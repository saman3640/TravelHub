# DDD در عمل — راهنمای Phase 1

این سند مفاهیم Domain-Driven Design را با کد واقعی پروژه نشان می‌دهد. هر بخش لینک به فایلی دارد که همان لحظه می‌توانی باز کنی.

> DDD (Domain-Driven Design): طراحی نرم‌افزار بر اساس مدل کسب‌وکار، نه بر اساس جدول‌های دیتابیس.

---

## ۱. چرا مدل دامنه اهمیت دارد

دو راه برای پیاده‌سازی «تعلیق یک Tenant» وجود دارد:

```csharp
// مسیر بد: منطق در Service/Controller. هر مسیر جدید می‌تواند قاعده را دور بزند.
tenant.Status = TenantStatus.Suspended;
await db.SaveChangesAsync();

// مسیر درست: قاعده داخل خود Aggregate است.
tenant.Suspend("fraud report", clock);
```

در مسیر اول، هیچ چیز جلوی تعلیق یک Tenant با وضعیت `Closed` را نمی‌گیرد. در مسیر دوم، `Tenant.Suspend` وضعیت را بررسی می‌کند و خطا می‌دهد.

کد: [Tenant.Suspend](../src/Services/Organization/Organization.Domain/Aggregates/Tenant.cs) → متد `Suspend`

---

## ۲. Entity در برابر Value Object

| | Entity | Value Object |
| --- | --- | --- |
| هویت | دارد (`Id`) | ندارد |
| برابری | با `Id` | با مقدار همه اجزا |
| تغییر | تغییرپذیر (از طریق رفتار) | تغییرناپذیر |
| نمونه در پروژه | `Tenant`، `Wallet`، `LedgerEntry` | `Money`، `Currency`، `TenantCode`، `DateRange` |

مثال عملی: دو `Money(100, IRR)` حتی اگر دو شیء جدا باشند برابرند. دو `Tenant` با Id یکسان نیز برابرند، اما با Id متفاوت نه — حتی اگر نامشان یکی باشد.

کد:
- [Money](../src/BuildingBlocks/BuildingBlocks.Domain/ValueObjects/Money.cs)
- [Currency](../src/BuildingBlocks/BuildingBlocks.Domain/ValueObjects/Currency.cs)
- [TenantCode](../src/Services/Organization/Organization.Domain/ValueObjects/TenantCode.cs)
- [DateRange](../src/Services/Reservation/Reservation.Domain/ValueObjects/DateRange.cs)

تست: `Value_objects_compare_by_all_components` در [DomainPrimitivesTests](../tests/UnitTests/BuildingBlocks.UnitTests/DomainPrimitivesTests.cs)

---

## ۳. Aggregate و Aggregate Root

**Aggregate (تجمیع):** خوشه‌ای از اشیاء که با هم یک واحد ثبات (Consistency Boundary) می‌سازند.

**Aggregate Root:** تنها دروازه ورود. بیرون فقط با Root کار می‌کند و فقط Root از Repository بارگذاری می‌شود.

چرا مهم است؟ چون مرز تراکنش و مرز Invariant همان مرز Aggregate است.

مثال: `Wallet` و `LedgerEntry`هایش. برای افزودن یک سطر دفتر کل باید `Wallet` را بارگذاری کنی و `wallet.Deposit(...)` را صدا بزنی. `LedgerEntry` سازنده `internal` دارد، پس بیرون از `Wallet.Domain` کسی نمی‌تواند سطر دستی بسازد.

کد:
- [Wallet](../src/Services/Wallet/Wallet.Domain/Aggregates/Wallet.cs)
- [LedgerEntry](../src/Services/Wallet/Wallet.Domain/Entities/LedgerEntry.cs) (`internal LedgerEntry`, بدون setter)
- [OrganizationUser](../src/Services/Organization/Organization.Domain/Entities/OrganizationUser.cs) (داخل `Tenant`)

قاعده مرز: `Tenant` یک Aggregate و `Gsa` یک Aggregate دیگر است. برای همین `Gsa.Deactivate` نمی‌تواند خودش Tenantها را بشمارد و تعداد Tenant فعال را به‌عنوان پارامتر می‌گیرد. این کار تصمیم Use Case است.

کد: [Gsa.Deactivate](../src/Services/Organization/Organization.Domain/Aggregates/Gsa.cs)

---

## ۴. Invariant — قاعده‌ای که همیشه باید برقرار باشد

Invariant یعنی «در هیچ لحظه‌ای نباید نقض شود». در کد، اگر نقض شود `DomainException` با یک `Code` پایدار پرتاب می‌شود.

