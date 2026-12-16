# استراتژی تست

## ۱. هرم تست در TravelHub

```text
            ┌─────────────────────┐
            │  E2E (Gateway)      │  ۲ سناریوی واقعی: رزرو موفق، پرداخت ناموفق
            ├─────────────────────┤
            │  Integration / API  │  WebApplicationFactory + PostgreSQL واقعی
            ├─────────────────────┤
            │  Contract / Arch    │  شکل پیام‌ها، OpenAPI، مرز لایه‌ها، نام‌گذاری
            ├─────────────────────┤
            │  Unit               │  Domain، Application، Security، Saga، Gateway، SocketLab
            └─────────────────────┘
```

قاعده‌ی پروژه: هیچ تستی از EF InMemory استفاده نمی‌کند. تست‌های Integration روی PostgreSQL واقعی اجرا می‌شوند؛ اگر دیتابیس در دسترس نباشد، تست با دلیل روشن Skip می‌شود، نه Fail یا Hang.

## ۲. پروژه‌های تست

| پروژه | نوع | چه چیزی را می‌سنجد |
| --- | --- | --- |
| `tests/UnitTests/Wallet.UnitTests` | Unit | Ledger دوطرفه، Idempotency، Reversal، Payment |
| `tests/UnitTests/Organization.UnitTests` | Unit | Tenant/GSA، گذار وضعیت، Invariant |
| `tests/UnitTests/Reservation.UnitTests` | Unit | Reservation، DateRange، وضعیت |
| `tests/UnitTests/BuildingBlocks.UnitTests` | Unit | Money، Cache، Storage، Search، Observability |
| `tests/UnitTests/Security.UnitTests` | Unit | JWT، Policy، TenantScope |
| `tests/UnitTests/SocketLab.UnitTests` | Unit | TCP Framing و Partial Read |
| `tests/UnitTests/Reservation.Saga.UnitTests` | Unit | Saga State Machine با MassTransit Test Harness |
| `tests/UnitTests/Gateway.UnitTests` | Unit | YARP Provider، Consul، Rate Limit |
| `tests/UnitTests/Architecture.UnitTests` | Architecture | مرز لایه‌ها، Namespace و نام‌گذاری |
| `tests/IntegrationTests/TravelHub.Api.IntegrationTests` | Integration + API + Contract | APIها با WebApplicationFactory روی PostgreSQL واقعی؛ Redis/RustFS/Elasticsearch واقعی؛ gRPC، WebSocket، SignalR |

## ۳. Testcontainers در برابر دیتابیس بیرونی

فایل `PostgresFixture.cs` دو راه دارد:

1. `TRAVELHUB_TEST_DB` برابر Connection String یک PostgreSQL در حال اجرا (مثل CI Service یا کانتینر Compose).
2. `TRAVELHUB_TESTCONTAINERS=true` تا خود Fixture با `Testcontainers.PostgreSql` یک کانتینر `postgres:17-alpine` بالا بیاورد.

اگر هیچ‌کدام نباشد، تست‌های `[PostgresFact]` Skip می‌شوند و دلیلش در خروجی نوشته می‌شود.

```bash
# مسیر ۱: دیتابیس بیرونی
TRAVELHUB_TEST_DB="Host=127.0.0.1;Port=55433;Database=travelhub_test;Username=travelhub;Password=travelhub" \
  dotnet test tests/IntegrationTests/TravelHub.Api.IntegrationTests

# مسیر ۲: Testcontainers (Docker باید در دسترس باشد)
TRAVELHUB_TESTCONTAINERS=true dotnet test tests/IntegrationTests/TravelHub.Api.IntegrationTests
```

Fixture برای هر تست کلاس‌ها جدول‌ها را TRUNCATE می‌کند تا اجرای دوباره روی دیتابیس مشترک قابل‌تکرار باشد.

سه تست `RealInfrastructureTests` به سرویس واقعی نیاز دارند و با متغیر محیطی روشن می‌شوند:

| متغیر | سرویس |
| --- | --- |
| `TRAVELHUB_TEST_REDIS` | Redis (`localhost:6379`) |
| `TRAVELHUB_TEST_MINIO` | RustFS سازگار S3 (`localhost:9000`) |
| `TRAVELHUB_TEST_ELASTICSEARCH` | Elasticsearch (`http://localhost:9200`) |

## ۴. تست‌های API بدون پورت

`WebApplicationFactory` سرور را در حافظه اجرا می‌کند؛ نه پورت باز می‌کند و نه Kestrel واقعی لازم دارد. برای تست‌های مسیر واقعی، فقط `PostgresFixture` یک دیتابیس واقعی می‌دهد. احراز هویت در تست‌ها با `TestAuthentication` (Handler ساختگی) انجام می‌شود تا Policyها و Tenant Isolation واقعی بدون نیاز به Identity سرور تست شوند.

