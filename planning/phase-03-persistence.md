# Phase 3 — Persistence (EF Core + PostgreSQL)

**وضعیت:** ✅ کامل
**پیش‌نیاز:** Phase 2
**تاریخ:** 2026-12-14

## 1. هدف آموزشی

EF Core 10، Migration، نگاشت Aggregate، Owned Type برای Value Object، Optimistic Concurrency با `xmin`، Index، Transaction.

## 2. مسئله کسب‌وکار

Phase 2 داده را در حافظه نگه می‌داشت و با هر Restart همه چیز از بین می‌رفت. بدون دیتابیس، دو نمونه از یک سرویس نمی‌توانند یک داده را ببینند و Concurrency واقعی وجود ندارد.

## 3. معماری و تصمیم‌ها

1. **یک Context برای هر سرویس** (`OrganizationDbContext`، `ReservationDbContext`، `WalletDbContext`) با Migration جدا. مرز سرویس در دیتابیس هم دیده می‌شود.
2. **Value Object با `OwnsOne`/`OwnsMany`** نه جدول جدا. `Money` و `Currency` در همان ردیف والد ذخیره می‌شوند؛ `Currency` با Value Converter به یک ستون ۳ حرفی.
3. **`xmin` به‌عنوان Concurrency Token** فقط برای `Wallet`. هر UPDATE قدیمی صفر ردیف را می‌زند و `DbUpdateConcurrencyException` می‌دهد.
4. **تاریخچه‌ی Migration مخصوص هر Context** (`__wallet_migrations` و ...) تا در تست، هر سه سرویس بتوانند یک دیتابیس داشته باشند. در محیط واقعی هر سرویس دیتابیس خودش را دارد.
5. **Repositoryها Async و Scoped**؛ `SaveChangesAsync` داخل Repository. Phase 4 آن را به UnitOfWork منتقل می‌کند.
6. **ابزار `dotnet ef` در `dotnet-tools.json` قفل شد** تا نسخه بین ماشین‌ها یکی باشد.
7. **تست دیتابیس با PostgreSQL واقعی**؛ Provider InMemory استفاده نشد چون `xmin` و رفتار Unique Index را شبیه‌سازی نمی‌کند.

## 4. کارهای انجام‌شده (فایل به فایل)

### BuildingBlocks.Persistence (جدید)

| فایل | کار |
| --- | --- |
| `MoneyMapping.cs` | نگاشت مشترک `Money`/`Currency` با `decimal(19,4)` و Converter |
| `UintRowVersion.cs` | `UseXminAsConcurrencyToken()` |

### Organization.Infrastructure (جدید)

`OrganizationDbContext`، `Configurations/TenantConfiguration.cs` (Tenant + Gsa + owned Users)، `Persistence/OrganizationRepositories.cs` (دو Repository Async)، `OrganizationPersistenceExtensions.cs`، `OrganizationDbContextFactory.cs`، `Migrations/20261214193734_InitialCreate`.

### Wallet.Infrastructure (جدید)

`WalletDbContext`، `Configurations/WalletConfiguration.cs`، `Persistence/WalletRepository.cs`، `WalletPersistenceExtensions.cs`، `WalletDbContextFactory.cs`، `Migrations/20261214193837_InitialCreate`.

### Reservation.Infrastructure (جدید)

`ReservationDbContext`، `Configurations/ReservationConfiguration.cs`، `Persistence/ReservationRepository.cs`، `ReservationPersistenceExtensions.cs`، `ReservationDbContextFactory.cs`، `Migrations/20261214193802_InitialCreate`.

### تغییرات API

- `Program.cs` هر سه API: `AddXxxPersistence(builder.Configuration)`.
- `appsettings.json` هر API: Connection String محلی.
- Endpointها Async شدند و `CancellationToken` می‌گیرند.
- `Wallet.Api/ConcurrencyExceptionHandler.cs`: `DbUpdateConcurrencyException` → `409` با `code=wallet.concurrency_conflict`.
- پوشه `Persistence` حافظه‌ای از APIها حذف شد.
- `BuildingBlocks.Domain`: سازنده‌ی بدون پارامتر برای Materialization به `Money`، `Currency`، `TenantCode`، `ContactInfo`، `DateRange` اضافه شد و propertyها `private set` گرفتند.
- `LedgerEntry.Amount` از `get;` به `get; private set;` تغییر کرد (دلیل در بخش 8).

