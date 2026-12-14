# ADR-010 — سرویس توکن: JWT + Identity.Api به‌جای OpenIddict کامل

**وضعیت:** پذیرفته (جایگزین [ADR-005](ADR-005-authentication.md))
**تاریخ:** 2026-12-14

## زمینه

ADR-005 می‌گفت `Identity.Api` با **OpenIddict** ساخته شود و جریان Authorization Code + PKCE را پشتیبانی کند. OpenIddict یک سرور OAuth 2.0 / OpenID Connect کامل و Apache-2.0 است و .NET 10 را پشتیبانی می‌کند (نسخه 7.10.1).

اما جریان Authorization Code به یک صفحه ورود نیاز دارد: کاربر در مرورگر وارد می‌شود، OpenIddict کد می‌دهد و برنامه کد را با توکن عوض می‌کند. این پروژه یک Backend سازمانی است و هیچ SPA یا صفحه ورودی در دامنه‌ی آن نیست. ساخت یک صفحه ورود فقط برای «کامل بودن» OpenIddict، تکنولوژی را برای نامش وارد می‌کند و با قاعده‌ی پروژه در تناقض است. همچنین نگهداری سه جدول OpenIddict (Applications، Authorizations، Tokens) در فاز ۵ هزینه‌ای می‌داد که در این مرحله چیزی به آموزش اضافه نمی‌کرد.

## تصمیم

1. `Identity.Api` یک سرویس مستقل است و **توکن JWT** صادر می‌کند. سه Grant پیاده شد:
   - `password` برای کاربر (دمو).
   - `refresh_token` با **Rotation**: هر توکن یک بار مصرف می‌شود.
   - `client_credentials` برای تماس سرویس به سرویس.
2. مسیر `POST /identity/token` همان قرارداد OAuth 2.0 را دارد: `grant_type`، `access_token`، `token_type`، `expires_in`، `refresh_token` و خطاهای `invalid_grant` / `invalid_client` / `unsupported_grant_type`.
3. امضای توکن با **HMAC-SHA256** و کلید مشترک از Configuration است. هر سرویس با `AddTravelHubSecurity` همان کلید را می‌خواند.
4. سیاست‌ها (Policy) در `BuildingBlocks.Security` تعریف می‌شوند؛ نام Policy همان نام Permission است.
5. Tenant Isolation در دو لایه است: فیلتر Route برای `{tenantId}` و بررسی Tenant در Handlerها برای شناسه‌های داخلی (IDOR).
6. Azure Entra ID، Keycloak یا OpenIddict می‌توانند بعداً جای این سرویس را بگیرند، چون مصرف‌کننده فقط JWT و Claimهای استاندارد را می‌بیند.

## پیامدها

**مزیت‌ها**

- همه‌ی مسیر قابل اجرا و تست است: توکن واقعی صادر می‌شود، امضا بررسی می‌شود، Claimها در Policy استفاده می‌شوند.
- بدون صفحه ورود، بدون سه جدول اضافه، بدون وابستگی به مرورگر.
- ۶ تست یکپارچه روی خود سرویس و ۳۲ تست کل APIها سبز است.

**هزینه‌ها**

- OpenID Connect Discovery (`/.well-known/openid-configuration`) و `id_token` وجود ندارد. برای یک کلاینت شخص ثالث لازم می‌شود.
- Grant نوع `password` در OAuth 2.1 منسوخ است. فقط برای دمو است و در تولید باید Authorization Code + PKCE بیاید.
- Refresh Token در حافظه است. با ری‌استارت، کاربران خارج می‌شوند و در چند نمونه (Instance) کار نمی‌کند. Interface `IRefreshTokenStore` برای جایگزینی با Redis یا جدول دیتابیس آماده است.
- کلید امضا در `appsettings.json` است (فقط دمو). در تولید باید از Secret Store بیاید و چرخش (Rotation) داشته باشد.

## جایگزین‌های بررسی‌شده

| گزینه | چرا نه (در این فاز) |
| --- | --- |
| OpenIddict 7.10.1 | برای Authorization Code به صفحه ورود نیاز دارد؛ هزینه‌ی نگهداری سه جدول بدون مصرف‌کننده‌ی واقعی |
| Duende IdentityServer | Licensing تجاری برای استفاده‌ی درآمدی |
| ASP.NET Core Identity + JWT | برای همین نتیجه، اما وابستگی به EF و Migration اضافه می‌کرد؛ در فاز ۵ دیتابیس Identity لازم نبود |
| Microsoft Entra ID | سرویس ابری؛ پروژه باید بدون اینترنت هم اجرا شود |

## زمان بازبینی

Phase 16 (Blazor Admin): اگر پنل به ورود مرورگری نیاز داشت، مهاجرت به OpenIddict یا Entra ID با همین Interfaceها بررسی شود.
