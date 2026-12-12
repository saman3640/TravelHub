# Phase 9 — Saga & Reservation Workflow

**وضعیت:** ⬜ شروع نشده
**پیش‌نیاز:** Phase 8

## هدف آموزشی

Orchestration در برابر Choreography، State Machine، Compensation، Timeout، Correlation، Eventual Consistency، و چرا Transaction دیتابیسی بین سرویس‌ها ممکن نیست.

## دامنه کار

- MassTransit State Machine برای Reservation
- مسیر موفق: Requested → AvailabilityChecked → PaymentAuthorized → SupplierBooked → Confirmed
- مسیر شکست: SupplierBookingFailed → ReleaseOrRefundPayment → Failed
- Compensation با Idempotency (دو بار Refund نشود)
- Timeout برای پاسخ Provider
- تست Saga برای هر مسیر (MassTransit Test Harness)
- مستند `docs/learning/saga-pattern.md`، `docs/scenarios/distributed-transaction-failure.md`

## معیار خروج

- سناریو F پرامپت (پرداخت موفق، Provider خطا) پول را برمی‌گرداند و وضعیت قابل مشاهده است

## فاز بعدی

[Phase 10 — Gateway & Discovery](phase-10-gateway-discovery.md)
