# پیشرفت یادگیری TravelHub

این فایل نشان می‌دهد هر مفهوم در پروژه **کجا** آموزش داده شده و **در کدام کد** قابل مشاهده است. ستون وضعیت را بعد از خواندن مستند پر کن: `⬜` نخوانده، `🟨` خوانده، `✅` تمرین انجام شده.

## قالب هر ردیف

`مفهوم | مستند آموزشی | کد مرتبط | وضعیت`

## Phase 0 — پایه معماری

| مفهوم | مستند | کد | وضعیت |
| --- | --- | --- | --- |
| Solution Structure و مدیریت نسخه Package | `docs/decisions/ADR-001-architecture-style.md` | `Directory.Build.props`، `Directory.Packages.props`، `global.json` | ⬜ |
| یکپارچگی Aggregate و Entity | `docs/architecture/domain-model.md` | `src/BuildingBlocks/BuildingBlocks.Domain/Primitives/AggregateRoot.cs` | ⬜ |
| Value Object | `docs/architecture/domain-model.md` | `Primitives/ValueObject.cs` | ⬜ |
| Domain Event در برابر Integration Event | `docs/architecture/communication-architecture.md` | `Primitives/IDomainEvent.cs`، `BuildingBlocks.Contracts/IIntegrationEvent.cs` | ⬜ |
| مرز سرویس و مالکیت داده | `docs/architecture/service-boundaries.md` | — | ⬜ |
| ADR و ثبت تصمیم | `docs/decisions/README.md` | پوشه `docs/decisions` | ⬜ |

## Phase 1 — Domain Modeling

| مفهوم | مستند | کد | وضعیت |
| --- | --- | --- | --- |
| DDD و Anemic Domain Model | `docs/learning/ddd.md` | `src/Services/Organization/Organization.Domain/Aggregates/Tenant.cs` | ⬜ |
| Entity در برابر Value Object | `docs/learning/ddd.md` | `ValueObjects/Money.cs`، `ValueObjects/TenantCode.cs` | ⬜ |
| Aggregate و مرز تراکنش | `docs/learning/ddd.md` | `Aggregates/Wallet.cs`، `Entities/LedgerEntry.cs` | ⬜ |
| Invariant و DomainException | `docs/learning/ddd.md` | `Primitives/Exceptions` و `Guard` | ⬜ |
| Domain Event | `docs/learning/ddd.md` | `Primitives/DomainEvent.cs`، `Events/WalletEvents.cs` | ⬜ |
| Ledger دوطرفه (Double-entry) | `docs/learning/ddd.md` | `Wallet.RecordPair` و `WalletTests.AssertBalanced` | ⬜ |
| Shared Kernel برای پول | `docs/decisions/ADR-008-shared-kernel-money.md` | `BuildingBlocks.Domain/ValueObjects/Money.cs` | ⬜ |
| تست دامنه بدون دیتابیس | `docs/learning/ddd.md` | `tests/UnitTests/Wallet.UnitTests` | ⬜ |

## Phase 2 — ASP.NET Core & REST API

| مفهوم | مستند | کد | وضعیت |
| --- | --- | --- | --- |
| Minimal API و Endpoint Group | `docs/learning/aspnet-core.md` | `src/Services/Organization/Organization.Api/Endpoints/OrganizationEndpoints.cs` | ⬜ |
| ترتیب Middleware | `docs/learning/aspnet-core.md` | `Organization.Api/Program.cs` | ⬜ |
| Correlation ID | `docs/learning/aspnet-core.md` | `BuildingBlocks.Web/CorrelationIdMiddleware.cs` | ⬜ |
| Problem Details (RFC 9457) | `docs/learning/rest-api.md` | `BuildingBlocks.Web/ProblemDetails/DomainExceptionHandler.cs` | ⬜ |
| کد خطای پایدار (`code`) | `docs/learning/rest-api.md` | `MapStatusCode` در همان فایل | ⬜ |
| Validation شکل داده با DataAnnotations | `docs/learning/rest-api.md` | `BuildingBlocks.Web/Validation/ValidationFilter.cs` | ⬜ |
| Pagination و Filtering | `docs/learning/rest-api.md` | `BuildingBlocks.Web/Paging/PagedResult.cs` | ⬜ |
| DTO جدا از Entity | `docs/learning/rest-api.md` | `Organization.Api/Contracts/OrganizationContracts.cs` | ⬜ |
| OpenAPI و Scalar | `docs/learning/aspnet-core.md` | `Program.cs` (هر سه API) | ⬜ |
| تست یکپارچه با WebApplicationFactory | `docs/learning/aspnet-core.md` | `tests/IntegrationTests/TravelHub.Api.IntegrationTests` | ⬜ |

