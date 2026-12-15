# Outbox و Inbox

دو مشکل واقعی در پیام‌رسانی:

1. **پیام گم می‌شود:** دیتابیس Commit شد ولی Publish خطا داد (Broker قطع بود).
2. **پیام دو بار اثر می‌گذارد:** Consumer پیام را پردازش کرد، قبل از ACK قطع شد، پیام دوباره رسید.

Outbox مشکل اول، Inbox مشکل دوم را حل می‌کند.

## 1. Outbox

کد در `BuildingBlocks.Messaging/Outbox/`.

```text
Handler:  payment.Add()  +  outbox.Add(PaymentCompleted)  →  یک SaveChanges (یک Transaction)
Dispatcher: هر ۵۰۰ms ردیف‌های pending را می‌خواند → Publish → MarkProcessed
```

| فایل | نقش |
| --- | --- |
| `OutboxMessage.cs` | ردیف: `Id`، `Type`، `Payload` (JSON)، `ProcessedOn`، `Attempts`، `NextAttemptOn`، `Error` |
| `OutboxMessageConfiguration.cs` | جدول `outbox_messages` + Index روی `(processed_on, next_attempt_on)` |
| `EfOutbox<TContext>` | پیام را به DbContext اضافه می‌کند؛ **SaveChanges نمی‌زند** تا Commit با تغییر کسب‌وکار یکی باشد |
| `OutboxDispatcher<TContext>` | BackgroundService: خواندن، Publish، علامت‌گذاری |

نکات:

- `Type` نام کامل اسمبلی‌دار است تا Dispatcher نوع را بازسازی کند.
- خطای Publish ردیف را پاک نمی‌کند. `Attempts` زیاد می‌شود و `NextAttemptOn` با Backoff جلو می‌رود (حداکثر ۶۰ ثانیه).
- `IIntegrationEventOutbox` در `BuildingBlocks.Application` است تا Application به EF و MassTransit وابسته نشود.

پیاده‌سازی در Wallet: `CreatePaymentHandler` بعد از `RecordAttempt` موفق، `PaymentCompletedIntegrationEvent` را در Outbox می‌نویسد؛ `PaymentRepository.AddAsync` هر دو ردیف را با هم Save می‌کند.

## 2. Inbox

کد در `BuildingBlocks.Messaging/Inbox/`.

| فایل | نقش |
| --- | --- |
| `InboxMessage.cs` | کلید ترکیبی `(MessageId, Consumer)` |
| `InboxMessageConfiguration.cs` | جدول `inbox_messages` با Primary Key ترکیبی؛ همان تضمین Unique است |
| `EfInboxStore<TContext>` | `TryBeginAsync` (Insert؛ اگر تکراری بود `false`)، `ReleaseAsync` |
| `InboxFilter<T>` | فیلتر MassTransit دور هر `Consume` |

جریان مصرف:

```text
Message arrives (MessageId = X)
  → InboxFilter: TryBeginAsync(X) → false؟ پس پیام تکراری است، تمام.
  → true: Consumer اجرا می‌شود.
      موفق → ردیف Inbox می‌ماند.
      خطا  → ReleaseAsync(X) و Exception → Broker دوباره می‌فرستد.
```

دو لایه دفاع در یک Consumer:

1. **Inbox** پیام با همان `MessageId` را حذف می‌کند.
2. **وضعیت Aggregate** جلوی اثر پیام دوم با `MessageId` متفاوت را می‌گیرد (`Status != Pending` → return).

## 3. بدهی‌های شناخته‌شده

1. Insert ردیف Inbox و تغییر کسب‌وکار در دو `SaveChanges` جدا هستند. اگر پروسه بین این دو قطع شود، پیام گم می‌شود. راه‌حل کامل: نوشتن Inbox در همان DbContext و همان Transaction؛ در Phase 9 بررسی شود.
2. ردیف‌های Outbox پردازش‌شده و Inbox پاک نمی‌شوند. Job نگه‌داری در Phase 12.
3. OutboxDispatcher با چند Instance هم‌زمان ممکن است یک ردیف را دو بار Publish کند. `FOR UPDATE SKIP LOCKED` یا قفل ردیف لازم است؛ چون Consumerها Idempotent هستند، اثر دوگانه ندارد ولی ترافیک اضافه است.
4. RabbitMQ واقعی در این محیط بالا نیامد (Docker Hub مسدود)؛ تست‌ها با InMemory اجرا شدند.

## 4. تست

`MessagingTests` سه چیز را ثابت می‌کند:

- پس از پرداخت موفق، ردیف Outbox ساخته و توسط Dispatcher با `ProcessedOn` علامت‌گذاری می‌شود.
- با رسیدن `PaymentCompleted`، رزرو `Confirmed` می‌شود و پیام دوباره چیزی را عوض نمی‌کند.
- `TryBeginAsync` برای یک `MessageId` بار دوم `false` برمی‌گرداند و `ReleaseAsync` قفل را آزاد می‌کند.

## 5. تمرین

1. در `OutboxDispatcher` قبل از Publish یک Exception بساز و `Attempts` و `NextAttemptOn` را در جدول ببین.
2. Consumer را طوری خراب کن که Exception بدهد؛ ببین Retry چند بار اجرا می‌شود و Inbox چطور آزاد می‌شود.
3. یک Index روی `(processed_on) WHERE processed_on IS NULL` بساز و پلن کوئری را مقایسه کن.
