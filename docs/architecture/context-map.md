# نقشه Context (Context Map)

> **Bounded Context (زمینه محدود):** مرزی که در آن یک مدل و یک زبان مشترک معتبر است. کلمه `User` در Identity (هویت ورود) و Organization (عضو سازمان) دو معنی متفاوت دارد؛ به همین دلیل دو Context است.

> **Microservice:** واحد استقرار. یک Bounded Context می‌تواند یک Microservice باشد، ولی لازم نیست. در این پروژه هر Context = یک سرویس، چون استقلال داده و استقرار همه آن‌ها لازم است.

## ۱. فهرست Contextها

| Context | مسئولیت اصلی | نوع رابطه با بقیه |
| --- | --- | --- |
| Identity | احراز هویت، Token، Refresh، Client | Upstream برای همه |
| Organization | Platform/GSA/Tenant/User/Permission | Upstream برای تقریباً همه |
| Wallet | حساب، دفتر کل، انتقال، Hold | Downstream از Organization |
| Payment | پرداخت و Refund با Provider | Downstream از Organization و Reservation |
| Reservation | رزرو پرواز/هتل/ویزا | Upstream برای Wallet و Payment |
| Notification | ارسال پیام و وضعیت زنده | Downstream از همه |
| Reporting (آینده) | گزارش تحلیلی، خواندن از Event | Downstream |

## ۲. نمودار

```mermaid
graph LR
    ID[Identity<br/>هویت و Token]
    ORG[Organization<br/>سازمان و مجوز]
    RES[Reservation<br/>رزرو و ویزا]
    WAL[Wallet<br/>حساب و دفتر کل]
    PAY[Payment<br/>پرداخت]
    NOT[Notification<br/>اطلاع‌رسانی]
    PROV[ProviderSimulator<br/>تأمین‌کننده جعلی]

    ID -- "JWT / OIDC" --> ORG
    ID -- "JWT" --> RES
    ORG -- "gRPC: Tenant + Permission" --> RES
    RES -- "Command: Hold / Authorize" --> WAL
    RES -- "Command: Authorize / Refund" --> PAY
    RES -- "REST: نرخ و ظرفیت" --> PROV
    PAY -- "Integration Event: PaymentAuthorized" --> RES
    WAL -- "Integration Event: FundsHeld" --> RES
    RES -- "Integration Event: StatusChanged" --> NOT
    PAY -- "Integration Event" --> NOT
```

## ۳. الگوی رابطه هر جفت

### Identity → همه: Shared Kernel در سطح قرارداد

- Identity فقط Token صادر می‌کند. Claimها قرارداد مشترک‌اند (`sub`، `tenant_id`، `gsa_id`، `permissions`).
- هیچ سرویسی رمز کاریرا نمی‌بیند. هیچ سرویسی جدول `Users` را نمی‌خواند.

### Organization → Reservation: Customer/Supplier با gRPC

- Reservation مشتری است و Organization تأمین‌کننده. قرارداد gRPC نسخه‌دار است (`v1`).
- اگر Organization در دسترس نباشد، Reservation باید **Fail closed** کند: بدون تأیید Tenant و Permission هیچ رزروی ساخته نمی‌شود.

### Reservation → Wallet و Payment: Command با پیام

- Reservation می‌گوید «این رزرو نیاز به Hold دارد»، نمی‌گوید «موجودی را کم کن». Wallet مالک تصمیم مالی است.
- پاسخ با Integration Event برمی‌گردد، نه Response همگام. این پایه Saga است.

### Reservation → ProviderSimulator: Anti-Corruption Layer

- پاسخ Provider بیرونی در `FlightOffer` و `HotelOffer` نگاشت می‌شود. مدل Provider هرگز وارد دامنه نمی‌شود.
- در آینده اگر Provider واقعی جایگزین شود، فقط لایه ACL تغییر می‌کند.

### همه → Notification: Downstream بدون وابستگی برگشتی

- Notification هیچ‌وقت Source of Truth نیست. شکست آن باعث شکست رزرو نمی‌شود.
- فقط Event مصرف می‌کند و نتیجه ارسال را در دیتابیس خودش ثبت می‌کند.

## ۴. قواعد مرزی

1. یک Context فقط داده خودش را می‌خواند و می‌نویسد.
2. اشتراک مدل بین دو Context ممنوع است، مگر در `BuildingBlocks.Contracts` (قرارداد پیام) یا `TravelHub.Grpc.Contracts` (قرارداد gRPC).
3. هر Integration Event پسوند نسخه دارد و هرگز تغییر شکسته نمی‌گیرد.
4. اگر دو Context نیاز به داده یکدیگر دارند، یکی مالک است؛ دیگری کپی می‌کند یا می‌پرسد.
5. نام کلاس‌ها بین Contextها می‌تواند تکراری باشد. `Tenant` در Organization یک Aggregate است؛ در Reservation فقط `TenantId` است.

## ۵. چرا Reporting سرویس مستقل نشده است (فعلاً)

Reporting نیاز به خواندن داده چند سرویس دارد. اگر آن را زود بسازیم، مجبور می‌شویم یا به دیتابیس بقیه وصل شود (نقض مالکیت داده) یا Query همگام سنگین بزنیم. تصمیم: بعد از پایدار شدن Eventها، Reporting از Eventها تغذیه می‌شود. تا آن زمان گزارش‌های ساده در همان سرویس مالک داده انجام می‌شوند.