## Phase 3 — Persistence

| مفهوم | مستند | کد | وضعیت |
| --- | --- | --- | --- |
| DbContext برای هر سرویس | `docs/learning/entity-framework-core.md` | `Wallet.Infrastructure/WalletDbContext.cs` | ⬜ |
| Owned Type برای Value Object | `docs/learning/entity-framework-core.md` | `Configurations/WalletConfiguration.cs` | ⬜ |
| Value Converter برای Currency | `docs/learning/entity-framework-core.md` | `BuildingBlocks.Persistence/MoneyMapping.cs` | ⬜ |
| شناسه Strongly Typed | `docs/learning/entity-framework-core.md` | `TenantConfiguration` (`HasConversion`) | ⬜ |
| Migration و Migration جدا برای هر سرویس | `docs/learning/entity-framework-core.md` | `*/Migrations/*_InitialCreate.cs` | ⬜ |
| Index و Unique Constraint | `docs/learning/entity-framework-core.md` | `ux_wallets_owner_currency` | ⬜ |
| Optimistic Concurrency با xmin | `docs/learning/database-transactions.md` | `UintRowVersion.cs`، `ConcurrencyExceptionHandler.cs` | ⬜ |
| Lost Update و تست واقعی آن | `docs/learning/database-transactions.md` | `WalletConcurrencyTests` | ⬜ |
| Repository Async و CancellationToken | `docs/learning/entity-framework-core.md` | `Persistence/*Repository.cs` | ⬜ |

## Phase 4 — Clean Architecture & CQRS

| مفهوم | مستند | کد | وضعیت |
| --- | --- | --- | --- |
| مرز لایه‌ها و جهت وابستگی | `docs/learning/clean-architecture.md` | `Organization.Application` و `Organization.Infrastructure` | ⬜ |
| Interface در Application، پیاده‌سازی در Infrastructure | `docs/learning/clean-architecture.md` | `Application/Abstractions/ITenantRepository.cs` | ⬜ |
| Command و Query | `docs/learning/cqrs-mediator.md` | `Organization.Application/Commands` و `Queries` | ⬜ |
| Handler و Pipeline Behavior | `docs/learning/cqrs-mediator.md` | `BuildingBlocks.Application/Messaging/Sender.cs` | ⬜ |
| Validation Behavior و FluentValidation | `docs/learning/cqrs-mediator.md` | `Validation/ValidationBehavior.cs` | ⬜ |
| Logging Behavior | `docs/learning/cqrs-mediator.md` | `Logging/LoggingBehavior.cs` | ⬜ |
| Mediator داخلی به‌جای MediatR | `docs/decisions/ADR-009-in-process-mediator.md` | `Messaging/Sender.cs` | ⬜ |
| Architecture Test | `docs/learning/clean-architecture.md` | `tests/UnitTests/Architecture.UnitTests` | ⬜ |

## Phase 5 — Identity & Authorization

| مفهوم | مستند | کد | وضعیت |
| --- | --- | --- | --- |
| OAuth 2.0 و Grantها | `docs/learning/oauth2-openid-connect.md` | `Identity.Api/Endpoints/IdentityEndpoints.cs` | ⬜ |
| Refresh Token Rotation | `docs/learning/oauth2-openid-connect.md` | `Identity.Api/Tokens/RefreshTokenStore.cs` | ⬜ |
| JWT، Claim و امضا | `docs/learning/oauth2-openid-connect.md` | `BuildingBlocks.Security/JwtAccessTokenIssuer.cs` | ⬜ |
| Policy-based Authorization | `docs/learning/hierarchical-authorization.md` | `SecurityServiceCollectionExtensions.cs` | ⬜ |
| Permission سلسله‌مراتبی | `docs/learning/hierarchical-authorization.md` | `BuildingBlocks.Security/Permissions.cs` | ⬜ |
| Tenant Isolation و IDOR | `docs/learning/multi-tenancy.md` | `TenantScope.cs`، `TenantIsolationFilter.cs` | ⬜ |
| رمز عبور با PBKDF2 | `docs/learning/oauth2-openid-connect.md` | `Identity.Api/Authentication/PasswordHasher.cs` | ⬜ |
| تست مجوز با TestAuthHandler | `docs/learning/hierarchical-authorization.md` | `tests/IntegrationTests/.../TestAuthentication.cs` | ⬜ |
| ADR-010: سرویس توکن | `docs/decisions/ADR-010-token-service.md` | کل `Identity.Api` | ⬜ |

