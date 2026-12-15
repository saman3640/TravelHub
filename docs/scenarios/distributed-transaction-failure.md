# سناریو: پرداخت موفق، خطای Provider

این سناریو (F پرامپت اصلی) نشان می‌دهد چرا بین سرویس‌ها به Saga و Compensation نیاز است.

## وضعیت اولیه

- رزرو در وضعیت `Pending` با کد `SAGA-1` و مبلغ 100 USD.
- پرداخت انجام شده و `PaymentAuthorized` با مرجع `PAY-1` دریافت شده.
- Saga در وضعیت `BookingSupplier` است و Timeout ۳۰ ثانیه‌ای فعال است.

## جریان

1. Supplier پاسخ خطا می‌دهد → `SupplierBookingFailedEvent { ReservationId, Reason = "Supplier is down." }`.
2. Saga در `During(BookingSupplier, When(SupplierBookingFailed)...)`:
   - `FailureReason` را ذخیره می‌کند.
   - `RefundPaymentCommand { ReservationId, TenantId, Reference = Code, Reason }` را **یک بار** منتشر می‌کند.
   - به `Compensating` می‌رود.
3. اگر همان خطا دوباره برسد (Retry یا پیام تکراری)، Saga در `Compensating` آن را Ignore می‌کند. دستور Refund دوم ساخته نمی‌شود.
4. Wallet (در سیستم کامل) مبلغ را برمی‌گرداند و `PaymentRefundedEvent` می‌فرستد.
5. Saga به `Failed` می‌رود و `ReservationFailedIntegrationEvent` را با همان Reason منتشر می‌کند.
6. `ReservationSagaOutcomeConsumer` رزرو را `Failed` می‌کند و SignalR به گروه Tenant خبر می‌دهد.
7. `GET /api/reservations/{id}` → `status = Failed` و `failureReason = "Supplier is down."`.

## مسیر Timeout

اگر Supplier هیچ جوابی ندهد:

1. بعد از ۳۰ ثانیه پیام `ReservationBookingTimeout` می‌رسد.
2. Saga مثل مسیر خطا رفتار می‌کند: Reason = `"The supplier did not answer in time."`، یک Refund، سپس `Compensating` → `Failed`.

## چه چیزی تست شد و چه چیزی نه

| بخش | تست | وضعیت |
| --- | --- | --- |
| Saga: خطا → یک Refund → Failed | `ReservationSagaTests` (Test Harness) | ✅ |
| Saga: Refund تکراری بی‌اثر | همان تست | ✅ |
| Saga: Timeout → Refund → Failed | `ReservationSagaTests` (پیام Timeout مستقیم) | ✅ |
| اعمال نتیجه روی Aggregate رزرو | `ReservationSagaOutcomeConsumer` (تست جدا ندارد) | ⚠️ |
| برگشت واقعی پول در Wallet | Consumer برای `RefundPaymentCommand` وجود ندارد | ❌ بدهی |
| Timeout واقعی ۳۰ ثانیه‌ای روی RabbitMQ | Delayed Exchange plugin لازم است | ❌ تست نشد |

## چرا Refund باید Idempotent باشد

پیام `PaymentRefunded` ممکن است دو بار برسد یا Saga قبل از ثبت `Failed` ری‌استارت شود. دو لایه دفاع:

1. Saga فقط در `BookingSupplier` دستور Refund می‌سازد.
2. Wallet باید Refund را با کلید Idempotent (`reservationId` یا `Reference`) انجام دهد؛ همان الگوی Phase 6 (`Idempotency-Key` و `idempotency_records`).
