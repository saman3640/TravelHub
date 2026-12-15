# کش با Redis — Cache Aside، TTL و Invalidation

## ۱. مسئله

پروفایل Tenant تقریباً در هر درخواست خوانده می‌شود، اما کم تغییر می‌کند. خواندن مستقیم از PostgreSQL برای هر درخواست هم دیتابیس را درگیر می‌کند و هم Latency را بالا می‌برد. راه‌حل رایج، نگه‌داشتن یک کپی کوتاه‌مدت در حافظه‌ی خارج از سرویس (Redis) است تا چند Instance آن را به اشتراک بگذارند.

## ۲. الگوی Cache Aside

```
خواندن:
  Get(key) ── hit ──► برگردان مقدار
      │
     miss
      ▼
  خواندن از دیتابیس ──► Set(key, value, TTL) ──► برگردان مقدار

نوشتن:
  SaveChanges در دیتابیس ──► Remove(key)
```

نکته‌ی مهم: کش **منبع حقیقت نیست**. دیتابیس همیشه درست است و کش فقط یک کپی است. در `TenantHandlers.cs`، هندلر `GetTenantHandler` از `GetOrSetAsync` استفاده می‌کند و هندلرهای نوشتن (`Activate`، `Suspend`، `Reactivate`، `AddTenantUser`) بعد از `SaveChangesAsync` کلید را حذف می‌کنند. TTL پنج دقیقه‌ای فقط تور ایمنی است؛ درستی پاسخ به Invalidation وابسته است نه به TTL.

## ۳. تصمیم‌ها در TravelHub

1. **`BuildingBlocks.Caching`** روی `IDistributedCache` می‌نشیند. سرویس‌ها فقط `ICacheService` را می‌بینند و نمی‌دانند Redis پشت آن است یا Memory.
2. **`Redis:Enabled=false` پیش‌فرض است.** در این حالت `AddDistributedMemoryCache()` ثبت می‌شود تا تست‌ها و اجرای محلی بدون Redis کار کنند. با `true`، `AddStackExchangeRedisCache` با `ConnectionString` و `InstanceName` ثبت می‌شود.
3. **کلیدها یک‌جا در `CacheKeys` ساخته می‌شوند:** `tenant:{tenantId}`. `InstanceName` (`travelhub:`) جلوتر از همه می‌نشیند تا چند سرویس بتوانند یک Redis مشترک داشته باشند.
4. **خطای Redis کشنده نیست.** `DistributedCacheService` در Get/Set/Remove استثنای غیر Cancel را می‌گیرد، Warning لاگ می‌کند و مثل Cache Miss رفتار می‌کند. قطع بودن Redis فقط Latency را زیاد می‌کند، پاسخ را خراب نمی‌کند.
5. **Cache Stampede:** اگر ده درخواست هم‌زمان روی کلید خالی برسند، همه‌شان به دیتابیس می‌زنند. `GetOrSetAsync` برای هر کلید یک `SemaphoreSlim` دارد؛ فقط یکی Factory را اجرا می‌کند و بقیه بعد از آزاد شدن قفل، مقدار را از کش می‌خوانند.

## ۴. محدودیت قفل per-key

قفل درون یک Process است. اگر دو Instance هم‌زمان Miss بخورند، هر کدام یک بار Factory را اجرا می‌کنند (درست است، فقط دو بار هزینه دارد). برای قفل توزیع‌شده می‌شود از Redis `SET NX PX` یا Redlock استفاده کرد؛ در این فاز لازم نبود و به‌عنوان بدهی ثبت شده است.

## ۵. Package و Licensing

`Microsoft.Extensions.Caching.StackExchangeRedis` 10.0.15 — مجوز MIT، بخشی از Microsoft.Extensions، سازگار با .NET 10. در `Directory.Packages.props` Pin شده است.

## ۶. تست

- `CacheServiceTests` با `MemoryDistributedCache` واقعی: Miss → Factory یک بار، Hit → Factory دیگر اجرا نمی‌شود، Remove → Factory دوباره، ۱۲ فراخوانی هم‌زمان → Factory فقط یک بار، کش خراب → Miss/بدون استثنا، ثبت DI با `Redis:Enabled=false`.
- تست یکپارچه `OrganizationApiTests`: ساخت GSA و Tenant → Activate → GET (کش می‌شود، Active) → Suspend → GET (باید Suspended باشد). اگر Invalidation حذف شود این تست قرمز می‌شود.
- تست با Redis واقعی اجرا نشد چون Docker Hub در این محیط مسدود است؛ `docker compose up -d redis` روی ماشین با دسترسی Docker همین تست‌ها را با Redis واقعی اجرا می‌کند (کافی است `Redis:Enabled=true` شود).

## ۷. تمرین

1. `docker compose up -d redis` سپس `Redis:Enabled=true` را در `Organization.Api` روشن کن و با `redis-cli KEYS 'travelhub:*'` کلیدها را ببین.
2. TTL را صفر یا کوتاه کن و ببین بعد از انقضا دوباره از دیتابیس خوانده می‌شود.
3. Invalidation را موقتاً کامنت کن و تست یکپارچه را اجرا کن تا Cache Stale را ببینی.
