# Phase 1 — Domain Modeling

**وضعیت:** ✅ کامل
**پیش‌نیاز:** Phase 0
**تاریخ:** 2026-12-12

## 1. هدف آموزشی

DDD در عمل: Aggregate، Aggregate Root، Value Object، Invariant، Domain Event، و تفاوت Entity و Value Object. همچنین شناخت Anemic Domain Model و دلیل پرهیز از آن.

## 2. مسئله کسب‌وکار

قواعد سازمانی (Platform → GSA → Tenant) و قواعد مالی (موجودی، Hold، انتقال) باید در جایی زندگی کنند که نتوان دور زد. اگر این قواعد در Service یا Controller بنشینند، هر مسیر جدید می‌تواند آن‌ها را نقض کند.

## 3. معماری و تصمیم‌ها

| تصمیم | دلیل | ثبت |
| --- | --- | --- |
| `Money` و `Currency` در `BuildingBlocks.Domain` (Shared Kernel) | یک تعریف واحد از مبلغ معتبر در همه سرویس‌ها | [ADR-008](../docs/decisions/ADR-008-shared-kernel-money.md) |
| Domain Event پایه به‌صورت `DomainEvent` abstract record | همه رخدادها `EventId` و `OccurredOn` می‌گیرند | `BuildingBlocks.Domain/Primitives/DomainEvent.cs` |
| Namespace هر سرویس `TravelHub.<Service>.Domain` | جلوگیری از تداخل نام Namespace با نام Aggregate (مثل `Wallet`) | — |
| انتقال بین دو Wallet فقط Debit + رخداد `FundsTransferred` | یک Aggregate = یک مرز تراکنش؛ بستانکار کردن مقصد کار رخداد است (Phase 6 و 8) | [Wallet.TransferTo](../src/Services/Wallet/Wallet.Domain/Aggregates/Wallet.cs) |
| `LedgerEntry` بدون setter و با سازنده `internal` | رکورد مالی append-only است | [LedgerEntry](../src/Services/Wallet/Wallet.Domain/Entities/LedgerEntry.cs) |
| شناسه‌ها به‌صورت `record struct` (مثل `TenantId`) | جلوگیری از جابه‌جایی Guid اشتباه | `Ids/*.cs` |
| `TimeProvider` به‌جای `DateTime.UtcNow` | تست قطعی؛ آماده برای زمان سرور در تست | `TestTimeProvider` |

## 4. کارهای انجام‌شده (فایل به فایل)

### ۴.۱ Shared Kernel — `src/BuildingBlocks/BuildingBlocks.Domain`

| فایل | نقش |
| --- | --- |
| `Primitives/DomainEvent.cs` | record پایه رخداد دامنه با `EventId` و `OccurredOn` |
| `ValueObjects/Currency.cs` | کد ISO 4217، نرمال‌سازی `usd` → `USD`، برابری با Code |
| `ValueObjects/Money.cs` | مبلغ + ارز؛ منع منفی، منع بیش از ۴ رقم اعشار، سقف `decimal(19,4)`، منع جمع دو ارز مختلف |

### ۴.۲ Organization — `src/Services/Organization/Organization.Domain`

| فایل | نقش |
| --- | --- |
| `Aggregates/Tenant.cs` | `Create`، `Activate`، `Suspend`، `Reactivate`، `Close`، `ChangeContactInfo`، `Rename`، `AddUser`، `DeactivateUser` |
| `Aggregates/Gsa.cs` | `Create`، `Rename`، `Deactivate(activeTenantCount)` |
| `Entities/OrganizationUser.cs` | کاربر داخل Tenant؛ `Deactivate` فقط از داخل Aggregate |
| `ValueObjects/TenantCode.cs` | `^[A-Z0-9][A-Z0-9-]{2,19}$`، غیرقابل تغییر پس از ایجاد |
| `ValueObjects/ContactInfo.cs` | Email + Phone + Address با اعتبارسنجی |
| `Enums/TenantStatus.cs` | `Pending → Active → Suspended → Closed` |
| `Id: GsaId`، `TenantId`، `OrganizationUserId` | شناسه‌های نوع‌دار |
| `Events/TenantEvents.cs` | `TenantCreated`، `TenantActivated`، `TenantSuspended` |

### ۴.۳ Wallet — `src/Services/Wallet/Wallet.Domain`

| فایل | نقش |
| --- | --- |
| `Aggregates/Wallet.cs` | `Create`، `Deposit`، `Hold`، `ReleaseHold`، `TransferTo`؛ موجودی `Available`/`Held` از Ledger جدا است |
| `Entities/LedgerEntry.cs` | سطر دفتر کل، تغییرناپذیر، با `Account` و `Type` (Debit/Credit) |
| `Enums/WalletEnums.cs` | `WalletOwnerType`، `WalletAccount` (`External`/`Available`/`Held`)، `LedgerEntryType` |
| `Events/WalletEvents.cs` | `WalletCreated`، `FundsDeposited`، `FundsHeld`، `HoldReleased`، `FundsTransferred` |

هر عملیات یک جفت سطر (Debit + Credit) با همان `Reference` می‌نویسد. تست `AssertBalanced` برابری Debit و Credit را برای هر Reference چک می‌کند.

### ۴.۴ Reservation — `src/Services/Reservation/Reservation.Domain`

