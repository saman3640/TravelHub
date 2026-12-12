# مالکیت داده (Database Ownership)

> **Database per Service:** هر سرویس دیتابیس منطقی خودش را دارد و فقط خودش به آن می‌نویسد. سرویس دیگر برای رسیدن به داده، API یا Event می‌خواهد — نه اتصال به جدول.

## ۱. جدول مالکیت

| سرویس | Database | Schema اصلی | جدول‌های کلیدی |
| --- | --- | --- | --- |
| Identity | `travelhub_identity` | `public` | `AspNetUsers`، `AspNetUserRoles`، `OpenIddictApplications`، `OpenIddictTokens` |
| Organization | `travelhub_organization` | `org` | `Gsas`، `Tenants`، `TenantMembers`، `Roles`، `RolePermissions`، `Customers`، `AuditLogs` |
| Reservation | `travelhub_reservation` | `res` | `Reservations`، `ReservationItems`، `VisaRequests`، `VisaDocuments`، `Providers` |
| Wallet | `travelhub_wallet` | `wal` | `Wallets`، `LedgerAccounts`، `LedgerEntries`، `Transactions` |
| Payment | `travelhub_payment` | `pay` | `Payments`، `PaymentAttempts`، `Refunds` |
| Notification | `travelhub_notification` | `ntf` | `Notifications`، `DeliveryAttempts` |
| هر سرویس | همان دیتابیس خودش | همان Schema | `OutboxMessages`، `InboxMessages`، `IdempotencyRecords` |

در محیط آموزشی یک Instance از PostgreSQL کافی است، اما **Database و User جدا** برای هر سرویس ساخته می‌شود و حق دسترسی هر User فقط به Database خودش است. این تفاوت بین «یک PostgreSQL» و «یک دیتابیس مشترک» است.

## ۲. قواعد سخت

1. **Cross-Service Join ممنوع.** اگر Query نیاز به داده دو سرویس دارد، جواب یکی از این‌هاست: کپی داده از Event، اضافه کردن فیلد در Event، یا خواندن با API.
2. **Migration فقط با کد سرویس خودش.** هیچ‌کس مستقیم روی Schema سرویس دیگر `ALTER` نمی‌زند.
3. **Transaction فقط داخل یک سرویس.** یک `SaveChanges` نمی‌تواند دو دیتابیس را Atomic کند. برای بین سرویس‌ها: Saga + Outbox.
4. **Foreign Key بین دیتابیس‌ها وجود ندارد.** ارجاع به `TenantId` یک مقدار منطقی است، نه FK. Integrity با Event و Validation کنترل می‌شود.
5. **Read Model مخصوص خودش.** اگر `Reservation` نیاز دارد نام Tenant را نشان دهد، یک ستون `TenantName` (Snapshot در زمان رزرو) نگه می‌دارد.

## ۳. داده تکراری و Snapshot

| داده | مالک | کپی در سرویس دیگر؟ | چرا |
| --- | --- | --- | --- |
| `TenantId` | Organization | بله، در همه | شناسه، فقط ارجاع منطقی |
| `TenantName` | Organization | Snapshot در Reservation | نام در زمان رزرو باید ثابت بماند |
| `Permissions` | Organization | داخل JWT (کوتاه‌عمر) | جلوگیری از Sync call در هر درخواست |
| `AvailableBalance` | Wallet | نه | باید همیشه از مالک خوانده شود |
| `ReservationStatus` | Reservation | Cache کوتاه در Notification | فقط برای نمایش |

## ۴. چرا Cache داده مالی خطرناک است؟

موجودی Wallet اگر در سرویس دیگر Cache شود، ممکن است دو رزرو هم‌زمان موجودی یکسان را ببینند و هر دو تأیید شوند. تصمیم پروژه: موجودی همیشه از Wallet (gRPC یا API) با TTL صفر خوانده می‌شود؛ فقط نرخ ارز و کاتالوگ Cache می‌شوند.

## ۵. Concurrency

| سرویس | روش |
| --- | --- |
| Wallet | Optimistic Concurrency با `xmin` + Transaction + بازخوانی موجودی داخل Transaction |
| Organization | Unique Index روی `Code`، Update معمولی |
| Reservation | `xmin` روی Aggregate، جلوگیری از دوبار Confirm |

## ۶. Migration و نسخه‌دهی

- نام Migration: `<Verb><Subject>` مثل `AddLedgerUniqueReference`.
- هر Migration باید روی دیتابیس خالی و روی دیتابیس با داده تست شود.
- Migration مخرب (Drop Column) دو مرحله‌ای است: اول کد را از ستون جدا کن، بعد Drop کن.
- در Compose، Migration با `dotnet ef database update` در Startup یا Job جدا اجرا می‌شود (تصمیم نهایی: Job جدا، تا چند Instance هم‌زمان Race نکنند).

## ۷. بکاپ و بازیابی (محیط آموزشی)

- PostgreSQL: Volume محلی + `pg_dump` در `deploy/scripts/backup.sh`.
- MinIO: Bucket نسخه‌دار برای فایل ویزا.
- مقدار واقعی RPO/RTO در محیط آموزشی تعهد نمی‌شود؛ در سند عملیات (Phase 13) ثبت می‌شود.

## ۸. وضعیت پیاده‌سازی

هیچ دیتابیسی هنوز ساخته نشده است. Phase 3 اولین Migration را برای Organization می‌سازد.