## Phase 6 — Wallet & Payment

| مفهوم | مستند | کد | وضعیت |
| --- | --- | --- | --- |
| Ledger دوطرفه و تعادل هر Reference | `docs/learning/wallet-and-ledger.md` | `Wallet.RecordPair`، تست `every_reference_balances` | ⬜ |
| Balance در برابر Ledger | `docs/learning/wallet-and-ledger.md` | `Wallet.Entries` | ⬜ |
| `decimal` در برابر `double` | `docs/learning/wallet-and-ledger.md` | `Money`، `numeric(18,2)` | ⬜ |
| Idempotency با Unique Index | `docs/learning/wallet-and-ledger.md` | `EfIdempotencyStore`، `ux_idempotency_records_scope_key` | ⬜ |
| Reversal با Compensating Entry | `docs/learning/wallet-and-ledger.md` | `Wallet.ReverseDeposit` | ⬜ |
| Payment و Provider | `docs/learning/wallet-and-ledger.md` | `Payment`، `SimulatedPaymentProvider` | ⬜ |
| انتقال دوطرفه در یک Transaction | `docs/learning/wallet-and-ledger.md` | `TransferFundsHandler` | ⬜ |

## Phase 7 — Network Communications

| مفهوم | مستند | کد | وضعیت |
| --- | --- | --- | --- |
| Protobuf و قرارداد `.proto` | `docs/learning/grpc.md` | `src/Contracts/TravelHub.Grpc.Contracts/Protos/*.proto` | ⬜ |
| Unary، Server Streaming، Bidirectional | `docs/learning/grpc.md` | `Organization.Api/Grpc/TenantGrpcService.cs`، `Wallet.Api/Grpc/WalletGrpcService.cs` | ⬜ |
| پول روی gRPC با رشته | `docs/learning/grpc.md` | `WalletGrpcService.GetBalance` | ⬜ |
| Deadline و Cancellation | `docs/learning/grpc.md` | `WalletGrpcService.WatchBalance` | ⬜ |
| WebSocket Handshake و Close | `docs/learning/websocket.md` | `Reservation.Api/Realtime/ReservationSocketEndpoints.cs` | ⬜ |
| SignalR Hub و Group | `docs/learning/websocket.md` | `Reservation.Api/Realtime/ReservationHub.cs` | ⬜ |
| Push از Handler با Interface | `docs/learning/websocket.md` | `IReservationNotifier`، `SignalRReservationNotifier` | ⬜ |
| TCP Framing و Partial Read | `docs/learning/tcp-socket.md` | `src/Labs/SocketLab/LengthPrefixedProtocol.cs` | ⬜ |

## Phase 8 — Messaging

| مفهوم | مستند | کد | وضعیت |
| --- | --- | --- | --- |
| Exchange، Queue، Routing و ACK | `docs/learning/rabbitmq.md` | `MessagingServiceCollectionExtensions.cs` | ⬜ |
| Retry با Backoff و DLQ | `docs/learning/rabbitmq.md` | `UseMessageRetry` در `MessagingServiceCollectionExtensions` | ⬜ |
| Consumer و IPublishEndpoint | `docs/learning/masstransit.md` | `Reservation.Api/Messaging/PaymentCompletedConsumer.cs` | ⬜ |
| Outbox در همان Transaction | `docs/learning/outbox-inbox.md` | `EfOutbox<TContext>`، `CreatePaymentHandler` | ⬜ |
| Outbox Dispatcher با Backoff | `docs/learning/outbox-inbox.md` | `OutboxDispatcher<TContext>` | ⬜ |
| Inbox با کلید یکتا | `docs/learning/outbox-inbox.md` | `EfInboxStore<TContext>`، `InboxMessageConfiguration` | ⬜ |
| فیلتر Idempotent Consumer | `docs/learning/outbox-inbox.md` | `InboxFilter<T>` | ⬜ |
| Transport حافظه برای تست | `docs/learning/masstransit.md` | `Messaging:Transport = InMemory`، `MessagingTests` | ⬜ |

## Phase 9 — Saga

