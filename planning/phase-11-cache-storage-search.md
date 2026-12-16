# Phase 11 — Cache, Storage & Search

**وضعیت:** ✅ کامل — با سرویس‌های واقعی Docker تست شد (با بدهی‌های ثبت‌شده)
**پیش‌نیاز:** Phase 4 و Phase 10
**تاریخ:** 2026-12-15

## 1. هدف آموزشی

Cache Aside، TTL، Invalidation، Cache Stampede، ذخیره‌سازی شیءمحور با Presigned URL و قوانین اعتبارسنجی فایل، و Index کردن داده در موتور جست‌وجو با فیلتر Tenant.

## 2. مسئله کسب‌وکار

- پروفایل Tenant در هر درخواست خوانده می‌شود؛ باید کش شود تا دیتابیس کمتر درگیر شود، اما بعد از Suspend نباید پاسخ قدیمی برگردد.
- مدارک ویزای رزرو باید جایی مشترک و امن ذخیره شوند و فقط با لینک کوتاه‌مدت خوانده شوند.
- جست‌وجوی رزرو بر اساس کد و ایمیل باید سریع و در محدوده‌ی Tenant باشد.

## 3. معماری و تصمیم‌ها

1. **Redis پشت `IDistributedCache`.** `BuildingBlocks.Caching` سرویس `ICacheService` را با Get/Set/Remove/GetOrSet ارائه می‌دهد. `Redis:Enabled=false` پیش‌فرض → `AddDistributedMemoryCache`؛ با `true` → `AddStackExchangeRedisCache`. بسته `Microsoft.Extensions.Caching.StackExchangeRedis` 10.0.15 (MIT).
2. **Cache Aside + Invalidation صریح.** `GetTenantHandler` از `GetOrSetAsync` با TTL ۵ دقیقه استفاده می‌کند. چهار هندلر نوشتن (Activate/Suspend/Reactivate/AddUser) بعد از `SaveChanges` کلید `tenant:{id}` را حذف می‌کنند.
3. **Cache Stampede.** `GetOrSetAsync` برای هر کلید یک `SemaphoreSlim` دارد و بعد از گرفتن قفل دوباره کش را بررسی می‌کند. قفل درون‌پردازشی است (بدهی ثبت‌شده).
4. **خطای کش کشنده نیست.** استثنای Redis در Get/Set/Remove گرفته و به‌صورت Miss/Warning رفتار می‌شود.
5. **MinIO SDK رسمی `Minio` 7.0.0 (Apache-2.0) روی هر S3 سازگار.** `BuildingBlocks.Storage` با `IDocumentStorage` و `MinioDocumentStorage`: Bucket خصوصی `visa-documents`، Presign با انقضای ۳۰۰ ثانیه، ساخت Bucket در اولین آپلود، `WithRegion` برای Presign بدون تماس شبکه. Image رسمی جامعه‌ی MinIO در ۲۰۲۶ از Docker Hub حذف شد؛ در Compose به‌جای آن `rustfs/rustfs` (متن‌باز و S3 سازگار) آمده و کد و SDK هیچ تغییری لازم نداشت.
6. **قوانین فایل در `DocumentRules`:** PDF/JPEG/PNG، حداکثر ۵MB، فایل خالی رد؛ کلید `tenant/{tenantId}/reservation/{reservationId}/{documentId}` ساخته می‌شود (نام فایل کاربر هرگز وارد کلید نمی‌شود). Endpointها: `POST /api/reservations/{id}/documents` (نیاز `ReservationCreate`) و `GET /api/reservations/{id}/documents/{documentId}` (نیاز `ReservationRead`)؛ ابتدا `GetReservationQuery` با محدوده‌ی Tenant اجرا می‌شود. با `Storage:Enabled=false` پاسخ `503 storage.disabled` است.
7. **Elasticsearch با HttpClient خام.** بدون کلاینت رسمی (Elastic License/SSPL)؛ `ElasticsearchReservationSearchIndex` در `Reservation.Infrastructure/Search` با `SearchOptions` از `BuildingBlocks.Search`. سند `ReservationSearchDocument` در `BuildingBlocks.Contracts`. `Search:Enabled=false` پیش‌فرض → `NullReservationSearchIndex`. Index با Mapping صریح (فیلد `tenantId` به‌صورت `keyword`) یک بار ساخته می‌شود؛ بدون آن Dynamic Mapping GUID را تکه‌تکه می‌کرد و فیلتر Tenant کار نمی‌کرد.
8. **Index کردن Best-Effort.** Index/Delete خطا را لاگ می‌کند و تغییر رزرو را نمی‌شکند. Index پس از Create/Confirm/Cancel/Fail و در `PaymentCompletedConsumer` و `ReservationSagaOutcomeConsumer` به‌روز می‌شود.
9. **جست‌وجو با فیلتر Tenant.** `GET /api/reservations/search?q=&tenantId=` → `SearchReservationsQuery`؛ Query بدنه `bool` با `filter: term tenantId` و `must: multi_match (code^3, customerEmail)` یا `match_all` برای متن خالی؛ `size=20`.
10. **Dragonfly کد جدا ندارد.** پروتکلش سازگار با Redis است؛ مستند `docs/learning/dragonfly.md` توضیح می‌دهد که با عوض کردن Image در Compose بدون تغییر کد کار می‌کند.

