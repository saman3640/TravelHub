# ADR-005 — احراز هویت: OpenIddict

- **وضعیت:** جایگزین‌شده با [ADR-010](ADR-010-token-service.md)
- **تاریخ:** 2026-12-12
- **بازبینی:** Phase 5 (تصمیم عوض شد: JWT + Identity.Api)

## زمینه

نیازها:

- OAuth 2.0 و OpenID Connect استاندارد، بدون پیاده‌سازی دستی پروتکل.
- Authorization Code + PKCE برای Admin Panel.
- Client Credentials برای ارتباط سرویس‌به‌سرویس.
- Refresh Token Rotation و ابطال Token.
- امکان صدور Claim سلسله‌مراتبی (`tenant_id`، `gsa_id`، `permissions`).
- لایسنس قابل قبول برای پروژه آموزشی/تجاری.

## تصمیم

**OpenIddict** به‌عنوان Identity Provider، روی ASP.NET Core Identity برای ذخیره کاربر.

- Access Token کوتاه‌عمر (۱۰ دقیقه) به‌صورت JWT.
- Refresh Token با Rotation و Revocation.
- Claimهای سازمانی داخل Access Token، ولی **Permissionهای ریزدانه در سرویس** دوباره بررسی می‌شوند (JWT تنها منبع حقیقت نیست).
- امضای Token با کلید نامتقارن (RS256). کلید در محیط توسعه از `dotnet dev-certs` و در استقرار از Secret.

## پیامدها

**مثبت:** OSS (Apache-2.0)، پشتیبانی کامل OIDC، کنترل کامل روی Claim و Client، بدون هزینه لایسنس.

**منفی:** تنظیم اولیه پیچیده‌تر از یک سرویس آماده، نیاز به مدیریت کلید و Rotation، مستندات کمتر از IdentityServer در بعضی موارد.

## جایگزین‌ها

| جایگزین | دلیل رد |
| --- | --- |
| Duende IdentityServer | لایسنس تجاری برای استفاده تجاری؛ برای پروژه آموزشی هزینه اضافه |
| Auth0 / Entra ID (SaaS) | وابستگی بیرونی، خلاف هدف آموزش و اجرای محلی کامل |
| پیاده‌سازی دستی OAuth | پرامپت صریحاً ممنوع کرده؛ خطر امنیتی بالا |
| ASP.NET Core Identity بدون OIDC | Token استاندارد و Client Credentials ندارد |

## نکته امنیتی

Claim `permissions` در Token فقط برای کاهش رفت‌وبرگشت است. سرویس مالک داده (Organization) همیشه Permission نهایی را بررسی می‌کند. اگر Permission در Token قدیمی باشد، دسترسی غیرمجاز ممکن نشود — برای همین TTL کوتاه است و بررسی دوباره انجام می‌شود.
