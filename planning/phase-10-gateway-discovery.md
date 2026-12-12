# Phase 10 — API Gateway & Service Discovery

**وضعیت:** ⬜ شروع نشده
**پیش‌نیاز:** Phase 2

## هدف آموزشی

Reverse Proxy، Routing، Rate Limiting، Health-aware Routing، Service Registry، و تفاوت Consul با Service Discovery بومی Kubernetes.

## دامنه کار

- `TravelHub.Gateway` با YARP
- Routing به سرویس‌ها، CorrelationId، Rate Limiting (Fixed Window / Sliding)
- Consul در Compose؛ ثبت سرویس و Health Check
- چند Instance از یک سرویس و Load Balancing
- مستند `docs/learning/yarp-api-gateway.md`، `consul-service-discovery.md`

## معیار خروج

- با خاموش کردن یک Instance، Gateway ترافیک را به Instance سالم می‌فرستد

## فاز بعدی

[Phase 11 — Cache, Storage, Search](phase-11-cache-storage-search.md)
