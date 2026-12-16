# Phase 6 — Wallet & Payment

**وضعیت:** ✅ کامل
**پیش‌نیاز:** Phase 5
**تاریخ:** 2026-12-14

## 1. هدف آموزشی

Ledger دوطرفه، تفاوت Balance و Ledger، `decimal` در برابر `double`، Idempotency، Reversal، پرداخت و Provider، هم‌زمانی و Atomicity.

## 2. مسئله کسب‌وکار

Deposit بدون محافظ بود: یک Timeout و تلاش دوباره، پول را دو بار اضافه می‌کرد. انتقال، Wallet مقصد را Credit نمی‌کرد. هیچ راهی برای برگرداندن یک واریز اشتباه نبود. پرداخت هم وجود نداشت.

## 3. معماری و تصمیم‌ها

1. **Idempotency در دیتابیس، نه در حافظه.** جدول `idempotency_records` با Unique Index روی `(scope, key)`. رکورد قبل از عملیات نوشته می‌شود؛ درخواست دوم پاسخ ذخیره‌شده را می‌گیرد.
2. **کلید از Header می‌آید، نه Body.** Retry همان Body و همان Header را می‌فرستد.
3. **Reversal رکورد جدید است، نه حذف.** Reference برگشت `reversal:<original>` است.
4. **پرداخت جدا از Wallet.** `Payment` موجودی را تغییر نمی‌دهد؛ فقط نتیجه‌ی درگاه را ثبت می‌کند. پرداخت داخل همین سرویس ماند تا یک Aggregate و یک Transaction داشته باشد.
5. **انتقال دوطرفه در یک SaveChanges.** `TransferTo` + `ReceiveTransfer`. اگر Wallet مقصد نباشد، `wallet.not_found` و هیچ تغییری ثبت نمی‌شود.
6. **Provider پشت Interface.** `IPaymentProvider` در Application، `SimulatedPaymentProvider` در Infrastructure. درگاه واقعی فقط همین Interface را پیاده می‌کند.

## 4. کارهای انجام‌شده (فایل به فایل)

### Domain

| فایل | تغییر |
| --- | --- |
| `Aggregates/Wallet.cs` | `ReceiveTransfer`، `Withdraw`، `ReverseDeposit` (بررسی `insufficient_funds` و `already_reversed`) |
| `Aggregates/Payment.cs` | جدید: `Start`، `RecordAttempt`، گذار فقط از `Pending` |
| `Entities/PaymentAttempt.cs` | جدید: تلاش‌های درگاه، تغییرناپذیر |
| `Entities/IdempotencyRecord.cs` | جدید: `Start`/`Complete` |
| `Enums/PaymentEnums.cs`، `Ids/PaymentIds.cs`، `Events/*` | وضعیت پرداخت، شناسه‌ها، رخدادهای `PaymentSucceeded`/`PaymentFailed`/`FundsReceived`/`FundsWithdrawn`/`DepositReversed` |

### Application

- `Abstractions/IPaymentRepository.cs`، `Abstractions/IIdempotencyStore.cs`، `Abstractions/IPaymentProvider.cs` (`IPaymentProvider` + `PaymentCharge` + `PaymentProviderResult`).
- `Commands/WalletCommands.cs`: `IdempotencyKey` برای Deposit/Transfer + `WithdrawFundsCommand`، `ReverseDepositCommand`، `CreatePaymentCommand`.
- `Handlers/WalletHandlers.cs`: Deposit/Withdraw/Transfer/Reverse با `IdempotentOperation`.
- `Handlers/PaymentHandlers.cs`: ساخت پرداخت، خواندن، لیست.
- `Handlers/IdempotentOperation.cs`: الزام کلید + Fingerprint SHA-256 از فیلدهای کسب‌وکار.
- `Views/WalletViews.cs`: `PaymentView`، `PaymentAttemptView`.
- `Validators/WalletValidators.cs`: چهار Validator جدید.

### Infrastructure

