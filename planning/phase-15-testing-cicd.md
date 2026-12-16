# Phase 15 — Testing & CI/CD

**وضعیت:** ✅ کامل
**تاریخ:** 2026-12-16
**پیش‌نیاز:** Phase 9 (و همه فازهای قبل)

## ۱. هدف آموزشی

هرم تست، Testcontainers، Contract Test، Architecture Test، End-to-End واقعی از Gateway و Pipeline CI/CD با GitLab CI و مقایسه‌ی GitHub Actions.

## ۲. مسئله کسب‌وکار

نسخه‌ی فعلی تست‌ها زیاد بود ولی چند شکاف داشت: قرارداد پیام‌ها و OpenAPI قفل نبود، قواعد نام‌گذاری در Architecture Test نبود، سناریوی کامل رزرو/پرداخت فقط دستی در Runbook اجرا می‌شد و هیچ Pipeline‌ای Commitها را بررسی نمی‌کرد. باید هر Commit به‌طور خودکار Restore → Build → Unit → Integration → Architecture → Contract → E2E → Docker → Publish → Deploy را طی کند و تست‌ها روی سرویس‌های واقعی اجرا شوند.

## ۳. معماری و تصمیم‌ها

| تصمیم | توضیح |
| --- | --- |
| PostgreSQL واقعی در تست | `PostgresFixture` یا `TRAVELHUB_TEST_DB` (دیتابیس بیرونی) یا `TRAVELHUB_TESTCONTAINERS=true` (Testcontainers) را می‌پذیرد؛ بدون هیچ‌کدام تست‌ها Skip می‌شوند نه Fail. |
| سرویس‌های واقعی Redis/RustFS/Elasticsearch | سه تست `RealInfrastructureTests` با متغیرهای `TRAVELHUB_TEST_REDIS`، `TRAVELHUB_TEST_MINIO` و `TRAVELHUB_TEST_ELASTICSEARCH` اجرا می‌شوند. |
| Contract Test | `MessageContractTests` شکل JSON رویداد `PaymentCompletedIntegrationEvent` و فیلدهای همه‌ی `IIntegrationEvent`ها را قفل می‌کند؛ `OpenApiContractTests` وجود مسیرهای Reservation را در `/openapi/v1.json` بررسی می‌کند. |
| Architecture Naming Test | `NamingConventionTests` نام Command/Query/Handler را طبق قرارداد پروژه بررسی می‌کند. |
| E2E اسکریپتی | `tests/e2e/scenarios.sh` با `curl` و `python3` دو سناریوی واقعی را فقط از طریق Gateway اجرا می‌کند؛ روی Compose و Kubernetes یکسان کار می‌کند. |
| GitLab CI طبق برنامه‌ی فاز | `.gitlab-ci.yml` با ده مرحله: restore، build، unit، integration، architecture، contract، e2e، docker، publish، deploy. سرویس‌های Postgres، Redis، RustFS و Elasticsearch به‌صورت GitLab Service اجرا می‌شوند و E2E/Docker با Docker-in-Docker است. |
| بدون WireMock | Provider پرداخت در همین Process شبیه‌سازی می‌شود و سرویس خارجی HTTP وجود ندارد؛ اضافه کردن WireMock فقط برای نمایش خلاف قاعده‌ی پروژه بود. در `testing-strategy.md` توضیح داده شد. |
| GitHub Actions | فقط در مستند با GitLab CI مقایسه شد؛ چون برنامه‌ی فاز `.gitlab-ci.yml` را خواسته بود، Workflow جداگانه‌ای اضافه نشد. |

## ۴. کارهای انجام‌شده (فایل به فایل)

1. **`tests/IntegrationTests/TravelHub.Api.IntegrationTests/ContractTests.cs`** (جدید) — دو تست قرارداد پیام (JSON و پر بودن `EventId`/`OccurredOn`/`Source`) و یک تست قرارداد OpenAPI سرویس Reservation.
2. **`tests/UnitTests/Architecture.UnitTests/NamingConventionTests.cs`** (جدید) — دو تست نام‌گذاری: Requestها به `Command` یا `Query` و Handlerها به `Handler` ختم می‌شوند.
3. **`tests/e2e/scenarios.sh`** (جدید، قابل اجرا با `bash`) — سناریوی ۱ (رزرو و پرداخت موفق تا `Confirmed`) و سناریوی ۲ (پرداخت `99.99` ناموفق و ماندن رزرو در `Pending`) از طریق Gateway.
4. **`.gitlab-ci.yml`** (جدید) — Pipeline با کش NuGet مبتنی بر `Directory.Packages.props`، Build با `-warnaserror`، Unit (حلقه روی پروژه‌ها)، Architecture، Integration با چهار Service واقعی، Contract با Postgres، E2E با DinD، Docker build، Publish به Registry روی `main`، Deploy دستی با `kubectl`/`helm`.
5. **`docs/learning/testing-strategy.md`** (جدید) — هرم تست، جدول پروژه‌های تست، Testcontainers، Contract/Architecture Test، E2E، توضیح WireMock و دستورهای اجرا.
6. **`docs/learning/cicd.md`** (جدید) — ساختار `.gitlab-ci.yml`، نکات Service/DinD/Secret، اجرای محلی مراحل و مقایسه‌ی GitHub Actions.
7. **مستندات وضعیت** — `planning/plan.md`، `PROJECT_STATUS.md` و `LEARNING_PROGRESS.md` به‌روزرسانی شدند.

## ۵. دستورهای اجرا و نتیجه Build/Test

