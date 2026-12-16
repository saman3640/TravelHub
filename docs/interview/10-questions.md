# ۱۰ سؤال کلیدی مصاحبه — TravelHub

## ۱. چرا Clean Architecture و CQRS؟ چرا Mediator داخلی به‌جای MediatR؟

**پاسخ کوتاه:** لایه‌ها را جدا کردم تا Domain به Infrastructure وابسته نباشد و Logic کسب‌وکار داخل Endpoint نرود. Command/Query از Application عبور می‌کنند و Endpoint فقط `ISender` را صدا می‌زند.

**نکته‌ی عمیق:** Mediator را خودم پیاده کردم تا وابستگی اضافه و Reflection سنگین نداشته باشم؛ `ValidationBehavior` و `LoggingBehavior` به‌صورت Decorator اضافه می‌شوند. تست‌های معماری (`Architecture.UnitTests`) مرز لایه‌ها و نام‌گذاری را قفل می‌کنند.

**مرجع:** `docs/decisions/ADR-009-in-process-mediator.md`، `src/BuildingBlocks/BuildingBlocks.Application/`

---

## ۲. Multi-tenancy را چطور پیاده کردی و IDOR را چطور جلوگیری می‌کنی؟

**پاسخ کوتاه:** سه لایه: Claim `tenant_id` در JWT، Policy برای Permission، و `TenantScope.Resolve` که Tenant درخواست را با Claim مقایسه می‌کند. اختلاف Tenant به `404` تبدیل می‌شود تا وجود منبع لو نرود.

**نکته‌ی عمیق:** Queryهای سازمانی فیلتر Tenant را در Repository/Handler اعمال می‌کنند. در فاز ۱۷ متوجه شدم Endpointهای Wallet و Payment فقط Permission را بررسی می‌کردند و `walletId` یا `tenantId` را با Claim مقایسه نمی‌کردند؛ این IDOR را بستم و با تست یکپارچه قفل کردم. برای Transfer هر دو طرف بررسی می‌شوند. هزینه‌اش یک خواندن اضافه است که می‌توان بعداً به Query دیتابیس منتقل کرد.

**مرجع:** `src/BuildingBlocks/BuildingBlocks.Security/TenantScope.cs`، `WalletEndpoints.cs`، `PaymentEndpoints.cs`، `docs/architecture/final-review.md`

---

## ۳. احراز هویت و Refresh Token را توضیح بده. چرا توکن در پنل Admin در JavaScript نیست؟

**پاسخ کوتاه:** Access Token از نوع JWT کوتاه‌عمر است؛ Refresh Token با Rotation صادر می‌شود و استفاده‌ی مجدد از Refresh قدیمی کل خانواده را باطل می‌کند. پنل Admin سمت سرور توکن را با Gateway می‌گیرد و در Cookie رمزنگاری‌شده‌ی HttpOnly نگه می‌دارد.

**نکته‌ی عمیق:** توکن و Refresh در حافظه‌ی Circuit نگه‌داری می‌شوند و `GatewayApiClient` قبل از انقضا آن را تازه می‌کند؛ هیچ توکنی در JS یا Log نیست. Claimهای JWT فقط برای UI و Policy هستند و سرویس مالک Permission نهایی را بررسی می‌کند.

**مرجع:** `docs/decisions/ADR-010-token-service.md`، `docs/learning/blazor-admin.md`، `src/Clients/Admin.Web/Services/GatewayApiClient.cs`

---

## ۴. Ledger دوطرفه و Idempotency پرداخت را چطور طراحی کردی؟

**پاسخ کوتاه:** مبلغ `decimal` با Currency است. هر حرکت مالی دو سطر Debit/Credit در `LedgerEntry` ایجاد می‌کند و موجودی از جمع سطرها به‌دست می‌آید. Idempotency با جدول `idempotency_records` و Unique Index روی `(Scope, Key)` است؛ همان کلید همان پاسخ ذخیره‌شده را برمی‌گرداند و کلید با Body متفاوت `409` می‌دهد.

**نکته‌ی عمیق:** برای جلوگیری از Lost Update از `xmin` PostgreSQL استفاده کردم؛ درخواست هم‌زمان `DbUpdateConcurrencyException` و پاسخ `409 wallet.concurrency_conflict` می‌گیرد. Reversal رکورد جدید می‌سازد و چیزی حذف نمی‌شود. Deposit/Withdraw/Reverse/Transfer/Payment همه از `IdempotentOperation` مشترک استفاده می‌کنند.

**مرجع:** `docs/learning/wallet-and-ledger.md`، `WalletPaymentTests.cs`، `WalletConcurrencyTests.cs`

---

## ۵. چرا Saga به‌جای Distributed Transaction؟ Compensation چطور کار می‌کند؟

**پاسخ کوتاه:** تراکنش توزیع‌شده‌ی دو فازی بین Reservation، Wallet و Supplier عملی نیست و قفل طولانی می‌سازد. Saga Orchestration با MassTransit State Machine شش حالت دارد: CheckingAvailability، AwaitingPayment، BookingSupplier، Compensating، Confirmed، Failed. اگر Supplier بعد از پرداخت خطا بدهد یا Timeout شود، Saga یک بار `RefundPaymentCommand` می‌فرستد و در `Compensating` منتظر `PaymentRefunded` می‌ماند.

**نکته‌ی عمیق:** در `Compensating` رویدادهای تکراری Supplier/Timeout نادیده گرفته می‌شوند تا Refund دوم ساخته نشود؛ Refund در Wallet هم باید Idempotent باشد. صادقانه بگو State فعلاً در حافظه است، Workerهای واقعی و Consumer Refund در Wallet بدهی باقی‌مانده‌اند.

**مرجع:** `docs/learning/saga-pattern.md`، `docs/scenarios/distributed-transaction-failure.md`، `ReservationSaga.cs`

