# Phase 4 — Clean Architecture & CQRS

**وضعیت:** ✅ کامل
**پیش‌نیاز:** Phase 3
**تاریخ:** 2026-12-14

## 1. هدف آموزشی

لایه‌بندی Domain / Application / Infrastructure / Api، مرز وابستگی، Command و Query، Handler، Pipeline Behavior (Validation، Logging) و Architecture Test.

## 2. مسئله کسب‌وکار

تا Phase 3، Endpoint مستقیم Repository را صدا می‌زد. با رشد پروژه، هر Endpoint می‌توانست قاعده‌ی خودش را داشته باشد و Validation در چند جا تکرار شود. همچنین Api به EF Core وابسته بود، پس تست بدون دیتابیس ممکن نبود.

## 3. معماری و تصمیم‌ها

1. **Mediator داخلی به‌جای MediatR** — دلیل در [ADR-009](../docs/decisions/ADR-009-in-process-mediator.md): بدون ریسک Licensing و قابل خواندن در یک فایل.
2. **Interface Repository در Application، پیاده‌سازی در Infrastructure.** جهت وابستگی حفظ می‌شود.
3. **Api فقط Request DTO دارد.** پاسخ‌ها `View`های Application هستند؛ دو قرارداد موازی ساخته نشد.
4. **Validation از Api به Application منتقل شد.** `ValidationFilter` حذف و `ValidationBehavior` + FluentValidation جای آن آمد. `ValidationException` با هندلر به `400 validation.failed` تبدیل می‌شود.
5. **Paging از BuildingBlocks.Web به BuildingBlocks.Application منتقل شد.** صفحه‌بندی مفهوم Use Case است، نه HTTP.
6. **Architecture Test بدون Package جدید** با Reflection روی Assembly.

## 4. کارهای انجام‌شده (فایل به فایل)

### BuildingBlocks.Application (جدید)

`Messaging/IRequest.cs`، `IRequestHandler.cs`، `IPipelineBehavior.cs`، `Sender.cs` (+`AddMessaging`)، `Validation/ValidationException.cs`، `Validation/ValidationBehavior.cs`، `Logging/LoggingBehavior.cs`، `Paging/PagedResult.cs`.

### Organization.Application (جدید)

`Abstractions/ITenantRepository.cs`، `Abstractions/IGsaRepository.cs`، `Views/OrganizationViews.cs`، `Commands/OrganizationCommands.cs`، `Queries/OrganizationQueries.cs`، `Handlers/GsaHandlers.cs`، `Handlers/TenantHandlers.cs`، `Validators/OrganizationValidators.cs`، `DependencyInjection.cs`.

### Reservation.Application و Wallet.Application (جدید)

همان ساختار: Interface، View، Command/Query، Handler، Validator، DI.

- Reservation: ۴ Command، ۲ Query، ۴ Validator.
- Wallet: ۵ Command، ۳ Query، ۵ Validator.

### تغییرات

- `Organization.Api`، `Reservation.Api`، `Wallet.Api`: Endpointها فقط `ISender` را صدا می‌زنند؛ Contractها `ToCommand()` دارند.
- `BuildingBlocks.Web`: `ValidationFilter` حذف؛ `ValidationExceptionHandler` اضافه.
- سه Infrastructure: Interface از Application می‌آید.
- `PROJECT_STATUS`، `planning/plan.md`، `LEARNING_PROGRESS.md`، `docs/decisions/README.md` به‌روزرسانی شد.

### تست (جدید)

`tests/UnitTests/Architecture.UnitTests/LayerBoundaryTests.cs` با ۶ تست:

1. Domain بدون EF Core / ASP.NET Core / Npgsql / FluentValidation.
2. Application بدون Infrastructure و Api.
3. Endpoint و Contract بدون `DbContext` در امضا.
4. Handler فقط در `.Handlers`.
5. هر Command/Query دقیقاً یک Handler.
6. Validator فقط در `.Validators`.

## 5. دستورهای اجرا و نتیجه Build/Test

```bash
dotnet build TravelHub.sln -v q --nologo     # Build succeeded, 0 Warning

TRAVELHUB_TEST_DB="Host=127.0.0.1;Port=55433;Database=travelhub_test;Username=travelhub" \
  dotnet test TravelHub.sln --nologo -v q
```

نتیجه: **۶۳ تست سبز** — BuildingBlocks 6، Organization 9، Reservation 14، Wallet 10، Architecture 6، Integration 18 (روی PostgreSQL).

سند: Solution به ۲۴ پروژه رسید (6 BuildingBlocks، 3 Domain، 3 Application، 3 Infrastructure، 3 Api، 7 تست).

## 6. کامیت‌ها

| کامیت | موضوع |
| --- | --- |
| `feat(application): add in-process mediator, behaviors and paging` | لایه Application مشترک |
| `feat(organization,reservation,wallet): add commands, queries and handlers` | سه سرویس + انتقال Repository Interface |
| `refactor(api): send one command or query per endpoint` | Endpointها و Contractها |
| `test(architecture): enforce layer boundaries` | ۶ تست معماری |
| `docs(phase-4): add clean architecture and cqrs guides with phase report` | مستندات و ADR-009 |

## 7. مستندات تولیدشده

- [x] `docs/learning/clean-architecture.md`
- [x] `docs/learning/cqrs-mediator.md`
- [x] `docs/decisions/ADR-009-in-process-mediator.md` + فهرست ADR
- [x] این گزارش
- [x] به‌روزرسانی `PROJECT_STATUS.md`، `LEARNING_PROGRESS.md`، `planning/plan.md`، `docs/learning/rest-api.md`

## 8. کارهای باقی‌مانده / بدهی فنی

1. **`SaveChangesAsync` هنوز در Handler صدا زده می‌شود.** یک `TransactionBehavior` و `IUnitOfWork` در Phase 8 (با Outbox) منطقی‌تر است، چون آنجا مرز Transaction با پیام گره می‌خورد.
2. **Command یا Query با چند Aggregate:** `DeactivateGsaCommand` صفر ردیف را تغییر می‌دهد اگر Count قدیمی باشد. برای این پروژه قابل قبول؛ در محیط واقعی باید در یک Transaction با Lock بررسی شود.
3. **Sender از Reflection استفاده می‌کند.** اندازه‌گیری نشده است. اگر نگرانی Performance شد، در Phase 17 با Benchmark بررسی شود.
4. **Api هنوز Infrastructure را Reference می‌کند** (برای Composition Root). تست معماری فقط نشت نوع `DbContext` به امضاهای HTTP را چک می‌کند.
5. **`CreateReservationRequest` هنوز چند DataAnnotation دارد** که نقشی ندارند؛ پاک‌سازی به Phase 17.

## 9. راهنمای شروع فاز بعد

Phase 5: Identity و Authorization. `Identity.Api` با OpenIddict، Policyها، و Tenant Isolation. جزئیات: `planning/phase-05-identity-authorization.md`.
