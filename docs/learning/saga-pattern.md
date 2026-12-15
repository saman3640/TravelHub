# Saga و State Machine

یک رزرو سه کار روی سه سیستم انجام می‌دهد: بررسی موجودی، پرداخت، رزرو نزد Provider. یک Transaction دیتابیسی نمی‌تواند این سه را با هم Commit یا Rollback کند. Saga یک **تراکنش بلندمدت** است که با پیام و جبران (Compensation) کار می‌کند.

کد: `src/Services/Reservation/Reservation.Api/Sagas/ReservationSaga.cs`

## 1. Orchestration در برابر Choreography

| موضوع | Orchestration | Choreography |
| --- | --- | --- |
| کنترل جریان | یک هماهنگ‌کننده (Saga) | هر سرویس با رخداد بعدی را راه می‌اندازد |
| دیدن وضعیت | یک جا (State) | پخش در چند سرویس |
| تست | ساده‌تر | سخت‌تر |
| وابستگی | Saga همه‌ی مراحل را می‌شناسد | سرویس‌ها فقط رخداد می‌شناسند |

پروژه Orchestration را انتخاب کرد چون مسیر شکست و Compensation باید یک جا قابل دیدن و تست باشد.

## 2. State Machine پروژه

```text
Submitted ──► CheckingAvailability ──AvailabilityChecked──► AwaitingPayment
                    │                                              │
                    │ AvailabilityCheckFailed                      │ PaymentAuthorized + Schedule(30s)
                    ▼                                              ▼
                  Failed                                     BookingSupplier
                                                                   │
                                      SupplierBooked ──────────────┼──────► Confirmed
                                                                   │
                                      SupplierBookingFailed ───────┼──► Compensating
                                      BookingTimeout ──────────────┘         │ PaymentRefunded
                                                                              ▼
                                                                            Failed
```

- `Compensating` منتظر جواب Refund می‌ماند. تا وقتی صدای Refund نیامده، رزرو Failed اعلام نمی‌شود.
- `Ignoring` رخدادهای تکراری در `Compensating`، `Confirmed` و `Failed` صریح نوشته شده تا پیام دیررس وضعیت را عوض نکند.
- `Schedule` یک پیام `ReservationBookingTimeout` بعد از ۳۰ ثانیه می‌فرستد. تست آن را مستقیم می‌فرستد تا ۳۰ ثانیه صبر نکند.

## 3. Correlation

همه‌ی پیام‌ها `ReservationId` دارند و CorrelationId saga هم همان است:

```csharp
Event(() => Submitted, e => e.CorrelateById(context => context.Message.ReservationId));
```

اگر Correlation عوض شود یا یک پیام برای رزرو دیگر برسد، saga آن را به نمونه‌ی خودش وصل می‌کند؛ تست `Given_two_reservations...` همین را نشان می‌دهد.

## 4. اتصال به Reservation

Saga در پایان `ReservationConfirmedIntegrationEvent` یا `ReservationFailedIntegrationEvent` منتشر می‌کند. `ReservationSagaOutcomeConsumer` آن را به Aggregate رزرو اعمال می‌کند و وضعیت در `GET /api/reservations/{id}` دیده می‌شود. اگر رزرو دیگر `Pending` نباشد، Consumer کاری نمی‌کند (Idempotent).

## 5. تست با Test Harness

`tests/UnitTests/Reservation.Saga.UnitTests` پنج تست دارد:

1. مسیر موفق → `Confirmed` و هیچ Refund.
2. خطای موجودی → `Failed` و هیچ Authorize.
3. خطای Provider بعد از پرداخت → **یک** Refund، سپس `PaymentRefunded` → `Failed`.
4. Timeout → Refund → `Failed`.
5. دو رزرو موازی → وضعیت هر کدام مستقل است.

```csharp
var harness = provider.GetRequiredService<ITestHarness>();
await harness.Start();
await harness.Bus.Publish(new SupplierBookingFailedEvent(reservationId, "Supplier is down."));
```

## 6. Timeout و Scheduler

`Schedule` به Scheduler نیاز دارد. `AddDelayedMessageScheduler()` و `UseDelayedMessageScheduler()` در `AddTravelHubMessaging` ثبت شده‌اند. در RabbitMQ واقعی این به Delayed Exchange نیاز دارد (بدهی ثبت شده).

## 7. بدهی‌ها

1. **State در حافظه است** (`InMemoryRepository`). با ری‌استارت سرویس از دست می‌رود. مرحله بعد: `MassTransit.EntityFrameworkCore` با جدول `reservation_saga_states`.
2. **Wallet مصرف‌کننده‌ی `RefundPaymentCommand` را ندارد.** Saga دستور Refund را می‌فرستد، ولی برگشت پول واقعی به اتصال Payment به Wallet نیاز دارد (بدهی Phase 6).
3. **Requester واقعی Saga وجود ندارد.** رخداد `ReservationSubmittedIntegrationEvent` هنوز از `CreateReservationHandler` با Outbox منتشر نمی‌شود؛ جریان فعلی رزرو مستقیم از API است.
4. **CheckAvailability، AuthorizePayment و BookSupplier Worker ندارند.** در سیستم واقعی این Commandها به سرویس مربوط می‌روند.
5. **Timeout در RabbitMQ واقعی تست نشد** (نیاز به Delayed Exchange plugin).

## 8. تمرین

1. در تست مسیر موفق، `SupplierBookedEvent` را دو بار بفرست و ببین فقط یک `ReservationConfirmedIntegrationEvent` منتشر می‌شود.
2. ۳۰ ثانیه صبر کن و ببین `ReservationBookingTimeout` خودش می‌رسد.
3. یک `Then` برای Log کردن `context.Saga.CurrentState` اضافه کن.
