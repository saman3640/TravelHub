# Phase 13 — Docker Compose

**وضعیت:** ⬜ شروع نشده
**پیش‌نیاز:** Phase 12

## هدف آموزشی

Multi-stage Build، Image کوچک، Layer Cache، Container Networking، Volume، Health Check، Secrets و Environment Configuration.

## دامنه کار

- Dockerfile برای همه سرویس‌ها (multi-stage، non-root user)
- `deploy/compose/docker-compose.yml` با همه سرویس‌ها + RabbitMQ، PostgreSQL، Redis، MinIO، Elasticsearch، Kibana، Consul، OTel Collector، Prometheus، Grafana
- Health Check برای هر Container
- Volume برای PostgreSQL و MinIO
- `.env.example` و Profile برای سرویس‌های سنگین
- مستند `docs/learning/docker.md`، `docs/operations/` (runbook)

## معیار خروج

- `docker compose up -d` تمام سرویس‌ها را Healthy می‌کند
- Scenario 1 و 2 از بیرون قابل اجراست

## فاز بعدی

[Phase 14 — Kubernetes](phase-14-kubernetes.md)
