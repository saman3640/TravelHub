# RabbitMQ در TravelHub

RabbitMQ یک صف پیام است: Producer پیام را به **Exchange** می‌دهد و Exchange آن را بر اساس **Routing Key** به **Queue** می‌ریزد. Consumer از Queue می‌خواند و بعد از پردازش `ACK` می‌دهد.

## 1. با شروع سریع

```bash
docker compose up -d rabbitmq
# RabbitMQ Management: http://localhost:15672  (travelhub / travelhub)
```

اگر Docker Hub مسدود است، سرویس‌های تست با Transport حافظه (`Messaging:Transport = InMemory`) اجرا می‌شوند.

## 2. مفاهیم

| مفهوم | معنی | در پروژه |
| --- | --- | --- |
| Exchange | مسیریاب پیام؛ Producer پیام را به آن می‌دهد | MassTransit با نام `namespace:mass-transit` می‌سازد |
| Queue | محل نگه‌داری پیام تا مصرف | یک Queue به ازای هر Consumer (`payment-completed`) |
| Binding | قاعده اتصال Exchange به Queue | `ConfigureEndpoints` خودکار می‌سازد |
| Routing Key | کلید انتخاب Queue | نام Type پیام |
| ACK | تأیید پردازش | MassTransit بعد از موفقیت `Consume` |
| NACK | رد پیام | Exception در Consumer → Retry یا DLQ |
| DLQ | صف پیام‌های شکست‌خورده | Exchange/Queue `<queue>_error` |
| Prefetch | حداکثر پیام تحویل‌نشده به یک Consumer | قابل تنظیم روی Endpoint |

## 3. Retry و Dead Letter

در `MessagingServiceCollectionExtensions.ConfigurePipeline`:

```csharp
cfg.UseMessageRetry(retry => retry.Exponential(
    5,
    TimeSpan.FromMilliseconds(100),
    TimeSpan.FromSeconds(5),
    TimeSpan.FromMilliseconds(200)));
```

یعنی تا ۵ تلاش با فاصله‌ی ۱۰۰ms، ۲۰۰ms، ۴۰۰ms و … . اگر همه شکست بخورند، MassTransit پیام را به `payment-completed_error` می‌برد. آنجا پیام سمی است و برای بررسی دستی می‌ماند.

## 4. «حداقل یک بار»

RabbitMQ تحویل **حداقل یک بار** را تضمین می‌کند، نه دقیقاً یک بار. اگر Consumer پیام را پردازش کند و قبل از ACK قطع شود، پیام دوباره می‌رسد. پس Consumer باید Idempotent باشد؛ راه‌حل پروژه Inbox است: [outbox-inbox.md](outbox-inbox.md).

## 5. چرا RabbitMQ و نه Kafka

- RabbitMQ برای Command و پیام‌های کوچک و Routing پیچیده ساده‌تر است.
- Kafka برای Stream حجیم و Log پایدار است و Replay می‌دهد.
- پروژه Saga و Consumer دارد، نه Analytics Stream. تصمیم در [ADR-004](../decisions/ADR-004-messaging.md).

## 6. تمرین

1. `docker compose up -d rabbitmq` و بعد `hybrid: Transport = RabbitMq`. یک Payment بساز و در Management صف `payment-completed` را ببین.
2. در Consumer یک Exception بینداز و صف `payment-completed_error` را ببین.
3. `rabbitmqctl list_queues name messages_unacknowledged` را اجرا کن.
