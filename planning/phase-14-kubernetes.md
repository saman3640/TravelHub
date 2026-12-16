# Phase 14 — Kubernetes

**وضعیت:** ✅ کامل
**تاریخ:** 2026-12-16
**پیش‌نیاز:** Phase 13

## ۱. هدف آموزشی

Pod، Deployment، Service، Namespace، ConfigMap، Secret، Ingress، StatefulSet، PVC، Liveness/Readiness/Startup Probe، Resource Request/Limit، HPA و Helm — و مقایسه‌ی Service Discovery بومی Kubernetes با Consul.

## ۲. مسئله کسب‌وکار

Docker Compose محیط تک‌Host را بالا می‌آورد، ولی خودترمیمی، Load Balancing، مقیاس‌پذیری و Rolling Update خودکار ندارد. در Kubernetes همان Imageهای Phase 13 باید بدون تغییر کد اجرا شوند، Probeهای واقعی داشته باشند، فقط Gateway از بیرون در دسترس باشد و دیتابیس/RabbitMQ/RustFS داده‌شان را از دست ندهند. Consul هم نباید هم‌زمان با DNS بومی Kubernetes یک منبع حقیقت دوم بسازد.

## ۳. معماری و تصمیم‌ها

| تصمیم | توضیح |
| --- | --- |
| Endpointهای Probe واقعی | `/health/live` (فقط زنده بودن Process) و `/health/ready` (Check دیتابیس) به `/health` اضافه شدند. `Organization`، `Reservation` و `Wallet` با `DatabaseHealthCheck<TContext>` اتصال PostgreSQL را بررسی می‌کنند؛ `Identity` و `Gateway` دیتابیس ندارند. |
| Service Discovery | در Kubernetes از DNS و `Service` بومی استفاده شد؛ `Consul__Enabled=false` و `Gateway__ConsulEnabled=false` در ConfigMap. این تصمیم در [ADR-011](../docs/decisions/ADR-011-kubernetes-service-discovery.md) ثبت شد. |
| Gateway تنها ورودی بیرونی | `Ingress` از نوع `nginx` برای Host `travelhub.local` روی `Service` به نام `gateway`. |
| Secret بدون Git | `secret.example.yaml` فقط الگو با `change-me` است. Secret واقعی با `kubectl create secret generic ...` در Cluster ساخته می‌شود. |
| نام کامل Image برای RabbitMQ و RustFS | در manifestها `docker.io/library/rabbitmq:4-management-alpine` و `docker.io/rustfs/rustfs:latest` آمد؛ kubelet تصویر importشده در containerd را با این نام پیدا کرد و از Pull دوباره جلوگیری شد. |
| Timeout Probe | Probeهای HTTP اپلیکیشن `timeoutSeconds: 3` دارند. Probeهای RabbitMQ با `rabbitmq-diagnostics -q ping` شروع کندی داشتند؛ `timeoutSeconds: 15` و CPU Limit به ۱ هسته رسید تا Erlang زیر فشار زمان‌بندی نشود. |
| Resource و HPA | هر Container Request/Limit دارد. HPA برای `reservation` و `wallet` (CPU ۷۰٪، ۱ تا ۴ Replica) در `apps/hpa.yaml` است. |
| Helm برای لایه‌ی برنامه | زیرساخت با manifestهای `deploy/kubernetes/infrastructure/` و پنج سرویس با Chart در `deploy/helm/travelhub/` نصب شد؛ Secret جداگانه ساخته می‌شود تا رمز در Values نیاید. |

## ۴. کارهای انجام‌شده (فایل به فایل)

