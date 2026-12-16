# Blazor Admin و طراحی رابط کاربری

این مستند به کد واقعی Phase 16 در `src/Clients/Admin.Web` ارجاع می‌دهد. هدف: بفهمی چرا پنل مدیریت این‌طور ساخته شده، چطور به Gateway وصل می‌شود و چرا جداسازی مستأجر فقط در UI کافی نیست.

## ۱. Blazor Web App و حالت رندر

پروژه یک **Blazor Web App** با Interactive Server است:

- `Program.cs` → `AddRazorComponents().AddInteractiveServerComponents()` و در انتها `MapRazorComponents<App>().AddInteractiveServerRenderMode()`.
- `Components/App.razor` → `<Routes @rendermode="InteractiveServer" />` و `<HeadOutlet @rendermode="InteractiveServer" />`.
- `Components/Routes.razor` → `AuthorizeRouteView` با `DefaultLayout` برابر `MainLayout`؛ اگر کاربر مجوز نداشت `RedirectToLogin` او را به `/login?returnUrl=...` می‌فرستد.

**Interactive Server یعنی چه؟** کامپوننت‌ها روی سرور اجرا می‌شوند و فقط تغییرات DOM از طریق یک اتصال SignalR به مرورگر می‌رود. مزیت: توکن و منطق سمت سرور می‌ماند و در JavaScript مرورگر نیست. قیمت: هر کاربر یک Circuit روی سرور می‌گیرد و اتصال باید پایدار باشد.

## ۲. ورود، توکن و Cookie

فایل `Auth/AuthEndpoints.cs`:

1. فرم `/login` با `AntiforgeryToken` به `POST /auth/login` ارسال می‌شود.
2. Handler سمت سرور با `HttpClient` نام‌دار `gateway` به `identity/token` در Gateway درخواست `grant_type=password` می‌فرستد.
3. پاسخ (`access_token`، `refresh_token`) با `JwtClaimsReader.TryRead` خوانده می‌شود؛ **امضای توکن اینجا بررسی نمی‌شود**، بررسی امضا کار APIهاست. UI فقط Claimها را برای پنهان/نمایش منو و پیام خطا می‌خواند.
4. `JwtClaimsReader.CreatePrincipal` یک `ClaimsPrincipal` می‌سازد و `SignInAsync` آن را در Cookie رمزنگاری‌شده (`travelhub.admin`) می‌نویسد. توکن‌ها Claim داخل همان Cookie هستند و در JavaScript مرورگر دیده نمی‌شوند.
5. `POST /auth/logout` Cookie را پاک می‌کند.

**قاعده‌ی طلایی:** هرچه UI پنهان کند، API هم باید رد کند. در `docs/learning/multi-tenancy.md` دیدی که `TenantScope` و `TenantIsolationFilter` در سرور اختلاف مستأجر را `404` می‌کنند؛ پنل Admin فقط همان واقعیت را نمایش می‌دهد.

## ۳. اتصال فقط از طریق Gateway

فایل `Services/GatewayApiClient.cs` تنها راه ارتباط با سرویس‌هاست:

- `BaseAddress` از `Gateway:BaseUrl` (پیش‌فرض `http://localhost:18088`) می‌آید.
- هر درخواست `Authorization: Bearer <access_token>` دارد.
- اگر توکن تا ۳۰ ثانیه‌ی آینده منقضی شود یا API پاسخ `401` بدهد، کلاینت با `refresh_token` توکن جدید می‌گیرد و درخواست را یک بار تکرار می‌کند. توکن جدید در حافظه‌ی همان Circuit می‌ماند.
- پاسخ خطا به شکل ProblemDetails (`code`، `detail`، `title`) به `ApiError` تبدیل می‌شود تا صفحه پیام فارسی نشان دهد.
- هیچ Token یا Password در Log نوشته نمی‌شود؛ فقط Method، Path و Status خطاها Log می‌شوند (`LoggerMessage`).

