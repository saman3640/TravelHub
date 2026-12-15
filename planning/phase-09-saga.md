# Phase 9 — Saga & Reservation Workflow

**وضعیت:** ✅ کامل (با بدهی‌های ثبت‌شده)
**پیش‌نیاز:** Phase 8
**تاریخ:** 2026-12-15

## 1. هدف آموزشی

Orchestration در برابر Choreography، State Machine، Compensation، Timeout، Correlation، Eventual Consistency، و چرا Transaction دیتابیسی بین سرویس‌ها ممکن نیست.

## 2. مسئله کسب‌وکار

رزرو باید موجودی را بررسی کند، پرداخت را بگیرد و نزد Provider رزرو کند. اگر Provider بعد از پرداخت خطا بدهد، پول باید برگردد و رزرو Failed شود. اگر Provider جواب ندهد، نباید پول بلوکه بماند.

## 3. معماری و تصمیم‌ها

1. **Orchestration با MassTransit State Machine.** یک `ReservationSaga` وضعیت را نگه می‌دارد و مراحل را با Command پیش می‌برد.
2. **Correlation با `ReservationId`.** همه‌ی پیام‌ها همین شناسه را دارند.
3. **Compensation فقط در `BookingSupplier`.** `SupplierBookingFailed` یا `BookingTimeout` باعث یک `RefundPaymentCommand` و انتقال به `Compensating` می‌شود. تا `PaymentRefunded` نیاید، رزرو Failed اعلام نمی‌شود.
4. **پیام دیررس نادیده گرفته می‌شود.** `Ignore` صریح در `Compensating`، `Confirmed` و `Failed` برای `SupplierBookingFailed`، `SupplierBooked`، `PaymentRefunded` و Timeout.
5. **Timeout با `Schedule` (۳۰ ثانیه).** در تست پیام Timeout مستقیم فرستاده می‌شود.
6. **Saga در API می‌ماند.** Application به MassTransit وابسته نیست.
7. **نتیجه با دو رخداد برمی‌گردد.** `ReservationConfirmedIntegrationEvent` و `ReservationFailedIntegrationEvent`؛ `ReservationSagaOutcomeConsumer` آن‌ها را به Aggregate رزرو اعمال می‌کند (فقط اگر `Pending` باشد).
8. **State در حافظه** (`InMemoryRepository`) برای سادگی آموزشی؛ بدهی: ذخیره‌سازی پایدار.

## 4. کارهای انجام‌شده (فایل به فایل)

| فایل | توضیح |
| --- | --- |
| `BuildingBlocks.Contracts/ReservationSagaContracts.cs` | رخدادها و Commandهای Saga: Submitted، Confirmed، Failed، CheckAvailability، AvailabilityChecked/Failed، AuthorizePayment، PaymentAuthorized/Failed، BookSupplier، SupplierBooked/Failed، RefundPayment، PaymentRefunded، ReservationBookingTimeout |
| `Reservation.Api/Sagas/ReservationSagaState.cs` | State پایدار: CorrelationId، CurrentState، TenantId، Code، Amount، Currency، ProviderReference، FailureReason، BookingTimeoutTokenId |
| `Reservation.Api/Sagas/ReservationSaga.cs` | State Machine با شش State، Correlation، Schedule و Ignore |
| `Reservation.Api/Messaging/ReservationSagaOutcomeConsumer.cs` | اعمال Confirmed/Failed روی Aggregate رزرو + اعلان SignalR |
| `Reservation.Api/Program.cs` | ثبت `AddSagaStateMachine<ReservationSaga, ReservationSagaState>().InMemoryRepository()` |
| `BuildingBlocks.Messaging/MessagingServiceCollectionExtensions.cs` | `AddDelayedMessageScheduler()` و `UseDelayedMessageScheduler()` برای Timeout |
| `Directory.Packages.props` | `MassTransit.TestFramework` 8.5.12 |
| `tests/UnitTests/Reservation.Saga.UnitTests/` | پروژه تست جدید + ۵ تست Saga |

## 5. دستورها و نتیجه Build/Test

```bash
dotnet build TravelHub.sln -v q --nologo     # Build succeeded، 0 Warning

TRAVELHUB_TEST_DB="Host=127.0.0.1;Port=55433;Database=travelhub_test;Username=travelhub" \
  dotnet test TravelHub.sln --nologo -v q
```

نتیجه: **۱۲۱ تست سبز** — Unit: 72 (19+6+9+14+8+5+6+5)، Integration: 49.

مشکل میانه‌ی کار: بعد از پیام تکراری `SupplierBookingFailed` در `Compensating`، assertion روی `Published.Any` زودتر از پردازش پیام بعدی برمی‌گشت و تست شکست می‌خورد. با `Ignore` صریح و انتظار Poll روی State حل شد (`WaitForStateAsync`).

## 6. کامیت‌ها

| کامیت | موضوع |
| --- | --- |
| `feat(saga): add reservation state machine and outcome consumer` | Contracts + Reservation |
| `test(saga): cover success, failure, refund and timeout paths` | تست‌ها |
| `docs(phase-9): add saga guide, failure scenario and phase report` | مستندات |

## 7. مستندات تولیدشده

- [x] `docs/learning/saga-pattern.md`
- [x] `docs/scenarios/distributed-transaction-failure.md`
- [x] این گزارش + `plan.md`، `PROJECT_STATUS.md`، `LEARNING_PROGRESS.md`

## 8. کارهای باقی‌مانده / بدهی فنی

1. **State در حافظه است.** `InMemoryRepository` با ری‌استارت پاک می‌شود. `MassTransit.EntityFrameworkCore` + جدول `reservation_saga_states` لازم است.
2. **Wallet برای `RefundPaymentCommand` Consumer ندارد.** در نتیجه برگشت پول واقعی انجام نمی‌شود؛ اتصال Payment به Deposit/Wallet هم از Phase 6 باز است.
3. **Saga هنوز از API راه نمی‌افتد.** `CreateReservationHandler` رخداد `ReservationSubmittedIntegrationEvent` را از Outbox منتشر نمی‌کند و Worker برای بررسی موجودی/پرداخت/Provider وجود ندارد.
4. **Timeout واقعی روی RabbitMQ** به Delayed Exchange plugin نیاز دارد و تست نشد؛ در تست InMemory Scheduler کار می‌کند.
5. **Consumer نتیجه‌ی Saga** (اعمال Confirmed/Failed) تست یکپارچه ندارد.
6. **تضمین Idempotency Refund در Wallet** (کلید یکتا) هنوز پیاده نشده است.

## 9. راهنمای شروع فاز بعد

Phase 10: Gateway با YARP و Service Discovery با Consul. جزئیات: `planning/phase-10-gateway-discovery.md`.
