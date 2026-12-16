# ADR-011 — Service Discovery در Kubernetes: DNS بومی به‌جای Consul

**وضعیت:** پذیرفته
**تاریخ:** 2026-12-16

## زمینه

در Phase 10 سرویس‌ها در Consul ثبت می‌شدند و Gateway آدرس Instanceهای سالم را از Consul می‌خواند (`ConsulProxyConfigProvider`). این مدل برای Docker Compose آموزش خوبی بود، چون Compose Service Discovery بومی ندارد.

در Kubernetes هر `Service` یک نام DNS پایدار داخل Cluster دارد (مثل `http://wallet:8080`). kube-dns این نام را به Podهای آماده (Readiness) می‌رساند و Load Balancing لایه‌ی چهارم را خود Kubernetes انجام می‌دهد. اگر هم‌زمان Consul هم روشن باشد، دو منبع حقیقت برای آدرس سرویس‌ها داریم: یکی Consul و یکی DNS. این با قاعده‌ی پروژه (یک منبع حقیقت) در تناقض است.

## تصمیم

1. در Kubernetes، **Consul خاموش است**: `Consul__Enabled=false` و `Gateway__ConsulEnabled=false` در `deploy/kubernetes/configmap.yaml`.
2. Gateway در Kubernetes از `Gateway__StaticDestinations__<service>__0` استفاده می‌کند که به نام Serviceهای Kubernetes اشاره می‌کند. همان فرمت آرایه‌ای که در Compose هم لازم بود (`__0`).
3. هر سرویس یک `Service` از نوع ClusterIP با Selector روی Label `app.kubernetes.io/name` دارد. Probeها:
   - Liveness و Startup روی `/health/live` (فقط زنده بودن Process).
   - Readiness روی `/health/ready` (اتصال دیتابیس برای Organization/Reservation/Wallet).
   راه‌اندازی این Endpointها در `BuildingBlocks.Web/Health/HealthEndpointExtensions.cs` و بررسی دیتابیس در `BuildingBlocks.Persistence/DatabaseHealthCheck.cs` است.
4. Consul فقط در Docker Compose می‌ماند و در K8s استفاده نمی‌شود.
5. Gateway تنها سرویس بیرونی است (Ingress → Service `gateway`).

## پیامدها

**مزیت‌ها**

- یک منبع حقیقت: DNS و Serviceهای Kubernetes.
- Readiness Probe باعث می‌شود Pod ناسالم از Endpointهای Service حذف شود و ترافیک به آن نرسد.
- ارتقا به چند Replica و Rolling Update بدون تغییر در Gateway یا Consul ممکن است.

**هزینه‌ها**

- در محیط‌های ترکیبی (بخشی از سرویس‌ها روی VM و بخشی در K8s) به Consul یا یک Gateway/Load Balancer دیگری نیاز می‌شود. در این پروژه همه‌ی سرویس‌ها در یک Cluster هستند.
- Gateway پویایی Consul را از دست می‌دهد؛ آدرس‌ها از ConfigMap می‌آیند. با Helm می‌توان این آدرس‌ها را مقداردهی کرد.
- Health Check دیتابیس در Readiness باید سریع و سبک باشد؛ `CanConnectAsync` برای این کار کافی است.

## جایگزین‌های بررسی‌شده

| گزینه | چرا نه |
| --- | --- |
| Consul در K8s | دو منبع حقیقت برای Service Discovery، هزینه‌ی نگهداری و مصرف منابع بدون نیاز واقعی |
| Service Mesh (Istio/Linkerd) | برای این اندازه پروژه پیچیدگی اضافه می‌کند؛ در آینده قابل بررسی است |
| Gateway با DNS Name سیستم | کار می‌کند ولی با StaticDestinations همین پروژه سازگارتر و قابل مشاهده‌تر است |

## زمان بازبینی

اگر پروژه به محیط ترکیبی (Kubernetes + سرورهای مجازی) یا چند Cluster رسید، تصمیم Service Discovery بازبینی شود.
