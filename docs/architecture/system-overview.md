# نمای کلی سیستم TravelHub

> وضعیت: Phase 0 — این سند **معماری هدف** است. بخش «وضعیت پیاده‌سازی» در انتها می‌گوید امروز چه چیزی واقعاً وجود دارد.

## ۱. سیستم چه کاری انجام می‌دهد؟

TravelHub یک پلتفرم توزیع B2B است. آژانس مسافرتی (Tenant) از طریق یک API مرکزی، پرواز و هتل رزرو می‌کند، درخواست ویزا ثبت می‌کند، از کیف پول خود پرداخت می‌کند و کمیسیون می‌گیرد. GSA مجموعه‌ای از Tenantها را مدیریت می‌کند. Platform بالاترین سطح است و کل پلتفرم، سیاست‌های مالی و GSAها را کنترل می‌کند.

کاربران نهایی با این سیستم کار نمی‌کنند. مشتری آژانس مسافرتی است.

## ۲. بازیگران

| بازیگر | چه می‌خواهد | سطح دسترسی |
| --- | --- | --- |
| Platform Admin | مدیریت GSA، سیاست مالی، تنظیمات کلی | همه Tenantها |
| GSA Operator | مدیریت Tenantها، دیدن گزارش فروش زیرمجموعه | فقط Tenantهای خودش |
| Tenant Admin | مدیریت کاربر، Wallet، رزرو | فقط Tenant خودش |
| Reservation Agent | ساخت و پیگیری رزرو | فقط Tenant خودش |
| Finance Operator | تراکنش، تسویه، برگشت وجه | فقط Tenant خودش |
| ReadOnly User | مشاهده گزارش | فقط Tenant خودش |

## ۳. سرویس‌ها (معماری هدف)

| سرویس | مسئولیت در یک خط | داده مالک |
| --- | --- | --- |
| Identity | صدور Token، لاگین، Refresh | `Users`، `Roles`، `Clients` |
| Organization | سلسله‌مراتب Platform/GSA/Tenant، کاربر و Permission | `Gsas`، `Tenants`، `Memberships`، `Permissions` |
| Reservation | چرخه عمر رزرو پرواز/هتل | `Reservations`، `ReservationItems` |
| Wallet | حساب، دفتر کل، موجودی، انتقال | `Wallets`، `LedgerEntries` |
| Payment | پردازش پرداخت و Refund با Provider | `Payments`، `PaymentAttempts` |
| Notification | ارسال ایمیل/پیام و وضعیت لحظه‌ای | `Notifications` |
| ProviderSimulator | شبیه‌ساز Airline/Hotel/Visa Provider | ندارد (In-memory) |
| Gateway | نقطه ورود، Routing، Rate Limit | ندارد |

جزئیات مرز هر سرویس: [service-boundaries.md](service-boundaries.md).

## ۴. جریان اصلی (سناریو رزرو)

```text
Client
  │  POST /api/reservations (REST + JWT)
  ▼
YARP Gateway ──► Reservation.Api
                   │ 1. gRPC: Tenant و Permission  (Organization)
                   │ 2. gRPC: موجودی Wallet        (Wallet)
                   │ 3. REST: نرخ و ظرفیت          (ProviderSimulator)
                   │ 4. ثبت Reservation در وضعیت Pending (PostgreSQL + Outbox)
                   ▼
             RabbitMQ (Integration Event)
                   ├──► Wallet: Hold/Authorize
                   └──► Payment: Authorize
                          │
                          ▼
                   Saga (MassTransit State Machine)
                          │ موفق → SupplierBooked → Confirmed
                          └ خطا  → RefundPayment → Failed
                   │
                   ▼
             SignalR / WebSocket → به‌روزرسانی وضعیت برای کاربر
```

## ۵. اصول معماری

1. **Database per Service.** هیچ سرویس به جدول سرویس دیگر دست نمی‌زند. هیچ Join بین سرویس‌ها نداریم.
2. **مرزها بر اساس مسئولیت کسب‌وکار، نه Entity.** Visa داخل Reservation است چون چرخه عمرش با رزرو یکی است؛ یک Microservice برای هر جدول نمی‌سازیم.
3. **ارتباط همگام فقط برای Query کوتاه و لازم.** هر تغییر وضعیت در چند سرویس با Event و Saga انجام می‌شود.
4. **پول فقط `decimal` و فقط از طریق Ledger.** هیچ‌جا موجودی به‌صورت مستقیم `+=` نمی‌شود.
5. **هر عملیات حساس Idempotent است.** تکرار درخواست یا پیام، اثر مالی دوباره نمی‌سازد.
6. **هر درخواست قابل ردیابی است.** CorrelationId از Gateway تا Consumer منتقل می‌شود.

## ۶. ساختار مخزن

```text
src/BuildingBlocks/     پایه مشترک (Domain، Contracts، Testing، بعداً Messaging/Observability)
src/ApiGateway/         TravelHub.Gateway (YARP)
src/Services/<Name>/    <Name>.Domain / .Application / .Infrastructure / .Api
src/Clients/Admin.Web   Blazor Admin
src/Communication/      Contracts، gRPC Contracts، IntegrationEvents
tests/                  Unit، Integration، Contract، Architecture، E2E
deploy/                 compose، docker، kubernetes، helm، monitoring
docs/                   architecture، learning، decisions، scenarios، diagrams
planning/               برنامه فازها و گزارش هر فاز
```

## ۷. وضعیت پیاده‌سازی (صادقانه)

| مورد | وضعیت |
| --- | --- |
| Solution و BuildingBlocks.Domain/Contracts/Testing | ✅ ساخته شده |
| سرویس‌ها | ⬜ هنوز کد ندارند (Phase 1–2) |
| PostgreSQL، RabbitMQ، Redis، MinIO، Elasticsearch | ⬜ در Compose نیامده‌اند (Phase 3، 8، 11، 13) |
| Gateway، Observability، Kubernetes | ⬜ فازهای 10، 12، 14 |

## ۸. اسناد مرتبط

- [مدل دامنه](domain-model.md) · [نقشه Context](context-map.md) · [مرز سرویس‌ها](service-boundaries.md)
- [مالکیت داده](database-ownership.md) · [ارتباطات](communication-architecture.md)
- [امنیت](security-architecture.md) · [استقرار](deployment-architecture.md)
- [ADRها](../decisions/README.md)
