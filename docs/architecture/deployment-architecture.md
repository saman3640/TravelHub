# معماری استقرار

> وضعیت: پیاده‌سازی‌شده. Compose در Phase 13 و Kubernetes/Helm در Phase 14 ساخته شد.

## ۱. مسیر تکامل

```text
Phase 0-12: اجرای محلی با dotnet run + Container فقط برای زیرساخت
Phase 13:   همه سرویس‌ها در Docker Compose (Dockerfile چندمرحله‌ای، Health Check)
Phase 14:   همان Imageها در Kubernetes + Helm
```

تصمیم: هر سرویس از روز اول باید بدون Docker هم اجرا شود (برای Debug سریع)، و از Phase 13 همان سرویس داخل Container بالا بیاید. تفاوت محیط فقط از طریق Configuration است، نه تغییر کد.

## ۲. توپولوژی Compose (هدف Phase 13)

```text
[client] ──► gateway:8080 ──► identity / organization / reservation / wallet / payment / notification
                                   │
        ┌──────────────────────────┼─────────────────────────┐
        ▼                          ▼                         ▼
   postgres:5432              rabbitmq:5672            redis:6379
   (۶ دیتابیس)                (management:15672)       minio:9000/9001
        │                          │                         │
        └──────────────┬───────────┴──────────┬──────────────┘
                       ▼                      ▼
              otel-collector:4317      elasticsearch:9200 ──► kibana:5601
                       │                      ▲
                       ├──► prometheus:9090 ──┘
                       └──► tempo/jaeger
                       ▼
                   grafana:3000
              consul:8500 (Service Discovery)
```

سرویس‌های سنگین (Elasticsearch، Kibana، Prometheus، Grafana) با Docker Compose **Profile** جدا می‌شوند:

```bash
docker compose --profile core up -d            # حداقل برای توسعه
docker compose --profile observability up -d   # ELK + Grafana
docker compose --profile full up -d            # همه
```

## ۳. Dockerfile استاندارد هر سرویس

- مرحله `build`: SDK 10، `dotnet restore` با Cache Layer، `dotnet publish -c Release`.
- مرحله `final`: `aspnet:10.0` (نه SDK)، user غیر root، `EXPOSE` فقط پورت لازم.
- `HEALTHCHECK` روی `/health/live`.
- `Directory.Packages.props` و `.csproj` قبل از کد کپی می‌شوند تا Layer Cache کار کند.

## ۴. Configuration

| کلید نمونه | محیط |
| --- | --- |
| `ConnectionStrings__OrganizationDb` | محلی / Compose / K8s |
| `RabbitMq__Host`، `RabbitMq__VirtualHost` | همان |
| `Redis__Configuration` | همان |
| `Minio__Endpoint`، `Minio__AccessKey` (Secret) | همان |
| `Oidc__Authority`، `Oidc__Audience` | همان |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | همان |

قاعده: هیچ آدرس یا رمزی در `appsettings.json` مخصوص محیط Production نیست. فقط مقدار توسعه در `appsettings.Development.json`.

## ۵. Kubernetes (هدف Phase 14)

| منبع | استفاده |
| --- | --- |
| `Namespace` | `travelhub` |
| `Deployment` | هر سرویس، ۲ Replica برای مسیرهای بحرانی (Reservation، Wallet) |
| `Service` | ClusterIP داخلی |
| `Ingress` | فقط Gateway از بیرون |
| `ConfigMap` | پیکربندی غیرحساس |
| `Secret` | رمز دیتابیس، کلید JWT |
| `StatefulSet` | PostgreSQL و RabbitMQ در محیط آموزشی (در Production از Operator یا سرویس مدیریت‌شده استفاده می‌شود) |
| `PVC` | داده PostgreSQL و MinIO |
| `Probe` | Liveness `/health/live`، Readiness `/health/ready` |
| `HPA` | بر اساس CPU و (در صورت امکان) صف RabbitMQ |

**Service Discovery:** در Kubernetes از DNS داخلی و `Service` استفاده می‌شود؛ Consul در آن محیط لازم نیست. Consul فقط در Compose برای آموزش Service Discovery به‌کار می‌رود. استفاده هم‌زمان هر دو در یک محیط = دو منبع حقیقت، و ممنوع است.

## ۶. Health Check

| Endpoint | چه چیزی را بررسی می‌کند | استفاده |
| --- | --- | --- |
| `/health/live` | فقط Process زنده است | Liveness |
| `/health/ready` | دیتابیس و Broker قابل دسترس | Readiness |
| `/health/startup` | Migration و Warmup تمام شد | Startup |

قاعده: Probe نباید سرویس وابسته را به‌صورت Cascading از کار بیندازد. Readiness اگر Redis نبود، **fail نمی‌شود** (Cache اختیاری).

## ۷. استقرار و انتشار

1. Build Image با Tag = `git sha` + `latest`.
2. Push به Registry (در آموزش: Registry محلی).
3. `docker compose pull && up -d` یا `helm upgrade --install`.
4. بررسی Health و Smoke Test سناریو 1.
5. Rollback با Image Tag قبلی (نه با `git revert`).

## ۸. وضعیت پیاده‌سازی

- **Phase 13 (انجام شد):** `deploy/docker/Dockerfile` مشترک، `docker-compose.yml` با ۱۳ سرویس و Profile `observability`، مستند [Docker](../learning/docker.md) و [Runbook](../operations/runbook.md).
- **Phase 14 (انجام شد):** Manifestها در `deploy/kubernetes/`، Chart در `deploy/helm/travelhub/`، پایان‌های `/health/live` و `/health/ready`، HPA برای Reservation و Wallet، و تصمیم Service Discovery در [ADR-011](../decisions/ADR-011-kubernetes-service-discovery.md). مستند [Kubernetes](../learning/kubernetes.md).
- **CI/CD (Phase 15):** `.gitlab-ci.yml` با مراحل Restore تا Deploy؛ مستند [CI/CD](../learning/cicd.md).
