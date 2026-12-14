# ASP.NET Core در TravelHub

این مستند به کد واقعی Phase 2 ارجاع می‌دهد. هدف: بفهمی چرا هر تکه سرجایش است، نه فقط اینکه چه کاری می‌کند.

## 1. Minimal API در برابر Controller

در Phase 2 هر سرویس یک پروژه `Microsoft.NET.Sdk.Web` دارد و Endpointها با Minimal API نوشته شده‌اند.

| موضوع | Minimal API (اینجا) | Controller |
| --- | --- | --- |
| تعریف مسیر | `app.MapPost("/api/gsas", CreateGsa)` | `[HttpPost]` روی متد کلاس |
| تست | `WebApplicationFactory` | همان |
| کد تکراری | کمتر، چون Endpoint یک متد است | بیشتر، چون کلاس و Attribute لازم است |
| مناسب برای | سرویس‌های کوچک و متوسط با DTO صریح | تیم‌های بزرگ با Convention قدیمی |

کد: `src/Services/Organization/Organization.Api/Program.cs` و `Endpoints/OrganizationEndpoints.cs`

## 2. لایه‌بندی واقعی در Phase 2

```text
Program.cs                 → ساخت Host، ثبت سرویس‌ها، ترتیب Middleware
Endpoints/*.cs             → فقط ترجمه: خواندن ورودی، صدا زدن یک متد دامنه، ساخت خروجی
Contracts/*.cs             → DTO ورودی/خروجی (جدا از Entity)
Persistence/*.cs           → پیاده‌سازی حافظه‌ای Repository
Domain (پروژه جدا)         → قاعده کسب‌وکار
```

قاعده ساده: اگر در `Endpoints` یک `if` برای قاعده کسب‌وکار دیدی، کد را جابه‌جا کن.

## 3. ترتیب Middleware

در `Program.cs`:

```csharp
app.UseMiddleware<CorrelationIdMiddleware>(); // اول: همه چیز id دارد
app.UseExceptionHandler();                    // دوم: خطای پایین‌دست را تبدیل می‌کند
app.MapOpenApi();
app.MapScalarApiReference();
app.MapOrganizationEndpoints();
```

`UseExceptionHandler` باید بعد از CorrelationId بیاید تا `ProblemDetails` همان `traceId` را ببیند.

## 4. Correlation ID

`src/BuildingBlocks/BuildingBlocks.Web/CorrelationIdMiddleware.cs`

- هدر `X-Correlation-Id` را از کلاینت می‌پذیرد، اما فقط اگر ۶۴ کاراکتر یا کمتر و شامل حرف/رقم/`-`/`_` باشد.
- اگر نبود، `Guid` می‌سازد.
- مقدار را در `HttpContext.Items`، `TraceIdentifier`، هدر پاسخ و Log Scope می‌گذارد.

تمرین: در تست `Given_a_client_correlation_id_...` هدر را عوض کن و ببین پاسخ چه می‌شود.

## 5. مسئله‌ای که حل شد

بدون این لایه، هر Endpoint مجبور بود خودش `try/catch` بنویسد و هر بار شکل خطا فرق می‌کرد. حالا یک `DomainException` همه‌جا به یک شکل برمی‌گردد (بخش Problem Details در `rest-api.md`).

## 6. تست بدون پورت و بدون دیتابیس

`tests/IntegrationTests/TravelHub.Api.IntegrationTests/ApiIntegrationTests.cs`

```csharp
public sealed class OrganizationApiFactory : WebApplicationFactory<OrganizationApiEntryPoint>;
```

- `WebApplicationFactory` اپ را در حافظه بالا می‌آورد؛ `HttpClient` واقعی است، شبکه واقعی نیست.
- کلاس Marker (`OrganizationApiEntryPoint`) فقط برای پیدا کردن Assembly است.
- هر کلاس تست یک Factory مشترک دارد، چون Repository حافظه‌ای حالت نگه می‌دارد.

## 7. اشتباه‌های رایج که در همین فاز رخ داد

1. **نام Namespace با نام Aggregate تداخل کرد.** `namespace Wallet.Api` باعث شد `Wallet` به Namespace تفسیر شود. راه‌حل: `using WalletAggregate = TravelHub.Wallet.Domain.Aggregates.Wallet;`. درس: یا Namespace را عوض کن، یا Alias بده؛ هرگز Aggregate را تغییر نام نده فقط برای رفع تداخل.
2. **`ProblemDetails` هم Namespace بود هم Type.** Namespace را به `BuildingBlocks.Web.Errors` تغییر دادیم و Type را کامل نوشتیم: `Microsoft.AspNetCore.Mvc.ProblemDetails`.
3. **کد ثابت روی نوع Generic.** Analyzer `CA1000` هشدار داد. متدهای `From` و `Normalize` به کلاس غیرجنریک `Paging` رفتند.
