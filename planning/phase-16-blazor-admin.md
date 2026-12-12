# Phase 16 — Blazor Admin Panel

**وضعیت:** ⬜ شروع نشده
**پیش‌نیاز:** Phase 5 (APIهای پایه)

## هدف آموزشی

Blazor Web App، دریافت Token، اتصال به API Gateway، Authorization در UI (نه به‌جای Backend).

## دامنه کار

- `src/Clients/Admin.Web` (Blazor Web App)
- صفحات: Login، Dashboard، GSA، Tenant، User، Wallet، Transactions، Reservations، Payment، Visa Requests، Audit Logs
- اتصال فقط از طریق YARP Gateway
- SignalR برای به‌روزرسانی وضعیت رزرو

## معیار خروج

- یک کاربر TenantAdmin می‌تواند رزرو خودش را ببیند و رزرو Tenant دیگر را نبیند

## فاز بعدی

[Phase 17 — Final Review](phase-17-final-review.md)
