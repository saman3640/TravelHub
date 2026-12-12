# Phase 14 — Kubernetes

**وضعیت:** ⬜ شروع نشده
**پیش‌نیاز:** Phase 13

## هدف آموزشی

Pod، Deployment، Service، Namespace، ConfigMap، Secret، Ingress، PV/PVC، Liveness/Readiness/Startup Probe، Resource Request/Limit، HPA.

## دامنه کار

- Manifest برای هر سرویس در `deploy/kubernetes/`
- Helm Chart (در صورت مناسب بودن) در `deploy/helm/`
- Probe واقعی روی `/health/live` و `/health/ready`
- HPA بر اساس CPU و صف RabbitMQ (در صورت امکان)
- StatefulSet یا Chart آماده برای PostgreSQL و RabbitMQ
- مقایسه Service Discovery بومی K8s با Consul
- مستند `docs/learning/kubernetes.md`

## معیار خروج

- Cluster محلی (kind یا Docker Desktop) سرویس‌ها را بالا می‌آورد

## فاز بعدی

[Phase 15 — Testing & CI/CD](phase-15-testing-cicd.md)
