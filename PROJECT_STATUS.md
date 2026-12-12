# وضعیت پروژه TravelHub

آخرین به‌روزرسانی: 2026-12-12 — پایان Phase 1

## خلاصه

| مورد | مقدار |
| --- | --- |
| فاز جاری | Phase 2 — ASP.NET Core & REST API (شروع نشده) |
| فازهای کامل‌شده | Phase 0، Phase 1 |
| تعداد سرویس‌های اجرایی | 0 |
| پروژه‌های Solution | 10 (3 BuildingBlocks، 3 Domain، 4 تست) |
| Build | موفق — 0 Warning، 0 Error |
| Unit Test | موفق (39 تست) |
| شاخه Git | `develop` |

## وضعیت محیط

| ابزار | نسخه | وضعیت |
| --- | --- | --- |
| .NET SDK | 10.0.301 | ✅ |
| Runtime های نصب‌شده | 6.0.33، 8.0.28، 9.0.17، 10.0.9 | ✅ |
| Docker | 29.9.3 (Docker Desktop) | ✅ |
| Docker Compose | v5.7.1 | ✅ |
| Git | 2.56.0.windows.2 | ✅ |
| PostgreSQL / RabbitMQ / Redis | هنوز راه‌اندازی نشده | ⏳ Phase 3 و 8 |

## آنچه ساخته شده است (Phase 1)

- `Organization.Domain`: Aggregateهای `Tenant` و `Gsa`، `OrganizationUser`، Value Objectهای `TenantCode` و `ContactInfo`، رخدادهای `TenantCreated`/`TenantActivated`/`TenantSuspended`.
- `Wallet.Domain`: Aggregate `Wallet` با `Available`/`Held`، `LedgerEntry` تغییرناپذیر (Double-entry)، رخدادهای `WalletCreated`/`FundsDeposited`/`FundsHeld`/`HoldReleased`/`FundsTransferred`.
- `Reservation.Domain`: Aggregate `Reservation` با گذار وضعیت، `ReservationItem`، `DateRange`، رخدادهای `ReservationRequested`/`Confirmed`/`Failed`/`Cancelled`.
- Shared Kernel: `Money` و `Currency` در `BuildingBlocks.Domain` ([ADR-008](docs/decisions/ADR-008-shared-kernel-money.md)).
- 3 پروژه تست دامنه (33 تست) + 6 تست BuildingBlocks.

## آنچه ساخته شده است (Phase 0)

- `TravelHub.sln` و پوشه‌بندی `src/`، `tests/`.
- `Directory.Build.props` (TargetFramework، Nullable، ImplicitUsings)، `Directory.Packages.props` (مدیریت متمرکز نسخه Package)، `global.json` (SDK pin)، `.editorconfig`، `.gitignore`.
- `BuildingBlocks.Domain`: `Entity<TId>`، `AggregateRoot<TId>`، `ValueObject`، `IDomainEvent`، `DomainException`، `Guard`.
- `BuildingBlocks.Contracts`: قرارداد `IIntegrationEvent`.
- `BuildingBlocks.Testing`: `TestTimeProvider` برای تست‌های قطعی.
- 5 Unit Test برای این پایه‌ها.
- مستندات معماری، ADRها، نمودارها و پوشه `planning`.

## آنچه وجود ندارد (عمداً)

| مورد | فاز |
| --- | --- |
| سرویس‌های اجرایی و Endpointها | Phase 2 |
| PostgreSQL و Migration | Phase 3 |
| Identity و Authorization | Phase 5 |
| Wallet، Payment، Ledger | Phase 6 |
| gRPC، WebSocket، SignalR، SocketLab | Phase 7 |
| RabbitMQ، Saga، Outbox/Inbox | Phase 8–9 |
| YARP، Consul، Redis، MinIO، Elasticsearch | Phase 10–11 |
| Observability | Phase 12 |
| Docker Compose و Kubernetes | Phase 13–14 |
| CI/CD و پایان پروژه | Phase 15، 17 |
| Blazor Admin | Phase 16 |

## ریسک‌های شناسایی‌شده

1. **Licensing:** MediatR نسخه 13+ و MassTransit نسخه 9+ تجاری شده‌اند. تصمیم: MediatR 12.x (Apache-2.0) یا Abstraction داخلی، و MassTransit 8.x. جزئیات: [ADR-004](docs/decisions/ADR-004-messaging.md).
2. **تعداد پروژه‌ها:** 40+ پروژه در Solution. Build باید سریع بماند؛ ساخت سرویس‌ها فقط در فاز مربوط به خودش انجام می‌شود.
3. **Consul و Kubernetes:** در Kubernetes، Service Discovery بومی وجود دارد. استفاده هم‌زمان از هر دو باید مستند و محدود شود.
4. **ابزارهای سنگین (ELK، Grafana، Prometheus):** مصرف RAM بالا. Compose باید پروفایل‌بندی شود تا فقط بخش لازم بالا بیاید.

## قدم بعدی

Phase 2: Minimal API روی همین Aggregateها با ذخیره‌سازی در حافظه، Problem Details، Validation و OpenAPI. بدون Database.

بدهی فنی Phase 1 در [planning/phase-01-domain-modeling.md](planning/phase-01-domain-modeling.md) بخش 8 ثبت شده است.
