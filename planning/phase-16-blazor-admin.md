# Phase 16 — Blazor Admin Panel

**وضعیت:** ✅ کامل
**تاریخ:** 2026-12-16
**پیش‌نیاز:** Phase 5 (APIهای پایه) و Phase 10 (Gateway)

## ۱. هدف آموزشی

Blazor Web App، دریافت Token، اتصال به API Gateway، Authorization در UI (نه به‌جای Backend)، استفاده از کامپوننت‌های Radzen، توکن‌های طراحی و دو تم رنگی، زیرساخت SEO برای بخش عمومی و به‌روزرسانی زنده با SignalR.

## ۲. مسئله کسب‌وکار

کاربران سازمانی (مدیر پلتفرم، مدیر GSA و کاربر مستأجر) به یک پنل واحد برای دیدن و مدیریت GSAها، مستأجرها، کاربران، کیف پول، تراکنش‌ها، رزروها، پرداخت‌ها و اسناد ویزا نیاز داشتند. این پنل باید فقط از Gateway به سرویس‌ها وصل شود، محدودیت مستأجر در API را نمایش دهد، ظاهر قابل قبول با دو تم رنگی و پالت الهام‌گرفته از سایت‌های سفر ایرانی داشته باشد و بخش عمومی آن برای موتورهای جست‌وجو آماده باشد.

## ۳. معماری و تصمیم‌ها

| تصمیم | توضیح |
| --- | --- |
| Blazor Web App (Interactive Server) | پروژه در `src/Clients/Admin.Web`؛ کامپوننت‌ها روی سرور اجرا می‌شوند و توکن در مرورگر نیست. |
| Cookie رمزنگاری‌شده + Claimهای JWT | `/auth/login` توکن Identity را از Gateway می‌گیرد و Claimها/توکن‌ها را در Cookie می‌گذارد؛ `JwtClaimsReader` برای تست واحد جدا شده است. |
| اتصال فقط از Gateway | `GatewayApiClient` با `HttpClient` نام‌دار `gateway` و `Gateway:BaseUrl` به `identity`، `api/gsas`، `api/tenants`، `api/reservations`، `api/wallets`، `api/payments` وصل می‌شود؛ Refresh خودکار با `refresh_token` و تکرار یک‌باره در `401`. |
| Radzen.Blazor 13.8.0 | مجوز MIT، پشتیبانی .NET 10؛ DataGrid، TextBox، DropDown، Numeric، Icon و Notification. |
| توکن طراحی و دو تم | `wwwroot/css/tokens.css` با پالت آبی/نارنجی الهام‌گرفته از utravs.com، تم `light`/`dark`، Map متغیرهای Radzen به توکن‌ها؛ `theme.js` تم را در `localStorage` نگه می‌دارد. |
| SEO بخش عمومی | `SeoHead` (title/description/canonical/OG/Twitter/JSON-LD)، `robots.txt`، `sitemap.xml`، `og-cover.svg`، نوعداون `noindex` برای صفحات Admin. |
| SignalR از Gateway | `ReservationRealtimeService` به `/hubs/reservations` وصل می‌شود، گروه مستأجرها را Subscribe می‌کند و بعد از Reconnect دوباره Subscribe می‌کند. |
| صفحه‌های بدون Backend | Audit Logs فقط داده‌ی واقعی `/identity/me` و نقشه‌ی اتصال آینده را نشان می‌دهد؛ درخواست ویزا از Endpointهای واقعی اسناد رزرو استفاده می‌کند. هیچ داده‌ی ساختگی اضافه نشد. |
| اصلاح دو مشکل واقعی کشف‌شده | (۱) `ListWalletsQuery` در Wallet به‌خاطر `OrderBy(wallet => wallet.Currency.Code)` روی Owned Type خطای ترجمه‌ی EF Core می‌داد و `500` برمی‌گرداند؛ حذف شد و تست یکپارچه اضافه شد. (۲) به کاربر نمایشی `admin@travelhub.test` مجوز `tenant.manage_users` اضافه شد تا ساخت کاربر از پنل قابل نمایش باشد. |

## ۴. کارهای انجام‌شده (فایل به فایل)

