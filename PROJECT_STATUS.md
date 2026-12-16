# وضعیت پروژه TravelHub

آخرین به‌روزرسانی: 2026-12-16 — پایان Phase 17 (پایان برنامه)

## خلاصه

| مورد | مقدار |
| --- | --- |
| فاز جاری | Phase 0 تا Phase 17 کامل شدند؛ ادامه‌ی پیشنهادی: بستن بدهی‌های اولویت بالا |
| فازهای کامل‌شده | Phase 0 تا Phase 17 |
| سرویس‌های اجرایی | 5 (Identity، Organization، Reservation، Wallet، Gateway) + پنل Admin.Web |
| پروژه‌های Solution | 41 (13 BuildingBlocks، 3 Domain، 3 Application، 3 Infrastructure، 4 Api، 1 Contracts، 1 Labs، 1 Client، 1 Gateway، 10 Unit Test، 1 Integration Test) |
| Build | موفق — 0 Warning، 0 Error |
| Unit + Integration Test | موفق (172 تست: 107 Unit + 65 Integration؛ شامل 3 تست روی Redis/RustFS/Elasticsearch واقعی) |
| شاخه Git | `develop` |

## وضعیت محیط

| ابزار | نسخه | وضعیت |
| --- | --- | --- |
| .NET SDK | 10.0.301 | ✅ |
| Runtime های نصب‌شده | 6.0.33، 8.0.28، 9.0.17، 10.0.9 | ✅ |
| Docker | 29.9.3 (Docker Desktop) | ✅ |
| Docker Compose | v5.7.1 | ✅ |
| Kubernetes (kind) | kind v0.33.0، Kubernetes v1.37.0 | ✅ (Cluster محلی `travelhub`، ۹ Pod Running) |
| Helm | v3.16.4 | ✅ |
| Git | 2.56.0.windows.2 | ✅ |
| PostgreSQL | کلاستر موقت روی پورت 55433 برای تست‌ها اجرا شد + Compose Container روی 55432 | ✅ |
| PostgreSQL 18 محلی | سرویس `postgresql-x64-18` روی 5432 فعال (رمز در مخزن ثبت نمی‌شود) | ✅ |
| SQL Server محلی | سرویس `MSSQLSERVER` و `MSSQL$SQLEXPRESS` فعال، `sqlcmd` در دسترس (رمز در مخزن ثبت نمی‌شود) | ✅ |
| Redis / RustFS / Elasticsearch (Docker) | در حال اجرا روی 6379، 9000، 9200 | ✅ |
| Observability Stack (Docker) | Collector 4317/8889، Tempo 13200، Prometheus 9090، Grafana 3000، Kibana 5601 | ✅ |

## آنچه ساخته شده است (Phase 17)

- بازبینی نهایی معماری، امنیت (OWASP Top 10، Secret، لاگ حساس، IDOR)، Performance (Query، N+1، Cache، Index) و ۱۵ سناریوی شکست در [final-review.md](docs/architecture/final-review.md) ثبت شد.
- **رفع IDOR کیف پول و پرداخت:** همه‌ی Endpointهای Wallet و Payment با `TenantScope` به Tenant توکن محدود شدند؛ در Transfer هر دو طرف بررسی می‌شود؛ منبع بیرون از محدوده `404` می‌گوید. ۲ تست یکپارچه جدید این رفتار را قفل کرد.
- اسکریپت E2E و Runbook با مدل مالکیت جدید هم‌راستا شدند.
- راهنمای مصاحبه: [README.md](docs/interview/README.md) و [10-questions.md](docs/interview/10-questions.md).
- بدهی‌های اولویت بالا برای Production: Saga واقعی، Outbox با `SKIP LOCKED`، Authorization برای gRPC، محافظ کلید امضای توسعه.
- 172 تست سبز (107 Unit + 65 Integration)، Build با 0 Warning.

## آنچه ساخته شده است (Phase 16)