| مفهوم | مستند | کد | وضعیت |
| --- | --- | --- | --- |
| Orchestration در برابر Choreography | `docs/learning/saga-pattern.md` | `Reservation.Api/Sagas/ReservationSaga.cs` | ⬜ |
| State Machine و State | `docs/learning/saga-pattern.md` | `ReservationSaga.cs`، `ReservationSagaState.cs` | ⬜ |
| Correlation با ReservationId | `docs/learning/saga-pattern.md` | `Event(... CorrelateById)` در `ReservationSaga` | ⬜ |
| Compensation و Refund | `docs/learning/saga-pattern.md` | `RefundPaymentCommand`، `Compensating` | ⬜ |
| Timeout با Schedule | `docs/learning/saga-pattern.md` | `Schedule(() => BookingTimeout, ...)` | ⬜ |
| پیام دیررس و تکراری | `docs/learning/saga-pattern.md` | `Ignore(...)` در `Compensating`، `Confirmed`، `Failed` | ⬜ |
| سناریوی خطای Provider | `docs/scenarios/distributed-transaction-failure.md` | `ReservationSagaTests` | ⬜ |
| تست Saga با Test Harness | `docs/learning/saga-pattern.md` | `tests/UnitTests/Reservation.Saga.UnitTests` | ⬜ |

## Phase 10 — Gateway & Service Discovery

| مفهوم | مستند | کد | وضعیت |
| --- | --- | --- | --- |
| Route، Cluster و Destination در YARP | `docs/learning/yarp-api-gateway.md` | `TravelHub.Gateway/ConsulProxyConfigProvider.cs` | ⬜ |
| پیکربندی پویا و Change Token | `docs/learning/yarp-api-gateway.md` | `ConsulProxyConfigProvider.RefreshAsync` | ⬜ |
| Load Balancing و Health Check | `docs/learning/yarp-api-gateway.md` | `ClusterConfig` در `ConsulProxyConfigProvider` | ⬜ |
| Rate Limiting (Fixed، Sliding، Concurrency) | `docs/learning/yarp-api-gateway.md` | `Program.cs` (Gateway) | ⬜ |
| ثبت سرویس در Consul | `docs/learning/consul-service-discovery.md` | `BuildingBlocks.ServiceDiscovery/ConsulServiceRegistration.cs` | ⬜ |
| کشف سرویس سالم از Consul | `docs/learning/consul-service-discovery.md` | `ConsulProxyConfigProvider.ResolveFromConsulAsync` | ⬜ |
| Health Check و Deregister | `docs/learning/consul-service-discovery.md` | `/health` در چهار API و `StopAsync` | ⬜ |

## Phase 11 — Cache, Storage & Search

| مفهوم | مستند | کد | وضعیت |
| --- | --- | --- | --- |
| Cache Aside و TTL | `docs/learning/redis-caching.md` | `TenantHandlers.GetTenantHandler`، `DistributedCacheService.GetOrSetAsync` | ✅ |
| Invalidation بعد از نوشتن | `docs/learning/redis-caching.md` | هندلرهای نوشتن `TenantHandlers.cs` | ✅ |
| Cache Stampede و قفل per-key | `docs/learning/redis-caching.md` | `DistributedCacheService` (`ConcurrentDictionary<string, SemaphoreSlim>`) | ✅ |
| خطای غیرکشنده کش | `docs/learning/redis-caching.md` | `DistributedCacheService` (catch + Warning) | ✅ |
| جایگزینی Redis با Dragonfly | `docs/learning/dragonfly.md` | `docker-compose.yml` (فقط تغییر Image) | 📖 |
| Presigned URL و Bucket خصوصی | `docs/learning/minio-object-storage.md` | `MinioDocumentStorage`، `DocumentEndpoints` | ✅ |
| اعتبارسنجی نوع/حجم و کلید امن | `docs/learning/minio-object-storage.md` | `DocumentRules` | ✅ |
| Index، Query و فیلتر Tenant در Elasticsearch | `docs/learning/elasticsearch.md` | `ElasticsearchReservationSearchIndex` | ✅ |
| ایندکس Best-Effort و Source of Truth | `docs/learning/elasticsearch.md` | هندلرهای نوشتن + دو Consumer | ✅ |
| تست‌ها | `docs/learning/redis-caching.md`، `minio-object-storage.md`، `elasticsearch.md` | `CacheAndStorageTests`، `SearchIndexTests`، `ReservationDocumentsTests` | ✅ |

## Phase 12 — Observability