نکته: اگر کاربر Circuit را ببندد و بعد از انقضای ۱۵ دقیقه‌ای توکن دوباره صفحه را باز کند، Cookie قدیمی منقضی است؛ چون Cookie فقط در درخواست HTTP قابل به‌روزرسانی است نه در Circuit. راه‌حل کامل: یک Endpoint `/auth/refresh` با Cookie یا OpenIddict کامل که در بدهی فاز ثبت شده است.

## ۴. صفحات و مجوزها

منوی `Components/Layout/MainLayout.razor` بر اساس Permissionهای Claim ساخته می‌شود:

| صفحه | مسیر | مجوز لازم (UI و API) | منبع داده واقعی |
| --- | --- | --- | --- |
| داشبورد | `/dashboard` | ورود | `identity/me` + شمارش صفحه‌های مجاز |
| GSA | `/gsas` | `platform.manage_gsas` | `api/gsas` |
| مستأجرها | `/tenants` | `tenant.read` | `api/tenants` (مدیر پلتفرم) یا `api/tenants/{id}` (کاربر مستأجر) |
| کاربران | `/users` | `tenant.read`؛ افزودن: `tenant.manage_users` | `api/tenants/{id}` و `api/tenants/{id}/users` |
| کیف پول‌ها | `/wallets` | `wallet.read`؛ ساخت: `wallet.operate` | `api/wallets` |
| تراکنش‌ها | `/transactions` | `wallet.read`؛ واریز: `wallet.operate` | `api/wallets/{id}/entries` و `.../deposits` |
| رزروها | `/reservations` | `reservation.read`؛ عملیات: `reservation.create` | `api/reservations` |
| پرداخت‌ها | `/payments` | `payment.read`؛ ثبت: `payment.create` | `api/payments` |
| درخواست ویزا | `/visa-requests` | `reservation.read`؛ بارگذاری: `reservation.create` | Endpointهای واقعی اسناد رزرو |
| گزارش حسابرسی | `/audit-logs` | ورود | `identity/me` + جدول واقعی رویدادهای قابل حسابرسی |

**صفحاتی که Backend ندارند:** «درخواست ویزا» یک موجودیت کامل در Backend ندارد؛ صفحه از Endpointهای واقعی سند استفاده می‌کند و این محدودیت را صریح روی صفحه نوشته است. «Audit Logs» هم هنوز سرویس Audit ندارد؛ صفحه به‌جای داده‌ی ساختگی، هویت واقعی نشست را نشان می‌دهد و نقطه‌ی اتصال آینده است. این دو در بدهی فنی فاز ثبت شده‌اند.

## ۵. Radzen و توکن‌های طراحی

**Radzen.Blazor نسخه 13.8.0** (مجوز MIT) در `Directory.Packages.props` ثبت شده است. از کامپوننت‌های `RadzenDataGrid`، `RadzenTextBox`، `RadzenDropDown`، `RadzenNumeric`، `RadzenIcon`، `NotificationService` و `RadzenDataGridColumn` استفاده شده است.

**توکن‌های طراحی** در `wwwroot/css/tokens.css`:

- پالت از سایت‌های سفر ایرانی الهام گرفته شده (آبی هوانوردی و نارنجی غروب مانند utravs): `--th-brand-*` و `--th-accent-*`.
- توکن‌های معنایی: `--th-bg`، `--th-surface`، `--th-border`، `--th-text`، `--th-text-muted`، رنگ‌های وضعیت و سایه‌ها.
- مقیاس فاصله (`--th-space-*`)، شعاع (`--th-radius-*`) و تایپوگرافی (`--th-font-sans` با Vazirmatn و فالبک Tahoma).
- متغیرهای Radzen به همین توکن‌ها Map شده‌اند: `--rz-primary`، `--rz-text-color`، `--rz-body-background-color`، `--rz-font-family` و ...

**دو تم رنگی:**