## ۵. Contract Test

فایل `tests/IntegrationTests/TravelHub.Api.IntegrationTests/ContractTests.cs` دو دسته قرارداد را قفل می‌کند:

- **قرارداد پیام**: نام فیلدهای JSON در `PaymentCompletedIntegrationEvent` (مثل `eventId`، `amount`، `currency`، `reference`، `source`) و پر بودن `EventId`، `OccurredOn` و `Source` در همه‌ی `IIntegrationEvent`ها. تغییر شکسته در Event باید تست را Fail کند.
- **قرارداد HTTP**: سند OpenAPI سرویس Reservation در `GET /openapi/v1.json` مسیرهای `/api/reservations` را منتشر می‌کند.

## ۶. تست‌های Architecture

در `tests/UnitTests/Architecture.UnitTests`:

- Domain به EF Core، ASP.NET Core، Npgsql و FluentValidation وابسته نیست.
- Application به Infrastructure و Api وابسته نیست.
- Endpoint و Contract هیچ `DbContext` در امضا ندارند.
- Handlerها در Namespace `*.Handlers` و Validatorها در `*.Validators` هستند.
- هر Command/Query دقیقاً یک Handler دارد.
- **نام‌گذاری**: Requestها به `Command` یا `Query` ختم می‌شوند و Handlerها به `Handler` (`NamingConventionTests.cs`).

این تست‌ها جلوی فاسد شدن تدریجی معماری را می‌گیرند؛ چیزی که Compiler نمی‌بیند.

## ۷. E2E واقعی از Gateway

فایل `tests/e2e/scenarios.sh` دو سناریوی کسب‌وکار را از بیرون و فقط از طریق Gateway اجرا می‌کند:

1. **Scenario 1**: ساخت GSA → Tenant → فعال‌سازی → کیف پول → شارژ → رزرو → پرداخت موفق → انتظار برای `Confirmed`.
2. **Scenario 2**: رزرو با مبلغ `99.99` → پرداخت ناموفق → رزرو در `Pending` می‌ماند.

این اسکریپت به `curl` و `python3` نیاز دارد و آدرس Gateway را از `TRAVELHUB_E2E_GATEWAY` می‌گیرد (پیش‌فرض `http://localhost:18088`).

```bash
# روی Compose
TRAVELHUB_E2E_GATEWAY=http://localhost:18088 bash tests/e2e/scenarios.sh

# روی Kubernetes با port-forward
kubectl port-forward -n travelhub svc/gateway 18088:8080 &
TRAVELHUB_E2E_GATEWAY=http://localhost:18088 bash tests/e2e/scenarios.sh
```

## ۸. WireMock چه شد؟

قرارداد پرداخت در این پروژه با `SimulatedPaymentProvider` در همان Process شبیه‌سازی می‌شود و هیچ سرویس خارجی HTTPای وجود ندارد که Stub بخواهد. اضافه کردن WireMock فقط برای نمایش، با قاعده‌ی «هیچ تکنولوژی فقط برای نمایش» در تناقض بود. اگر در آینده Provider واقعی HTTP اضافه شد، WireMock (یا `HttpMessageHandler` ساختگی) دقیقاً لایه‌ی همان Adapter را تست می‌کند.

## ۹. اجرای کامل

```bash
# ۱) زیرساخت لازم برای تست‌های واقعی
docker compose --profile observability up -d postgres redis rustfs elasticsearch

# ۲) دیتابیس تست جداگانه
docker run -d --name travelhub-test-db \
  -e POSTGRES_USER=travelhub -e POSTGRES_PASSWORD=travelhub -e POSTGRES_DB=travelhub_test \
  -p 55433:5432 postgres:17

# ۳) همه‌ی تست‌ها
TRAVELHUB_TEST_DB="Host=127.0.0.1;Port=55433;Database=travelhub_test;Username=travelhub;Password=travelhub" \
TRAVELHUB_TEST_REDIS="localhost:6379" \
TRAVELHUB_TEST_MINIO="localhost:9000" \
TRAVELHUB_TEST_ELASTICSEARCH="http://localhost:9200" \
dotnet test TravelHub.sln --nologo
```

## ۱۰. تمرین

1. یک فیلد به `PaymentCompletedIntegrationEvent` اضافه کن و ببین `ContractTests` چه می‌گوید.
2. یک Reference از Domain به EF Core اضافه کن و `LayerBoundaryTests` را اجرا کن.
3. یک تست Integration را با `TRAVELHUB_TESTCONTAINERS=true` اجرا کن و تفاوت زمان شروع را ببین.
4. `tests/e2e/scenarios.sh` را یک بار روی Compose و یک بار روی Kubernetes اجرا کن.