## 4. کارهای انجام‌شده (فایل به فایل)

### BuildingBlocks (سه پروژه جدید)

| پروژه | فایل‌ها | توضیح |
| --- | --- | --- |
| `BuildingBlocks.Caching` | `CacheOptions.cs`، `CacheKeys.cs`، `ICacheService.cs`، `DistributedCacheService.cs`، `CachingExtensions.cs` | Cache Aside، قفل Stampede، خطای غیرکشنده، `AddTravelHubCaching` |
| `BuildingBlocks.Storage` | `StorageOptions.cs`، `DocumentRules.cs`، `IDocumentStorage.cs`، `MinioDocumentStorage.cs`، `StorageServiceCollectionExtensions.cs` | اعتبارسنجی، کلید، آپلود، Presigned URL |
| `BuildingBlocks.Search` | `SearchOptions.cs` | Config مشترک جست‌وجو |
| `BuildingBlocks.Contracts` | `ReservationSearchDocument.cs` | مدل خواندنی Index |

### Organization

- `Organization.Application.csproj`: ارجاع به `BuildingBlocks.Caching`.
- `TenantHandlers.cs`: `GetTenantHandler` با Cache Aside؛ Invalidation در `ActivateTenantHandler`، `SuspendTenantHandler`، `ReactivateTenantHandler`، `AddTenantUserHandler`.
- `Organization.Api/Program.cs` و `appsettings.json`: `AddTravelHubCaching` و بخش `Redis`.

### Reservation

- `Reservation.Application`: `Abstractions/IReservationSearchIndex.cs` و `Abstractions/NullReservationSearchIndex.cs`، `Queries/SearchReservationsQuery`، `Handlers/SearchReservationsHandler`، `ReservationSearchMapper`، به‌روزرسانی Index در چهار هندلر نوشتن؛ ثبت Null در DI.
- `Reservation.Infrastructure`: `Search/ElasticsearchReservationSearchIndex.cs`، `Search/ReservationSearchExtensions.cs` (`AddReservationSearch`)؛ ارجاع به `BuildingBlocks.Search` و Packageهای `Microsoft.Extensions.Configuration.Binder` و `Microsoft.Extensions.Http`.
- `Reservation.Api`: `Documents/DocumentEndpoints.cs`، `Get /api/reservations/search` در `ReservationEndpoints.cs`، به‌روزرسانی Index در دو Consumer، `Program.cs` و `appsettings.json` (بخش‌های `Storage` و `Search`).

### زیرساخت و تست

- `docker-compose.yml`: سرویس‌های `redis` (6379)، `rustfs` (S3 روی 9000، Console روی 9001) و `elasticsearch` 8.17.0 (single-node، بدون Security) + Volume `travelhub-rustfs-data`. هر سه سرویس بالا آمدند و Health Check آن‌ها سبز شد.
- `tests/UnitTests/BuildingBlocks.UnitTests`: `CacheAndStorageTests.cs` (۵ تست Cache، ۸ تست DocumentRules، ۲ تست MinIO) و `SearchIndexTests.cs` (۵ تست Elasticsearch با Handler ساختگی، شامل ساخت Index با Mapping).
- `tests/IntegrationTests/TravelHub.Api.IntegrationTests`: `ReservationDocumentsTests.cs` با `FakeDocumentStorage` (۴ تست)، تست Cache Invalidation در `ApiIntegrationTests.cs` و `RealInfrastructureTests.cs` با سه تست روی سرویس‌های واقعی (وقتی Env تنظیم باشد): Redis، آپلود/دانلود Presigned روی RustFS و Index/Search/Update/Delete روی Elasticsearch.

## 5. دستورها و نتیجه Build/Test

```bash
dotnet build TravelHub.sln -v q --nologo     # Build succeeded، 0 Warning

TRAVELHUB_TEST_DB="Host=127.0.0.1;Port=55433;Database=travelhub_test;Username=travelhub" \
TRAVELHUB_TEST_REDIS="localhost:6379" \
TRAVELHUB_TEST_MINIO="localhost:9000" \
TRAVELHUB_TEST_ELASTICSEARCH="http://localhost:9200" \
  dotnet test TravelHub.sln --no-build --nologo -v q
```

