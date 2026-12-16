# Kubernetes

## ۱. چرا Kubernetes؟

در Docker Compose، Containerها روی یک Host کنار هم هستند. اگر یک Container خطا کند، Compose آن را دوباره بالا می‌آورد ولی جای آن را تغییر نمی‌دهد و Load Balancing بین چند نمونه را خودش انجام نمی‌دهد. Kubernetes این کارها را انجام می‌دهد:

- **خودترمیمی**: Pod خراب را دوباره می‌سازد.
- **مقیاس‌پذیری**: تعداد Replicaها را با HPA تغییر می‌دهد.
- **Service Discovery و Load Balancing**: هر سرویس یک نام DNS و IP پایدار دارد.
- **به‌روزرسانی تدریجی**: Rolling Update با Readiness Probe.
- **پیکربندی جدا از کد**: ConfigMap و Secret.

همان Imageهای Phase 13 (`travelhub/identity:local` و ...) در Kubernetes اجرا می‌شوند؛ فقط Configuration و پیکربندی استقرار عوض می‌شود.

## ۲. Pod، Deployment و ReplicaSet

- **Pod** کوچک‌ترین واحد اجراست: یک Container (در این پروژه) با Volume و Network خودش.
- **Deployment** می‌گوید چند Pod از یک Image باید باشند؛ ReplicaSet و Rolling Update را مدیریت می‌کند.
- فایل‌های `deploy/kubernetes/apps/*.yaml` برای پنج سرویس (Identity، Organization، Reservation، Wallet، Gateway) هر کدام یک Deployment و یک Service دارند.

```bash
kubectl get deployments -n travelhub
kubectl get pods -n travelhub
kubectl describe pod -n travelhub -l app.kubernetes.io/name=gateway
```

## ۳. Service و Service Discovery

در Compose سرویس‌ها با نام سرویس به هم وصل می‌شوند (`wallet:8080`). در Kubernetes هم همین‌طور است، ولی با یک تفاوت مهم: یک `Service` پایدار روی Podهایی که Label درست دارند و **آماده (Ready)** هستند قرار می‌گیرد و DNS名前 `wallet` را به آن می‌دهد.

`deploy/kubernetes/apps/wallet.yaml`:

```yaml
apiVersion: v1
kind: Service
metadata:
  name: wallet
spec:
  selector:
    app.kubernetes.io/name: wallet
  ports:
    - port: 8080
      targetPort: 8080
```

Gateway با `Gateway__StaticDestinations__wallet__0 = http://wallet:8080` این نام را می‌شناسد. Consul در Kubernetes خاموش است؛ مقایسه‌ی این تصمیم در [ADR-011](../decisions/ADR-011-kubernetes-service-discovery.md) آمده است.

## ۴. Namespace، ConfigMap و Secret

- **Namespace** `travelhub`: همه‌ی منابع پروژه در این فضای نام جدا هستند.
- **ConfigMap** `travelhub-config` (`deploy/kubernetes/configmap.yaml`): مقادیر غیرحساس مانند `Redis__ConnectionString=redis:6379`، `Messaging__Transport=RabbitMq` و آدرس‌های Gateway. همه‌ی Podها با `envFrom` آن را می‌خوانند.
- **Secret** `travelhub-secrets`: رمز Postgres، RabbitMQ، کلیدهای S3، کلید امضای JWT، Connection Stringها و رمز دمو. فایل `deploy/kubernetes/secret.example.yaml` فقط الگو با مقدارهای `change-me` است؛ **هیچ Secret واقعی در Git نیست**. Secret واقعی با `kubectl create secret generic ...` در Cluster ساخته می‌شود.

.env در Compose همین نقش را داشت. در Kubernetes:
- ConfigMap = فایل `.env` غیرحساس
- Secret = مقادیر حساس (Base64 نیست رمزنگاری؛ برای تولید به Encryption at Rest و Secret Store نیاز است)

## ۵. StatefulSet و PVC برای زیرساخت

پنج سرویس برنامه stateless هستند، ولی سه سرویس داده دارند:

| منبع | فایل | توضیح |
| --- | --- | --- |
| PostgreSQL | `deploy/kubernetes/infrastructure/postgres.yaml` | StatefulSet با PVC 1Gi، ConfigMap اسکریپت ساخت سه دیتابیس |
| RabbitMQ | `deploy/kubernetes/infrastructure/rabbitmq.yaml` | StatefulSet با PVC 512Mi |
| RustFS | `deploy/kubernetes/infrastructure/rustfs.yaml` | Deployment + PVC 1Gi |
| Redis | `deploy/kubernetes/infrastructure/redis.yaml` | Deployment بدون Volume (Cache است) |

StatefulSet برای Pod یک نام پایدار (`postgres-0`) و Volume اختصاصی می‌سازد. Volumeها با `volumeClaimTemplates` تعریف شده‌اند و در kind با StorageClass پیش‌فرض (`standard`) ساخته می‌شوند.

