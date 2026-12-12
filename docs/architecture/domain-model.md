# مدل دامنه TravelHub

این سند مدل دامنه را قبل از پیاده‌سازی تعریف می‌کند، تا کد از مدل پیروی کند و نه برعکس.

> اصطلاحات کلیدی:
> **Entity (موجودیت):** شیئی با هویت پایدار. دو Entity با Id یکسان، برابرند.
> **Value Object (شیء ارزشی):** مفهوم تغییرناپذیر بدون هویت. برابری بر اساس مقادیر.
> **Aggregate Root (ریشه تجمیع):** تنها نقطه ورود به یک خوشه از اشیاء. مرز تراکنش و مرز Invariant.
> **Invariant (شرط همیشگی):** قاعده‌ای که در هر لحظه باید برقرار باشد.

## ۱. جدول موجودیت‌ها

| نام | نوع | Bounded Context | توضیح |
| --- | --- | --- | --- |
| `Platform` | Root Entity (Singleton) | Organization | تنظیمات سطح پلتفرم |
| `Gsa` | Aggregate Root | Organization | نماینده فروش عمومی |
| `Tenant` | Aggregate Root | Organization | آژانس مسافرتی |
| `OrganizationUser` | Entity (داخل Tenant) | Organization | کاربر متعلق به یک Tenant |
| `TenantMembership` | Entity | Organization | رابطه کاربر و Tenant و نقش |
| `Role` | Entity | Organization | مجموعه Permission |
| `Permission` | Value Object | Organization | کد دسترسی مثل `Tenant.CreateReservations` |
| `Customer` | Entity (داخل Tenant) | Organization | مشتری نهایی آژانس (مسافر) |
| `Wallet` | Aggregate Root | Wallet | کیف پول یک سطح سازمانی |
| `LedgerAccount` | Entity (داخل Wallet) | Wallet | حساب بدهکار/بستانکار |
| `LedgerEntry` | Entity (Immutable) | Wallet | یک سطر دفتر کل |
| `Money` | Value Object | Wallet / Reservation | مبلغ + Currency |
| `Currency` | Value Object | مشترک | کد ISO 4217 |
| `ExchangeRate` | Value Object | Wallet | نرخ تبدیل با مبدأ و مقصد |
| `Transaction` | Aggregate Root | Wallet | عملیات مالی (Transfer، Deposit، Reversal) |
| `IdempotencyRecord` | Entity | Wallet / Payment | کلید یکتای درخواست تکراری |
| `Payment` | Aggregate Root | Payment | پرداخت یک رزرو |
| `PaymentAttempt` | Entity | Payment | تلاش با Provider |
| `Reservation` | Aggregate Root | Reservation | رزرو پرواز یا هتل |
| `ReservationItem` | Entity | Reservation | بخشی از رزرو (پرواز/اتاق) |
| `FlightOffer` | Value Object | Reservation | پیشنهاد پرواز دریافتی از Provider |
| `HotelOffer` | Value Object | Reservation | پیشنهاد هتل |
| `VisaRequest` | Aggregate Root | Reservation | درخواست ویزا (با رزرو مرتبط) |
| `VisaDocument` | Entity | Reservation | مدرک آپلودشده (متادیتا؛ فایل در MinIO) |
| `Provider` | Entity | Reservation | تعریف Provider و وضعیت آن |
| `Notification` | Aggregate Root | Notification | پیام قابل ارسال |
| `AuditLog` | Entity (Append-only) | هر سرویس (جدول خودش) | رکورد تغییر حساس |
| `OutboxMessage` | Entity | هر سرویس | پیام آماده انتشار |
| `InboxMessage` | Entity | هر سرویس | پیام مصرف‌شده (ضد تکرار) |

## ۲. رابطه سلسله‌مراتبی

`Platform (1) ──< Gsa (1) ──< Tenant (1) ──< User (0..*)`

قواعد:

1. یک Tenant دقیقاً یک GSA دارد و GSA آن بعد از ایجاد تغییر نمی‌کند (مهاجرت Tenant یک فرایند جدا و Audit شده است).
2. یک کاربر می‌تواند در چند Tenant عضو باشد، اما هر Membership یک نقش جدا دارد.
3. حذف GSA فقط وقتی مجاز است که Tenant فعال نداشته باشد.

## ۳. Aggregateها و Invariantها

### `Tenant` (Organization)

- Invariant: `Code` یکتا و غیرقابل تغییر پس از ایجاد.
- Invariant: `Status` فقط از `Pending` → `Active` → `Suspended` → `Closed` حرکت می‌کند (گذار معکوس ممنوع).
- عملیات: `Create`، `Activate`، `Suspend`، `ChangeContactInfo`، `Close`
- Domain Event: `TenantCreated`، `TenantActivated`، `TenantSuspended`

### `Wallet` (Wallet)