| مفهوم | مستند | کد | وضعیت |
| --- | --- | --- | --- |
| Structured Logging با Serilog | `docs/learning/observability.md` | `ObservabilityExtensions.AddTravelHubObservability` | ✅ |
| Correlation با TraceId/SpanId در Log | `docs/learning/observability.md` | `Serilog.Enrichers.Span` + ASP.NET Core Activity | ✅ |
| Distributed Tracing و Span دستی | `docs/learning/observability.md` | `TravelHubDiagnostics`، `reservation.create`، `payment.completed.apply` | ✅ |
| Metric کسب‌وکاری و Runtime | `docs/learning/observability.md` | `TravelHubMetrics`، `AddRuntimeInstrumentation` | ✅ |
| Propagation بین HTTP و RabbitMQ | `docs/learning/observability.md` | `AddHttpClientInstrumentation`، `AddSource("MassTransit")` | ✅ |
| OTLP Collector و Fan-out | `docs/learning/observability.md` | `deploy/otel/collector-config.yaml` | ✅ |
| Trace در Tempo و Metric در Prometheus | `docs/learning/observability.md` | `deploy/tempo/tempo.yaml`، `deploy/prometheus/prometheus.yml` | ✅ |
| Dashboard در Grafana و Log در Kibana | `docs/learning/observability.md` | `deploy/grafana/dashboards/*.json` | ✅ |
| تست | `docs/learning/observability.md` | `ObservabilityTests` | ✅ |

## Phase 14 — Kubernetes

| مفهوم | مستند | کد | وضعیت |
| --- | --- | --- | --- |
| Pod، Deployment و ReplicaSet | `docs/learning/kubernetes.md` | `deploy/kubernetes/apps/*.yaml` | ✅ |
| Service، DNS و Load Balancing | `docs/learning/kubernetes.md` | `deploy/kubernetes/apps/gateway.yaml`، `configmap.yaml` | ✅ |
| مقایسه با Consul و Service Discovery بومی | `docs/decisions/ADR-011-kubernetes-service-discovery.md` | `deploy/kubernetes/configmap.yaml` (`Consul__Enabled=false`) | ✅ |
| Namespace، ConfigMap و Secret | `docs/learning/kubernetes.md` | `deploy/kubernetes/namespace.yaml`، `configmap.yaml`، `secret.example.yaml` | ✅ |
| StatefulSet و PVC برای داده | `docs/learning/kubernetes.md` | `deploy/kubernetes/infrastructure/postgres.yaml`، `rabbitmq.yaml`، `rustfs.yaml` | ✅ |
| Liveness/Readiness/Startup Probe | `docs/learning/kubernetes.md` | `BuildingBlocks.Web/Health/HealthEndpointExtensions.cs`، `BuildingBlocks.Persistence/DatabaseHealthCheck.cs` | ✅ |
| Resource Request/Limit و HPA | `docs/learning/kubernetes.md` | `deploy/kubernetes/apps/hpa.yaml`، manifestهای سرویس‌ها | ✅ |
| Ingress برای Gateway | `docs/learning/kubernetes.md` | `deploy/kubernetes/apps/gateway.yaml` | ✅ |
| Helm Chart | `docs/learning/kubernetes.md` | `deploy/helm/travelhub/Chart.yaml`، `values.yaml`، `templates/*.yaml` | ✅ |
| اجرای واقعی روی kind و E2E | `docs/learning/kubernetes.md`، `tests/e2e/scenarios.sh` | Cluster `travelhub`، ۹ Pod Running، `SCENARIO1_OK`/`SCENARIO2_OK` | ✅ |

## Phase 15 — Testing & CI/CD

| مفهوم | مستند | کد | وضعیت |
| --- | --- | --- | --- |
| هرم تست و مرز Unit/Integration | `docs/learning/testing-strategy.md` | `tests/UnitTests`، `tests/IntegrationTests` | ✅ |
| Testcontainers برای PostgreSQL | `docs/learning/testing-strategy.md` | `tests/IntegrationTests/TravelHub.Api.IntegrationTests/PostgresFixture.cs` | ✅ |
| سرویس‌های واقعی Redis/RustFS/Elasticsearch | `docs/learning/testing-strategy.md` | `tests/IntegrationTests/TravelHub.Api.IntegrationTests/RealInfrastructureTests.cs` | ✅ |
| Contract Test پیام و OpenAPI | `docs/learning/testing-strategy.md` | `tests/IntegrationTests/TravelHub.Api.IntegrationTests/ContractTests.cs` | ✅ |
| Architecture Test و نام‌گذاری | `docs/learning/testing-strategy.md` | `tests/UnitTests/Architecture.UnitTests/LayerBoundaryTests.cs`، `NamingConventionTests.cs` | ✅ |
| E2E سناریوهای رزرو موفق و شکست | `docs/learning/testing-strategy.md` | `tests/e2e/scenarios.sh` | ✅ |
| GitLab CI و مراحل Pipeline | `docs/learning/cicd.md` | `.gitlab-ci.yml` | ✅ |
| مقایسه GitLab CI با GitHub Actions | `docs/learning/cicd.md` | — | ✅ |

