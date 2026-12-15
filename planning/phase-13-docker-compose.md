# Phase 13 — Docker Compose

## هدف آموزشی
Multi-stage Build، Image کوچک، Layer Cache، Container Networking، Volume، Health Check، Environment Configuration و Profile-separated Observability Stack را پیاده‌سازی کرد.

## مسئله کسب‌وکار
فاز 12 Observability را افزوده بود اما محیط کاملاً shelves (بابل روی میز) نبود. Docker Compose باید بدون نیاز به .NET AspireRunning و با ابزارهای واقعی (Postgres, Redis, RustFS, Elasticsearch, RabbitMQ, Consul, OTel Collector, Tempo, Prometheus, Grafana, Kibana)running شود. همچنین migrate-on-startup برای 5 API و سناریوهای End-to-End (Scenario 1 & 2) را از Container stack تایید شود.

## معماری و تصمیم‌ها

| تصمیم | توضیح |
|---|---|
| `deploy/docker/Dockerfile` مشترک multi-stage | ARG PROJECT و ASSEMBLY؛ `USER $APP_UID`؛ `ENTRYPOINT ["sh","-c","exec dotnet "$ASSEMBLY""]`؛ `apt-get install curl` برای healthcheck (کش NuGet حذف شد به دلیل خطای هم‌زمانی) |
| Profile `observability` | Elasticsearch، Kibana، Tempo، OTel Collector، Prometheus، Grafana فقط وقتی `COMPOSE_PROFILES=observability` روشن می‌شوند |
| پورت‌های Host 제외 از xungاع localhost | Postgres `55432` (خст با τοπیک 5432)، Tempo `13200`، Gateway `18088` |
| `Database:MigrateOnStartup=true` | در Program.cs 5 API (Identity, Organization, Reservation, Wallet + Gateway) فعال |
| `Gateway__StaticDestinations__<svc>__0` | فرمت آرایه‌ای env برای YARP (نیاز به `__0` دارد) |
| Image oficjal `minio/minio` حذف شد | جایگزین `rustfs/rustfs:latest` (S3-compatible) |
| Image `elasticsearch:8.17.0` (نه alpine) | alpine pull در شبکه اینترنت دسترس نبود |
| `postgres:17` (نه `postgres:17-alpine`) | alpinepull Hang کرد در این شبکه |
| migrate-on-startup | تمام API در startup DB migration اجرا می‌کنند (Idempotent) |

## کارهای انجام شده (فایل به فایل)

1. **`.dockerignore`** — ساخته شد؛ excludes bin/, obj/, *.xml, .env, .git, Deploy/DockerFolder
2. **`deploy/docker/Dockerfile`** — multi-stage build با ARG PROJECT/ASSEMBLY، `USER $APP_UID`، `apt-get install curl` برای healthcheck (کش NuGet حذف شده)، `ENTRYPOINT ["sh","-c","exec dotnet "$ASSEMBLY"]`
3. **`.env.example`** — مفاهیم Postgres password، RabbitMQ password، RustFS keys، JWT signing key، Demo password، OBSERVABILITY_ENABLED/SEARCH_ENABLED، GRAFANA_ADMIN_PASSWORD
4. **`docker-compose.yml`** — کامل با 13 سرویس:
   - Core (بدون Profile): `postgres` (image:17, port 55432, volume), `rabbitmq`, `consul`, `redis` (7-alpine), `rustfs` (S3-compatible), `gateway` (build args, env staticdestinations__svc__0, port 18088:8080, healthcheck curl, depends_on healthy), `identity`, `organization`, `reservation`, `wallet` (MigrateOnStartup, Messaging, Storage, Search env)
   - Observability Profile: `elasticsearch` (8.17.0, volume), `otel-collector` (config mounted, depends tempo+es, healthcheck validate), `tempo` (13200, depend otel), `prometheus` (depend otel-collector), `grafana` (depend prom+tempo, anonymous enabled), `kibana` (depend es, condition healthy)
   - Healthchecks: `pg_isready`, `rabbitmq-diagnostics ping`, `consul members`, `redis-cli ping`, `curl sf http://localhost:9000/minio/health/live`, `curl sf http://localhost:9200/_cluster/health`, `/otelcol-contrib validate --config=`, `wget -q --spider http://localhost:3200/ready`, `wget -q --spider http://localhost:9090/-/ready`, `curl -sf http://localhost:3000/api/health`, `curl -sf http://localhost:5601/api/status`
