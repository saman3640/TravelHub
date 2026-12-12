# Phase 12 — Observability

**وضعیت:** ⬜ شروع نشده
**پیش‌نیاز:** Phase 8 (برای Trace یک مسیر رزرو کامل)

## هدف آموزشی

تفاوت Log، Metric و Trace. Structured Logging با Serilog، Distributed Tracing با OpenTelemetry، Correlation بین سرویس‌ها و RabbitMQ.

## دامنه کار

- `BuildingBlocks.Observability`: OTEL، Serilog، Trace/Correlation propagation
- OTLP Collector در Compose
- Prometheus: Dashboard رزرو، Payment، Queue Depth، Error Rate
- Grafana: 3 داشبورد (Reservation، Payment، Infrastructure)
- Kibana: جست‌وجوی لاگ ساختاریافته
- Trace واقعی از Gateway → Reservation → Wallet → Payment → RabbitMQ → Provider
- مستند `docs/learning/observability.md`

## معیار خروج

- یک درخواست رزرو در Grafana/Jaeger-like view به‌صورت یک Trace دیده می‌شود

## فاز بعدی

[Phase 13 — Docker Compose](phase-13-docker-compose.md)