```bash
# Build
dotnet build TravelHub.sln -v q --nologo
# Build succeeded — 0 Warning, 0 Error

# همه‌ی تست‌ها با PostgreSQL بیرونی و سرویس‌های واقعی
TRAVELHUB_TEST_DB="Host=127.0.0.1;Port=55433;Database=travelhub_test;Username=travelhub;Password=travelhub" \
TRAVELHUB_TEST_REDIS="localhost:6379" \
TRAVELHUB_TEST_MINIO="localhost:9000" \
TRAVELHUB_TEST_ELASTICSEARCH="http://localhost:9200" \
dotnet test TravelHub.sln --no-build --nologo -v q
# 165 Passed, 0 Failed, 0 Skipped
# Unit (103): Wallet 19، Reservation 14، Organization 9، SocketLab 5، BuildingBlocks 29،
#             Security 8، Architecture 8، Gateway 6، Reservation.Saga 5
# Integration (62): شامل ۳ تست Redis/RustFS/Elasticsearch واقعی

# مسیر Testcontainers (Postgres:17-alpine داخل Docker)
TRAVELHUB_TESTCONTAINERS=true dotnet test \
  tests/IntegrationTests/TravelHub.Api.IntegrationTests/TravelHub.Api.IntegrationTests.csproj \
  --no-build --nologo -v q
# 59 Passed, 3 Skipped, 0 Failed
# ۳ Skip همان تست‌های RealInfrastructure هستند چون متغیرهای سرویس واقعی ست نشده بودند.

# E2E روی Kubernetes محلی (kind) از طریق Port Forward
TRAVELHUB_E2E_GATEWAY=http://localhost:18088 bash tests/e2e/scenarios.sh
# SCENARIO1_OK
# SCENARIO2_OK
# (دو بار اجرا شد: یک بار بعد از استقرار اول، یک بار بعد از Helm Upgrade)

# اعتبارسنجی YAML Pipeline (GitLab Runner روی این ماشین نیست)
python -c "import yaml; d=yaml.safe_load(open('.gitlab-ci.yml', encoding='utf-8')); print(len(d['stages']))"
# 10
```

**محدودیت اجرا:** Pipeline واقعی GitLab روی این ماشین اجرا نشد چون GitLab Runner و مخزن GitLab در دسترس نبود؛ فقط YAML از نظر ساختار اعتبارسنجی شد و همه‌ی مراحل با همان دستورها به‌صورت محلی (Build، تست‌ها، Testcontainers، E2E روی kind و ساخت Docker Image) اجرا و سبز شدند. Deploy هم به‌صورت دستی روی kind تأیید شد.

## ۶. کامیت‌ها

| کامیت | توضیح |
| --- | --- |
| `247e268 test(e2e): add end-to-end gateway scenario script` | اسکریپت دو سناریوی واقعی از Gateway |
| `f8b1b3a test(contract): add message, OpenAPI and naming convention tests` | تست‌های Contract و Naming Convention |
| `d968141 ci: add GitLab pipeline for build, test, docker and deploy` | `.gitlab-ci.yml` با ده مرحله |
| `docs(phase-15): add testing and CI/CD guides and phase report` | مستندات آموزشی، گزارش این فاز و به‌روزرسانی وضعیت |

## ۷. مستندات تولیدشده

- `docs/learning/testing-strategy.md` — هرم تست، Testcontainers، Contract/Architecture Test و E2E
- `docs/learning/cicd.md` — Pipeline GitLab CI، اجرای محلی و مقایسه با GitHub Actions
- `planning/phase-15-testing-cicd.md` — همین گزارش

## ۸. کارهای باقی‌مانده / بدهی فنی

| بدهی | توضیح / اقدام بعدی |
| --- | --- |
| Pipeline روی GitLab Runner واقعی اجرا نشد | YAML اعتبارسنجی شد و دستورها محلی سبز شدند؛ در محیط دارای Runner، مرحله‌ی `integration/e2e` را با تصاویر Service و دسترسی شبکه بررسی کنید. |
| Deploy وابسته به KUBECONFIG است | متغیر `KUBECONFIG` (Protected/Masked) در CI/CD Variables تعریف نشده و Deploy دستی است. |
| Contract Test سطح محدود | فقط پیام `PaymentCompletedIntegrationEvent` و OpenAPI سرویس Reservation قفل شده‌اند؛ اسنپ‌شات کامل OpenAPI و Schemaهای دیگر می‌تواند در آینده اضافه شود. |
| E2E به curl و python3 نیاز دارد | در محیط CI تصویر `docker:29` این‌ها را به‌صورت پیش‌فرض ندارد و Job با `apk add` نصب می‌کند. |
| تست‌های E2E در `dotnet test` نیستند | E2E یک اسکریپت جدا و آگاهانه از Stack واقعی است تا تست‌های معمول سریع بمانند. |
| پوشش Coverage عددی محاسبه نشد | `coverlet.collector` در پروژه هست ولی حد پوشش و گزارش پوشش در Pipeline تعریف نشده است. |
| Serviceهای GitLab ممکن است کند بالا بیایند | Integration Job منتظر آماده شدن Postgres/RustFS/Elasticsearch با Retry خود تست‌ها است؛ در Runner کند ممکن است به `before_script` انتظار اضافه لازم شود. |
| تست‌های RealInfrastructure در Testcontainers Skip می‌شوند | فقط Postgres با Testcontainers بالا می‌آید؛ Redis/RustFS/Elasticsearch با متغیر محیطی یا Serviceهای Pipeline تأمین می‌شوند. |

## ۹. راهنمای شروع فاز بعد

Phase 16 — Blazor Admin در [phase-16-blazor-admin.md](phase-16-blazor-admin.md). [plan.md](plan.md) و [PROJECT_STATUS.md](../PROJECT_STATUS.md) وضعیت را نشان می‌دهند.
