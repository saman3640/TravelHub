# CI/CD

## ۱. چرا CI/CD؟

هر Commit باید به‌صورت خودکار از این مراحل عبور کند: Restore، Build، Unit Test، Integration Test، Architecture Test، Contract Test، E2E، ساخت Image، انتشار Image و استقرار. اگر مرحله‌ای شکست بخورد، تغییر وارد شاخه‌ی اصلی نمی‌شود. این همان قانون «Build سبز + تست سبز» در `planning/plan.md` است که از حالت دستی به حالت خودکار می‌رود.

## ۲. Pipeline پروژه (`.gitlab-ci.yml`)

فازها به ترتیب:

```text
restore → build → unit → architecture/integration/contract → e2e → docker → publish → deploy
```

| Job | تصویر/سرویس | کار |
| --- | --- | --- |
| `restore` | `mcr.microsoft.com/dotnet/sdk:10.0` | `dotnet restore` و کش پکیج‌های NuGet با کلید `Directory.Packages.props` |
| `build` | همان | `dotnet build -warnaserror`؛ خروجی `bin/` به‌عنوان Artifact برای Jobهای بعد |
| `unit` | همان | حلقه روی همه‌ی `tests/UnitTests/*/*.csproj` با `--no-build` |
| `architecture` | همان | `Architecture.UnitTests` جداگانه |
| `integration` | SDK + Serviceهای `postgres:17`، `redis:7-alpine`، `rustfs/rustfs:latest`، `elasticsearch:8.17.0` | تست‌های یکپارچه روی سرویس‌های واقعی با متغیرهای `TRAVELHUB_TEST_*` |
| `contract` | SDK + `postgres:17` | تست‌های Contract با فیلتر `FullyQualifiedName~ContractTests` |
| `e2e` | `docker:29` + `docker:29-dind` | `docker compose up -d --build`، اجرای `tests/e2e/scenarios.sh`، سپس `docker compose down -v` |
| `docker` | Docker-in-Docker | `docker compose build` برای پنج سرویس |
| `publish` | Docker-in-Docker | فقط `main` و وقتی `CI_REGISTRY` تنظیم است: Tag با `CI_COMMIT_SHORT_SHA` و Push به Registry |
| `deploy` | `alpine/k8s` | فقط `main` و **manual**: `kubectl apply -k deploy/kubernetes` و `helm upgrade --install` |

نکته‌های مهم:

- **Serviceهای GitLab CI** مثل Containerهای کنار Job اجرا می‌شوند و با Alias (`postgres`، `redis`، `rustfs`، `elasticsearch`) در دسترس‌اند. Connection Stringها در `variables:` Job هستند، نه در کد.
- **Docker-in-Docker** برای Build و E2E لازم است؛ `DOCKER_TLS_CERTDIR=/certs` و `DOCKER_HOST=tcp://docker:2376` تنظیم شده‌اند.
- **Deploy دستی** است چون Cluster واقعی مقصد در این مخزن تعریف نشده؛ در محیط واقعی `KUBECONFIG` یا `KUBE_CONFIG` را در CI/CD Variables (Protected/Masked) می‌گذارند.
- **هیچ Secretی در فایل Pipeline نیست**؛ فقط نام متغیرها آمده است (`CI_REGISTRY_PASSWORD`، `KUBECONFIG` و ...).
- کش NuGet با `key.files: Directory.Packages.props` باطل می‌شود؛ با تغییر نسخه‌ی پکیج، کش قدیمی استفاده نمی‌شود.

## ۳. اجرای محلی همان مراحل

چون Pipeline GitLab روی این ماشین GitLab Runner ندارد، همان دستورها را می‌توان محلی اجرا کرد:

```bash
dotnet restore TravelHub.sln
dotnet build TravelHub.sln --no-restore --nologo -v q -warnaserror

for project in tests/UnitTests/*/*.csproj; do
  dotnet test "$project" --no-build --nologo -v q
done

TRAVELHUB_TEST_DB="Host=127.0.0.1;Port=55433;Database=travelhub_test;Username=travelhub;Password=travelhub" \
TRAVELHUB_TEST_REDIS="localhost:6379" \
TRAVELHUB_TEST_MINIO="localhost:9000" \
TRAVELHUB_TEST_ELASTICSEARCH="http://localhost:9200" \
dotnet test tests/IntegrationTests/TravelHub.Api.IntegrationTests/TravelHub.Api.IntegrationTests.csproj --no-build --nologo -v q

TRAVELHUB_E2E_GATEWAY=http://localhost:18088 bash tests/e2e/scenarios.sh
```

## ۴. مقایسه با GitHub Actions

این مخزن روی GitHub نگهداری می‌شود و Pipeline اصلی طبق برنامه‌ی فاز به‌صورت GitLab CI نوشته شده است. اگر بخواهیم همین مراحل را روی GitHub Actions اجرا کنیم، نگاشت مفاهیم چنین است:

| GitLab CI | GitHub Actions |
| --- | --- |
| `stages:` | Jobها و `needs:` |
| `image:` | `runs-on: ubuntu-latest` + `actions/setup-dotnet` |
| `services:` | `services:` در سطح Job (با `ports` و `options`) |
| `cache:` | `actions/cache` با کلید `Directory.Packages.props` |
| `artifacts:` | `actions/upload-artifact` و `download-artifact` |
| `rules: if:` | `if:` در Job |
| `when: manual` | `workflow_dispatch` یا Environment Protection |
| `CI_REGISTRY_*` | `secrets.*` و `ghcr.io` |

نمونه‌ی معادل برای Job تست (فقط برای مقایسه، در مخزن اضافه نشده):

```yaml
name: ci
on: [push, pull_request]
jobs:
  test:
    runs-on: ubuntu-latest
    services:
      postgres:
        image: postgres:17
        env:
          POSTGRES_USER: travelhub
          POSTGRES_PASSWORD: travelhub
          POSTGRES_DB: travelhub_test
        ports: ["5432:5432"]
        options: >-
          --health-cmd "pg_isready -U travelhub"
          --health-interval 5s --health-timeout 3s --health-retries 20
    steps:
      - uses: actions/checkout@v4
      - uses: actions/setup-dotnet@v4
        with:
          dotnet-version: "10.0.x"
      - run: dotnet build TravelHub.sln -warnaserror
      - run: dotnet test TravelHub.sln --no-build
        env:
          TRAVELHUB_TEST_DB: "Host=localhost;Port=5432;Database=travelhub_test;Username=travelhub;Password=travelhub"
```

تفاوت‌های عملی: GitHub Actions سرویس‌ها را با Port روی Host در دسترس می‌گذارد و `needs:` وابستگی Jobها را واضح‌تر می‌کند؛ GitLab CI با `services:` و Alias شبکه‌ی داخلی می‌سازد و Manual Job برای Deploy راحت‌تر است.

## ۵. تمرین

1. یک تست را عمداً بشکن و ببین کدام Job شکست می‌خورد.
2. `README` یا `docs` را تغییر بده و ببین Pipeline چطور فقط Jobهای لازم را اجرا می‌کند (اگر `rules: changes` اضافه کنی).
3. در `deploy` مقدار `CI_COMMIT_SHORT_SHA` را با `latest` عوض کن و درباره‌ی مزایای Tag با SHA و Rollback با Tag قبلی فکر کن.
4. یک GitLab Runner محلی نصب کن و `.gitlab-ci.yml` را با Executor داکر اجرا کن.