## ۶. Probeها: Liveness، Readiness، Startup

برای هر Container سه Probe تعریف شده است:

| Probe | Endpoint | کار |
| --- | --- | --- |
| Startup | `/health/live` | فرصت کافی برای شروع و Migration می‌دهد؛ تا موفق نشود Liveness اجرا نمی‌شود |
| Liveness | `/health/live` | اگر شکست بخورد، Kubernetes Pod را ری‌استارت می‌کند |
| Readiness | `/health/ready` | اگر شکست بخورد، Pod از Endpointهای Service حذف می‌شود ولی ری‌استارت نمی‌شود |

Endpointها در `src/BuildingBlocks/BuildingBlocks.Web/Health/HealthEndpointExtensions.cs` ثبت شده‌اند:
- `/health` — همه‌ی Checkها (برای Compose و Consul)
- `/health/live` — هیچ Checkی اجرا نمی‌شود؛ فقط Process باید زنده باشد
- `/health/ready` — Checkهای ثبت‌شده اجرا می‌شوند

در Organization، Reservation و Wallet یک Check دیتابیس ثبت شده است:

```csharp
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck<WalletDbContext>>("database");
```

`DatabaseHealthCheck<TContext>` (`src/BuildingBlocks/BuildingBlocks.Persistence/DatabaseHealthCheck.cs`) یک Scope می‌سازد و `Database.CanConnectAsync` را صدا می‌زند. Identity و Gateway دیتابیس ندارند، پس Readiness آن‌ها فقط زنده بودن Process را نشان می‌دهد.

اگر Redis یا Broker قطع باشد، Readiness سرویس‌ها به‌خاطر دیتابیس سالم می‌ماند؛ این تصمیم آگاهانه است تا خطای یک وابستگی اختیاری کل سرویس را از دسترس خارج نکند (الگوی Cascading Failure).

## ۷. Resource Request/Limit و HPA

هر Container این مقادیر را دارد:

```yaml
resources:
  requests:
    cpu: 100m
    memory: 128Mi
  limits:
    cpu: 500m
    memory: 512Mi
```

- **Request** مبنای زمان‌بندی (Scheduling) است.
- **Limit** سقف مصرف است؛ برای CPU محدودیت زمانی (Throttling) و برای Memory کشتن Pod (OOMKilled) می‌شود.

`deploy/kubernetes/apps/hpa.yaml` برای Reservation و Wallet دو `HorizontalPodAutoscaler` با هدف ۷۰٪ CPU و بازه‌ی ۱ تا ۴ Replica دارد. HPA به **metrics-server** نیاز دارد؛ در kind به‌صورت پیش‌فرض نصب نیست:

```bash
kubectl apply -f https://github.com/kubernetes-sigs/metrics-server/releases/latest/download/components.yaml
kubectl get hpa -n travelhub
```

## ۸. Ingress و دسترسی از بیرون

فقط Gateway باید از بیرون در دسترس باشد:

- `apps/gateway.yaml` شامل `Ingress` با `ingressClassName: nginx` و Host `travelhub.local` است.
- Ingress به Ingress Controller نیاز دارد (مثلاً ingress-nginx). در kind بدون Controller می‌توان با Port Forward تست کرد:

```bash
kubectl port-forward -n travelhub svc/gateway 18088:8080
curl -s http://localhost:18088/health
```

## ۹. Helm Chart

فایل‌های خام Kubernetes در `deploy/kubernetes/` برای یادگیری و کنترل کامل هستند. برای نصب تکرارپذیر لایه‌ی برنامه، یک Chart در `deploy/helm/travelhub/` هست:

```bash
helm lint deploy/helm/travelhub
helm template travelhub deploy/helm/travelhub >/tmp/travelhub.yaml
helm upgrade --install travelhub deploy/helm/travelhub --namespace travelhub
```

- `values.yaml`: آدرس Imageها، تعداد Replica، مقادیر ConfigMap و هدف‌های HPA.
- `templates/deployments.yaml` و `templates/services.yaml`: یک حلقه روی `.Values.services`؛ برای اضافه کردن سرویس جدید فقط `values.yaml` عوض می‌شود.
- `templates/configmap.yaml`: ConfigMap را از `.Values.config` می‌سازد.
- `templates/hpa.yaml` و `templates/ingress.yaml`: منابع اختیاری.
- Secret در Chart ساخته نمی‌شود؛ همان Secret جداگانه ساخته می‌شود تا رمز در Values نیاید.

`deploy/kubernetes/secret.example.yaml` نقشه‌ی کلیدها را نشان می‌دهد.

## ۱۰. اجرای کامل روی kind

پیش‌نیاز: Docker Desktop (یا Docker Engine)، `kind`، `kubectl`، `helm`.

