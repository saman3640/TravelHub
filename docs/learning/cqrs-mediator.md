# CQRS و Mediator در TravelHub

این مستند با کد واقعی Phase 4 کار می‌کند.

## 1. CQRS یعنی چه؟

Command = تغییر وضعیت، بدون خواندن برای نمایش.
Query = خواندن، بدون تغییر.

```text
POST /api/tenants/{id}/activate   → ActivateTenantCommand   → یک متد دامنه
GET  /api/tenants/{id}            → GetTenantQuery          → یک خواندن
```

CQRS در این پروژه **سطح سبک** است: یک مدل دامنه، دو نوع پیام. مخزن جدا برای خواندن (Read Database) نداریم. دلیل: بدون Load واقعی، جداسازی دیتابیس خواندن/نوشتن پیچیدگی بی‌فایده است.

## 2. چرا Command جدا از DTO؟

| DTO (Api) | Command (Application) |
| --- | --- |
| شکل JSON را تعریف می‌کند | شکل Use Case را تعریف می‌کند |
| فیلد اضافی مرورگر ممکن است داشته باشد | فقط داده‌ای که Use Case لازم دارد |
| با تغییر API عوض می‌شود | با تغییر رفتار کسب‌وکار عوض می‌شود |

کد نگاشت: `Organization.Api/Contracts/OrganizationContracts.cs` متد `ToCommand()`.

## 3. Mediator داخلی

`src/BuildingBlocks/BuildingBlocks.Application/Messaging/Sender.cs`

- `SendAsync<TResponse>(IRequest<TResponse>)` نوع Handler را از DI می‌گیرد.
- Behaviorها به‌ترتیب معکوس اجرا می‌شوند: آخرین ثبت‌شده بیرونی‌ترین است.
- ثبت خودکار: `AddMessaging(assembly)` هر `IRequestHandler<,>` و `IPipelineBehavior<,>` را پیدا می‌کند.

دلیل انتخاب داخلی: [ADR-009](../decisions/ADR-009-in-process-mediator.md).

## 4. Pipeline

```text
Endpoint → Sender → LoggingBehavior → ValidationBehavior → Handler → Domain → Repository
```

| Behavior | کار | کد |
| --- | --- | --- |
| Logging | نام Request + زمان اجرا | `Logging/LoggingBehavior.cs` |
| Validation | اجرای Validatorها، پرتاب `ValidationException` | `Validation/ValidationBehavior.cs` |

ترتیب مهم است: Validation بعد از Logging ثبت شده، پس بیرونی‌ترین Behavior، Validation است و درخواست نامعتبر حتی لاگِ Handler نمی‌گیرد. اگر برعکس شد، Logging زمان Validation را هم می‌شمارد.

## 5. Validatorها

`Organization.Application/Validators/OrganizationValidators.cs`

```csharp
RuleFor(command => command.Email).NotEmpty().EmailAddress().MaximumLength(256);
```

فقط شکل داده. قاعده کسب‌وکار (مثلاً «Tenant غیرفعال نمی‌تواند کاربر بگیرد») در Aggregate است.

## 6. خطاها

| خطا | منبع | پاسخ |
| --- | --- | --- |
| `ValidationException` | Validation Behavior | `400` + `errors` + `code=validation.failed` |
| `DomainException` | Aggregate | `400/404/409` + `code` دامنه |
| `DbUpdateConcurrencyException` | EF Core | `409 wallet.concurrency_conflict` |

`ValidationExceptionHandler` در `BuildingBlocks.Web/ProblemDetails`.

## 7. چه زمانی CQRS را زیاد نکنیم؟

- اگر فقط CRUD ساده است و قاعده‌ای ندارد، Command و Handler دو لایه اضافه‌اند.
- اگر Query همان Aggregate را می‌خواند و DTO کوچک است، می‌توان مستقیم Repository را صدا زد — اما در این پروژه همه‌چیز از `ISender` می‌رود تا یک مسیر یادگیری داشته باشیم.

## 8. تمرین

1. `GetTenantQuery` را در `TenantHandlers.cs` پیدا کن. یک `TenantSummaryView` با فیلدهای کمتر بساز و ببین Api چقدر تغییر می‌کند.
2. یک `CachingBehavior` بنویس که فقط برای Queryها کش کند (Phase 11).
3. تست `Given_every_command_and_query...` را عمداً با حذف یک Handler بشکن و پیام خطا را ببین.