1. **`src/BuildingBlocks/BuildingBlocks.Web/Health/HealthEndpointExtensions.cs`** — نگاشت `/health`، `/health/live` (بدون Check) و `/health/ready` (با Checkها).
2. **`src/BuildingBlocks/BuildingBlocks.Persistence/DatabaseHealthCheck.cs`** — `IHealthCheck` برای `DbContext` که با `IServiceScopeFactory` یک Scope می‌سازد و `Database.CanConnectAsync` را صدا می‌زند؛ `BuildingBlocks.Persistence.csproj` یک `FrameworkReference` به `Microsoft.AspNetCore.App` گرفت.
3. **`Program.cs` پنج سرویس** — استفاده از `MapTravelHubHealthChecks()`؛ در Organization، Reservation و Wallet ثبت `AddCheck<DatabaseHealthCheck<...>>("database")`.
4. **`deploy/kubernetes/namespace.yaml`** — Namespace `travelhub`.
5. **`deploy/kubernetes/configmap.yaml`** — پیکربندی غیرحساس مشترک شامل Redis، RabbitMQ، Storage، Search و آدرس‌های `Gateway__StaticDestinations__<svc>__0`.
6. **`deploy/kubernetes/secret.example.yaml`** — الگوی Secret؛ شامل رمزها، Connection Stringها، کلید JWT و رمز دمو (مقادیر `change-me`).
7. **`deploy/kubernetes/infrastructure/postgres.yaml`** — ConfigMap اسکریپت ساخت دیتابیس‌ها، Service، StatefulSet با PVC 1Gi و Probeهای `pg_isready`.
8. **`deploy/kubernetes/infrastructure/rabbitmq.yaml`** — Service و StatefulSet با PVC 512Mi، Probeهای `rabbitmq-diagnostics` و Resource مناسب Erlang.
9. **`deploy/kubernetes/infrastructure/redis.yaml`** — Deployment و Service بدون Volume.
10. **`deploy/kubernetes/infrastructure/rustfs.yaml`** — PVC 1Gi، Service، Deployment با Probe HTTP روی `/minio/health/live`.
11. **`deploy/kubernetes/apps/identity.yaml`، `organization.yaml`، `reservation.yaml`، `wallet.yaml`، `gateway.yaml`** — Deployment و Service هر سرویس با `envFrom` از ConfigMap، `secretKeyRef` برای مقادیر حساس، سه Probe، Resource، `runAsNonRoot` و Security Context. `Ingress` در انتهای فایل Gateway است.
12. **`deploy/kubernetes/apps/hpa.yaml`** — دو HorizontalPodAutoscaler برای Reservation و Wallet.
13. **`deploy/kubernetes/kustomization.yaml`** — فهرست منابع برای `kubectl apply -k deploy/kubernetes` (Secret و `secret.example.yaml` عمداً خارج از آن هستند).
14. **`deploy/helm/travelhub/`** — Chart با `Chart.yaml`، `values.yaml`، `templates/_helpers.tpl`، `configmap.yaml`، `deployments.yaml`، `services.yaml`، `ingress.yaml` و `hpa.yaml`. حلقه‌ی `range` روی `.Values.services` Deployment و Service پنج سرویس را می‌سازد.
15. **`tests/IntegrationTests/TravelHub.Api.IntegrationTests/HealthEndpointTests.cs`** — بررسی ۲۰۰ و `Healthy` بودن `/health/live` و `/health/ready` برای Organization و Wallet.
16. **`docs/decisions/ADR-011-kubernetes-service-discovery.md`** و به‌روزرسانی `docs/decisions/README.md`.
17. **`docs/learning/kubernetes.md`** — مستند آموزشی Kubernetes و Helm با ارجاع به همین فایل‌ها.
18. **`docs/architecture/deployment-architecture.md`** — وضعیت پیاده‌سازی Phase 13 و 14 ثبت شد.

## ۵. دستورهای اجرا و نتیجه Build/Test

```bash
# Build و تست‌ها (همان خروجی نهایی Phase 15)
dotnet build TravelHub.sln -v q --nologo
# Build succeeded — 0 Warning, 0 Error

# Cluster محلی
kind version                 # v0.33.0 windows/amd64
kind create cluster --name travelhub
# Kubernetes v1.37.0، Node آماده بعد از ۱۴ ثانیه

# ساخت Imageها و بارگذاری در Node (روش جایگزین kind load که در این محیط کار کرد)
docker compose build
for img in postgres:17 rabbitmq:4-management-alpine redis:7-alpine rustfs/rustfs:latest \
           travelhub/gateway:local travelhub/identity:local travelhub/organization:local \
           travelhub/reservation:local travelhub/wallet:local; do
  docker save "$img" -o /tmp/img.tar
  docker exec -i travelhub-control-plane ctr -n k8s.io images import --platform linux/amd64 - < /tmp/img.tar
done

# Secret محلی (فقط برای تمرین؛ در Git نیست)
kubectl apply -f deploy/kubernetes/namespace.yaml
kubectl create secret generic travelhub-secrets -n travelhub --from-literal=...

# زیرساخت و لایه‌ی برنامه
kubectl apply -f deploy/kubernetes/infrastructure/
helm lint deploy/helm/travelhub
# 1 chart(s) linted, 0 chart(s) failed
helm template travelhub deploy/helm/travelhub > /tmp/helm-template.yaml  # ۱۴ منبع
helm upgrade --install travelhub deploy/helm/travelhub --namespace travelhub
# STATUS: deployed، REVISION: 2

# اعتبارسنجی manifestهای خام
kubectl kustomize deploy/kubernetes > /tmp/kustomize-out.yaml  # ۲۵ منبع
kubectl apply -k deploy/kubernetes --dry-run=server
# همه‌ی منابع configure/unchanged (server dry run) شدند

# بررسی Cluster
kubectl get pods -n travelhub
# gateway, identity, organization, reservation, wallet, postgres-0, rabbitmq-0, redis, rustfs
# هر ۹ Pod با READY 1/1 و STATUS Running

kubectl get hpa -n travelhub
# reservation و wallet: TARGETS cpu: <unknown>/70% (metrics-server نصب نیست)
kubectl get ingress -n travelhub
# gateway  nginx  travelhub.local  80

# دسترسی و سناریوی واقعی
kubectl port-forward -n travelhub svc/gateway 18088:8080
curl -s -o /dev/null -w "%{http_code}\n" http://localhost:18088/health/live   # 200
curl -s http://localhost:18088/health/ready                                  # Healthy (200)
TRAVELHUB_E2E_GATEWAY=http://localhost:18088 bash tests/e2e/scenarios.sh
# SCENARIO1_OK
# SCENARIO2_OK
```

