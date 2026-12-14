# Phase 5 — Identity & Authorization

**وضعیت:** ✅ کامل
**پیش‌نیاز:** Phase 4
**تاریخ:** 2026-12-14

## 1. هدف آموزشی

OAuth 2.0، JWT (Claim، Expiration، Refresh Token Rotation)، Policy-based Authorization، Multi-tenancy، Permission سلسله‌مراتبی، IDOR.

## 2. مسئله کسب‌وکار

تا Phase 4 هر کسی می‌توانست هر Endpoint را صدا بزند. یک آژانس می‌توانست رزرو آژانس دیگر را بخواند. هیچ راهی نبود که بدانیم کاربر مال کدام Tenant است.

## 3. معماری و تصمیم‌ها

1. **سرویس توکن با JWT به‌جای OpenIddict کامل** — دلیل و هزینه در [ADR-010](../docs/decisions/ADR-010-token-service.md). ADR-005 جایگزین شد.
2. **`BuildingBlocks.Security`** یک‌جا مسئول است: نام Claim، لیست Permission، ثبت Authentication و Policy، فیلتر Tenant.
3. **نام Policy = نام Permission.** Route، توکن و تست یک رشته را می‌شناسند.
4. **Tenant Isolation سه لایه:** Claim ← فیلتر Route ← بررسی در Handler. اختلاف Tenant همیشه `404` است.
5. **Refresh Token یک بار مصرف** با Rotation. استفاده‌ی دوم `invalid_grant` می‌دهد.
6. **رمز عبور با PBKDF2-SHA256** (۱۰۰٬۰۰۰ تکرار، Salt تصادفی) و مقایسه‌ی زمان‌ثابت.
7. **تست‌ها با `TestAuthHandler`** همان Pipeline واقعی را اجرا می‌کنند؛ فقط امضا جعلی است.

## 4. کارهای انجام‌شده (فایل به فایل)

### `src/BuildingBlocks/BuildingBlocks.Security` (جدید)

| فایل | نقش |
| --- | --- |
| `Permissions.cs` | ۸ Permission و لیست `All` |
| `TravelHubClaims.cs` | نام Claimها + `GetTenantId`، `HasPermission`، `IsPlatformOperator` |
| `JwtOptions.cs` | Issuer/Audience/Key/Expiry + `CreateValidationParameters` |
| `JwtAccessTokenIssuer.cs` | صدور و بررسی JWT (`MapInboundClaims = false`) |
| `TenantScope.cs` | تبدیل توکن به یک Tenant مجاز |
| `TenantIsolationFilter.cs` | فیلتر Route برای `{tenantId}` |
| `SecurityServiceCollectionExtensions.cs` | `AddTravelHubSecurity` |

### `src/Services/Identity/Identity.Api` (جدید)

- `Program.cs`: Composition Root.
- `Endpoints/IdentityEndpoints.cs`: `POST /identity/token` با سه Grant و `GET /identity/me`.
- `Authentication/PasswordHasher.cs`: PBKDF2.
- `Authentication/ConfigurationUserDirectory.cs`: کاربر و Client از Configuration.
- `Tokens/RefreshTokenStore.cs`: ذخیره‌ی در حافظه، یک بار مصرف.
- `Contracts/TokenContracts.cs`: پاسخ OAuth با نام‌های snake_case.
- `appsettings.json`: سه کاربر دمو و یک Client سرویس.

### تغییرات

- `Organization.Api`: GSA و Platform با `platform.manage_gsas`؛ خواندن Tenant با `tenant.read` + فیلتر؛ کاربران Tenant با `tenant.manage_users`.
- `Reservation.Api`: Permission روی هر Endpoint؛ Scope از توکن به Command/Query؛ `EnsureTenant` در همه‌ی Handlerها.
- `Wallet.Api`: `wallet.read` و `wallet.operate`.
- `DomainExceptionHandler`: `*.forbidden` → `403` (قبلاً ۴۰۰ می‌شد).
- `LoggingBehavior` و `ValidationBehavior`: نام پارامتر `nextHandler` (رفع CA1725، بازگشت به ۰ Warning).
- `Directory.Packages.props`: `Microsoft.AspNetCore.Authentication.JwtBearer` 10.0.9 (MIT، بخشی از ASP.NET Core).

