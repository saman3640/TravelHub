# ذخیره‌سازی فایل با MinIO (شیءمحور)

## ۱. مسئله

مدارک ویزا (اسکن پاسپورت، PDF) نباید در دیتابیس یا دیسک سرویس ذخیره شوند. سرویس‌ها ممکن است جابه‌جا یا چند Instance شوند و فایل باید بین آن‌ها مشترک باشد. ذخیره‌سازی شیءمحور (Object Storage) فایل را با یک کلید در Bucket نگه می‌دارد و MinIO همان API S3 را به‌صورت متن‌باز و قابل اجرا در Local فراهم می‌کند.

## ۲. مدل داده و امنیت

- Bucket: `visa-documents` — **خصوصی** است؛ خواندن مستقیم ندارد.
- کلید شیء: `tenant/{tenantId}/reservation/{reservationId}/{documentId}`. پیشوند Tenant و Reservation یعنی دو مستأجر هرگز در یک مسیر نمی‌نشینند.
- آپلود فقط از طریق API انجام می‌شود: اول `GetReservationQuery` با محدوده‌ی Tenant اجرا می‌شود (اگر رزرو مال Tenant دیگر باشد `404 reservation.not_found`)، بعد قوانین فایل بررسی می‌شوند.
- قوانین در `DocumentRules`: فقط `application/pdf`، `image/jpeg`، `image/png`؛ حجم حداکثر ۵ مگابایت (`Storage:MaxFileBytes`)؛ فایل خالی رد می‌شود. کدها: `document.type_not_allowed`، `document.empty`، `document.too_large` — همه `400`.
- دانلود با **Presigned URL** انجام می‌شود: سرویس با کلیدهای خودش یک URL امضاشده می‌سازد که فقط ۳۰۰ ثانیه (`Storage:PresignExpirySeconds`) اعتبار دارد. Secret در URL نیست؛ امضا (HMAC) هست و با انقضای URL باطل می‌شود. کلاینت هرگز کلید MinIO را نمی‌بیند.

## ۳. API

| متد | مسیر | Permission | پاسخ |
| --- | --- | --- | --- |
| `POST` | `/api/reservations/{id}/documents` | `ReservationCreate` (+ `ReservationRead` گروه) | `201` با `id`، `key`، `url`، `expiresInSeconds` |
| `GET` | `/api/reservations/{id}/documents/{documentId}` | `ReservationRead` | `200` با Presigned URL تازه |

اگر `Storage:Enabled=false` باشد، هر دو مسیر `503` با کد `storage.disabled` برمی‌گردانند. در تست‌ها همان `IDocumentStorage` با یک Fake عوض می‌شود تا قوانین و کنترل دسترسی واقعی API تست شوند.

## ۴. پیاده‌سازی

- `BuildingBlocks.Storage`: `StorageOptions`، `DocumentRules`، `IDocumentStorage`، `MinioDocumentStorage`، `AddTravelHubDocumentStorage`.
- SDK رسمی MinIO (`Minio` 7.0.0، مجوز Apache-2.0) استفاده شد.
- کلاینت با `WithRegion(options.Region)` ساخته می‌شود تا Presign محلی باشد و برای امضا به تماس شبکه با سرور نیاز نباشد.
- Bucket در اولین آپلود با `BucketExistsAsync`/`MakeBucketAsync` و یک `SemaphoreSlim` ساخته می‌شود (یک بار در طول عمر سرویس).
- `UploadAsync` بعد از `PutObjectAsync` همان Presigned URL را برمی‌گرداند.

## ۵. MinIO در برابر S3 و دیسک

| موضوع | MinIO | S3 | دیسک محلی |
| --- | --- | --- | --- |
| API | S3 | S3 | فایل‌سیستم |
| اجرا روی ماشین خودمان | ✅ | ❌ | ✅ |
| چند Instance | ✅ | ✅ | فقط با Volume مشترک |
| دسترسی موقت | Presigned URL | Presigned URL | ندارد |

کد فقط به `IDocumentStorage` وابسته است؛ مهاجرت به S3 با تغییر Config و کلاینت ممکن است.

## ۶. تست

- `DocumentRulesTests`: نوع مجاز، exe رد، فایل خالی، حجم زیاد، ساخت کلید.
- `MinioDocumentStorageTests`: Presigned URL شامل `X-Amz-Expires=300` و `X-Amz-Signature` است و Secret در آن نیست؛ آپلود نوع غیرمجاز قبل از هر تماس ذخیره‌سازی رد می‌شود.
- `ReservationDocumentsTests` (یکپارچه، `FakeDocumentStorage`): آپلود PDF → `201` با کلید زیر Tenant؛ آپلود exe → `400 document.type_not_allowed`؛ Tenant دیگر → `404`؛ مالک → URL امضاشده.
- تست واقعی با `TRAVELHUB_TEST_MINIO=localhost:9000` روی RustFS اجرا شد: آپلود PDF، Presigned URL با `X-Amz-Expires=120` و دانلود با همان محتوا.

## ۷. وضعیت Image در ۲۰۲۶

MinIO انتشار Image جامعه‌ی خود را متوقف کرد و `minio/minio` از Docker Hub حذف شد. چون کد فقط پروتکل S3 را می‌شناسد، `docker-compose.yml` به‌جای آن `rustfs/rustfs` را اجرا می‌کند (S3 سازگار، متن‌باز) و SDK همان `Minio` 7.0.0 مانده است. تست واقعی `RealInfrastructureTests` آپلود PDF، ساخت Presigned URL و دانلود همان بایت‌ها را روی RustFS تأیید کرد.

## ۸. تمرین

1. `docker compose up -d minio`، `Storage:Enabled=true` را روشن کن و در کنسول `http://localhost:9001` (کاربر `travelhub` / رمز `travelhub-secret`) فایل آپلودشده را ببین.
2. URL را بعد از ۵ دقیقه باز کن تا انقضا را ببینی.
3. یک فایل با نام `../etc/passwd` آپلود کن؛ چون کلید از IDها ساخته می‌شود نه از نام فایل، مسیر دلخواه هرگز پذیرفته نمی‌شود.
