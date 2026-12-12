# Phase 2 — ASP.NET Core & REST API

**وضعیت:** ⬜ شروع نشده
**پیش‌نیاز:** Phase 1

## هدف آموزشی

Minimal API، Middleware، Exception Handling یکپارچه، Problem Details (RFC 9457)، Validation، OpenAPI، Pagination و Filtering.

## دامنه کار

- `Organization.Api`، `Reservation.Api`، `Wallet.Api`
- Endpointهای CRUD سازمان و رزرو (بدون پرداخت واقعی)
- Middleware: CorrelationId، Exception → ProblemDetails، Request Logging
- OpenAPI با Scalar یا Swagger UI
- DTO جدا از Entity
- `docs/learning/aspnet-core.md`، `docs/learning/rest-api.md`

## معیار خروج

- همه Endpointها با OpenAPI قابل مشاهده
- خطای دامنه به 4xx با `code` پایدار تبدیل می‌شود
- تست API برای مسیر موفق و ناموفق

## فاز بعدی

[Phase 3 — Persistence](phase-03-persistence.md)
