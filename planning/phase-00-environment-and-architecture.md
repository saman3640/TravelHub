# Phase 0 — Environment Inspection & Architecture Planning

**وضعیت:** ✅ کامل
**تاریخ:** 2026-12-12
**پیش‌نیاز:** هیچ
**فاز بعدی:** [Phase 1 — Domain Modeling](phase-01-domain-modeling.md)

---

## 1. هدف آموزشی

پیش از نوشتن هر خط کد کسب‌وکار، باید بتوانی این جمله‌ها را توضیح بدهی:

- چرا این پروژه Microservice است و مرز هر سرویس از کجا می‌آید؟
- Bounded Context چیست و چه تفاوتی با Microservice دارد؟
- چرا هر سرویس دیتابیس خودش را دارد و Join بین سرویس‌ها ممنوع است؟
- کدام تصمیم‌های معماری ثبت شده‌اند و چه جایگزینی داشتند؟ (ADR)

## 2. مسئله کسب‌وکار

TravelHub یک پلتفرم B2B است: Platform → GSA → Tenant → User. مسئله اصلی، **جداسازی داده و پول بین سطوح سازمانی** است. اگر مرزها را اشتباه بگذاریم، بعداً جدا کردن داده یک Tenant از Tenant دیگر تقریباً غیرممکن می‌شود. بنابراین مرزها قبل از کد تعیین می‌شوند.

## 3. بررسی محیط (انجام‌شده)

| ابزار | نسخه | نتیجه |
| --- | --- | --- |
| .NET SDK | 10.0.301 | ✅ مطابق هدف (.NET 10) |
| ASP.NET Core Runtime | 10.0.9 | ✅ |
| Docker | 29.9.3 (Docker Desktop) | ✅ |
| Docker Compose | v5.7.1 | ✅ |
| Git | 2.56.0.windows.2 | ✅ مخزن موجود، شاخه `develop` |
| محتوای قبلی مخزن | فقط `README.md` (یک خط) | ✅ چیزی برای حفظ کردن وجود نداشت |

نتیجه: امکان اجرای PostgreSQL، RabbitMQ، Redis، MinIO، Elasticsearch با Docker وجود دارد. در Phase 3 و 8 واقعاً بالا آورده می‌شوند.

## 4. تصمیم‌های معماری این فاز

| موضوع | تصمیم | ADR |
| --- | --- | --- |
| سبک معماری | Microservice + Clean Architecture + DDD، تکامل تدریجی از Modular Monolith ذهنی | [ADR-001](../docs/decisions/ADR-001-architecture-style.md) |
| مالکیت داده | Database per Service، بدون Join بین سرویس‌ها | [ADR-002](../docs/decisions/ADR-002-database-ownership.md) |
| ارتباط | REST برای مرز بیرونی، gRPC برای سرویس‌به‌سرویس، Event برای جریان‌های ناهمگام | [ADR-003](../docs/decisions/ADR-003-rest-vs-grpc.md) |
| پیام | RabbitMQ + MassTransit 8.x (Apache-2.0)، Outbox/Inbox | [ADR-004](../docs/decisions/ADR-004-messaging.md) |
| احراز هویت | OpenIddict، OAuth 2.0 + OIDC، JWT کوتاه‌عمر | [ADR-005](../docs/decisions/ADR-005-authentication.md) |
| Cache | Redis با الگوی Cache Aside و TTL کوتاه | [ADR-006](../docs/decisions/ADR-006-caching.md) |
| مشاهده‌پذیری | OpenTelemetry به‌عنوان لایه مشترک، Prometheus + Grafana + ELK | [ADR-007](../docs/decisions/ADR-007-observability.md) |

## 5. کارهای انجام‌شده (فایل به فایل)

### پیکربندی مخزن

| فایل | نقش |
| --- | --- |
| `TravelHub.sln` | Solution اصلی |
| `global.json` | قفل SDK روی 10.0.301 با `rollForward: latestFeature` |
| `Directory.Build.props` | `net10.0`، `Nullable=enable`، `ImplicitUsings`، VersionPrefix |
| `Directory.Packages.props` | Central Package Management؛ نسخه Package فقط اینجا |
| `.editorconfig` | قواعد نام‌گذاری (`_camelCase`، `Async` suffix)، file-scoped namespace |
| `.gitignore` | حذف `bin`، `obj`، `.env`، secrets، داده محلی Compose |

