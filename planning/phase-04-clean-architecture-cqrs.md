# Phase 4 — Clean Architecture & CQRS

**وضعیت:** ⬜ شروع نشده
**پیش‌نیاز:** Phase 3

## هدف آموزشی

لایه‌بندی Domain / Application / Infrastructure / Api، مرز Dependency، Command و Query، Handler، Pipeline Behavior (Validation، Logging، Transaction)، و اینکه چرا CQRS برای هر عملیات ساده لازم نیست.

## دامنه کار

- `BuildingBlocks.Application` (Abstraction برای Mediator، Result، Validation)
- انتخاب MediatR: نسخه 12.x (Apache-2.0) **یا** Abstraction داخلی — بررسی Licensing قبل از نصب
- Commandها: `CreateTenantCommand`، `CreateReservationCommand`، `TransferWalletBalanceCommand`
- Queryها: `GetTenantByIdQuery`، `GetWalletBalanceQuery`
- FluentValidation + Validation Behavior
- Architecture Test برای مرز لایه‌ها
- مستند `docs/learning/clean-architecture.md`، `docs/learning/cqrs-mediator.md`

## معیار خروج

- Architecture Test جلوی ارجاع Domain به Infrastructure را می‌گیرد
- Handler بدون Business Logic تکراری

## فاز بعدی

[Phase 5 — Identity & Authorization](phase-05-identity-authorization.md)
