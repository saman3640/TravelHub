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

## فازهای آینده (خلاصه موضوعات)

| فاز | موضوعات یادگیری |
| --- | --- |
| 2 | Minimal API، Middleware، Problem Details، OpenAPI، Validation |
| 3 | EF Core، Migration، Index، Concurrency، PostgreSQL |
| 4 | Clean Architecture، CQRS، Mediator، Pipeline Behavior |
| 5 | OAuth 2.0، OpenID Connect، JWT، Policy، Multi-tenancy، IDOR |
| 6 | Ledger دوطرفه، decimal، Idempotency، Reversal، Concurrency مالی |
| 7 | REST در برابر gRPC، Protobuf، Streaming، WebSocket، SignalR، TCP Framing |
| 8 | RabbitMQ، Exchange، Queue، Retry، DLQ، Outbox، Inbox |
| 9 | Saga، State Machine، Compensation، Eventual Consistency |
| 10 | YARP، Consul، Health Check، Load Balancing |
| 11 | Cache Aside، TTL، Invalidation، Cache Stampede، Elasticsearch، MinIO |
| 12 | Logs / Metrics / Traces، OpenTelemetry، Prometheus، Grafana، Kibana |
| 13 | Dockerfile چندمرحله‌ای، Compose، Health Check، Volume |
| 14 | Pod، Deployment، Service، ConfigMap، Secret، Ingress، HPA |
| 15 | استراتژی تست، Testcontainers، Contract Test، GitLab CI |
| 16 | Blazor Web App، اتصال به API |
| 17 | بررسی نهایی، Performance، امنیت، Cod Review |