- `src/Clients/Admin.Web`: Blazor Web App (Interactive Server) با اتصال فقط از طریق YARP Gateway؛ صفحات Login، Dashboard، GSA، Tenant، User، Wallet، Transactions، Reservations، Payment، Visa Requests، Audit Logs.
- احراز هویت با Cookie رمزنگاری‌شده و Claimهای JWT؛ `GatewayApiClient` توکن را با Refresh Token در حافظه‌ی Circuit تازه می‌کند؛ هیچ توکنی در JavaScript یا Log نیست.
- Radzen.Blazor 13.8.0 (MIT)؛ توکن‌های طراحی در `wwwroot/css/tokens.css` با پالت آبی/نارنجی الهام‌گرفته از utravs.com و دو تم `light`/`dark` با ذخیره در `localStorage`.
- زیرساخت SEO بخش عمومی: `SeoHead` (title، description، canonical، OpenGraph، Twitter، JSON-LD)، `robots.txt`، `sitemap.xml`، `og-cover.svg`؛ صفحات Admin با `noindex, nofollow`.
- SignalR از Gateway برای به‌روزرسانی زنده وضعیت رزرو و اشتراک گروهی بر اساس مستأجر.
- ۴ تست واحد `Admin.UnitTests` برای `JwtClaimsReader` و ۱ تست یکپارچه برای لیست کیف پول.
- اصلاح خطای واقعی EF Core در `WalletRepository.ListAllAsync` (`OrderBy` روی Owned Type `Currency`) که باعث `500` در لیست کیف پول می‌شد.
- بررسی زنده: `/` با SEO، `/robots.txt`، `/sitemap.xml`، ریدایرکت `/dashboard`، ورود با `agent@travelhub.test` و نمایش ۴ رزرو فقط از مستأجر خودش.
- [blazor-admin.md](docs/learning/blazor-admin.md)، [ADR-012](docs/decisions/ADR-012-blazor-admin.md)

## آنچه ساخته شده است (Phase 15)

- `.gitlab-ci.yml` با ده مرحله: Restore → Build → Unit → Integration → Architecture → Contract → E2E → Docker → Publish → Deploy؛ سرویس‌های Postgres/Redis/RustFS/Elasticsearch و Docker-in-Docker برای E2E/Docker. Pipeline YAML اعتبارسنجی شد و همه‌ی مراحل با همان دستورها محلی سبز شدند (GitLab Runner روی این ماشین نبود).
- `ContractTests`: قفل کردن JSON رویداد `PaymentCompletedIntegrationEvent`، فیلدهای `IIntegrationEvent` و مسیرهای Reservation در OpenAPI.
- `NamingConventionTests`: نام Command/Query/Handler طبق قرارداد پروژه.
- `tests/e2e/scenarios.sh`: دو سناریوی کامل از Gateway؛ روی Kubernetes محلی خروجی `SCENARIO1_OK` و `SCENARIO2_OK`.
- مسیر Testcontainers با `TRAVELHUB_TESTCONTAINERS=true` واقعاً اجرا شد: 59 Passed، 3 Skipped (تست‌های Redis/RustFS/Elasticsearch که Env آن‌ها ست نشده بود)، 0 Failed.
- 165 تست سبز (103 Unit + 62 Integration)، 0 Failed، 0 Skipped.
- [testing-strategy.md](docs/learning/testing-strategy.md)، [cicd.md](docs/learning/cicd.md)

## آنچه ساخته شده است (Phase 14)

- `deploy/kubernetes/`: Namespace، ConfigMap، Secret نمونه، StatefulSet/Service/PVC برای PostgreSQL و RabbitMQ، Deployment/Service برای Redis و RustFS، پنج سرویس با Probe، Ingress برای Gateway، HPA برای Reservation و Wallet و `kustomization.yaml`.
- `deploy/helm/travelhub/`: Chart کامل لایه‌ی برنامه با `values.yaml` و Templateهای Deployment/Service/ConfigMap/Ingress/HPA.
- Endpointهای `/health/live` و `/health/ready`: در `BuildingBlocks.Web` و `DatabaseHealthCheck<TContext>` در `BuildingBlocks.Persistence`؛ سه API دیتابیس‌دار Check واقعی دارند.
- Cluster محلی kind (Kubernetes v1.37.0) با ۹ Pod Running/Ready بالا آمد؛ `helm lint`/`helm template` و `kubectl kustomize`/`kubectl apply --dry-run=server` سبز شدند؛ Gateway از طریق `port-forward` روی `18088` پاسخ `200` داد و سناریوی E2E کامل شد.
- [ADR-011](docs/decisions/ADR-011-kubernetes-service-discovery.md) و [kubernetes.md](docs/learning/kubernetes.md)

