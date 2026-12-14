# REST API و Problem Details در TravelHub

این مستند قواعد API پروژه را با ارجاع به کد Phase 2 توضیح می‌دهد.

## 1. شکل مسیرها

```text
POST   /api/gsas                          ساخت GSA
GET    /api/gsas?page=1&pageSize=20       لیست صفحه‌بندی‌شده
GET    /api/gsas/{id}                     یک GSA
POST   /api/gsas/{id}/deactivate          عملیات روی GSA
POST   /api/gsas/{id}/tenants             ساخت Tenant زیر GSA
GET    /api/tenants?status=Active         فیلتر
POST   /api/tenants/{id}/activate         گذار وضعیت
POST   /api/tenants/{id}/suspend          گذار وضعیت با بدنه
POST   /api/reservations                  ساخت رزرو
POST   /api/reservations/{id}/confirm     گذار وضعیت
POST   /api/wallets/{id}/deposits         واریز
POST   /api/wallets/{id}/holds            Hold
POST   /api/wallets/{id}/transfers        انتقال
GET    /api/wallets/{id}/entries          Ledger
```

قواعد:

1. اسم جمع برای Collection.
2. عمل‌های غیر CRUD به‌صورت Sub-resource با فعل (`/activate`, `/deposits`). این کار از `PATCH` مبهم جلوگیری می‌کند.
3. شناسه همیشه `:guid` در Route Constraint.
4. فیلترها و صفحه‌بندی Query String هستند.

## 2. کد خطا: `code` پایدار

هر خطا یک `code` ماشین‌خوان دارد که از دامنه می‌آید:

| کد | HTTP | معنی |
| --- | --- | --- |
| `validation.failed` | 400 | بدنه درخواست شکل درست ندارد |
| `tenant.invalid_transition` | 409 | گذار وضعیت مجاز نیست |
| `tenant.not_found` | 404 | موجود نیست |
| `user.email_duplicate` | 409 | تعارض داده |
| `wallet.insufficient_funds` | 400 | موجودی کافی نیست |
| `wallet.currency_mismatch` | 400 | ارز کیف پول متفاوت است |
| `gsa.has_active_tenants` | 400 | قاعده دامنه |

نقشه کد → Status در یک جا است: `src/BuildingBlocks/BuildingBlocks.Web/ProblemDetails/DomainExceptionHandler.cs` متد `MapStatusCode`.

چرا `code` مهم است؟

- کلاینت روی متن انگلیسی خطا `if` نمی‌نویسد.
- پیام می‌تواند ترجمه یا بازنویسی شود بدون تغییر رفتار کلاینت.
- تست‌ها به `code` تکیه می‌کنند، نه به متن.

## 3. RFC 9457 (Problem Details)

پاسخ خطا این شکل است:

```json
{
  "type": "https://travelhub.local/problems/tenant.invalid_transition",
  "title": "Request rejected",
  "status": 409,
  "detail": "Cannot activate a tenant in status Active. Expected Pending.",
  "instance": "/api/tenants/...",
  "code": "tenant.invalid_transition",
  "traceId": "..."
}
```

`code` و `traceId` در `Extensions` هستند (طبق RFC مجاز است).

## 4. Validation در دو لایه

| لایه | نمونه | مسئول |
| --- | --- | --- |
| شکل داده | خالی نبودن نام، طول رشته، ایمیل | `ValidationBehavior` + FluentValidation در لایه Application |
| قاعده کسب‌وکار | «Tenant فعال را نمی‌شود Suspend کرد مگر Active باشد» | دامنه |

از Phase 4، Validation در Application است: `ValidationBehavior` همه‌ی `IValidator<TRequest>` را قبل از Handler اجرا می‌کند و در صورت خطا `ValidationException` می‌دهد. `ValidationExceptionHandler` در `BuildingBlocks.Web` آن را به `400` با `code=validation.failed` و دیکشنری `errors` تبدیل می‌کند.

## 5. Pagination

- پیش‌فرض ۲۰، حداکثر ۱۰۰ (`Paging.DefaultPageSize` و `MaxPageSize`).
- پاسخ: `{ items, page, pageSize, totalCount, totalPages }`.
- ورودی نامعتبر خطا نیست؛ Normalize می‌شود. دلیل: لیست یک Query است، نه Command.

کد: `src/BuildingBlocks/BuildingBlocks.Web/Paging/PagedResult.cs`

## 6. OpenAPI

- `AddOpenApi()` و `MapOpenApi()` سند را در `/openapi/v1.json` می‌دهد.
- `MapScalarApiReference()` یک UI تعاملی می‌دهد.
- نام Endpoint (`WithName`) در سند استفاده می‌شود؛ بهتر است یکتا باشد.

## 7. چیزهایی که در Phase 2 عمداً نیستند

- احراز هویت (Phase 5).
- دیتابیس (Phase 3).
- Idempotency برای پرداخت (Phase 6).
- Versioning مسیر (`/v1`). اضافه کردن آن الان ساده، اما بدون مصرف‌کننده واقعی زود است.
