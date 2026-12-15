# Phase 8 — Messaging (RabbitMQ + MassTransit)

**وضعیت:** ✅ کامل
**پیش‌نیاز:** Phase 6
**تاریخ:** 2026-12-15

## 1. هدف آموزشی

Publisher/Consumer، Exchange، Queue، Routing Key، Acknowledgement، Retry، Dead Letter Queue، Outbox، Inbox، Idempotent Consumer.

## 2. مسئله کسب‌وکار

وقتی پرداخت موفق می‌شود، Reservation باید رزرو را Confirmed کند. اگر Reservation در همان لحظه در دسترس نباشد، یا Wallet بعد از Commit نتواند پیام بفرستد، رزرو باید در هر حال نهایتاً Confirm شود — و اگر پیام دو بار رسید، نباید دو بار اثر بگذارد.

## 3. معماری و تصمیم‌ها

1. **MassTransit 8.5.12 + RabbitMQ.** آخرین نسخه Apache-2.0 خط 8 (نسخه 9 تجاری است). بررسی‌شده: بسته net10.0 دارد. ADR-004 به‌روز شد.
2. **Outbox در DbContext همان سرویس.** جدول `outbox_messages` در دیتابیس Wallet. `EfOutbox` فقط `Add` می‌کند؛ `SaveChanges` متعلق به Repository است تا تغییر کسب‌وکار و ردیف Outbox در یک Transaction باشند.
3. **OutboxDispatcher با Backoff.** هر ۵۰۰ms دسته‌ی ۲۰تایی pending را می‌خواند؛ ردیف فقط بعد از Publish موفق `ProcessedOn` می‌گیرد. خطا → `Attempts` و `NextAttemptOn` (حداکثر ۶۰ ثانیه).
4. **Inbox با کلید ترکیبی `(MessageId, Consumer)`.** فیلتر MassTransit (`InboxFilter<T>`) قبل از Consumer ادعا می‌کند؛ تکراری → Skip؛ خطا → Release تا Retry دوباره اجرا کند.
5. **`IIntegrationEventOutbox` در `BuildingBlocks.Application`** است تا Application به EF و MassTransit وابسته نشود؛ پیاده‌سازی در `BuildingBlocks.Messaging`.
6. **Transport از Config.** `Messaging:Transport` = `RabbitMq` (پیش‌فرض)، `InMemory` (تست‌ها)، `None`. Retry و Inbox روی هر دو یکی است.
7. **لینک پرداخت به رزرو با `Reference`.** `Payment.Reference` اختیاری (کد رزرو) اضافه شد؛ `PaymentCompletedIntegrationEvent.Reference` همان است. Consumer فقط وقتی رزرو Pending پیدا کند Confirm می‌کند، پس پیام دوم با `MessageId` جدید هم بی‌اثر است.
8. **Consumer در `Reservation.Api/Messaging`.** Application به MassTransit وابسته نمی‌شود.

## 4. کارهای انجام‌شده (فایل به فایل)

### Contracts

| فایل | توضیح |
| --- | --- |
| `BuildingBlocks.Contracts/PaymentCompletedIntegrationEvent.cs` | قرارداد رویداد با `EventId`، `PaymentId`، `TenantId`، `Amount`، `Currency`، `Reference`، `ProviderReference` |

### BuildingBlocks.Messaging (پروژه جدید)

- `MessagingServiceCollectionExtensions.cs`: `AddTravelHubMessaging` با سه Transport، Retry `Exponential(5, …)`، فیلتر Inbox و `ConfigureEndpoints`.
- `Outbox/`: `OutboxMessage`، `OutboxMessageConfiguration`، `EfOutbox<TContext>`، `OutboxDispatcher<TContext>`.
- `Inbox/`: `InboxMessage`، `InboxMessageConfiguration`، `IInboxStore`، `EfInboxStore<TContext>`، `InboxFilter<T>`.
- `BuildingBlocks.Application/Messaging/IIntegrationEventOutbox.cs`.

### Wallet

- `Payment`: `Reference` اختیاری + اعتبارسنجی طول؛ `PaymentConfiguration` ستون `reference`.
- `CreatePaymentCommand`/`CreatePaymentRequest`/`PaymentView`: فیلد `Reference`.
- `CreatePaymentHandler`: پس از پرداخت موفق، `PaymentCompletedIntegrationEvent` را در Outbox می‌نویسد (قبل از `AddAsync`).
- `WalletDbContext`: جدول `outbox_messages`.
- `WalletPersistenceExtensions`: ثبت `IIntegrationEventOutbox` و `OutboxDispatcher<WalletDbContext>`.
- Migration `AddOutboxAndPaymentReference`.
- `Program.cs` + `appsettings.json`: Messaging و RabbitMq.