1. **`src/Clients/Admin.Web/Admin.Web.csproj`** — پروژه‌ی Web SDK با `Radzen.Blazor` و `Microsoft.AspNetCore.SignalR.Client` و ارجاع به `BuildingBlocks.Security`.
2. **`Program.cs`** — ثبت Razor Components (Interactive Server)، Cookie Authentication، Authorization، `HttpClient` نام‌دار `gateway`، `GatewayApiClient`، `ReservationRealtimeService`، `AddRadzenComponents`، میان‌افزار محافظت از مسیرهای Admin، Health Check و `MapStaticAssets`.
3. **`Auth/AuthEndpoints.cs`** — `POST /auth/login` و `POST /auth/logout` با اعتبارسنجی Antiforgery، خواندن توکن از Gateway، ساخت Claimها و Cookie؛ Log بدون توکن/رمز.
4. **`Security/JwtClaimsReader.cs`** — خواندن Payload توکن، ساخت `ClaimsPrincipal` و ثابت‌های Claim؛ تست واحد دارد.
5. **`Services/GatewayApiClient.cs`** — `GetAsync`، `PostAsync` (با `Idempotency-Key` اختیاری)، `UploadAsync`، مدیریت توکن و Refresh، تبدیل ProblemDetails به `ApiError`، Log امن با `LoggerMessage`.
6. **`Services/ReservationRealtimeService.cs`** — اتصال SignalR به Gateway، اشتراک گروه مستأجر، Reconnect خودکار، Dispose.
7. **`Services/SeoEndpoints.cs`** — `robots.txt` و `sitemap.xml` با `Seo:BaseUrl`.
8. **`Models/ApiModels.cs`** — مدل‌های پاسخ APIها مطابق JSON واقعی.
9. **`Components/`** — `App.razor` (RTL، فونت Vazirmatn، CSS توکن‌ها، اسکریپت تم)، `Routes.razor`، `_Imports.razor`، `Layout/MainLayout.razor` (منوی مبتنی بر Permission، تغییر تم، خروج)، `Layout/PublicLayout.razor`، `Shared/SeoHead.razor`، `Shared/StatusBadge.razor`، `Shared/PageHeader.razor`، `Shared/Pager.razor`، `Shared/RedirectToLogin.razor`.
10. **صفحه‌ها** — `Home.razor` (صفحه‌ی عمومی با Hero، امکانات، نقش‌ها و JSON-LD)، `Login.razor`، `Dashboard.razor`، `Gsas.razor`، `Tenants.razor`، `Users.razor`، `Wallets.razor`، `Transactions.razor`، `Reservations.razor` (با SignalR)، `Payments.razor`، `VisaRequests.razor`، `AuditLogs.razor`، `Error.razor`، `NotFound.razor`.
11. **`wwwroot/css/tokens.css`** — توکن‌های طراحی روشن/تیره و Map رادزن.
12. **`wwwroot/css/app.css`** — استایل کامل پنل، صفحه‌ی عمومی، لاگین، جدول‌ها، Responsive و RTL.
13. **`wwwroot/js/theme.js`** — `travelhubTheme.get/set/toggle` با `localStorage` و تعویض تم رادزن.
14. **`wwwroot/favicon.svg`** و **`wwwroot/img/og-cover.svg`** — آیکون و تصویر اشتراک‌گذاری.
15. **`appsettings.json`** و **`Properties/launchSettings.json`** — تنظیمات `Gateway:BaseUrl`، بخش `Seo`، `Admin:DemoHints` و پورت محلی `5180`.
16. **`tests/UnitTests/Admin.UnitTests/`** — ۴ تست واحد برای `JwtClaimsReader` (توکن مستأجر، مجوز تکی، توکن نامعتبر، ساخت Principal و Claimها).
17. **`tests/IntegrationTests/TravelHub.Api.IntegrationTests/WalletPaymentTests.cs`** — تست جدید لیست کیف پول برای قفل‌کردن رفع خطای ترجمه‌ی EF Core.
18. **`tests/IntegrationTests/TravelHub.Api.IntegrationTests/ContractTests.cs`** — رفع هشدار CA1305 با `CultureInfo.InvariantCulture` تا Build دوباره ۰ Warning شود.
19. **`Directory.Packages.props`** — افزودن `Radzen.Blazor` نسخه `13.8.0`.
20. **`TravelHub.sln`** — افزودن `Admin.Web` و `Admin.UnitTests`.
21. **`src/Services/Wallet/Wallet.Infrastructure/Persistence/WalletRepository.cs`** — حذف `OrderBy` غیرقابل‌ترجمه روی Owned Type `Currency`.
22. **`src/Services/Identity/Identity.Api/appsettings.json`** — افزودن `tenant.manage_users` به مجوزهای کاربر نمایشی admin.
23. **`docs/learning/blazor-admin.md`** و **`docs/decisions/ADR-012-blazor-admin.md`** — مستند آموزشی و ADR.
24. **به‌روزرسانی `docs/decisions/README.md`، `planning/plan.md`، `PROJECT_STATUS.md`، `LEARNING_PROGRESS.md`، `README.md`**.

## ۵. دستورهای اجرا و نتیجه Build/Test