```bash
# ۱) ساخت Cluster محلی
kind create cluster --name travelhub

# ۲) ساخت Imageهای Phase 13 (اگر قبلاً ساخته نشده‌اند)
docker compose build

# ۳) بارگذاری Imageها در Nodeهای kind
# اگر kind load docker-image در محیط شما کار کرد، همان کافی است. در این محیط Docker Desktop 29
# با BuildKit attestation، دستور kind load با خطای «content digest ... not found» شکست خورد.
# روش جایگزین زیر در همین پروژه واقعاً کار کرد (import فقط برای linux/amd64):
for img in postgres:17 rabbitmq:4-management-alpine redis:7-alpine rustfs/rustfs:latest \
           travelhub/gateway:local travelhub/identity:local travelhub/organization:local \
           travelhub/reservation:local travelhub/wallet:local; do
  docker save "$img" -o /tmp/img.tar
  docker exec -i travelhub-control-plane ctr -n k8s.io images import --platform linux/amd64 - < /tmp/img.tar
done

# ۴) Namespace، Secret و زیرساخت
kubectl apply -f deploy/kubernetes/namespace.yaml
kubectl create secret generic travelhub-secrets -n travelhub \
  --from-literal=POSTGRES_PASSWORD='travelhub' \
  --from-literal=RABBITMQ_PASSWORD='travelhub' \
  --from-literal=RUSTFS_ACCESS_KEY='travelhub' \
  --from-literal=RUSTFS_SECRET_KEY='travelhub-secret' \
  --from-literal=Authentication__SigningKey='dev-only-signing-key-change-me-0123456789abcdef' \
  --from-literal=Identity__DemoPassword='TravelHub!2026' \
  --from-literal=ConnectionStrings__Organization='Host=postgres;Port=5432;Database=travelhub_organization;Username=travelhub;Password=travelhub' \
  --from-literal=ConnectionStrings__Reservation='Host=postgres;Port=5432;Database=travelhub_reservation;Username=travelhub;Password=travelhub' \
  --from-literal=ConnectionStrings__Wallet='Host=postgres;Port=5432;Database=travelhub_wallet;Username=travelhub;Password=travelhub'

kubectl apply -f deploy/kubernetes/infrastructure/
# نکته: در manifestهای RabbitMQ و RustFS نام کامل Image آمد (docker.io/library/rabbitmq:4-management-alpine
# و docker.io/rustfs/rustfs:latest) تا kubelet تصویر importشده را با همان نام پیدا کند.

# ۵) لایه‌ی برنامه با Helm
helm upgrade --install travelhub deploy/helm/travelhub --namespace travelhub

# ۶) بررسی
kubectl get pods -n travelhub
kubectl rollout status deployment/gateway -n travelhub
kubectl port-forward -n travelhub svc/gateway 18088:8080
```

در ترمینال دیگر:

```bash
curl -s http://localhost:18088/health
# و برای اجرای سناریوی کامل:
TRAVELHUB_E2E_GATEWAY=http://localhost:18088 bash tests/e2e/scenarios.sh
```

> اگر DB با داده‌ی قبلی وجود دارد (`MigrateOnStartup=true` idempotent است)، اجرای دوباره‌ی سناریو با کدهای یکتا مشکلی ندارد.

نکته: در Kubernetes، `depends_on` وجود ندارد. سرویس‌ها ممکن است قبل از آماده شدن Postgres/RabbitMQ شروع شوند؛ Readiness Probe باعث می‌شود تا آماده شدن وابستگی‌ها ترافیک نگیرند و Startup/Liveness آن‌ها را ری‌استارت نکند مگر واقعاً مشکل داشته باشند. در محیط واقعی از `initContainer` یا Operator برای ترتیب شروع استفاده می‌شود.

## ۱۱. تفاوت‌های Compose و Kubernetes

| موضوع | Docker Compose | Kubernetes |
| --- | --- | --- |
| واحد اجرا | Container | Pod |
| ترتیب شروع | `depends_on: condition: service_healthy` | Probe + Retry/InitContainer |
| Service Discovery | نام سرویس Compose / Consul | DNS بومی Service |
| Config | `.env` + environment | ConfigMap + Secret |
| Storage | Volume نام‌دار | PVC و StatefulSet |
| مقیاس | `--scale` (محدود) | Replica + HPA |
| دسترسی بیرون | Port Mapping | Service + Ingress |

## ۱۲. تمرین

1. `kubectl scale deployment/reservation -n travelhub --replicas=2` را اجرا کن و `kubectl get pods` را ببین.
2. Readiness یک Pod را با `kubectl describe` بررسی کن.
3. یک Pod را `kubectl delete pod` کن و ببین Deployment چه می‌کند.
4. `kubectl logs -n travelhub deployment/gateway --tail=20` را ببین.
5. مقدار `hpa.maxReplicas` را در `values.yaml` عوض کن و `helm diff`/`helm upgrade` را امتحان کن.
6. اگر ingress-nginx نصب شد، `travelhub.local` را در `hosts` قرار بده و Gateway را از Host تست کن.