### Reservation

- `IReservationRepository.FindByCodeAsync` + پیاده‌سازی.
- `ReservationDbContext`: جدول `inbox_messages`؛ ثبت `IInboxStore`.
- Migration `AddInbox`.
- `Reservation.Api/Messaging/PaymentCompletedConsumer.cs`.
- `Program.cs`: `AddTravelHubMessaging` + `AddConsumer<PaymentCompletedConsumer>()`.
- `appsettings.json`: Messaging و RabbitMq.

### زیرساخت و تست

- `docker-compose.yml`: سرویس `rabbitmq:4-management-alpine` با Management روی 15672 و Health Check.
- `PostgresFixture`: تست‌ها `Messaging:Transport = InMemory`؛ Truncate جداول جدید.
- `MessagingTests.cs`: ۳ تست روی PostgreSQL واقعی.

## 5. دستورها و نتیجه Build/Test

```bash
dotnet build TravelHub.sln -v q --nologo     # Build succeeded، 0 Warning

dotnet ef migrations add AddOutboxAndPaymentReference \
  --project src/Services/Wallet/Wallet.Infrastructure \
  --startup-project src/Services/Wallet/Wallet.Infrastructure --output-dir Migrations

dotnet ef migrations add AddInbox \
  --project src/Services/Reservation/Reservation.Infrastructure \
  --startup-project src/Services/Reservation/Reservation.Infrastructure --output-dir Migrations

TRAVELHUB_TEST_DB="Host=127.0.0.1;Port=55433;Database=travelhub_test;Username=travelhub" \
  dotnet test TravelHub.sln --nologo -v q
```

نتیجه: **۱۱۶ تست سبز** — Unit: 67، Integration: 49 (که ۳ تای آن تست جدید Messaging است).

اشتباه‌های میانه‌ی کار:

1. `ToTable`/`HasColumnName` در BuildingBlocks.Messaging پیدا نمی‌شد: بسته `Microsoft.EntityFrameworkCore.Relational` اضافه شد.
2. `ConfigureEndpoints` روی `IBusFactoryConfigurator` غیرجنریک قابل استنتاج نبود: Pipeline در هر دو Lambda تکرار شد.
3. تست Inbox شکست خورد چون Entity اول در Change Tracker مانده بود؛ بررسی `AnyAsync` قبل از `Add` اضافه شد.

## 6. کامیت‌ها

| کامیت | موضوع |
| --- | --- |
| `feat(messaging): add outbox, inbox and masstransit setup` | BuildingBlocks + Contracts |
| `feat(wallet): publish payment completed through the outbox` | Wallet + Migration |
| `feat(reservation): consume payment completed with an inbox` | Reservation + Migration + Compose |
| `test(messaging): cover outbox dispatch, consumer and inbox key` | تست‌ها |
| `docs(phase-8): add messaging guides and phase report` | مستندات |

## 7. مستندات تولیدشده

- [x] `docs/learning/rabbitmq.md`
- [x] `docs/learning/masstransit.md`
- [x] `docs/learning/outbox-inbox.md`
- [x] به‌روزرسانی `ADR-004` با نسخه 8.5.12 و تاریخ پشتیبانی
- [x] این گزارش + `plan.md`، `PROJECT_STATUS.md`، `LEARNING_PROGRESS.md`

## 8. کارهای باقی‌مانده / بدهی فنی

1. **RabbitMQ واقعی اجرا نشد.** Docker Hub در این محیط مسدود است؛ تست‌ها با Transport حافظه اجرا شدند. معیار «پیام در Queue می‌ماند و DLQ» فقط با Broker واقعی قابل تأیید است.
2. **Inbox و تغییر کسب‌وکار در دو Transaction هستند.** شرح در `outbox-inbox.md` بخش 3؛ Phase 9 بازبینی شود.
3. **OutboxDispatcher با چند Instance** ممکن است یک ردیف را دو بار Publish کند (`SKIP LOCKED` لازم است).
4. **پاک‌سازی ردیف‌های Outbox/Inbox** انجام نمی‌شود؛ Job نگه‌داری در Phase 12.
5. **هیچ Outbox در Reservation نیست**؛ رویدادهای Reservation هنوز فقط Domain Event هستند.
6. **MassTransit v8 پشتیبانی رسمی‌اش در 2026-12-31 تمام می‌شود.** تصمیم مهاجرت در ADR-004 بازبینی شود.

## 9. راهنمای شروع فاز بعد

Phase 9: Saga و State Machine رزرو با MassTransit Test Harness. جزئیات: `planning/phase-09-saga.md`.