### تست (جدید)

- `tests/UnitTests/Security.UnitTests` — ۸ تست: round-trip Claim، دستکاری توکن، توکن منقضی، کلید کوتاه، سه حالت `TenantScope`.
- `tests/IntegrationTests/.../AuthorizationTests.cs` — ۸ تست: `401` بی‌توکن، `403` بدون Permission، IDOR رزرو و Tenant، لیست با Tenant دیگر.
- `tests/IntegrationTests/.../IdentityApiTests.cs` — ۶ تست: توکن کاربر، رمز غلط، Rotation، Client Credentials، Secret غلط، `/me` بدون توکن.
- `TestAuthentication.cs` — Scheme تست با Headerهای `X-Test-Tenant`، `X-Test-Permissions`، `X-Test-Anonymous`.

## 5. دستورهای اجرا و نتیجه Build/Test

```bash
dotnet build TravelHub.sln -v q --nologo     # Build succeeded، 0 Warning، 0 Error

TRAVELHUB_TEST_DB="Host=127.0.0.1;Port=55433;Database=travelhub_test;Username=travelhub" \
  dotnet test TravelHub.sln --nologo -v q
```

نتیجه: **۸۵ تست سبز**

| پروژه تست | تعداد |
| --- | --- |
| BuildingBlocks.UnitTests | 6 |
| Organization.UnitTests | 9 |
| Reservation.UnitTests | 14 |
| Wallet.UnitTests | 10 |
| Security.UnitTests | 8 |
| Architecture.UnitTests | 6 |
| Integration (روی PostgreSQL واقعی) | 32 |

یک شکست در میانه‌ی کار: تست round-trip Claim شکست خورد چون `JwtSecurityTokenHandler` پیش‌فرض Claimها را تغییر می‌داد. با `MapInboundClaims = false` رفع شد. همان درس در سند `oauth2-openid-connect.md` ثبت شد.

## 6. کامیت‌ها

| کامیت | موضوع |
| --- | --- |
| `feat(security): add jwt issuance, policies and tenant isolation` | BuildingBlocks.Security |
| `feat(identity): add token service with password, refresh and client grants` | Identity.Api |
| `feat(api): require permissions and scope requests to the token tenant` | سه API + Handlerها |
| `test(authorization): cover 401, 403 and idor with a test identity` | تست‌ها |
| `docs(phase-5): add oauth, multi-tenancy and authorization guides` | مستندات و ADR-010 |

## 7. مستندات تولیدشده

- [x] `docs/learning/oauth2-openid-connect.md`
- [x] `docs/learning/multi-tenancy.md`
- [x] `docs/learning/hierarchical-authorization.md`
- [x] `docs/decisions/ADR-010-token-service.md` (+ علامت جایگزینی روی ADR-005)
- [x] این گزارش و به‌روزرسانی `plan.md`، `PROJECT_STATUS.md`، `LEARNING_PROGRESS.md`

## 8. کارهای باقی‌مانده / بدهی فنی

1. **Grant `password` منسوخ است.** برای تولید، Authorization Code + PKCE با OpenIddict یا Entra ID.
2. **Refresh Token در حافظه** است: ری‌استارت و چند Instance را پشتیبانی نمی‌کند. `IRefreshTokenStore` آماده‌ی پیاده‌سازی Redis یا دیتابیس است.
3. **Revocation List نیست.** توکن تا انقضا معتبر می‌ماند.
4. **کلید امضا در `appsettings.json`** است (دمو). در تولید: Secret Store و چرخش کلید.
5. **Wallet مالکیت را بررسی نمی‌کند** (`OwnerId` با Claim مقایسه نمی‌شود). Phase 6.
6. **لیست GSA به Tenant محدود نیست.** فقط Platform است. برای GSA به فیلتر `gsa_id` نیاز دارد.
7. **کاربران از Configuration می‌آیند،** نه دیتابیس. برای دمو کافی است.
8. **`/identity/token` Rate Limit ندارد.** Phase 12/17.

## 9. راهنمای شروع فاز بعد

Phase 6: Wallet و Payment. Ledger دوطرفه، Idempotency، Payment Simulator، Transfer بین سطوح، Reversal. جزئیات: `planning/phase-06-wallet-payment.md`.