- `Configurations/PaymentConfiguration.cs`، `IdempotencyRecordConfiguration.cs` (Unique Index).
- `Persistence/PaymentRepository.cs`، `EfIdempotencyStore.cs` (Insert-first، Replay، حذف رکورد در شکست).
- `Payments/SimulatedPaymentProvider.cs`.
- Migration `20261214222045_AddPaymentsAndIdempotency` (سه جدول).
- `WalletPersistenceExtensions.cs`: ثبت Repository، Store و Provider.

### Api

- `Contracts/WalletContracts.cs`: کلید Idempotency در Command، `ReversalRequest`، `CreatePaymentRequest`.
- `Endpoints/WalletEndpoints.cs`: `withdrawals`، `reversals`، Header `Idempotency-Key`.
- `Endpoints/PaymentEndpoints.cs`: جدید.
- `DomainExceptionHandler`: `key_conflict`، `in_progress`، `already_reversed` → `409`.

### تست

- `tests/UnitTests/Wallet.UnitTests/PaymentAndReversalTests.cs`: ۷ تست (Reversal، انتقال دوطرفه، تعادل Ledger، وضعیت پرداخت).
- `tests/IntegrationTests/.../WalletPaymentTests.cs`: ۷ تست روی PostgreSQL (تکرار کلید، تعارض کلید، کلید نبود، انتقال دوطرفه، Reversal دوباره، پرداخت موفق، پرداخت ردشده).
- تست‌های قدیمی Deposit/Transfer اکنون Header می‌فرستند.

## 5. دستورها و نتیجه Build/Test

```bash
dotnet build TravelHub.sln -v q --nologo     # Build succeeded، 0 Warning

TRAVELHUB_TEST_DB="Host=127.0.0.1;Port=55433;Database=travelhub_test;Username=travelhub" \
  dotnet test TravelHub.sln --nologo -v q
```

نتیجه: **۱۰۱ تست سبز** — Unit: 6 + 9 + 14 + 19 + 8 + 6 = 62، Integration: 39 (روی PostgreSQL).

دو شکست در میانه‌ی کار: (۱) Reversal خط اشتباه Ledger را جمع می‌زد (Deposit خط Debit روی External است)؛ (۲) تست انتقال به Wallet ناموجود اشاره می‌کرد که با رفتار جدید `404` می‌شود. هر دو اصلاح شد.

## 6. کامیت‌ها

| کامیت | موضوع |
| --- | --- |
| `feat(wallet): add reversal, withdrawal and transfer credit` | Domain |
| `feat(wallet): make money operations idempotent` | Application + Infrastructure + Migration |
| `feat(wallet): add simulated payments and payment endpoints` | Payment |
| `test(wallet): cover idempotency, reversal and payment states` | تست‌ها |
| `docs(phase-6): add wallet and ledger guide with phase report` | مستندات |

## 7. مستندات تولیدشده

- [x] `docs/learning/wallet-and-ledger.md`
- [x] این گزارش + به‌روزرسانی `plan.md`، `PROJECT_STATUS.md`، `LEARNING_PROGRESS.md`

## 8. کارهای باقی‌مانده / بدهی فنی

1. **Multi-currency و نرخ تبدیل** پیاده نشده است.
2. **انتقال بین سرویس‌ها** (Platform → GSA → Tenant در سرویس‌های مختلف) به Outbox و Saga نیاز دارد: Phase 8–9.
3. **Hold/Release بدون Idempotency** هستند.
4. **پرداخت خودکار موجودی را زیاد نمی‌کند.** اتصال Payment به Deposit در Phase 9 (Saga) می‌آید.
5. **Rکورد Idempotency پاک نمی‌شود.** یک Job نگه‌داری (Retention) لازم است؛ Phase 12.
6. **کیف پول مالکیت را با Claim بررسی نمی‌کند** (بدهی Phase 5). Phase 10 (Gateway) یا 16 (پنل) بازبینی شود.

## 9. راهنمای شروع فاز بعد

Phase 7: gRPC، WebSocket، SignalR و SocketLab. جزئیات: `planning/phase-07-network-communications.md`.
