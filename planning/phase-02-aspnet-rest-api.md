# Phase 2 — ASP.NET Core & REST API

**وضعیت:** ✅ کامل
**پیش‌نیاز:** Phase 1
**تاریخ:** 2026-12-13

## 1. هدف آموزشی

Minimal API، Middleware، Exception Handling یکپارچه، Problem Details (RFC 9457)، Validation، OpenAPI، Pagination و Filtering.

## 2. مسئله کسب‌وکار

پلتفرم باید بتواند سازمان (GSA و Tenant)، رزرو و کیف پول را از طریق HTTP مدیریت کند. بدون یک قرارداد خطای مشترک و بدون DTO، کلاینت به شکل تصادفی پیاده‌سازی وابسته می‌شود و تغییر نام یک فیلد دامنه کلاینت را می‌شکند.

## 3. معماری و تصمیم‌ها

1. **یک لایه Web مشترک** (`BuildingBlocks.Web`) برای CorrelationId، Problem Details، Validation و Pagination. اگر هر سرویس این‌ها را جدا داشت، سه شکل مختلف خطا می‌داشتیم.
2. **`DomainException` → ProblemDetails`** با هندلر `IExceptionHandler`. خطای ناشناخته `500` می‌ماند و لاگ می‌شود؛ خطای دامنه `4xx` با `code` پایدار.
3. **نقشه Status از روی `code`**، نه از روی نوع Exception. کلاینت به کد وابسته می‌شود.
4. **Validation فقط برای شکل داده** با DataAnnotations و `ValidationFilter<T>`. قاعده کسب‌وکار در دامنه می‌ماند.
5. **`Paging` به‌عنوان کلاس غیرجنریک** برای جلوگیری از `CA1000` و برای اینکه قاعده صفحه‌بندی یک جا باشد.
6. **Repository اینترفیس + پیاده‌سازی حافظه‌ای**. Phase 3 فقط Implementation را عوض می‌کند؛ Endpoint دست نمی‌خورد.
7. **Alias برای Aggregateهایی که با Namespace تداخل دارند** (`WalletAggregate`, `ReservationAggregate`). Aggregate تغییر نام نداد.
8. **نسخه ثابت `Microsoft.OpenApi` 2.13.1** به‌دلیل هشدار امنیتی `NU1903` روی `2.0.0` (GHSA-v5pm-xwqc-g5wc). جزئیات در بخش 8.

## 4. کارهای انجام‌شده (فایل به فایل)

### BuildingBlocks.Web (جدید)

| فایل | کار |
| --- | --- |
| `BuildingBlocks.Web.csproj` | کتابخانه با `FrameworkReference Microsoft.AspNetCore.App` |
| `CorrelationIdMiddleware.cs` | تولید/پذیرش `X-Correlation-Id` و Log Scope |
| `ProblemDetails/DomainExceptionHandler.cs` | تبدیل `DomainException` به ProblemDetails + نقشه Status |
| `Validation/ValidationFilter.cs` | اعتبارسنجی DataAnnotations بدنه درخواست |
| `Paging/PagedResult.cs` | `PagedResult<T>` و `Paging` (Normalize/From) |

### Organization.Api (جدید)

| فایل | کار |
| --- | --- |
| `Program.cs` | ثبت سرویس‌ها، ترتیب Middleware، OpenAPI و Scalar |
| `Persistence/ITenantRepository.cs`، `GsaRepositories.cs` | Repository حافظه‌ای با `Lock` |
| `Contracts/OrganizationContracts.cs` | DTOها + نگاشت از Aggregate |
| `Endpoints/OrganizationEndpoints.cs` | ۱۱ Endpoint برای GSA و Tenant |
| `OrganizationApiEntryPoint.cs` | نوع Marker برای تست یکپارچه |

### Reservation.Api (جدید)

`Program.cs`، `Persistence/ReservationRepository.cs` (با بررسی کد تکراری)، `Contracts/ReservationContracts.cs`، `Endpoints/ReservationEndpoints.cs` (۵ Endpoint)، `ReservationApiEntryPoint.cs`.

### Wallet.Api (جدید)

`Program.cs`، `Persistence/WalletRepository.cs` (یک کیف پول برای هر Owner+Currency)، `Contracts/WalletContracts.cs`، `Endpoints/WalletEndpoints.cs` (۷ Endpoint)، `WalletApiEntryPoint.cs`.

### تست (جدید)

`tests/IntegrationTests/TravelHub.Api.IntegrationTests/` با ۱۷ تست:

- Organization: ساخت GSA، Validation، Activate، گذار تکراری (409)، 404، قاعده GSA با Tenant فعال، CorrelationId، صفحه‌بندی.
- Reservation: جمع قیمت توسط دامنه، `date_range.invalid`، Cancel، Confirm روی Cancelled (409).
- Wallet: Deposit + Ledger دوطرفه، `insufficient_funds`، `currency_mismatch`، Transfer، 404.

## 5. دستورهای اجرا و نتیجه Build/Test

```bash
dotnet build TravelHub.sln -v q --nologo
# Build succeeded. 0 Warning, 0 Error

dotnet test TravelHub.sln --nologo -v q
# BuildingBlocks 6، Organization 9، Reservation 14، Wallet 10، Integration 17
# مجموع: 56 تست، همه سبز
```

`sln` به ۱۶ پروژه رسید (4 BuildingBlocks، 3 Domain، 3 Api، 5 UnitTest، 1 IntegrationTest).

## 6. کامیت‌ها

| کامیت | موضوع |
| --- | --- |
| `feat(web): add problem details, correlation id and paging` | لایه مشترک Web |
| `feat(api): expose organization, reservation and wallet endpoints` | سه API و DTOها |
| `test(api): cover success and failure paths with integration tests` | ۱۷ تست یکپارچه |
| `docs(phase-2): add aspnet core and rest api guides with phase report` | مستندات |

## 7. مستندات تولیدشده

- [x] `docs/learning/aspnet-core.md`
- [x] `docs/learning/rest-api.md`
- [x] این گزارش
- [x] به‌روزرسانی `PROJECT_STATUS.md`، `LEARNING_PROGRESS.md`، `planning/plan.md`

## 8. کارهای باقی‌مانده / بدهی فنی

1. **Repository حافظه‌ای** داده را با Restart از دست می‌دهد؛ Phase 3 آن را با EF Core عوض می‌کند.
2. **بدون Authentication**؛ هر کسی می‌تواند هر Tenant را تغییر دهد. Phase 5.
3. **بدون Idempotency**؛ یک `POST /deposits` تکراری دو بار واریز می‌کند. Phase 6.
4. **`WithName` یکتاست اما Version سند OpenAPI ندارد.**
5. **لاگ ساخت‌یافته کامل نیست**؛ فقط CorrelationId و خطای دامنه لاگ می‌شوند. Phase 12.
6. **هشدار امنیتی بسته**: `Microsoft.AspNetCore.OpenApi` 10.0.9 به `Microsoft.OpenApi` 2.0.0 وابسته است که `NU1903` دارد؛ با Pin مرکزی به `2.13.1` رفع شد. در بازبینی Packageها دوباره چک شود.

## 9. راهنمای شروع فاز بعد

Phase 3: EF Core + PostgreSQL + Migration. Repositoryهای `InMemory*` را با Implementation واقعی عوض کن، بدون تغییر Endpointها. جزئیات: `planning/phase-03-persistence.md`.