### کد پایه (BuildingBlocks)

| فایل | نقش |
| --- | --- |
| `src/BuildingBlocks/BuildingBlocks.Domain/Primitives/Entity.cs` | برابری بر اساس Id و نوع |
| `.../Primitives/AggregateRoot.cs` | مرز سازگاری، `DomainEvents`، `Version`، `RowVersion` |
| `.../Primitives/ValueObject.cs` | برابری ساختاری بر اساس `GetEqualityComponents` |
| `.../Primitives/IDomainEvent.cs` | رخداد داخلی سرویس |
| `.../Exceptions/DomainException.cs` | خطای قاعده کسب‌وکار با `Code` پایدار |
| `.../Guard.cs` | بررسی Invariant با خطای دامنه‌ای، نه `ArgumentException` |
| `src/BuildingBlocks/BuildingBlocks.Contracts/IIntegrationEvent.cs` | قرارداد پیام بین سرویس‌ها |
| `src/BuildingBlocks/BuildingBlocks.Testing/TestTimeProvider.cs` | زمان قطعی در تست |
| `tests/UnitTests/BuildingBlocks.UnitTests/DomainPrimitivesTests.cs` | 6 تست برای پایه‌های بالا |

توجه: `BuildingBlocks.Application/Infrastructure/Messaging/Observability` عمداً ساخته نشدند. هر کدام در فازی ساخته می‌شوند که اولین کد واقعی را داشته باشند. ساخت پوشه خالی، بدهی بدون ارزش است.

### مستندات

- `README.md` (فارسی، نقشه پروژه)
- `PROJECT_STATUS.md`، `LEARNING_PROGRESS.md`
- `docs/architecture/` — system-overview، domain-model، context-map، service-boundaries، database-ownership، microservices-architecture، communication-architecture، security-architecture، deployment-architecture
- `docs/decisions/` — 7 ADR + فهرست
- `docs/diagrams/` — 5 نمودار Mermaid
- `planning/` — plan.md و یک فایل برای هر فاز

## 6. دستورهای اجرا و نتیجه

```bash
dotnet --version                     # 10.0.301
docker --version                     # 29.9.3
git status                           # شاخه develop، تمیز
dotnet new sln -n TravelHub
dotnet new classlib ...              # BuildingBlocks.Domain / Contracts
dotnet new xunit ...                 # BuildingBlocks.Testing / BuildingBlocks.UnitTests
dotnet build TravelHub.sln           # موفق
dotnet test tests/UnitTests/BuildingBlocks.UnitTests   # 6/6 موفق
# Build نهایی: 0 Warning، 0 Error
```

## 7. کامیت‌ها

| کامیت | توضیح |
| --- | --- |
| `7ce2a62` | `chore(phase-0): bootstrap solution structure and architecture planning` |
| `d7accd4` | `docs(planning): record phase-0 commit hash in the phase report` |
| `45a03ba` | `chore(build): allow underscore names in test methods` |

## 8. بدهی فنی و کارهای باقی‌مانده

1. `BuildingBlocks.Application/Infrastructure/Messaging/Observability` ساخته نشده‌اند — در فازهای 4، 3، 8، 12 ساخته می‌شوند.
2. Pocessing ADR-004 باید قبل از Phase 8 نسخه دقیق MassTransit و MediatR را با `dotnet list package --vulnerable` تأیید کند.
3. نمودار `container-diagram.mmd` سرویس‌هایی را نشان می‌دهد که هنوز کد ندارند؛ این نقشه هدف است، نه واقعیت فعلی.

## 9. راهنمای شروع فاز بعد

Phase 1 را ببین. اولین کاری که باید انجام شود: ساخت `Organization.Domain`، `Wallet.Domain` و `Reservation.Domain` با Aggregateهای واقعی و تست Invariantها. بدون API، بدون Database.
