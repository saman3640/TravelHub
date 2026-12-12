# Phase 11 — Cache, Object Storage & Search

**وضعیت:** ⬜ شروع نشده
**پیش‌نیاز:** Phase 3

## هدف آموزشی

Cache Aside، TTL، Invalidation، Cache Stampede، Penetration، Avalanche، و اینکه چرا داده مالی کورکورانه Cache نمی‌شود. MinIO و Presigned URL. Elasticsearch و تفاوت آن با Database.

## دامنه کار

- Redis: کش اطلاعات عمومی Tenant و کاتالوگ هتل، Invalidation بعد از تغییر
- Distributed Lock برای عملیات حساس (در صورت نیاز)
- MinIO: Bucket `visa-documents`، آپلود امن، Presigned URL با انقضای کوتاه
- Elasticsearch: ایندکس لاگ و جست‌وجوی رزرو
- Dragonfly lab: مقایسه سازگاری با Redis (اختیاری، مستند جدا)
- مستند `docs/learning/redis-caching.md`، `dragonfly.md`، `minio-object-storage.md`، `elasticsearch.md`

## معیار خروج

- فایل حساس فقط با URL امضاشده و منقضی‌شدنی قابل دریافت است

## فاز بعدی

[Phase 12 — Observability](phase-12-observability.md)