## Phase 16 — Blazor Admin

| مفهوم | مستند | کد | وضعیت |
| --- | --- | --- | --- |
| Blazor Web App و Interactive Server | `docs/learning/blazor-admin.md` | `src/Clients/Admin.Web/Program.cs`، `Components/App.razor` | ✅ |
| ورود با Cookie و Claimهای JWT | `docs/learning/blazor-admin.md` | `Auth/AuthEndpoints.cs`، `Security/JwtClaimsReader.cs` | ✅ |
| اتصال فقط از Gateway و Refresh توکن | `docs/learning/blazor-admin.md` | `Services/GatewayApiClient.cs` | ✅ |
| Authorization در UI در برابر API | `docs/learning/blazor-admin.md` | `Components/Layout/MainLayout.razor`، `TenantScope` در API | ✅ |
| Radzen و DataGrid/فرم/اعلان | `docs/learning/blazor-admin.md` | `Components/Pages/*.razor` | ✅ |
| توکن طراحی، دو تم و RTL | `docs/learning/blazor-admin.md` | `wwwroot/css/tokens.css`، `wwwroot/css/app.css`، `wwwroot/js/theme.js` | ✅ |
| زیرساخت SEO | `docs/learning/blazor-admin.md` | `Components/Shared/SeoHead.razor`، `Services/SeoEndpoints.cs` | ✅ |
| SignalR از Gateway | `docs/learning/blazor-admin.md` | `Services/ReservationRealtimeService.cs`، `Pages/Reservations.razor` | ✅ |
| تست واحد Claimخوان توکن | `docs/learning/blazor-admin.md` | `tests/UnitTests/Admin.UnitTests/JwtClaimsReaderTests.cs` | ✅ |
| ADR-012 | `docs/decisions/ADR-012-blazor-admin.md` | کل `src/Clients/Admin.Web` | ✅ |

## Phase 17 — Final Review

| مفهوم | مستند | کد | وضعیت |
| --- | --- | --- | --- |
| Code Review سازمانی و اولویت‌بندی ریسک | `docs/architecture/final-review.md` | کل Solution | ✅ |
| OWASP Top 10 و Secret/Log حساس | `docs/architecture/final-review.md` | `WalletEndpoints.cs`، `PaymentEndpoints.cs` | ✅ |
| IDOR و بررسی مالکیت با TenantScope | `docs/interview/10-questions.md` (سؤال ۲) | `TenantScope.cs`، `WalletPaymentTests.cs` | ✅ |
| Performance: Query، N+1، Cache، Index، Paging | `docs/architecture/final-review.md` (بخش ۵) | Repositoryها و Configurationها | ✅ |
| ۱۵ سناریوی شکست و شواهد تست | `docs/architecture/final-review.md` (بخش ۶) | تست‌های Integration/Saga/Gateway | ✅ |
| آمادگی مصاحبه‌ی فنی | `docs/interview/README.md`، `docs/interview/10-questions.md` | — | ✅ |

## خلاصه‌ی موضوعات یادگیری

| فاز | موضوعات یادگیری |
| --- | --- |
| 3 | EF Core، Migration، Index، Concurrency، PostgreSQL |
| 4 | Clean Architecture، CQRS، Mediator، Pipeline Behavior |
| 5 | OAuth 2.0، OpenID Connect، JWT، Policy، Multi-tenancy، IDOR |
| 7 | REST در برابر gRPC، Protobuf، Streaming، WebSocket، SignalR، TCP Framing |
| 8 | RabbitMQ، Exchange، Queue، Retry، DLQ، Outbox، Inbox |
| 9 | Saga، State Machine، Compensation، Eventual Consistency |
| 10 | YARP، Consul، Health Check، Load Balancing |
| 13 | Dockerfile چندمرحله‌ای، Compose، Health Check، Volume | ✅
| 14 | Pod، Deployment، Service، ConfigMap، Secret، Ingress، HPA | ✅ |
| 15 | استراتژی تست، Testcontainers، Contract Test، GitLab CI | ✅ |
| 17 | بررسی نهایی، Performance، امنیت، Code Review | ✅ |
