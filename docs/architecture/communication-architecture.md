# معماری ارتباطات

این سند می‌گوید **هر ارتباط چرا این شکل است**. مقایسه عمیق فنی در `docs/learning/rest-grpc-websocket-tcp-comparison.md` (Phase 7) نوشته می‌شود.

## ۱. جدول تصمیم

| ارتباط | از | به | چرا این شکل |
| --- | --- | --- | --- |
| REST/JSON | Browser، Admin Panel | Gateway | عمومی، قابل کش، ابزار استاندارد، دیباگ ساده |
| REST/JSON | Gateway | همه سرویس‌ها | نقطه ورود یکنواخت، OpenAPI |
| gRPC | Reservation | Organization | Query کوتاه، پرتکرار، Contract سخت‌گیرانه، سرعت بالا |
| gRPC | Reservation | Wallet | خواندن موجودی با Deadline کوتاه |
| gRPC Streaming | Reservation | Wallet/Organization | دریافت جریان تغییر وضعیت در سناریوی نمایشی |
| RabbitMQ Event | Reservation ↔ Wallet/Payment | — | تغییر وضعیت چندسرویسی، تحمل خطا، صف |
| SignalR | Notification | Browser | وضعیت لحظه‌ای رزرو برای کاربر |
| WebSocket خام | Reservation | Browser | نمایش آموزشی تفاوت با SignalR |
| TCP Socket | SocketLab | SocketLab | آموزش سطح پایین، خارج از سیستم اصلی |

## ۲. قاعده انتخاب

1. **کاربر منتظر جواب است و داده کوچک است؟** → همگام (REST یا gRPC).
2. **چند سرویس باید با خبر شوند و لازم نیست کاربر منتظر بماند؟** → Event.
3. **سرور باید بدون درخواست کاربر خبر بدهد؟** → WebSocket/SignalR.
4. **حجم بالا، Contract قطعی، داخل شبکه؟** → gRPC. اگر مرز عمومی است → REST.
5. **اگر ارتباط قطع شود و تکرار مجاز نیست؟** → Idempotency + Inbox (در هر دو حالت همگام و ناهمگام).

## ۳. Domain Event در برابر Integration Event

| | Domain Event | Integration Event |
| --- | --- | --- |
| محدوده | داخل یک سرویس | بین سرویس‌ها |
| کد | `IDomainEvent` در `BuildingBlocks.Domain` | `IIntegrationEvent` در `BuildingBlocks.Contracts` |
| نام‌گذاری | زمان گذشته، دقیق: `FundsHeld` | پایدار و نسخه‌دار: `WalletFundsHeldV1` |
| انتشار | در همان Transaction با Outbox | از Outbox به RabbitMQ |
| خطر | اگر لو برود، دامنه Couple می‌شود | تغییر شکسته، Consumerها را می‌شکند |

قاعده پروژه: Domain Event هرگز از سرویس بیرون نمی‌رود. Mapping از Domain Event به Integration Event در لایه Application انجام می‌شود.

## ۴. الگوی پیام در RabbitMQ

- Exchange از نوع `topic` برای هر Context: `travelhub.wallet`، `travelhub.reservation`.
- Routing Key: `<context>.<event>.<version>` مثل `wallet.funds_held.v1`.
- هر Consumer صف اختصاصی دارد: `reservation.wallet-funds-held`.
- Retry: ۳ تلاش با Backoff افزایشی، سپس Dead Letter Exchange `travelhub.dlx`.
- همه پیام‌ها `MessageId` و `CorrelationId` دارند.

## ۵. Saga: چرا همگام کافی نیست؟

سناریو: پرداخت موفق شد، Provider خطا داد. اگر همه‌چیز همگام بود، درخواست کاربر تا آخرین لحظه باز می‌ماند و هر شکست وسط راه، حالتی نیمه‌کاره می‌سازد. با Saga:

- هر مرحله یک Command/Event است و وضعیت ذخیره می‌شود.
- شکست، Compensation را فعال می‌کند (`RefundPayment`).
- اگر سرویس‌ها چند دقیقه خاموش باشند، فرایند از همان‌جا ادامه می‌یابد.

## ۶. Correlation و Trace

| مقدار | منبع | مسیر |
| --- | --- | --- |
| `X-Correlation-Id` | Gateway (یا کلاینت) | همه Headerها و پیام‌ها |
| `traceparent` | OpenTelemetry | HTTP، gRPC و RabbitMQ Header |
| `MessageId` | Producer | Outbox → RabbitMQ → Inbox |

## ۷. Failure Handling در هر نوع ارتباط

| نوع | Timeout | Retry | Circuit Breaker | نتیجه شکست |
| --- | --- | --- | --- | --- |
| REST (Gateway → Service) | ۵ ثانیه | فقط Idempotent (GET) | بله | 502/504 با ProblemDetails |
| gRPC (Service → Service) | Deadline ۱–۳ ثانیه | برای Query بی‌اثر بله | بله | `DeadlineExceeded` → خطای دامنه‌ای |
| Event | ندارد | بله + DLQ | — | پیام در صف می‌ماند |
| SignalR/WebSocket | Heartbeat | Reconnect کلاینت | — | اتصال دوباره و دریافت وضعیت فعلی |

## ۸. آنچه هنوز ساخته نشده

کل این سند معماری **هدف** است. اولین کد ارتباطی در Phase 2 (REST) و Phase 7 (gRPC/WebSocket) نوشته می‌شود.