نتیجه: **۱۳۷ تست سبز** — Unit: 80، Integration: 57 (۳ تست روی Redis، RustFS و Elasticsearch واقعی).

اشتباه‌های میانه‌ی کار:

1. `MinioDocumentStorage` هشدار CA1001 داشت (`SemaphoreSlim` Dispose نمی‌شد)؛ `IDisposable` پیاده شد.
1. Image رسمی `minio/minio` از Docker Hub حذف شده بود و `docker.elastic.co` در دسترس نبود؛ Elasticsearch از Image رسمی Docker Hub (`elasticsearch:8.17.0`) و ذخیره‌سازی شیء با `rustfs/rustfs` (S3 سازگار با MinIO SDK) راه‌اندازی شد. تست واقعی Elasticsearch نشان داد بدون Mapping صریح (`tenantId` به‌صورت `keyword`) فیلتر Tenant کار نمی‌کند؛ `EnsureIndexAsync` اضافه شد.
2. `Reservation.Infrastructure` به `Microsoft.Extensions.Configuration.Binder` (برای `Get<T>`) و `Microsoft.Extensions.Http` (برای `AddHttpClient`) نیاز داشت؛ به `Directory.Packages.props` اضافه شدند.
3. CA1859 در `DocumentEndpoints.StorageDisabled` → نوع بازگشتی `ProblemHttpResult`.
4. CA2016 در تست Stampede (توکن به `Task.Delay`) و CS8618 در Handler تست.

## 6. کامیت‌ها

| کامیت | موضوع |
| --- | --- |
| `feat(caching): add distributed cache with tenant cache-aside and invalidation` | BuildingBlocks.Caching + Organization |
| `feat(storage): add minio document storage and visa document endpoints` | BuildingBlocks.Storage + Reservation documents |
| `feat(search): add elasticsearch reservation index and search endpoint` | BuildingBlocks.Search + Reservation search |
| `test(phase-11): cover cache, document rules, minio presign and search index` | تست‌ها |
| `docs(phase-11): add caching, minio and elasticsearch guides with phase report` | مستندات + گزارش |
| `fix(search): create index mapping and verify real infra tests` | Mapping صریح Index، جایگزینی RustFS در Compose، سه تست واقعی |

## 7. مستندات آموزشی

- [redis-caching.md](../docs/learning/redis-caching.md)
- [dragonfly.md](../docs/learning/dragonfly.md)
- [minio-object-storage.md](../docs/learning/minio-object-storage.md)
- [elasticsearch.md](../docs/learning/elasticsearch.md)

## 8. بدهی فنی

1. **~~اجرای واقعی Redis/MinIO/Elasticsearch~~ انجام شد:** Docker Desktop در دسترس قرار گرفت. Redis 7، RustFS (S3 سازگار، جایگزین Image حذف‌شده‌ی MinIO) و Elasticsearch 8.17.0 با Compose بالا آمدند و سه تست در `RealInfrastructureTests` روی آن‌ها سبز شد. تست‌های API همچنان با `FakeDocumentStorage` اجرا می‌شوند تا به سرویس بیرونی وابسته نباشند.
2. **قفل Stampede درون‌پردازشی است:** چند Instance ممکن است هم‌زمان Factory را اجرا کنند؛ قفل توزیع‌شده (Redlock یا `SET NX PX`) اضافه نشده.
3. **Cache Invalidation فقط per-key است:** لیست Tenantها کش نمی‌شود؛ اگر بعداً کش شود باید Invalidation لیست هم اضافه شود.
4. **Index جست‌وجو Best-Effort است:** بدون Outbox/Retry؛ اگر Elasticsearch قطع باشد Index عقب می‌ماند. راه‌حل کامل: انتشار رویداد از Outbox و Consumer ایندکس‌کننده با Retry.
5. **Index فقط با اولین Index کردن ساخته می‌شود:** `EnsureIndexAsync` یک بار Index را با Mapping صریح می‌سازد؛ ساخت Index به‌صورت Migration/Startup جداگانه (با تحلیل‌گر فارسی و Synonym) انجام نشده است.
6. **`size=20` بدون صفحه‌بندی و Sort** در جست‌وجو.
7. **مدارک ویزا Metadata در دیتابیس ندارند:** فقط در MinIO هستند؛ اگر نیاز به لیست مدارک هر رزرو باشد، جدول Metadata لازم است.
8. **`Storage:Enabled=false` در `appsettings`** یعنی در Compose هم باید با Env روشن شود.
9. **`BuildingBlocks.Storage/IDocumentStorage` APIهای Delete/List ندارد.**

## 9. شروع فاز بعد

Phase 12 — Observability: OpenTelemetry، Structured Logging، Metrics، Tracing، Prometheus و Grafana. جزئیات: `planning/phase-12-observability.md`.