- Invariant: `AvailableBalance >= 0` برای هر حساب.
- Invariant: در هر Transaction مجموع Debit = مجموع Credit (Double-entry).
- Invariant: `Currency` حساب‌ها با Currency Wallet یکی است.
- عملیات: `Deposit`، `TransferTo`، `Hold`، `ReleaseHold`، `Reverse`
- Domain Event: `FundsDeposited`، `FundsTransferred`، `FundsHeld`، `TransactionReversed`

### `Reservation` (Reservation)

- Invariant: یک Reservation فقط در وضعیت `Pending` قابل تغییر است.
- Invariant: گذارهای مجاز محدوده‌اند: `Pending → Confirmed | Failed | Cancelled`.
- Invariant: `TotalPrice` بعد از Confirmed تغییر نمی‌کند؛ تغییر نیازمند Reversal و رزرو جدید است.
- عملیات: `Request`، `MarkConfirmed`، `MarkFailed`، `Cancel`
- Domain Event: `ReservationRequested`، `ReservationConfirmed`، `ReservationFailed`

### `VisaRequest` (Reservation)

- Invariant: گذار وضعیت‌ها فقط در Workflow مجاز است (`Draft → Submitted → UnderReview → Approved | Rejected`).
- Invariant: بدون حداقل یک مدرک لازم نمی‌توان `Submitted` شد.
- Domain Event: `VisaSubmitted`، `VisaApproved`، `VisaRejected`

### `Payment` (Payment)

- Invariant: یک Payment به یک Reservation اشاره می‌کند و مبلغ آن با مبلغ رزرو برابر است.
- Invariant: گذار `Authorized → Captured` یا `Authorized → Voided`، نه هر دو.
- عملیات: `Authorize`، `Capture`، `Void`، `Refund`

## ۴. قواعد مالی (الزامی)

1. همه مبالغ `decimal(19,4)` هستند. `double` و `float` ممنوع.
2. هر مبلغ Currency دارد. جمع دو مبلغ با Currency مختلف خطاست.
3. مبلغ همیشه مثبت است؛ جهت با Debit/Credit مشخص می‌شود، نه با علامت منفی.
4. رکورد مالی ثبت‌شده تغییر نمی‌کند؛ اصلاح فقط با `Reversal` یا سطر جبرانی.
5. Idempotency Key در سطح `(Scope, Key)` یکتاست.
6. هر Transaction باید Reference کسب‌وکار داشته باشد (`reservation:{id}`، `transfer:{id}`).

## ۵. تفاوت Wallet و Ledger (خلاصه)

| مفهوم | چیست | چرا |
| --- | --- | --- |
| `Wallet` | وضعیت فعلی: موجودی قابل استفاده، موجودی Hold شده | Query سریع و تصمیم‌گیری |
| `Ledger` | تاریخچه تغییرناپذیر همه سطرهای بدهکار/بستانکار | حسابرسی و بازسازی موجودی |

موجودی همیشه باید از Ledger قابل بازسازی باشد. اگر نبود، یک باگ است.

## ۶. پرهیز از Anemic Domain Model

قاعده پروژه: کلاس دامنه با `public set` و بدون رفتار ممنوع است. اگر `Tenant.Status` را از بیرون می‌توان ست کرد، قاعده گذار وضعیت قابل نقض است.

```csharp
// درست: رفتار و Invariant درون Aggregate
public void Suspend(string reason)
{
    if (Status != TenantStatus.Active)
        throw DomainException.Create("tenant.invalid_transition",
            "Only an active tenant can be suspended.");
    Status = TenantStatus.Suspended;
    RaiseDomainEvent(new TenantSuspended(Id, reason, _clock.GetUtcNow()));
}
```

## ۷. وضعیت پیاده‌سازی

| مورد | وضعیت |
| --- | --- |
| `Entity`، `AggregateRoot`، `ValueObject`، `DomainException`، `DomainEvent` | ✅ در `BuildingBlocks.Domain` |
| `Money`، `Currency` | ✅ Phase 1 — `BuildingBlocks.Domain/ValueObjects` ([ADR-008](../decisions/ADR-008-shared-kernel-money.md)) |
| `Tenant`، `Gsa`، `OrganizationUser` | ✅ Phase 1 — `src/Services/Organization/Organization.Domain` |
| `Wallet`، `LedgerEntry` | ✅ Phase 1 — `src/Services/Wallet/Wallet.Domain` |
| `Reservation`، `ReservationItem`، `DateRange` | ✅ Phase 1 — `src/Services/Reservation/Reservation.Domain` |
| Domain Eventهای واقعی | ✅ Phase 1 |
| `Payment`، `VisaRequest`، `Transaction` | ⬜ Phase 6 و 9 |
| نگاشت EF Core | ⬜ Phase 3 |

## ۸. تمرین

قبل از Phase 1، برای `Wallet.TransferTo` بنویس: چه Invariantهایی ممکن است نقض شوند؟ چه چیزی باید داخل یک Transaction دیتابیسی باشد؟ پاسخ را با Aggregate در `Wallet.Domain` مقایسه کن.