## آنچه ساخته شده است (Phase 13)
- `deploy/docker/Dockerfile`: multi-stage build، `USER $APP_UID`، curl برای healthcheck
- `docker-compose.yml`: 13 سرویس، Profile `observability`، migrate-on-startup در 5 API، env `Gateway__StaticDestinations__<svc>__0`
- Scenario 1 و 2 از 바깥 اجرای شد (`SCENARIO1_OK`, `SCENARIO2_OK`)
- Image sizes: gateway 356MB، identity 362MB، organization 374MB، wallet 381MB، reservation 383MB
- آمار کامل تست در پایان Phase 15: 165 تست سبز (103 Unit + 62 Integration)

## آنچه ساخته شده است (Phase 12)

- `BuildingBlocks.Observability`: Serilog (Console با TraceId/SpanId + OTLP)، OpenTelemetry 1.22 (AspNetCore، HttpClient، Runtime، MassTransit) با OTLP Exporter و Sampling نسبی. `Observability:Enabled=false` پیش‌فرض.
- `TravelHubDiagnostics` (یک ActivitySource/Meter مشترک) و سه Counter کسب‌وکاری: رزرو ساخته‌شده، تغییر وضعیت رزرو، پرداخت تکمیل‌شده.
- Span دستی `reservation.create` و `payment.completed.apply`.
- اتصال به چهار API و Gateway؛ Stack کامل در Compose: OTLP Collector، Tempo (13200)، Prometheus، Grafana با سه Dashboard Provisioned و Kibana.
- تست واقعی Stack: Trace در Tempo، متریک HTTP در Prometheus، لاگ در `travelhub-logs` و سه Dashboard در Grafana دیده شد.
- [observability.md](docs/learning/observability.md)

## آنچه ساخته شده است (Phase 11)

- `BuildingBlocks.Caching` روی `IDistributedCache`: `ICacheService` با Get/Set/Remove/GetOrSet، قفل per-key برای Cache Stampede و خطای غیرکشنده. `Redis:Enabled=false` پیش‌فرض (Memory)؛ با `true` Redis.
- Cache Aside برای `GetTenantQuery` با TTL پنج دقیقه و Invalidation در Activate/Suspend/Reactivate/AddTenantUser.
- `BuildingBlocks.Storage`: `MinioDocumentStorage` با SDK رسمی MinIO 7.0.0، Bucket خصوصی `visa-documents`، Presigned URL با انقضای ۵ دقیقه و قوانین `DocumentRules` (PDF/JPEG/PNG، حداکثر ۵MB).
- دو Endpoint سند ویزا در `Reservation.Api` با کنترل دسترسی و محدوده‌ی Tenant؛ `503 storage.disabled` وقتی Storage خاموش است.
- `BuildingBlocks.Search` + `ElasticsearchReservationSearchIndex` با HttpClient خام: Index/Delete Best-Effort بعد از Create/Confirm/Cancel/Fail و در دو Consumer؛ `GET /api/reservations/search?q=&tenantId=` با فیلتر Tenant و `multi_match`.
- سرویس‌های `redis`، `rustfs` (S3 سازگار؛ جایگزین Image حذف‌شده‌ی MinIO) و `elasticsearch` 8.17.0 در `docker-compose.yml`؛ ۲۱ تست واحد جدید BuildingBlocks، ۵ تست یکپارچه و ۳ تست واقعی روی سرویس‌های Docker.
- Index جست‌وجو با Mapping صریح (`tenantId` به‌صورت `keyword`) ساخته می‌شود؛ بدون آن فیلتر Tenant روی Elasticsearch واقعی کار نمی‌کرد.
- [redis-caching.md](docs/learning/redis-caching.md)، [dragonfly.md](docs/learning/dragonfly.md)، [minio-object-storage.md](docs/learning/minio-object-storage.md)، [elasticsearch.md](docs/learning/elasticsearch.md)

