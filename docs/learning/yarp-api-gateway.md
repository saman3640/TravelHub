# API Gateway با YARP

YARP (Yet Another Reverse Proxy) یک کتابخانه‌ی .NET است، نه یک سرور جدا. Gateway یک اپلیکیشن ASP.NET Core است و همان Pipeline آشنا (Middleware، Rate Limiter، Logging) روی آن کار می‌کند. کد: `src/Gateway/TravelHub.Gateway/`.

## 1. مسئله

کلاینت‌ها نباید آدرس داخلی چهار سرویس (Identity، Organization، Reservation، Wallet) و پورت هر Instance را بدانند. Gateway یک آدرس عمومی می‌دهد و ترافیک را بر اساس مسیر به سرویس سالم می‌فرستد.

## 2. مدل سه‌بخشی YARP

| مفهوم | معنی | در پروژه |
| --- | --- | --- |
| Route | قاعده‌ی ورودی: کدام مسیر به کدام Cluster | `/api/wallets/{**catch-all}` → `wallet` |
| Cluster | گروهی از Destinationها با سیاست Load Balancing | `wallet` با `RoundRobin` |
| Destination | آدرس یک Instance | `http://wallet-a:8080`، `http://wallet-b:8080` |

Route و Cluster در `ConsulProxyConfigProvider` ساخته می‌شوند، نه در فایل ثابت.

## 3. پیکربندی پویا

`IProxyConfigProvider` قرارداد YARP برای خواندن تنظیمات است. پیاده‌سازی `ConsulProxyConfigProvider`:

1. برای هر سرویس از Consul می‌پرسد: `GET /v1/health/service/{name}?passing=true`.
2. فقط Instanceهای سالم را Destination می‌کند.
3. اگر سرویس هیچ Instance سالمی نداشته باشد، Route آن منتشر نمی‌شود (پاسخ Gateway: 404).
4. Config جدید را با Change Token اعلام می‌کند؛ YARP بدون ری‌استارت مسیرها را عوض می‌کند.
5. اگر پرسش از Consul خطا بدهد، لیست قبلی می‌ماند تا ترافیک قطع نشود.

```csharp
builder.Services.AddSingleton<ConsulProxyConfigProvider>();
builder.Services.AddSingleton<IProxyConfigProvider>(sp => sp.GetRequiredService<ConsulProxyConfigProvider>());
builder.Services.AddHostedService(sp => sp.GetRequiredService<ConsulProxyConfigProvider>());
builder.Services.AddReverseProxy();
```

## 4. Load Balancing

`LoadBalancingPolicy = "RoundRobin"`: هر درخواست به Instance بعدی. YARP همچنین `Random`، `LeastRequests` و `PowerOfTwoChoices` دارد. سیاست‌های Active و Passive Health Check هم روی Cluster فعال‌اند: Instance خطادار از چرخه خارج می‌شود.

## 5. Rate Limiting

محدودیت نرخ روی Route اعمال می‌شود (`RouteConfig.RateLimiterPolicy`). سه سیاست در `Program.cs` ثبت شده‌اند:

| سیاست | الگو | استفاده |
| --- | --- | --- |
| `fixed` | پنجره ثابت: N درخواست در هر بازه | ساده و قابل پیش‌بینی |
| `sliding` | پنجره لغزان با ۵ بخش | جلوگیری از ترافیک انفجاری در مرز پنجره |
| `concurrency` | حداکثر درخواست هم‌زمان | محافظت از Backend کند |

پاسخ رد شده `429 Too Many Requests` است. سیاست پیش‌فرض مسیرها از `Gateway:DefaultRateLimiterPolicy` می‌آید.

## 6. Correlation ID

Gateway `CorrelationIdMiddleware` از `BuildingBlocks.Web` را دارد. اگر کلاینت `X-Correlation-Id` معتبر بفرستد همان می‌ماند، وگرنه شناسه جدید ساخته می‌شود. Header در پاسخ برمی‌گردد و YARP آن را به سرویس بعدی هم می‌فرستد. پس یک درخواست در Log همه‌ی سرویس‌ها یک شناسه دارد.

## 7. مسیرها در پروژه

| Prefix | سرویس |
| --- | --- |
| `/identity` | `identity` |
| `/api/gsas`, `/api/tenants` | `organization` |
| `/api/reservations`, `/ws`, `/hubs` | `reservation` (WebSocket و SignalR هم پشتیبانی می‌شوند) |
| `/api/wallets`, `/api/payments` | `wallet` |

## 8. اجرا

```bash
docker compose up -d consul
# سرویس‌ها با Consul__Enabled=true و Service__Address/Service__Port اجرا شوند.
dotnet run --project src/Gateway/TravelHub.Gateway
curl http://localhost:5000/api/wallets
```

بدون Consul: `"ConsulEnabled": false` در `appsettings.json` و آدرس‌های ثابت در `StaticDestinations`.

## 9. تست

`tests/UnitTests/Gateway.UnitTests` شش تست دارد: ساخت Cluster با RoundRobin، حذف Instance ناسالم و فعال شدن Change Token، Destination ثابت وقتی Consul خاموش است، گردش ترافیک بین دو Instance و انتقال کامل به Instance سالم پس از حذف یکی، پاسخ 429 پس از عبور از حد مجاز، و ثبت/حذف سرویس در Consul. Consul و سرویس‌های پایین‌دستی در تست شبیه‌سازی شده‌اند؛ خود YARP واقعی است.

## 10. بدهی‌ها

1. تست با Consul واقعی و چند Process واقعی اجرا نشد (Docker Hub مسدود است).
2. احراز هویت در Gateway نیست؛ JWT در خود سرویس‌ها بررسی می‌شود.
3. Retry و Circuit Breaker در Gateway تنظیم نشده است.
4. مسیرهای WebSocket و SignalR از YARP رد می‌شوند اما تست نشده‌اند.
5. Rate Limit بر اساس IP/کلاینت تنظیم نشده و کلید پیش‌فرض سراسری است.

## 11. تمرین

1. `SlidingPermitLimit` را ۲ کن و با `curl` پنج درخواست پشت سر هم بزن؛ 429 را ببین.
2. در `ConsulProxyConfigProvider` یک `Order` به Route بده تا مسیر دقیق‌تر اول بررسی شود.
3. یک سیاست `fixed` بساز و `DefaultRateLimiterPolicy` را به آن عوض کن.