## ۶. کامیت‌ها

| کامیت | توضیح |
| --- | --- |
| `7839c0e feat(health): add live and ready probes for Kubernetes` | سه Endpoint سلامت، `DatabaseHealthCheck<TContext>`، ثبت Check در سه API و تست Health |
| `ac80d2d feat(k8s): add Kubernetes manifests for TravelHub` | Manifestهای Namespace، ConfigMap، Secret نمونه، زیرساخت، پنج سرویس، Ingress، HPA و Kustomization |
| `7e0aaef feat(helm): add TravelHub Helm chart` | Chart با Values و Templateها برای پنج سرویس، ConfigMap، Ingress و HPA |
| `docs(phase-14): add Kubernetes ADR, guide and phase report` | ADR-011، `docs/learning/kubernetes.md`، به‌روزرسانی مستندات معماری، گزارش این فاز و فایل‌های وضعیت |

## ۷. مستندات تولیدشده

- `docs/learning/kubernetes.md` — آموزش Pod/Deployment/Service/ConfigMap/Secret/StatefulSet/PVC/Probe/HPA/Ingress/Helm و دستورهای واقعی
- `docs/decisions/ADR-011-kubernetes-service-discovery.md` — چرا DNS بومی Kubernetes به‌جای Consul
- `planning/phase-14-kubernetes.md` — همین گزارش

## ۸. کارهای باقی‌مانده / بدهی فنی

| بدهی | توضیح / اقدام بعدی |
| --- | --- |
| metrics-server در kind نصب نیست | HPA فعلاً `<unknown>/70%` نشان می‌دهد. با `kubectl apply -f https://github.com/kubernetes-sigs/metrics-server/releases/latest/download/components.yaml` فعال می‌شود؛ در محیط واقعی از قبل نصب است. |
| Ingress Controller نصب نیست | منبع `Ingress` ساخته و اعتبارسنجی شد، ولی چون ingress-nginx در kind نبود، تست واقعی از بیرون با `kubectl port-forward` روی Service انجام شد. |
| `kind load docker-image` در Docker Desktop 29 خطا داد | با BuildKit attestation، `ctr images import` با «content digest not found» شکست خورد؛ راه جایگزین `docker save` + `ctr images import --platform linux/amd64` در مستند و این گزارش ثبت شد. |
| نام کامل Image برای RabbitMQ/RustFS | kubelet با نام کوتاه آن‌ها Image را پیدا نکرد و دوباره Pull می‌کرد؛ نام کامل `docker.io/...` در manifestها گذاشته شد. |
| RabbitMQ Probe و Resource | `rabbitmq-diagnostics -q ping` در CPU محدود کند بود؛ `timeoutSeconds: 15` و CPU Limit یک هسته شد. در تولید از `tcpSocket`/HTTP Health Check یا Operator استفاده شود. |
| Secret فقط Base64 است | برای تولید به Encryption at Rest و Secret Store (Vault/External Secrets) نیاز است. |
| چند Replica و Migration | `Database:MigrateOnStartup=true` در Kubernetes با چند Replica هم‌زمان می‌تواند رقابت Migration بسازد؛ در تولید Migration به Job/InitContainer منتقل شود. |
| StatefulSet تک‌نمونه | PostgreSQL، RabbitMQ و RustFS برای آموزش تک‌نمونه‌اند؛ HA و Backup با Operator/سرویس مدیریت‌شده انجام می‌شود. |
| NetworkPolicy و Observability در K8s | NetworkPolicy و Elasticsearch/Kibana/Tempo/Prometheus/Grafana در Kubernetes مستقر نشدند؛ Scope این فاز نبود. |
| ConfigMap با `envFrom` | همه‌ی کلیدهای غیرحساس به همه‌ی Podها می‌رود؛ در صورت گسترش می‌توان به `configMapKeyRef` دقیق تغییر داد. |
| Podهای Terminating قدیمی | بعد از Force Delete در kind، Podهای قدیمی rustfs/wallet/reservation مدتی در وضعیت Terminating ماندند؛ Podهای جدید Running و Ready هستند. |

## ۹. راهنمای شروع فاز بعد

Phase 15 (Testing & CI/CD) در [phase-15-testing-cicd.md](phase-15-testing-cicd.md) کامل شد؛ قدم بعدی Phase 16 — Blazor Admin است. [plan.md](plan.md) و [PROJECT_STATUS.md](../PROJECT_STATUS.md) وضعیت را نشان می‌دهند.