---

## ۶. Outbox و Inbox چه مشکلی را حل می‌کنند؟ ضعف پیاده‌سازی فعلی چیست؟

**پاسخ کوتاه:** Outbox رویداد را در همان `SaveChanges` تراکنش دیتابیس کسب‌وکار می‌نویسد؛ Dispatcher بعداً آن را با Backoff به RabbitMQ می‌فرستد. پس قطع Broker باعث گم شدن رویداد نمی‌شود. Inbox با کلید یکتای `(MessageId, Consumer)` مانع اعمال دوباره‌ی پیام تکراری می‌شود؛ چون تحویل RabbitMQ at-least-once است.

**نکته‌ی عمیق:** ضعف می‌دانم: OutboxDispatcher بدون `SKIP LOCKED` است، پس با چند Replica ممکن است Publish تکراری رخ دهد؛ Inbox اثر را خنثی می‌کند ولی ترافیک اضافه است. پاک‌سازی رکوردهای قدیمی هم ندارد. راه‌حل: Claiming یا `FOR UPDATE SKIP LOCKED` و Job پاک‌سازی.

**مرجع:** `docs/learning/outbox-inbox.md`، `MessagingTests.cs`

---

## ۷. gRPC، REST، WebSocket و SignalR را کجا استفاده کردی؟

**پاسخ کوتاه:** REST برای APIهای عمومی پشت Gateway؛ gRPC برای Query داخلی سرویس‌به‌سرویس (موجودی Wallet و اطلاعات Tenant در Organization)؛ SignalR برای اطلاع‌رسانی وضعیت رزرو به گروه هر Tenant؛ WebSocket خام برای تمرین Frame/Monitor؛ و SocketLab برای یادگیری Framing با طول.

**نکته‌ی عمیق:** Paging و DTO در REST برای کلاینت راحت‌تر است؛ gRPC قرارداد قوی و Payload کوچک دارد. gRPC در این پروژه Authorization ندارد و فقط به شبکه‌ی داخلی تکیه می‌کند؛ این بدهی امنیتی ثبت شده و باید Client Credentials یا mTLS اضافه شود. SignalR هم Backplane ندارد.

**مرجع:** `docs/learning/grpc.md`، `websocket.md`، `tcp-socket.md`، `docs/learning/blazor-admin.md`

---

## ۸. Cache، Object Storage و Search را توضیح بده.

**پاسخ کوتاه:** Cache Aside برای Tenant با TTL پنج دقیقه و Invalidation در تغییرات؛ قفل per-key جلوی Cache Stampede را می‌گیرد و خطای Redis درخواست را Fail نمی‌کند. مدارک ویزا در Bucket خصوصی با Presigned URL پنج دقیقه‌ای و بررسی نوع/حجم/Magic Number است. Elasticsearch برای جست‌وجوی رزرو با Mapping صریح و `tenantId` به‌صورت `keyword` استفاده می‌شود تا فیلتر Tenant واقعاً کار کند.

**نکته‌ی عمیق:** Index جست‌وجو Best-Effort است و مسیر اصلی رزرو را Fail نمی‌کند؛ اما Outbox/Retry و Paging ندارد و نتیجه به ۲۰ مورد محدود است. این را به‌عنوان بدهی می‌شناسم.

**مرجع:** `docs/learning/redis-caching.md`، `minio-object-storage.md`، `elasticsearch.md`، `RealInfrastructureTests.cs`

---

## ۹. Observability و امنیت لاگ را چطور پیاده کردی؟

**پاسخ کوتاه:** Serilog برای Log ساختاریافته و OpenTelemetry برای Trace/Metric با OTLP؛ Collector به Tempo، Prometheus و Elasticsearch/Kibana می‌فرستد. `CorrelationId` در همه‌ی درخواست‌ها منتقل می‌شود و چند Counter کسب‌وکاری برای رزرو و پرداخت دارم.

**نکته‌ی عمیق:** در Log نباید Token، Password، Authorization Header یا داده‌ی حساس کارت ثبت شود؛ کدها را بازبینی کردم و `GatewayApiClient` هم فقط Status و پیام امن لاگ می‌کند. ضعف‌ها: Alert/SLO، Instrumentation EF/Redis و Sampling بهینه ندارم و Audit Log کامل در Backend نیست.

**مرجع:** `docs/learning/observability.md`، `src/BuildingBlocks/BuildingBlocks.Observability/`

---

## ۱۰. استقرار و CI/CD چطور است؟ چرا Kubernetes از Consul استفاده نمی‌کند؟

**پاسخ کوتاه:** Docker Compose برای محیط کامل محلی با Profile Observability؛ Kubernetes با Manifest و Helm شامل Deployment، Service، Ingress، HPA، Probeهای `/health/live` و `/health/ready` و Secret برای مقادیر حساس. CI/CD در `.gitlab-ci.yml` از Restore تا Deploy دارد و مراحل محلی اجرا شدند (Runner روی ماشین نبود). در Kubernetes از DNS/Service بومی استفاده می‌کنم و Consul را خاموش می‌کنم تا دو منبع حقیقت نداشته باشم؛ Consul فقط در Compose برای آموزش Service Discovery است.

**نکته‌ی عمیق:** HPA برای Reservation و Wallet تنظیم شده و Readiness دیتابیس را بررسی می‌کند ولی Redis اختیاری است تا قطع Cache سرویس را از دسترس خارج نکند. Admin.Web هنوز در Compose/K8s مستقر نشده و این بدهی شناخته‌شده است.

**مرجع:** `docs/learning/kubernetes.md`، `cicd.md`، `docs/decisions/ADR-011-kubernetes-service-discovery.md`، `docs/architecture/deployment-architecture.md`
