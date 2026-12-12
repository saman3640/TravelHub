# مرز سرویس‌ها

برای هر سرویس مشخص می‌کنیم: چه چیزی مالک است، چه API دارد، چه Event می‌دهد و چه Event می‌گیرد. اگر این چهار مورد روشن نباشد، مرز اشتباه است.

> قاعده: یک Microservice برای هر Entity نمی‌سازیم. مرز از **مسئولیت کسب‌وکار** و **استقلال داده** می‌آید.

## ۱. Identity

| مورد | مقدار |
| --- | --- |
| مسئولیت | احراز هویت، صدور و چرخش Token، مدیریت OAuth Client |
| مالک داده | `AspNetUsers`، `AspNetRoles`، `OpenIddictApplications`، `RefreshTokens` |
| API | `POST /connect/token`، `POST /api/auth/login`، `POST /api/auth/refresh` |
| منتشر می‌کند | `UserRegistered` (اختیاری) |
| مصرف می‌کند | هیچ |
| چرا جدا؟ | مسیر امنیتی باید مستقل Scale شود و رمز و Token هرگز در سرویس‌های کسب‌وکار ذخیره نشود |

## ۲. Organization

| مورد | مقدار |
| --- | --- |
| مسئولیت | سلسله‌مراتب Platform/GSA/Tenant، کاربران سازمانی، نقش و Permission، Audit سطح سازمان |
| مالک داده | `Gsas`، `Tenants`، `TenantMembers`، `Roles`، `RolePermissions`، `Customers` |
| API (REST) | `/api/gsas`، `/api/tenants`، `/api/tenants/{id}/users`، `/api/me/permissions` |
| gRPC | `GetTenant(tenantId)`، `CheckPermission(subjectId, tenantId, permission)`، `StreamTenantUpdates` |
| منتشر می‌کند | `TenantCreated`، `TenantSuspended`، `TenantUserAdded` |
| مصرف می‌کند | `ReservationConfirmed` (برای گزارش مصرف، اختیاری) |
| چرا جدا؟ | سلسله‌مراتب سازمان کلید Tenant Isolation در همه سرویس‌هاست و باید یک Source of Truth داشته باشد |

## ۳. Reservation

| مورد | مقدار |
| --- | --- |
| مسئولیت | کشف قیمت (از Provider)، چرخه عمر رزرو پرواز/هتل، درخواست ویزا و مدارک، هماهنگی Saga |
| مالک داده | `Reservations`، `ReservationItems`، `VisaRequests`، `VisaDocuments`، `Providers`، `Outbox`، `Inbox` |
| API (REST) | `/api/reservations`، `/api/flights/search`، `/api/hotels/search`، `/api/visa-requests` |
| gRPC Client | Wallet (موجودی)، Organization (Tenant/Permission) |
| منتشر می‌کند | `ReservationRequested`، `ReservationConfirmed`، `ReservationFailed`، `VisaSubmitted` |
| مصرف می‌کند | `PaymentAuthorized`، `PaymentFailed`، `FundsHeld`، `FundsReleased` |
| چرا رزرو و ویزا یک سرویس؟ | ویزا در عمل بخشی از یک پرونده سفر است؛ چرخه عمرش با رزرو گره خورده و به همان Tenant و Reservation وابسته است. جدا کردن آن در این مرحله یک Network hop اضافه بدون استقلال واقعی می‌سازد |

## ۴. Wallet

| مورد | مقدار |
| --- | --- |
| مسئولیت | حساب هر سطح، دفتر کل دوطرفه، موجودی، Hold/Release، انتقال بین سطوح، نرخ تبدیل |
| مالک داده | `Wallets`، `LedgerAccounts`، `LedgerEntries`، `Transactions`، `IdempotencyRecords` |
| API (REST) | `/api/wallets/{id}/balance`، `/api/wallets/{id}/transactions`، `POST /api/transfers` |
| gRPC | `GetBalance(walletId)`، `GetCreditLimit(tenantId)`، `StreamBalanceChanges` |
| منتشر می‌کند | `FundsHeld`، `FundsReleased`، `FundsTransferred`، `TransactionReversed` |
| مصرف می‌کند | `ReservationRequested` (Hold)، `ReservationFailed` (Release) |
| چرا جدا؟ | تنها سرویسی است که پول را تغییر می‌دهد. باید مستقل Audit، مستقل Deploy و مستقل تست شود |

## ۵. Payment

| مورد | مقدار |
| --- | --- |
| مسئولیت | ارتباط با Provider پرداخت، ثبت تلاش، Authorize/Capture/Void/Refund، تسویه |
| مالک داده | `Payments`، `PaymentAttempts`، `Refunds` |
| API (REST) | `/api/payments`، `/api/payments/{id}` |
| منتشر می‌کند | `PaymentAuthorized`، `PaymentCaptured`، `PaymentFailed`، `RefundCompleted` |
| مصرف می‌کند | `ReservationRequested` |
| چرا از Wallet جدا؟ | Wallet «پول داخلی پلتفرم» است و Payment «پول از دنیای بیرون». قواعد، شکست‌ها و Providerشان کاملاً متفاوت است. اگر یکی شوند، Refund بیرونی و Reversal داخلی قاطی می‌شوند |

## ۶. Notification

| مورد | مقدار |
| --- | --- |
| مسئولیت | ارسال ایمیل/SMS (Simulator)، نگه‌داری تاریخچه ارسال، SignalR Hub برای وضعیت |
| مالک داده | `Notifications`، `DeliveryAttempts` |
| API (REST) | `/api/notifications` (خواندن تاریخچه خود Tenant) |
| Hub | `/hubs/notifications` (Group به ازای `tenant:{id}`) |
| منتشر می‌کند | `NotificationSent`، `NotificationFailed` |
| مصرف می‌کند | `ReservationConfirmed`، `ReservationFailed`، `PaymentFailed`، `VisaApproved` |
| چرا جدا؟ | ارسال پیام کند و پرخطاست. نباید رزرو را کند یا Fail کند |

## ۷. ProviderSimulator

| مورد | مقدار |
| --- | --- |
| مسئولیت | شبیه‌سازی Airline/Hotel/Visa Provider: تأخیر، خطای تصادفی، ظرفیت محدود |
| مالک داده | ندارد (In-memory + Seed) |
| API | `GET /api/flights/search`، `POST /api/flights/book`، `GET /api/hotels/search`، `POST /api/hotels/book` |
| چرا جدا؟ | جای Provider واقعی را می‌گیرد و ابزار تست Failure Scenario است (Timeout، خطای 500، ظرفیت تمام) |

## ۸. Gateway

| مورد | مقدار |
| --- | --- |
| مسئولیت | Reverse Proxy، Routing، Rate Limit، CorrelationId، مسیر gRPC-Web در صورت نیاز |
| مالک داده | ندارد |
| چرا جدا؟ | کلاینت نباید آدرس داخلی سرویس‌ها را بشناسد |

## ۹. چه چیزی این مرزها را نقض می‌کند؟

- Query مستقیم به جدول سرویس دیگر (`SELECT` از `Tenants` در Reservation).
- Join بین دو DbContext.
- برگرداندن Entity سرویس خودی به سرویس دیگر.
- Event عمومی که دامنه داخلی را لو می‌دهد (مثلاً `LedgerEntryCreated` به بیرون؛ خروجی باید `FundsTransferred` باشد).
- Sync call زنجیره‌ای بیش از دو سطح (A → B → C → D) در یک درخواست کاربر.