## آنچه ساخته شده است (Phase 10)

- `TravelHub.Gateway` با YARP 2.3.0: مسیرها و Clusterها از `ConsulProxyConfigProvider` با Change Token و RoundRobin.
- Rate Limiting با سه سیاست `fixed`، `sliding` و `concurrency` (پاسخ `429`).
- `BuildingBlocks.ServiceDiscovery`: ثبت و حذف سرویس در Consul با HTTP API و Health Check روی `/health`.
- `/health` و بخش `Consul` در چهار API؛ سرویس `consul` در `docker-compose.yml`.
- ۶ تست جدید Gateway (Routing، Load Balancing، حذف Instance ناسالم، `429`، ثبت/حذف Consul).
- [yarp-api-gateway.md](docs/learning/yarp-api-gateway.md)، [consul-service-discovery.md](docs/learning/consul-service-discovery.md)

## آنچه ساخته شده است (Phase 9)

- `ReservationSaga` (MassTransit State Machine) با شش State: CheckingAvailability، AwaitingPayment، BookingSupplier، Compensating، Confirmed، Failed.
- Compensation: `SupplierBookingFailed` یا Timeout → یک `RefundPaymentCommand` → `Compensating` → با `PaymentRefunded` → `Failed`. پیام تکراری با `Ignore` بی‌اثر است.
- Outcome Consumer نتیجه را روی Aggregate رزرو اعمال می‌کند.
- ۵ تست Saga با MassTransit Test Harness: موفق، خطای موجودی، خطای Provider با Refund، Timeout، دو رزرو مستقل.
- [saga-pattern.md](docs/learning/saga-pattern.md)، [distributed-transaction-failure.md](docs/scenarios/distributed-transaction-failure.md)

## آنچه ساخته شده است (Phase 8)

- `BuildingBlocks.Messaging`: `AddTravelHubMessaging` با سه Transport (`RabbitMq`، `InMemory`، `None`)، Retry با Backoff و DLQ استاندارد MassTransit.
- Outbox: جدول `outbox_messages` در Wallet، `EfOutbox` بدون SaveChanges، `OutboxDispatcher` با Backoff.
- Inbox: جدول `inbox_messages` با کلید ترکیبی `(MessageId, Consumer)`، `InboxFilter<T>` و `EfInboxStore<T>`.
- `PaymentCompletedIntegrationEvent` از Wallet (Outbox) به Reservation (Consumer)؛ `Payment.Reference` اختیاری و رزرو با همان کد Confirm می‌شود.
- Migration `AddOutboxAndPaymentReference` (Wallet) و `AddInbox` (Reservation)؛ سرویس RabbitMQ در `docker-compose.yml`.
- ۳ تست جدید (Outbox dispatch، Consumer، Inbox unique key).
- [rabbitmq.md](docs/learning/rabbitmq.md)، [masstransit.md](docs/learning/masstransit.md)، [outbox-inbox.md](docs/learning/outbox-inbox.md)

## آنچه ساخته شده است (Phase 7)

- `TravelHub.Grpc.Contracts` با سه نوع Call: Unary، Server Streaming و Bidirectional (Dry Run برای انتقال).
- gRPC Server در Organization (`TenantDirectory`) و Wallet (`WalletLedger`)؛ پول به‌صورت رشته منتقل می‌شود.
- WebSocket خام `/ws/reservations/{reservationId}` با Monitor برای Close frame و بستن تمیز.
- SignalR Hub `/hubs/reservations` با Group به ازای Tenant و اعلان از Handler با `IReservationNotifier`.
- `SocketLab`: Length-Prefixed Framing، تست‌های Partial Read و چند Frame در یک Read.
- ۱۲ تست جدید: ۵ SocketLab، ۴ gRPC، ۳ Realtime.
- [grpc.md](docs/learning/grpc.md)، [websocket.md](docs/learning/websocket.md)، [tcp-socket.md](docs/learning/tcp-socket.md)

