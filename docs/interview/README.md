# راهنمای مصاحبه‌ی فنی TravelHub

این پوشه خلاصه‌ی آماده برای مصاحبه‌ی Senior .NET / Software Architect است.

- [10-questions.md](10-questions.md) — ده سؤال کلیدی با پاسخ کوتاه، نکته‌ی عمیق و فایل مرجع.

## ۱. توضیح دو دقیقه‌ای پروژه

> TravelHub یک سیستم رزرو سفر است که با ASP.NET Core (.NET 10) و معماری Microservice ساخته شده است. سرویس‌ها Identity، Organization، Reservation، Wallet و Gateway هستند و یک پنل Blazor Admin هم دارند. هر سرویس دیتابیس مستقل PostgreSQL دارد و ارتباط Sync از Gateway با REST/gRPC و ارتباط Async با RabbitMQ/MassTransit انجام می‌شود. قسمت مالی دفتر کل دوطرفه با `decimal` دارد و پرداخت‌ها Idempotency و Concurrency Control دارند. رویدادها با Outbox/Inbox منتشر و مصرف می‌شوند و Saga خطای Supplier را با Refund جبران می‌کند. Redis برای Cache، Object Storage برای مدارک ویزا با Presigned URL، Elasticsearch برای جست‌وجو، OpenTelemetry/Serilog برای Observability و Docker/Kubernetes/Helm برای استقرار استفاده می‌شوند. امنیت با JWT، Policy، Permission و TenantScope است و در فاز آخر IDOR کیف پول و پرداخت هم بسته و با تست قفل شد.

## ۲. ترتیب پیشنهادی دمو

1. `docs/architecture/system-overview.md` و `service-boundaries.md` — نقشه‌ی کلی.
2. یک سناریوی رزرو + پرداخت موفق از Gateway (سناریوی ۱ Runbook یا E2E).
3. سناریوی پرداخت ناموفق `.99`.
4. تست IDOR کیف پول/پرداخت (`WalletPaymentTests`) و `AuthorizationTests`.
5. یک Dashboard در Grafana یا Trace در Tempo.
6. پنل Admin با دو تم و SEO صفحه‌ی عمومی.

## ۳. موضوع‌هایی که باید مسلط باشی

| موضوع | مستند |
| --- | --- |
| Clean Architecture و CQRS | `docs/learning/` و `docs/decisions/ADR-009` |
| Multi-tenancy و IDOR | `docs/learning/multi-tenancy.md` |
| JWT و Refresh Rotation | `docs/decisions/ADR-010-token-service.md` |
| Ledger و Idempotency | `docs/learning/wallet-and-ledger.md` |
| Saga و Compensation | `docs/learning/saga-pattern.md`، `docs/scenarios/distributed-transaction-failure.md` |
| Outbox/Inbox و RabbitMQ | `docs/learning/outbox-inbox.md`، `rabbitmq.md`، `masstransit.md` |
| Gateway، Cache، Storage، Search | `docs/learning/yarp-api-gateway.md`، `redis-caching.md`، `minio-object-storage.md`، `elasticsearch.md` |
| Observability | `docs/learning/observability.md` |
| Kubernetes و CI/CD | `docs/learning/kubernetes.md`، `cicd.md`، `testing-strategy.md` |
| Blazor Admin و SEO | `docs/learning/blazor-admin.md` |
| بازبینی نهایی و بدهی‌ها | `docs/architecture/final-review.md` |

## ۴. نکات صداقت در مصاحبه

- بگو Saga کامل تست شده اما به جریان واقعی متصل نیست و Consumer واقعی Refund در Wallet وجود ندارد.
- نگو Chaos Test کامل انجام شده؛ فقط Health و تست‌های قطع/خطای منطقی را نام ببر.
- نگو Benchmark عددی داری؛ بگو چه Queryهایی ممکن است کند باشند و راه‌حل چیست.
- در مورد IDOR بگو این باگ در فاز ۱۷ کشف، رفع و با تست یکپارچه قفل شد.
