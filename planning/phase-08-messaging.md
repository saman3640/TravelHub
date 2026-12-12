# Phase 8 — Messaging (RabbitMQ + MassTransit)

**وضعیت:** ⬜ شروع نشده
**پیش‌نیاز:** Phase 6

## هدف آموزشی

Publisher/Consumer، Exchange، Queue، Routing Key، Acknowledgement، Retry، Dead Letter Queue، Outbox، Inbox، Idempotent Consumer.

## دامنه کار

- `BuildingBlocks.Messaging` روی MassTransit 8.x (Apache-2.0)
- RabbitMQ در `deploy/compose`
- Outbox با جدول `OutboxMessage` و Background Dispatcher
- Inbox با جدول `InboxMessage` و Unique Constraint روی `MessageId`
- Consumer نمونه: `PaymentCompletedConsumer` در Reservation
- Retry با Backoff و DLQ برای پیام سمی
- مستند `docs/learning/rabbitmq.md`، `masstransit.md`، `outbox-inbox.md`

## معیار خروج

- پیام تکراری موجودی را دو بار تغییر نمی‌دهد
- Consumer خاموش → پیام در Queue می‌ماند و بعد از بالا آمدن پردازش می‌شود
- پیام خراب به DLQ می‌رود و در RabbitMQ Management دیده می‌شود

## فاز بعدی

[Phase 9 — Saga](phase-09-saga.md)
