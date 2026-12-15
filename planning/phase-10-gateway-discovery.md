# Phase 10 — API Gateway & Service Discovery

**وضعیت:** ✅ کامل (با بدهی‌های ثبت‌شده)
**پیش‌نیاز:** Phase 2
**تاریخ:** 2026-12-15

## 1. هدف آموزشی

Reverse Proxy، Routing، Rate Limiting، Health-aware Routing، Service Registry، و تفاوت Consul با Service Discovery بومی Kubernetes.

## 2. مسئله کسب‌وکار

چهار سرویس و چند Instance از هر کدام وجود دارد. کلاینت باید یک آدرس داشته باشد، ترافیک باید بین Instanceهای سالم پخش شود، و یک Instance خراب نباید خطا بدهد. درخواست‌های پرحجم هم باید محدود شوند.

## 3. معماری و تصمیم‌ها

1. **Gateway با YARP 2.3.0.** آخرین نسخه پایدار (فوریه 2025)، سازگار با .NET 8 و بالاتر و اجراشده روی .NET 10. مجوز MIT.
2. **پیکربندی پویا با `IProxyConfigProvider`.** `ConsulProxyConfigProvider` از Consul فقط Instanceهای `passing=true` را می‌گیرد، Route و Cluster می‌سازد و با Change Token به YARP خبر می‌دهد.
3. **خطای Consul ترافیک را قطع نمی‌کند.** لیست قبلی Destinationها می‌ماند.
4. **ربات RoundRobin و Health Check فعال/غیرفعال روی Cluster.**
5. **Rate Limiting با سه سیاست:** `fixed`، `sliding` (پیش‌فرض) و `concurrency`. محدودیت‌ها از `IOptions<GatewayOptions>` می‌آیند تا با Config محیط عوض شوند. پاسخ رد: `429`.
6. **Correlation ID در Gateway.** `CorrelationIdMiddleware` از `BuildingBlocks.Web` استفاده شد.
7. **ثبت سرویس با Consul HTTP API، بدون کتابخانه اضافه.** `BuildingBlocks.ServiceDiscovery` فقط `HttpClient` و `System.Text.Json` دارد.
8. **Consul پیش‌فرض خاموش است** (`Consul:Enabled=false`) تا تست‌ها و اجرای محلی بدون Consul کار کنند؛ در Compose/محیط واقعی با Env روشن می‌شود.
9. **همه‌ی APIها `/health` دارند** برای Health Check در Consul و YARP.

## 4. کارهای انجام‌شده (فایل به فایل)

### BuildingBlocks.ServiceDiscovery (پروژه جدید)

| فایل | توضیح |
| --- | --- |
| `ConsulOptions.cs` | Enabled، Address، ServiceAddress، ServicePort، HealthCheckPath |
| `ConsulServiceRegistration.cs` | ثبت/حذف سرویس در Consul با HTTP API، Log بدون خطای کشنده |
| `ServiceDiscoveryExtensions.cs` | `AddConsulRegistration(services, configuration, serviceName)` |

### Gateway (پروژه جدید)

| فایل | توضیح |
| --- | --- |
| `Program.cs` | ثبت `IProxyConfigProvider`، Rate Limiter، Correlation ID، `/health` و `MapReverseProxy` |
| `GatewayOptions.cs` | سرویس‌ها و Prefixها، Destinationهای ثابت، تنظیمات Rate Limit و Consul |
| `ConsulProxyConfigProvider.cs` | خواندن Consul، ساخت Route/Cluster، بازخوانی دوره‌ای و Change Token |
| `appsettings.json` | چهار سرویس، مسیرها، Destinationهای ثابت محلی |

### سرویس‌ها

- `Identity.Api`، `Organization.Api`، `Reservation.Api`، `Wallet.Api`: `AddConsulRegistration`، `AddHealthChecks`، `MapHealthChecks("/health")` و بخش `Consul` در `appsettings.json`.
- هر چهار csproj به `BuildingBlocks.ServiceDiscovery` ارجاع داده شدند.

### زیرساخت و تست

- `docker-compose.yml`: سرویس `consul` (`hashicorp/consul:1.21`) با `-dev` و UI روی 8500.
- `tests/UnitTests/Gateway.UnitTests`: ۶ تست.

## 5. دستورها و نتیجه Build/Test

```bash
dotnet build TravelHub.sln -v q --nologo     # Build succeeded، 0 Warning

TRAVELHUB_TEST_DB="Host=127.0.0.1;Port=55433;Database=travelhub_test;Username=travelhub" \
  dotnet test TravelHub.sln --nologo -v q
```

نتیجه: **۱۲۷ تست سبز** — Unit: 78، Integration: 49.

اشتباه‌های میانه‌ی کار:

1. `ConfigureTestServices` نیاز به `using Microsoft.AspNetCore.TestHost` داشت و `IChangeToken` خاصیت `HasChanged` دارد.
2. پاسخ ساختگی Consul با Web Defaults به camelCase سریال می‌شد؛ Provider نام `Service` را پیدا نمی‌کرد. پاسخ به PascalCase شبیه Consul واقعی درست شد. ثبت‌کننده هم PascalCase می‌فرستد.
3. در تست Gateway، Override با `ConfigureAppConfiguration` لیست `Services` را با appsettings ادغام می‌کرد (۳ Route و ۲ Cluster). با `PostConfigure<GatewayOptions>` حل شد.
4. Rate Limit از Config مستقیم در `Program` خوانده می‌شد و Override تست اثر نداشت؛ تنظیم به `AddOptions<RateLimiterOptions>().Configure<IOptions<GatewayOptions>>` منتقل شد.

## 6. کامیت‌ها

| کامیت | موضوع |
| --- | --- |
| `feat(discovery): add consul registration and health endpoints` | BuildingBlocks + سرویس‌ها |
| `feat(gateway): add yarp gateway with consul routing and rate limits` | Gateway + Compose |
| `test(gateway): cover routing, balancing, rate limit and consul registration` | تست‌ها |
| `docs(phase-10): add gateway and service discovery guides with phase report` | مستندات |

## 7. مستندات تولیدشده

- [x] `docs/learning/yarp-api-gateway.md`
- [x] `docs/learning/consul-service-discovery.md`
- [x] این گزارش + `plan.md`، `PROJECT_STATUS.md`، `LEARNING_PROGRESS.md`

## 8. کارهای باقی‌مانده / بدهی فنی

1. **تست با Consul واقعی و چند Process واقعی اجرا نشد.** Docker Hub در این محیط مسدود است؛ Consul و سرویس‌های پایین‌دستی در تست شبیه‌سازی شدند.
2. **احراز هویت در Gateway نیست.** JWT در سرویس‌ها بررسی می‌شود؛ Gateway فقط مسیر می‌دهد.
3. **Retry و Circuit Breaker در Gateway تنظیم نشده است.**
4. **مسیرهای WebSocket و SignalR از YARP رد می‌شوند اما تست نشده‌اند.**
5. **Rate Limit کلید به ازای کلاینت ندارد** (سهمیه سراسری برای هر سیاست).
6. **Consul فقط در حالت `-dev`** در Compose آمده؛ Server پایدار، Volume و ACL برای محیط واقعی لازم است.
7. **دستور ثبت Gateway در Consul نوشته نشد**؛ فعلاً ثبت سرویس‌ها برای APIها انجام می‌شود.

## 9. راهنمای شروع فاز بعد

Phase 11: Redis، MinIO و Elasticsearch. جزئیات: `planning/phase-11-cache-storage-search.md`.
