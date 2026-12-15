# جست‌وجوی رزرو با Elasticsearch

## ۱. مسئله

جست‌وجوی متنی روی کد رزرو و ایمیل مشتری با `LIKE` در PostgreSQL هم کند است و هم امکاناتی مثل اولویت‌بندی فیلد و تحلیل متن ندارد. Elasticsearch یک موتور جست‌وجوی معکوس است: سندها را در Index می‌ریزد، متن را تحلیل می‌کند و پاسخ را با امتیاز (Score) برمی‌گرداند.

## ۲. تصمیم‌های معماری

1. **دیتابیس منبع حقیقت است، Index فقط یک کپی خواندنی.** هر تغییری روی Aggregate بعد از `SaveChangesAsync` سند جست‌وجو را هم به‌روز می‌کند: `Create`، `Confirm`، `Cancel`، `Fail` و همچنین Consumerهای پرداخت و نتیجه‌ی Saga.
2. **بدون کلاینت سنگین.** Elasticsearch HTTP API ساده دارد: `PUT /{index}/_doc/{id}?refresh=true`، `DELETE` و `POST /{index}/_search`. `ElasticsearchReservationSearchIndex` با `HttpClient` و `System.Text.Json` نوشته شد تا وابستگی و مسائل Licensing (Elastic License 2.0 / SSPL برای بسته‌های رسمی) نداشته باشیم.
3. **Index کردن Best-Effort است.** اگر Elasticsearch قطع باشد، خطا فقط Warning لاگ می‌شود و تغییر رزرو که در PostgreSQL ذخیره شده شکست نمی‌خورد. این انتخاب برای دسترس‌پذیری است؛ نتیجه‌اش امکان Stale بودن Index است که به‌عنوان بدهی ثبت شده است (راه‌حل کامل: Outbox رویداد به‌روزرسانی Index).
4. **`Search:Enabled=false` پیش‌فرض است.** در این حالت `NullReservationSearchIndex` ثبت می‌شود؛ نه تماس HTTP هست و نه Index لازم است. با `true`، `AddHttpClient<IReservationSearchIndex, ElasticsearchReservationSearchIndex>` ثبت می‌شود.
5. **فیلتر Tenant همیشه اعمال می‌شود.** کاربر Tenant فقط Tenant خودش را می‌بیند (`ClaimExtensions.Resolve`)؛ اپراتور پلتفرم می‌تواند `tenantId` بدهد یا همه را ببیند.

## ۳. شکل Query

```json
{
  "size": 20,
  "query": {
    "bool": {
      "filter": [ { "term": { "tenantId": "..." } } ],
      "must": [ { "multi_match": { "query": "RES-100", "fields": [ "code^3", "customerEmail" ] } } ]
    }
  }
}
```

- `filter` روی فیلدهای Exact مثل `tenantId` است: کش می‌شود و امتیاز نمی‌گیرد.
- `multi_match` روی `code` (با وزن ۳) و `customerEmail` جست‌وجو می‌کند. اگر `q` خالی باشد `match_all` جای آن می‌نشیند.

## ۴. Endpoint

`GET /api/reservations/search?q=RES-100[&tenantId=...]` — نیاز به `ReservationRead`. پاسخ فهرستی از `ReservationSearchDocument` است: `id`، `tenantId`، `code`، `customerEmail`، `status`، `totalAmount`، `currency`.

مسیر `search` پیش از `/{reservationId:guid}` ثبت شده و Route Constraint `guid` هم مانع تعارض می‌شود.

## ۵. Index و Refresh

- `EnsureIndexAsync` یک بار Index را با Mapping صریح می‌سازد: `tenantId`، `id`، `status`، `currency` به‌صورت `keyword` و `code` و `customerEmail` به‌صورت `text` با زیرفیلد `keyword` و `totalAmount` به‌صورت `double`. بدون این Mapping، Elasticsearch فیلد `tenantId` را `text` می‌ساخت و GUID در تکه‌ها شکسته می‌شد و فیلتر Tenant هیچ نتیجه‌ای نمی‌داد؛ تست واقعی همین را نشان داد. پاسخ `400` یعنی Index از قبل وجود دارد.
- `?refresh=true` باعث می‌شود سند بلافاصله قابل جست‌وجو باشد (در تولید معمولاً Refresh را به Elasticsearch می‌سپاریم).
- Queryها `size=20` ثابت دارند؛ صفحه‌بندی و `sort` به فاز بعد موکول شد.

## ۶. تست

تست‌های `ElasticsearchReservationSearchIndexTests` با یک `HttpMessageHandler` ساختگی اجرا می‌شوند و **کد واقعی** Index را اجرا می‌کنند:

- Index → `PUT /reservations/_doc/{id}?refresh=true` با JSON سند.
- خطای `500` یا خطای شبکه → بدون استثنا (Best-Effort).
- Search → `POST /reservations/_search` با فیلتر Tenant و `multi_match` روی `code^3` و `customerEmail`؛ پاسخ سند را برمی‌گرداند.
- `q` خالی → `match_all` داخل فیلتر Tenant.

- تست واقعی `RealInfrastructureTests` با `TRAVELHUB_TEST_ELASTICSEARCH=http://localhost:9200` روی Elasticsearch 8.17.0 اجرا شد: Index دو سند از دو Tenant، فیلتر Tenant، جست‌وجوی متنی، به‌روزرسانی وضعیت و حذف سند.

## ۷. تمرین

1. `docker compose up -d elasticsearch`، `Search:Enabled=true` را روشن کن و یک رزرو بساز.
2. `curl "http://localhost:9200/reservations/_search?pretty"` را ببین و سند Indexشده را پیدا کن.
3. یک رزرو را Confirm کن و ببین `status` در Index عوض می‌شود.
4. Elasticsearch را خاموش کن و رزرو بساز؛ باید `201` بگیری و فقط Warning ببینی.