```bash
# Build کل Solution
dotnet build TravelHub.sln --nologo -v q
# Build succeeded — 0 Warning, 0 Error

# تست‌های همه‌ی پروژه‌ها با PostgreSQL بیرونی و سرویس‌های واقعی
TRAVELHUB_TEST_DB="Host=127.0.0.1;Port=55433;Database=travelhub_test;Username=travelhub;Password=travelhub" \
TRAVELHUB_TEST_REDIS="localhost:6379" \
TRAVELHUB_TEST_MINIO="localhost:9000" \
TRAVELHUB_TEST_ELASTICSEARCH="http://localhost:9200" \
dotnet test TravelHub.sln --no-build --nologo -v q
# 170 Passed, 0 Failed, 0 Skipped
# Unit (107): قبلی‌ها (103) + Admin.UnitTests (4)
# Integration (63): قبلی‌ها (62) + تست لیست کیف پول (1)

# اجرای پنل روی Gateway محلی
dotnet run --project src/Clients/Admin.Web/Admin.Web.csproj --urls http://127.0.0.1:5180
```

### بررسی زنده‌ی پنل

- `GET /` → `200`؛ وجود `title`، `meta description`، `canonical`، `og:title`، JSON-LD (`schema.org`) تأیید شد.
- `GET /robots.txt` → مسیرهای Admin با `Disallow` و آدرس Sitemap؛ `GET /sitemap.xml` → دو URL عمومی.
- `GET /dashboard` بدون ورود → `302` به `/login?ReturnUrl=%2Fdashboard`.
- ورود با `agent@travelhub.test` از فرم لاگین → `302` به `/dashboard`؛ داشبورد `200` با `noindex, nofollow` و نام واقعی کاربر از `/identity/me`.
- `/reservations` با کاربر مستأجر → `200` و نمایش ۴ رزرو واقعی، همگی با `tenantId=11111111-...`؛ هیچ رزرو مستأجر دیگری دیده نشد.
- CSS/JS و دارایی‌های Radzen (`/_content/Radzen.Blazor/...`) همه `200`.
- **محدودیت بررسی زنده:** پس از اصلاح `WalletRepository`، به‌دلیل Timeout موتور Docker، Image جدید Wallet در Cluster kind جایگزین نشد؛ صحت اصلاح با تست یکپارچه‌ی `Given_wallets_When_the_list_is_requested_Then_it_returns_a_page_without_a_translation_error` تأیید شد. اتصال واقعی SignalR در مرورگر تعاملی و ظاهر بصری صفحه‌ها در این محیط به‌صورت خودکار بررسی نشد (اسکرین‌شات گرفته شد ولی ابزار نمایش تصویر پاسخ نداد).

## ۶. کامیت‌ها

- `69cbec3` — `fix(wallet): remove untranslatable currency ordering from wallet list` (شامل تست یکپارچه‌ی لیست کیف پول)
- `57d0c30` — `feat(identity): let the demo platform admin manage tenant users`
- `30261e8` — `fix(tests): use invariant culture in contract date parsing`
- `fc7290c` — `feat(admin): add Blazor admin app with gateway client, Radzen UI, themes and SEO` (شامل `Admin.Web`، `Admin.UnitTests`، `Directory.Packages.props` و `TravelHub.sln`)
- `233d02b` — `docs(phase-16): add Blazor admin guide, ADR and phase report`

## ۷. مستندات تولیدشده

- [docs/learning/blazor-admin.md](../docs/learning/blazor-admin.md)
- [docs/decisions/ADR-012-blazor-admin.md](../docs/decisions/ADR-012-blazor-admin.md)

## ۸. کارهای باقی‌مانده / بدهی فنی

1. **Audit Log backend:** جدول/سرویس Audit و Endpoint آن وجود ندارد؛ صفحه‌ی فعلی فقط هویت نشست و نقشه‌ی اتصال را نشان می‌دهد.
2. **مدل کامل Visa Request:** فقط اسناد ویزای رزرو با RustFS پیاده شده است؛ موجودیت درخواست ویزا با وضعیت و گردش‌کار وجود ندارد.
3. **Refresh توکن با Cookie:** توکن تازه فقط در حافظه‌ی Circuit است؛ بعد از بستن Circuit و انقضای توکن، ورود دوباره لازم است. Endpoint `/auth/refresh` یا OpenIddict کامل پیشنهاد می‌شود.
4. **استقرار Admin:** سرویس Admin در Docker Compose، Helm Chart و manifestهای Kubernetes اضافه نشده است.
5. **تست تعاملی UI:** تست خودکار Playwright/bUnit برای تعامل صفحه‌ها و SignalR اضافه نشده است.
6. **مالکیت Wallet در API:** طبق بازبینی Phase 15، Wallet هنوز مالکیت را با Claim مقایسه نمی‌کند؛ در Phase 17 باید بررسی شود.
7. **فونت آفلاین:** Vazirmatn از CDN می‌آید و در محیط بدون اینترنت به Tahoma برمی‌گردد.

## ۹. راهنمای شروع فاز بعد

Phase 17 — Final Review: `planning/phase-17-final-review.md`. ابتدا بدهی‌های امنیتی (مالکیت Wallet، Secretهای نمونه، Audit) و Performance (N+1 و Index) را بررسی کن، سپس `docs/architecture/final-review.md` و `docs/interview/` را کامل کن.
