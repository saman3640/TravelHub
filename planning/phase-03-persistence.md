# Phase 3 — Persistence (EF Core + PostgreSQL)

**وضعیت:** ⬜ شروع نشده
**پیش‌نیاز:** Phase 2

## هدف آموزشی

EF Core در .NET 10، Migration، Mapping Aggregate، Owned Type برای Value Object، Optimistic Concurrency با `xmin` در PostgreSQL، Index، Transaction، Query Optimization.

## دامنه کار

- `*.Infrastructure` برای Organization، Reservation، Wallet
- `DbContext` جدا برای هر سرویس، Migration جدا
- Mapping Value Object با `OwnsOne` / `ComplexProperty`
- `xmin` به‌عنوان Concurrency Token برای Wallet
- تست با Testcontainers + PostgreSQL واقعی (بدون InMemory برای رفتار PostgreSQL)
- `docker compose` محلی برای PostgreSQL
- مستند `docs/learning/entity-framework-core.md`، `docs/learning/database-transactions.md`

## معیار خروج

- Migrationها روی PostgreSQL اجرا می‌شوند
- تست Concurrency واقعی: دو تراکنش هم‌زمان روی یک Wallet
- `docs/architecture/database-ownership.md` به‌روزرسانی شود

## فاز بعدی

[Phase 4 — Clean Architecture & CQRS](phase-04-clean-architecture-cqrs.md)
