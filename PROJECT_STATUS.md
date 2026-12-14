# وضعیت پروژه TravelHub

آخرین به‌روزرسانی: 2026-12-14 — پایان Phase 4

## خلاصه

| مورد | مقدار |
| --- | --- |
| فاز جاری | Phase 5 — Identity & Authorization (شروع نشده) |
| فازهای کامل‌شده | Phase 0، Phase 1، Phase 2، Phase 3، Phase 4 |
| تعداد سرویس‌های اجرایی | 3 (Organization، Reservation، Wallet) |
| پروژه‌های Solution | 24 (6 BuildingBlocks، 3 Domain، 3 Application، 3 Infrastructure، 3 Api، 7 تست) |
| Build | موفق — 0 Warning، 0 Error |
| Unit + Integration Test | موفق (63 تست، 18 تای آن روی PostgreSQL) |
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

## آنچه وجود ندارد (عمداً)

| مورد | فاز |
| --- | --- |
| Identity و Authorization | Phase 5 |
| Clean Architecture نهایی و CQRS | Phase 4 |
| Identity و Authorization | Phase 5 |
| Idempotency و Payment | Phase 6 |
| gRPC، WebSocket، SignalR، SocketLab | Phase 7 |
| RabbitMQ، Saga، Outbox/Inbox | Phase 8–9 |
| YARP، Consul، Redis، MinIO، Elasticsearch | Phase 10–11 |
| Observability | Phase 12 |
| Docker Compose و Kubernetes | Phase 13–14 |
| CI/CD و پایان پروژه | Phase 15، 17 |
| Blazor Admin | Phase 16 |

## ریسک‌های شناسایی‌شده

1. **Licensing:** MediatR نسخه 13+ و MassTransit نسخه 9+ تجاری شده‌اند. تصمیم: MediatR 12.x (Apache-2.0) یا Abstraction داخلی، و MassTransit 8.x. جزئیات: [ADR-004](docs/decisions/ADR-004-messaging.md).
2. **امنیت Package:** `Microsoft.AspNetCore.OpenApi` 10.0.9 به `Microsoft.OpenApi` 2.0.0 وابسته است که `NU1903` دارد. با Pin مرکزی به 2.13.1 رفع شد. با هر به‌روزرسانی SDK دوباره بررسی شود.
3. **تعداد پروژه‌ها:** 16 پروژه در Solution. Build باید سریع بماند؛ ساخت سرویس‌ها فقط در فاز مربوط انجام می‌شود.
4. **Consul و Kubernetes:** در Kubernetes، Service Discovery بومی است. استفاده هم‌زمان باید مستند و محدود شود.
5. **ابزارهای سنگین (ELK، Grafana، Prometheus):** مصرف RAM بالا. Compose باید پروفایل‌بندی شود.

## قدم بعدی

Phase 5: Identity با OpenIddict، Policyها و Tenant Isolation. جزئیات: `planning/phase-05-identity-authorization.md`.

بدهی فنی Phase 4 در [planning/phase-04-clean-architecture-cqrs.md](planning/phase-04-clean-architecture-cqrs.md) بخش 8 ثبت شده است.