## آنچه ساخته شده است (Phase 6)

- Idempotency دیتابیسی (`idempotency_records` + Unique Index) برای Deposit، Transfer، Withdraw، Reversal و Payment.
- `Wallet.ReceiveTransfer`، `Withdraw` و `ReverseDeposit` (برگشت با رکورد جدید، بدون حذف).
- `Payment` جدا از Wallet با `PaymentAttempt` و `SimulatedPaymentProvider` (مبلغ `.99` رد می‌شود).
- Migration `AddPaymentsAndIdempotency`: جداول `payments`، `payment_attempts`، `idempotency_records`.
- ۱۴ تست جدید: ۷ واحد و ۷ یکپارچه.
- [wallet-and-ledger.md](docs/learning/wallet-and-ledger.md)

## آنچه ساخته شده است (Phase 5)

- `BuildingBlocks.Security`: صدور و بررسی JWT، ۸ Permission، Policy، `TenantScope` و `TenantIsolationFilter`.
- `Identity.Api`: سه Grant (`password`، `refresh_token` با Rotation، `client_credentials`) و `GET /identity/me`.
- رمز عبور با PBKDF2-SHA256؛ Secret با مقایسه‌ی زمان‌ثابت.
- سه API با Policy و Scope از توکن؛ `EnsureTenant` در همه‌ی Handlerهای رزرو.
- ۲۲ تست جدید: ۸ واحد امنیت، ۸ مجوز/IDOR، ۶ سرویس توکن.
- [ADR-010](docs/decisions/ADR-010-token-service.md): JWT به‌جای OpenIddict کامل؛ ADR-005 جایگزین شد.

## آنچه ساخته شده است (Phase 4)

- `BuildingBlocks.Application`: Mediator داخلی، `ValidationBehavior`، `LoggingBehavior`، `PagedResult` و `Paging`.
- سه پروژه Application با Command، Query، Handler، Validator و View؛ Interface Repository در Application است.
- Api فقط `ISender` را صدا می‌زند؛ پاسخ‌ها View هستند.
- ۶ Architecture Test برای مرز لایه‌ها.
- [ADR-009](docs/decisions/ADR-009-in-process-mediator.md): Mediator داخلی به‌جای MediatR.

## آنچه ساخته شده است (Phase 3)

- `Organization.Infrastructure`، `Reservation.Infrastructure`، `Wallet.Infrastructure`: `DbContext`، `IEntityTypeConfiguration`، Repository Async و Migration جدا.
- `BuildingBlocks.Persistence`: نگاشت مشترک `Money`/`Currency` و `UseXminAsConcurrencyToken`.
- Migration اولیه روی PostgreSQL اجرا شد؛ جدول‌ها: `gsas`، `tenants`، `organization_users`، `reservations`، `reservation_items`، `wallets`، `wallet_ledger_entries`.
- Optimistic Concurrency با `xmin` روی `wallets` + هندلر `409 wallet.concurrency_conflict`.
- `docker-compose.yml` برای PostgreSQL و `dotnet-tools.json` برای `dotnet-ef`.
- تست‌های API روی PostgreSQL واقعی + تست Lost Update با دو Context.

## آنچه ساخته شده است (Phase 2)

- `BuildingBlocks.Web`: `CorrelationIdMiddleware`، `DomainExceptionHandler` (ProblemDetails + نقشه Status از `code`)، `ValidationFilter<T>`، `PagedResult<T>` و `Paging`.
- `Organization.Api`: ۱۱ Endpoint برای GSA و Tenant، Repository حافظه‌ای، DTO جدا از Aggregate، OpenAPI + Scalar.
- `Reservation.Api`: ۵ Endpoint (ساخت، لیست، خواندن، Confirm، Cancel، Fail).
- `Wallet.Api`: ۷ Endpoint (ساخت، لیست، خواندن، Ledger، Deposit، Hold، ReleaseHold، Transfer).
- ۱۷ تست یکپارچه با `WebApplicationFactory` (بدون پورت و بدون دیتابیس).