- `[data-theme="light"]` و `[data-theme="dark"]` در `tokens.css`.
- `wwwroot/js/theme.js` تم را در `localStorage` ذخیره می‌کند و Stylesheet رادزن را بین `default.css` و `dark.css` عوض می‌کند.
- یک اسکریپت کوچک در Head (`App.razor`) تم را قبل از اولین Paint اعمال می‌کند تا پرش رنگ نداشته باشیم.
- دکمه‌ی تم در `MainLayout` و `PublicLayout` است.

RTL: `<html lang="fa" dir="rtl">` و چیدمان با CSS Logical/Grid ساخته شده است.

## ۶. زیرساخت SEO

صفحه‌ی عمومی `/` و `/login` با کامپوننت `SeoHead.razor` این موارد را تولید می‌کنند:

- `title` و `meta description`
- `canonical` و `og:url`
- `og:title`، `og:description`، `og:image`، `og:type`، `og:locale=fa_IR`
- `twitter:card` و `twitter:title/description/image`
- JSON-LD نوع `SoftwareApplication` با `application/ld+json`

فایل‌های خزنده:

- `GET /robots.txt` → مسیرهای عمومی مجاز و مسیرهای Admin با `Disallow` و آدرس Sitemap.
- `GET /sitemap.xml` → نقشه‌ی XML برای `/` و `/login` با `Seo:BaseUrl`.
- همه‌ی صفحات Admin با `NoIndex="true"` تگ `noindex, nofollow` می‌گیرند.
- تصویر اشتراک‌گذاری `wwwroot/img/og-cover.svg` و Favicon در `wwwroot/favicon.svg`.

تنظیمات در `appsettings.json` بخش `Seo` (`SiteName`، `BaseUrl`، `DefaultDescription`، `DefaultImage`) است. در محیط واقعی `Seo__BaseUrl` را روی دامنه‌ی نهایی بگذار.

## ۷. SignalR برای وضعیت رزرو

`Services/ReservationRealtimeService.cs`:

- اتصال `HubConnection` به `{Gateway}/hubs/reservations` با `AccessTokenProvider` که همان توکن Circuit را برمی‌گرداند.
- `WithAutomaticReconnect()` و اشتراک دوباره‌ی گروه‌ها بعد از Reconnect؛ چون SignalR Group به Connection وابسته است نه به User.
- رویداد `reservationChanged` رکورد رزرو را به‌روز می‌کند و `NotificationService` پیام می‌دهد.
- سرور در `ReservationHub.SubscribeTenant` بررسی می‌کند که کاربر فقط مستأجر خودش را Subscribe کند؛ مدیر پلتفرم می‌تواند مستأجر موردنظر را Subscribe کند.

## ۸. تست و اجرا

```bash
# Build
dotnet build TravelHub.sln --nologo -v q

# تست‌های واحد پنل (JwtClaimsReader)
dotnet test tests/UnitTests/Admin.UnitTests/Admin.UnitTests.csproj --nologo -v q

# اجرای Gateway (مثلاً Compose یا port-forward روی 18088) و سپس پنل:
dotnet run --project src/Clients/Admin.Web/Admin.Web.csproj --urls http://127.0.0.1:5180
```

حساب‌های نمایشی (فقط توسعه): `admin@travelhub.test`، `gsa@travelhub.test`، `agent@travelhub.test` با رمز پیش‌فرض `TravelHub!2026`.

## ۹. تمرین

1. در `tokens.css` رنگ `--th-brand-600` را عوض کن و ببین هر دو تم و کامپوننت‌های Radzen هم‌زمان تغییر می‌کنند.
2. با `agent@travelhub.test` وارد شو؛ صفحه‌ی `/tenants` فقط مستأجر خودش را نشان می‌دهد. با تغییر `tenantId` در URL، API همچنان `404` می‌دهد.
3. `Seo__BaseUrl` را عوض کن و خروجی `/sitemap.xml` و `canonical` را ببین.