### زیرساخت محلی و تست

- `docker-compose.yml`: سرویس `postgres` (PostgreSQL 17) با Volume و Health Check.
- `deploy/postgres/init/01-databases.sql`: ساخت دو دیتابیس دیگر.
- `dotnet-tools.json`: قفل `dotnet-ef` 10.0.16.
- تست‌های API حالا با PostgreSQL واقعی کار می‌کنند:
  - `PostgresFixture`: Migration + `TRUNCATE` + پشتیبانی از `TRAVELHUB_TEST_DB` و `TRAVELHUB_TESTCONTAINERS`.
  - `PostgresFactAttribute`: اگر دیتابیس تنظیم نشده باشد، تست Skip می‌شود و دلیلش را می‌نویسد.
  - `WalletConcurrencyTests`: تست Lost Update با دو Context.

## 5. دستورهای اجرا و نتیجه Build/Test

```bash
dotnet restore
dotnet build TravelHub.sln -v q --nologo          # Build succeeded, 0 Warning

dotnet ef migrations add InitialCreate --project ... --output-dir Migrations   # ۳ بار

TRAVELHUB_TEST_DB="Host=127.0.0.1;Port=55433;Database=travelhub_test;Username=travelhub" \
  dotnet test TravelHub.sln --nologo -v q
```

نتیجه: **57 تست سبز** — BuildingBlocks 6، Organization 9، Reservation 14، Wallet 10، Integration 18 (شامل Concurrency).

Migrationها روی PostgreSQL 18 اجرا و تست شدند. بدون دیتابیس، همان ۱۸ تست Skip می‌شوند (نه Fail).

## 6. کامیت‌ها

| کامیت | موضوع |
| --- | --- |
| `feat(persistence): add ef core contexts and repositories` | سه Infrastructure، DbContext، Repository، DI |
| `feat(persistence): add postgres migrations, xmin and compose` | Migrationها، xmin، compose، ابزار ef |
| `test(persistence): run api tests against postgres with concurrency check` | Fixture، PostgresFact، تست Lost Update |
| `docs(phase-3): add ef core and transaction guides with phase report` | مستندات |

## 7. مستندات تولیدشده

- [x] `docs/learning/entity-framework-core.md`
- [x] `docs/learning/database-transactions.md`
- [x] `docs/architecture/database-ownership.md` (بخش وضعیت پیاده‌سازی)
- [x] این گزارش
- [x] به‌روزرسانی `PROJECT_STATUS.md`، `LEARNING_PROGRESS.md`، `planning/plan.md`

## 8. کارهای باقی‌مانده / بدهی فنی

1. **`reservations` هنوز Concurrency Token ندارد.** با دو Confirm هم‌زمان، دومی روی داده‌ی قدیمی تصمیم می‌گیرد. Phase 9 با State Machine و xmin حل می‌کند.
2. **`SaveChangesAsync` در Repository است.** Phase 4 یک `IUnitOfWork` و Transaction Behavior اضافه می‌کند تا یک Use Case با چند Aggregate یک Transaction داشته باشد.
3. **Migration در Startup اجرا نمی‌شود.** تصمیم: Job جدا در Phase 13.
4. **Schema جدا (`org`، `res`، `wal`) پیاده نشد.** فعلاً `public` است.
5. **بدون Idempotency.** تکرار `POST /deposits` دو واریز می‌سازد. Phase 6.
6. **هشدار مهم:** تست‌ها به یک PostgreSQL نیاز دارند. در این محیط Docker Hub مسدود بود؛ تست‌ها با یک کلاستر PostgreSQL محلی روی پورت 55433 اجرا شدند. برای CI، Phase 15 یک Service Container اضافه می‌کند.
7. **باگ واقعی که تست پیدا کرد:** دو ردیف Ledger از یک نمونه‌ی مشترک `Money` استفاده می‌کردند. EF Core ردیف دوم را بدون ستون‌های پول Insert می‌کرد و PostgreSQL خطای `null value in column "amount"` می‌داد. راه‌حل: `Wallet.Copy(amount)` تا هر ردیف نمونه‌ی خودش را داشته باشد.

## 9. راهنمای شروع فاز بعد

Phase 4: لایه Application، Command/Query، Validation Behavior، و Architecture Test برای مرز لایه‌ها. Repositoryها به Interface در Application منتقل می‌شوند. جزئیات: `planning/phase-04-clean-architecture-cqrs.md`.