| Invariant | کد | تست |
| --- | --- | --- |
| مبلغ منفی ممنوع | [Money.Of](../src/BuildingBlocks/BuildingBlocks.Domain/ValueObjects/Money.cs) | `A_negative_amount_is_rejected` |
| حداکثر ۴ رقم اعشار | `Money.Of` | `An_amount_with_more_than_four_decimals_is_rejected` |
| جمع دو مبلغ با Currency متفاوت ممنوع | `Money.Add` | `Amounts_of_different_currencies_cannot_be_added` |
| موجودی کافی | `Wallet.EnsureAvailable` | `A_transfer_larger_than_the_available_balance_is_rejected` |
| Debit = Credit در هر Transaction | `Wallet.RecordPair` | `A_deposit_increases_available_and_writes_a_balanced_pair` |
| سطر مالی تغییر نمی‌کند | `LedgerEntry` بدون setter | `A_ledger_entry_cannot_be_changed_after_it_is_written` |
| وضعیت Tenant یک‌طرفه جلو می‌رود | `Tenant.EnsureStatus` | `Pending_tenant_cannot_be_suspended` |
| رزرو فقط در `Pending` تغییر می‌کند | `Reservation.EnsurePending` | `A_confirmed_reservation_cannot_be_cancelled` |
| رزرو بدون آیتم معنا ندارد | `Reservation.Request` | `A_reservation_without_items_is_rejected` |

---

## ۵. Domain Event

Domain Event یک «واقعیت رخ‌داده» درون یک Bounded Context است: `TenantCreated`، `FundsTransferred`، `ReservationRequested`.

سه قاعده پروژه:

1. رخداد درون Aggregate ساخته می‌شود (`RaiseDomainEvent`) و فقط تا Commit در لیست می‌ماند.
2. رخداد دامنه هرگز مستقیم روی Message Bus نمی‌رود؛ تبدیل به Integration Event در Phase 8 انجام می‌شود.
3. `ClearDomainEvents` فقط صف را خالی می‌کند، `Version` را برنمی‌گرداند — چون Version وضعیت Aggregate است.

کد:
- [DomainEvent](../src/BuildingBlocks/BuildingBlocks.Domain/Primitives/DomainEvent.cs)
- [TenantEvents](../src/Services/Organization/Organization.Domain/Events/TenantEvents.cs)
- [WalletEvents](../src/Services/Wallet/Wallet.Domain/Events/WalletEvents.cs)
- [ReservationEvents](../src/Services/Reservation/Reservation.Domain/Events/ReservationEvents.cs)

---

## ۶. مرز Aggregate در عمل: Transfer

انتقال پول بین دو Wallet دو Aggregate و در نتیجه دو تراکنش دیتابیسی است. اولویت با چه چیزی است؟ ثبات نهایی (Eventual Consistency).

پیاده‌سازی فعلی: `Wallet.TransferTo` فقط **بدهکار** می‌شود و رخداد `FundsTransferred` را بالا می‌آورد. **بستانکار** کردن Wallet مقصد کار `FundsTransferred` است که در Phase 6 (Payment) و Phase 8 (Messaging) وصل می‌شود.

نتیجه مهم: «جمع Debit = جمع Credit» در سطح یک Wallet بررسی می‌شود، نه در سطح دو Wallet. برای همین در تست `AssertBalanced` به ازای هر `Reference` این برابری چک می‌شود.

کد: [Wallet.TransferTo](../src/Services/Wallet/Wallet.Domain/Aggregates/Wallet.cs)

---

## ۷. Anemic Domain Model — خطای رایج

مدل کم‌خون یعنی کلاس‌هایی که فقط `public set` دارند و هیچ رفتاری ندارند؛ همه منطق در Service است. علامت‌های هشدار:

- `set;` عمومی روی ویژگی‌های دامنه
- کلاس دامنه بدون هیچ متد
- `if (wallet.Available > amount)` در Service به‌جای `Wallet`
- منطق تکراری در چند Controller

قاعده پروژه: هیچ ویژگی دامنه‌ای `public set` ندارد. تنها استثنا `protected set` برای EF Core (Phase 3) است.

---

## ۸. تست دامنه بدون دیتابیس

تست دامنه به سه چیز نیاز دارد: شیء، ورودی، و انتظار. هیچ دیتابیس، سرور یا Mock لازم نیست.

```csharp
[Fact]
public void A_hold_moves_money_from_available_to_held()
{
    var wallet = NewWallet();
    wallet.Deposit(Irr(500m), "deposit:1", Clock);

    wallet.Hold(Irr(200m), "reservation:1", Clock);

    Assert.Equal(Irr(300m), wallet.Available);
    Assert.Equal(Irr(200m), wallet.Held);
}
```

زمان با `TestTimeProvider` کنترل می‌شود، نه `DateTime.UtcNow`. این کار تست را قطعی می‌کند.

کد: [WalletTests](../tests/UnitTests/Wallet.UnitTests/WalletTests.cs)، [TestTimeProvider](../src/BuildingBlocks/BuildingBlocks.Testing/TestTimeProvider.cs)

---

## ۹. تمرین

1. در `Reservation` متد `ChangeCustomerEmail` اضافه کن. شرط: فقط در `Pending`. تست مسیر مجاز و غیرمجاز را بنویس.
2. Invariant «حداکثر ۵ کاربر فعال در هر Tenant» را اضافه کن. کدام کلاس؟ کدام Code خطا؟
3. برای `Wallet.TransferTo` بنویس: اگر Wallet مقصد در همان لحظه بسته باشد، چه اتفاقی باید بیفتد؟ در Phase 8 با Outbox/Inbox چه راهی داری؟
