# معماری امنیت

> وضعیت: طراحی. پیاده‌سازی از Phase 5 (Identity و Authorization) و Phase 11 (فایل امن) شروع می‌شود.

## ۱. مدل تهدید (خلاصه)

| تهدید | مسیر | کنترل |
| --- | --- | --- |
| دسترسی به داده Tenant دیگر | تغییر `tenantId` در URL (IDOR) | Policy + بررسی مالکیت Resource در هر Query |
| سرقت Token | XSS، Log، دستگاه گم‌شده | Access Token کوتاه، Refresh Rotation، عدم ثبت Token در Log |
| دسترسی سرویس غیرمجاز | فراخوانی داخلی بدون Token | Client Credentials + شبکه داخلی + بررسی Audience |
| ارسال دو بار درخواست پرداخت | Timeout کلاینت | Idempotency Key |
| دسترسی به فایل ویزا | URL حدس‌پذیر | Presigned URL، Bucket خصوصی، بررسی Tenant در صدور URL |
| افزایش دسترسی از طریق Body | Mass Assignment | DTO صریح، بدون Bind به Entity |
| تزریق SQL | ورودی کاربر | EF Core Parameterized، بدون رشته SQL |
| پوسته تزریقی در لاگ | ورودی حاوی CRLF | Structured Logging و Sanitize |

## ۲. احراز هویت

- OAuth 2.0 / OpenID Connect با **OpenIddict** ([ADR-005](../decisions/ADR-005-authentication.md)).
- Access Token JWT، RS256، عمر ۱۰ دقیقه.
- Refresh Token با Rotation؛ استفاده دوباره از Refresh Token قدیمی = ابطال کل خانواده Token.
- Client Credentials برای سرویس‌به‌سرویس (Audience مشخص).
- همه Endpointها پیش‌فرض `RequireAuthorization()`؛ «opt-out» فقط با دلیل و تست.

## ۳. مجوزدهی چهارلایه

| لایه | مثال | در کجا |
| --- | --- | --- |
| Role-based | `TenantAdmin` | Claim + Policy |
| Claims-based | `tenant_id`، `gsa_id` | بررسی در Scope |
| Policy-based | `Tenant.CreateReservations` | `AddPolicy` + Requirement |
| Resource-based | این رزرو متعلق به Tenant من است؟ | Authorization Handler + بررسی در Handler |

قاعده اجرایی: هر Query که داده سازمانی برمی‌گرداند **باید** `tenantId` را از Claim بگیرد، نه از Route. اگر Route هم `tenantId` دارد، تطابق آن اجباری است.

```csharp
// نمونه تصمیم: شناسه Tenant همیشه از Token می‌آید
var tenantId = user.FindFirstValue("tenant_id")
    ?? throw new UnauthorizedAccessException();
if (requestedTenantId != tenantId && !user.HasClaim("permission", "Platform.ManageTenants"))
    return Results.Forbid();
```

## ۴. جداسازی داده (Tenant Isolation)

1. EF Core Global Query Filter روی `TenantId` در Entityهای سازمانی.
2. `ITenantContext` با مقدار از Token؛ در Job و Consumer از پیام.
3. تست اجباری: با Token Tenant A، رزرو Tenant B باید 404 بدهد (نه 403؛ وجود منبع لو نرود).
4. Audit Log برای هر تلاش غیرمجاز.

## ۵. امنیت سرویس‌به‌سرویس

- هر سرویس در محیط داخلی با Client Credentials توکن می‌گیرد.
- Gateway فقط مسیرهای عمومی را Route می‌کند؛ Endpointهای داخلی (gRPC) از بیرون قابل دسترسی نیستند.
- در Kubernetes: NetworkPolicy برای محدود کردن ترافیک بین Namespaceها (Phase 14).

## ۶. مدیریت Secret

| محیط | روش |
| --- | --- |
| محلی | `.env` (در `.gitignore`) + `.env.example` بدون مقدار واقعی |
| Compose | Environment از `.env` |
| Kubernetes | `Secret` (Base64، نه رمزنگاری) + توصیه به Sealed Secrets در مستند |

هیچ Secret در Git، در Log یا در تصویر Docker نیست.

## ۷. ورودی، خروجی و فایل

- Validation با FluentValidation در لایه Application؛ خطای 400 با ProblemDetails.
- محدودیت حجم Body و Rate Limit روی Endpointهای عمومی و Login.
- آپلود ویزا: فقط PDF/JPG/PNG، سقف حجم، بررسی Magic Number (نه فقط Content-Type)، نام فایل تولیدشده توسط سرور (نه نام کاربر).
- Bucket MinIO خصوصی؛ دسترسی فقط با Presigned URL کوتاه‌مدت (۵ دقیقه).
- خروجی API با DTO؛ Entity هرگز Serialize نمی‌شود (جلوگیری از افشای فیلدهای داخلی).

## ۸. لاگ و حریم خصوصی

ممنوع در Log:

- `password`، `passwordHash`، `access_token`، `refresh_token`، `authorization` header
- شماره کارت، CVV، داده کامل هویتی مسافر
- محتوای مدارک ویزا

مجاز: `userId`، `tenantId`، `correlationId`، `reservationId`، کد خطا.

Serilog با Destructuring Policy این فیلدها را `***` می‌کند؛ تست لاگ در Phase 15.

## ۹. OWASP Top 10 — نقشه پوشش

| ریسک | کنترل در این پروژه | فاز |
| --- | --- | --- |
| A01 Broken Access Control | Policy + Resource Check + Global Filter + تست IDOR | 5 |
| A02 Cryptographic Failures | RSA برای JWT، TLS در Gateway، عدم ذخیره رمز خام | 5، 13 |
| A03 Injection | EF Core Parameterized، Validation، بدون Dynamic SQL رشته‌ای | 3، 4 |
| A04 Insecure Design | ADR، Idempotency، Saga، Rate Limit | 0–9 |
| A05 Security Misconfiguration | Config از Environment، بدون Secret در Git، CORS محدود | 13 |
| A06 Vulnerable Components | `dotnet list package --vulnerable` در CI | 15 |
| A07 Identification Failures | OpenIddict، Lockout، Refresh Rotation | 5 |
| A08 Integrity Failures | امضای JWT، بررسی Audience/Issuer | 5 |
| A09 Logging Failures | Structured Log + Audit Log + Alert | 12 |
| A10 SSRF | فراخوانی Provider فقط از Allowlist آدرس | 7 |

## ۱۰. چک‌لیست قبل از هر Release

- [ ] هیچ Endpoint بدون Authorization نیست (به‌جز Health و Login)
- [ ] تست IDOR برای هر منبع سازمانی وجود دارد
- [ ] Secret در Git نیست
- [ ] بسته‌های آسیب‌پذیر صفر است
- [ ] Log حاوی Token و داده حساس نیست
- [ ] CORS به دامنه مشخص محدود است