| فایل | نقش |
| --- | --- |
| `Aggregates/Reservation.cs` | `Request`، `MarkConfirmed`، `MarkFailed`، `Cancel`؛ قیمت جمع آیتم‌ها و پس از `Pending` ثابت |
| `Entities/ReservationItem.cs` | یک بخش رزرو با `DateRange` و `Money` |
| `ValueObjects/DateRange.cs` | پایان باید بعد از شروع باشد |
| `Enums/ReservationStatus.cs` | `Pending → Confirmed | Failed | Cancelled` |
| `Events/ReservationEvents.cs` | `ReservationRequested`، `ReservationConfirmed`، `ReservationFailed`، `ReservationCancelled` |
| `Id: ReservationId`، `ReservationItemId` | شناسه‌های نوع‌دار |

`TenantId` در این سرویس فقط `Guid` است: مرز سرویس، پس ارجاع به `Organization.Domain` ممنوع است (ADR-002).

### ۴.۵ تست‌ها

| پروژه | فایل | تعداد |
| --- | --- | --- |
| `Organization.UnitTests` | `TenantTests.cs` (شامل `GsaTests`) | 9 |
| `Wallet.UnitTests` | `WalletTests.cs` | 10 |
| `Reservation.UnitTests` | `ReservationTests.cs` (شامل `MoneyTests`) | 14 |
| `BuildingBlocks.UnitTests` | `DomainPrimitivesTests.cs` | 6 |

## 5. دستورهای اجرا و نتیجه Build/Test

```bash
dotnet sln TravelHub.sln add --solution-folder Services \
  src/Services/Organization/Organization.Domain/Organization.Domain.csproj \
  src/Services/Wallet/Wallet.Domain/Wallet.Domain.csproj \
  src/Services/Reservation/Reservation.Domain/Reservation.Domain.csproj

dotnet sln TravelHub.sln add --solution-folder tests/UnitTests \
  tests/UnitTests/Organization.UnitTests/Organization.UnitTests.csproj \
  tests/UnitTests/Wallet.UnitTests/Wallet.UnitTests.csproj \
  tests/UnitTests/Reservation.UnitTests/Reservation.UnitTests.csproj

dotnet build TravelHub.sln   # Build succeeded — 0 Warning, 0 Error
dotnet test TravelHub.sln    # Passed: 39, Failed: 0
```

| بررسی | نتیجه |
| --- | --- |
| Build | ✅ 0 Warning، 0 Error |
| Organization.UnitTests | ✅ 9/9 |
| Wallet.UnitTests | ✅ 10/10 |
| Reservation.UnitTests | ✅ 14/14 |
| BuildingBlocks.UnitTests | ✅ 6/6 |

دو تست در اولین اجرا شکست خوردند و اصلاح شدند (نه با تغییر کد دامنه، بلکه با اصلاح انتظار تست):

1. `A_transfer_moves_money_out_and_raises_funds_transferred` — انتظار «جمع کل بدون تغییر» غلط بود؛ پول از Wallet خارج شده است.
2. `A_failed_reservation_keeps_the_reason` — صف رخداد قبل از عمل پاک نشده بود، پس دو رخداد دیده شد.

## 6. کامیت‌ها

| کامیت | موضوع |
| --- | --- |
| `56ed6d9` | feat(domain): add shared money, currency and domain event base |
| `aea1376` | feat(organization): model tenant and gsa aggregates |
| `e65e866` | feat(wallet): model wallet with double-entry ledger |
| `893b78f` | feat(reservation): model reservation lifecycle |
| `5bc9920` | test(domain): cover organization, wallet and reservation invariants |
| `5da69e2` | docs(phase-1): add ddd guide, adr-008 and phase-1 report |

همه کامیت‌ها روی شاخه `develop`. `push` انجام نشده است.

## 7. مستندات تولیدشده

| مستند | محتوا |
| --- | --- |
| [docs/learning/ddd.md](../docs/learning/ddd.md) | DDD با ارجاع به کلاس واقعی، جدول Invariant → کد → تست، تمرین |
| [docs/decisions/ADR-008-shared-kernel-money.md](../docs/decisions/ADR-008-shared-kernel-money.md) | تصمیم `Money`/`Currency` مشترک |
| [docs/architecture/domain-model.md](../docs/architecture/domain-model.md) | بخش «وضعیت پیاده‌سازی» به‌روز شد |
| [LEARNING_PROGRESS.md](../LEARNING_PROGRESS.md) | ردیف‌های Phase 1 |

## 8. کارهای باقی‌مانده / بدهی فنی

1. **`Gsa.Deactivate` تعداد Tenant فعال را پارامتر می‌گیرد.** این کار درست است (مرز Aggregate)، اما در Phase 4 باید در Command Handler با Query انجام شود تا فراموش نشود.
2. **انتقال پول دوطرفه نیست.** `TransferTo` فقط Debit می‌زند؛ بستانکار کردن مقصد در Phase 6/8. تا آن زمان این مسیر در API باز نمی‌شود.
3. **State Machine صریح نیست.** گذارها با `if` نوشته شده‌اند. Phase 9 برای `Reservation` از State Machine استفاده می‌کند.
4. **`Wallet` سقف موجودی ندارد** و هیچ Invariant مربوط به سقف کسب‌وکار (مثل حد اعتبار) پیاده نشده است.
5. **`Reservation` پرداخت را نمی‌شناسد.** رابطه با `Payment` در Phase 6.

## 9. راهنمای شروع فاز بعد

Phase 2 — ASP.NET Core & REST API: این Aggregateها باید از یک Minimal API قابل فراخوانی شوند (`POST /api/tenants`، `POST /api/wallets/{id}/deposits`، `POST /api/reservations`). بدون دیتابیس؛ ذخیره‌سازی در حافظه با Repository ساده.

قبل از شروع، [phase-02-aspnet-rest-api.md](phase-02-aspnet-rest-api.md) را بخوان.