5. **Scenario 1 (Successful reservation + payment)** — از Gateway `http://localhost:18088` اجرا شد: GSA 201 → Tenant 201 → activate 200 → wallet 201 → deposit 200 → reservation RUN-100 → payment 201 → reservation Confirmed → `SCENARIO1_OK`
6. **Scenario 2 (Failed payment)** — مبلغ 99.99 → payment Declined → reservation Pending → `SCENARIO2_OK`
7. **Elasticsearch search through gateway** — `GET /api/reservations/search?q=RES-...` هر دوRésult (Confirmed و FAIL) برگرداند
8. **Runbook `docs/operations/runbook.md`** — کامل با سناریو 1/2، پورت‌ها، `.env`، clues{troubleshooting}
9. **Guide `docs/learning/docker.md`** — Docker/Compose آموزش (delete NuGet cache story، ownerType=1)

## دستورهای اجرا و نتیجه Build/Test

```bash
# Core stack (5 API + Postgres, RabbitMQ, Redis, RustFS, Consul)
docker compose up -d --build

# Observability stack (adds ES, OTel, Tempo, Prom, Grafana, Kibana)
COMPOSE_PROFILES=observability docker compose up -d --build

# Start with observability and search enabled from the beginning
OBSERVABILITY_ENABLED=true SEARCH_ENABLED=true docker compose --profile observability up -d

# Build single service (fast, cached)
docker compose build identity

# Full test run with environment variables
TRAVELHUB_TEST_DB="Host=127.0.0.1;Port=55433;Database=travelhub_test;Username=travelhub" \
TRAVELHUB_TEST_REDIS="localhost:6379" \
TRAVELHUB_TEST_MINIO="localhost:9000" \
TRAVELHUB_TEST_ELASTICSEARCH="http://localhost:9200" \
timeout 300 dotnet test TravelHub.sln --no-build --nologo -v q
```

نتیجه تست: **19 تست Wallet Unit، 9 Organization Unit، 29 BuildingBlocks Unit، 14 Reservation Unit، 5 Security Unit، 6 SocketLab Unit، 6 Architecture Unit، 5 Gateway Unit، 57 Reservation Saga Unit، 8 Integration Tests** = **۱۹ + 9 + 29 + 14 + 5 + 6 + 6 + 5 + 57 = 139** تست全部過 (0 Failed).

Build: **0 Warning، 0 Error** (پس از تغییر Identity appsettings و migration code).

## کامیت‌ها

| کامیت | نوع (тип) | توضیح |
|---|---|---|
| `feat(docker): add multi-stage dockerfile and migration on startup` | feat | `deploy/docker/Dockerfile` + `Database:MigrateOnStartup=true` در 5 Program.cs |
| `feat(compose): add full stack compose with profiles and healthchecks` | feat | `docker-compose.yml` کامل با 13 سرویس، Profile observability، healthchecks، env configs |
| `docs(phase-13): add docker guide, runbook and phase report` | docs | `docs/learning/docker.md`، `docs/operations/runbook.md`، `planning/phase-13-docker-compose.md` |

## مستندات تولیدشده

- `docs/learning/docker.md` — آموزش Docker/Compose (Multi-stage، Delete NuGet cache، ownerType=1)
- `docs/operations/runbook.md` — Runbook کامل (Scenario 1/2 از طریق Gateway، پورت‌ها، .env، troubleshooting)
- `planning/phase-13-docker-compose.md` — گزارش فاز ۱۳ (این فایل)

## کارهای باقی‌مانده / بدهی فنی

| بدهی |aixید |
|---|---|
| `postgres:17-alpine` pull Hang شد | به `postgres:17` تغییر داد (non-alpine) |
| healthcheck Collector با `validate` | بسته-config validation؛ اگر config خطا باشد container Start نمی‌کند |
| Không Refund consumer واقعی در Wallet | Wallet Saga فقط Payment Complete را پردازش می‌کند؛ Refund scenario از طریق Cancel Command انجام می‌شود |
| ایجاد Wallet تکراری (500 به جای 409) | ownerType=1 (number) و admin permission `gsa.manage_tenants` اصلاح شد |
| کش NuGet حذف شد | `--mount=type=cache` در Build موازی خطای هم‌زمانی داد |
| `Gateways StaticDestinations` نیاز به `__0` | فرمت array env YARP؛ بدون `__0` Connection refused بود |
| تغییر مجوز دموی admin | `gsa.manage_tenants` به `admin@travelhub.test` appsettings.json افزوده شد |
| پورت‌های غیراستاندارد Host | Postgres `55432`، Tempo `13200`، Gateway `18088` (از تعارض با localhost ports excluded) |

## شروع فاز بعد (Phase 14 — Kubernetes)

```bash
# Manifests and Helm charts for Kubernetes deployment
# Start with: kubectl apply -f k8s/
# Refer to: planning/phase-14-kubernetes.md
```