## آنچه ساخته شده است (Phase 1)

- `Organization.Domain`: `Tenant` و `Gsa`، `OrganizationUser`، `TenantCode`، `ContactInfo`، رخدادهای Tenant.
- `Wallet.Domain`: `Wallet` با `Available`/`Held`، `LedgerEntry` تغییرناپذیر، پنج رخداد، Ledger دوطرفه.
- `Reservation.Domain`: `Reservation` با گذار وضعیت، `ReservationItem`، `DateRange`، چهار رخداد.
- Shared Kernel: `Money` و `Currency` ([ADR-008](docs/decisions/ADR-008-shared-kernel-money.md)).
- 39 تست واحد دامنه و BuildingBlocks.

## آنچه ساخته شده است (Phase 0)

- `TravelHub.sln`، `Directory.Build.props`، `Directory.Packages.props`، `global.json`، `.editorconfig`، `.gitignore`.
- `BuildingBlocks.Domain`، `BuildingBlocks.Contracts`، `BuildingBlocks.Testing`.
- مستندات معماری، ADRها، نمودارها و پوشه `planning`.

## بدهی‌های شناخته‌شده و کارهای آینده

| مورد | اولویت |
| --- | --- |
| اتصال Saga به جریان واقعی، State پایدار EF و Consumer Idempotent Refund | بالا |
| قفل Outbox با `SKIP LOCKED` و پاک‌سازی Outbox/Inbox | بالا |
| Authorization برای gRPC داخلی | بالا |
| توقف Startup در Production با کلید امضای پیش‌فرض | بالا |
| استقرار Admin.Web در Compose/Kubernetes | متوسط |
| Audit Log و مدل کامل Visa Request | متوسط |
| Paging در دیتابیس برای Wallet/Payment، Search با Outbox/Retry | متوسط |

جدول کامل ریسک‌ها: [docs/architecture/final-review.md](docs/architecture/final-review.md) بخش ۷.

## ریسک‌های شناسایی‌شده

1. **Licensing:** MediatR نسخه 13+ و MassTransit نسخه 9+ تجاری شده‌اند. تصمیم: MediatR 12.x (Apache-2.0) یا Abstraction داخلی، و MassTransit 8.x. جزئیات: [ADR-004](docs/decisions/ADR-004-messaging.md).
2. **امنیت Package:** `Microsoft.AspNetCore.OpenApi` 10.0.9 به `Microsoft.OpenApi` 2.0.0 وابسته است که `NU1903` دارد. با Pin مرکزی به 2.13.1 رفع شد. با هر به‌روزرسانی SDK دوباره بررسی شود.
3. **تعداد پروژه‌ها:** 16 پروژه در Solution. Build باید سریع بماند؛ ساخت سرویس‌ها فقط در فاز مربوط انجام می‌شود.
4. **Consul و Kubernetes:** در Kubernetes، Service Discovery بومی است. استفاده هم‌زمان باید مستند و محدود شود.
5. **ابزارهای سنگین (ELK، Grafana، Prometheus):** مصرف RAM بالا. Compose باید پروفایل‌بندی شود.

## قدم بعدی

Phase 17: Final Review (بازبینی معماری، امنیت، Performance و گزارش نهایی). جزئیات: `planning/phase-17-final-review.md`. گزارش Phase 16: `planning/phase-16-blazor-admin.md`.

بدهی فنی Phase 12 (Alerting/SLO، نبود Instrumentation برای EF/Redis، ذخیره‌سازی Local در Tempo، Sampling پیش‌فرض ۱.۰ و ...) در [planning/phase-12-observability.md](planning/phase-12-observability.md) بخش 8 ثبت شده است.
