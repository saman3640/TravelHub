# ADR-009 — Mediator داخلی به‌جای MediatR

## وضعیت

پذیرفته — Phase 4

## زمینه

Phase 4 به Command/Query و Pipeline Behavior نیاز دارد. MediatR گزینه‌ی رایج است، اما MediatR نسخه 13+ تجاری شد ([ADR-004](ADR-004-messaging.md)). نسخه 12.5.0 هنوز Apache-2.0 است، اما روی نسخه‌ی قدیمی قفل می‌شویم و در آینده Patch امنیتی نمی‌گیرد.

## تصمیم

یک Sender کوچک در `BuildingBlocks.Application/Messaging` نوشتیم:

- `IRequest<TResponse>`، `ICommand<TResponse>`، `IQuery<TResponse>`
- `IRequestHandler<TRequest, TResponse>`
- `IPipelineBehavior<TRequest, TResponse>`
- `Sender` که Handler و Behavior را از DI می‌گیرد.

API فقط `ISender` را می‌شناسد: `sender.SendAsync(new CreateTenantCommand(...))`.

## پیامدها

**مزیت‌ها**

- بدون وابستگی تجاری و بدون ریسک Licensing.
- کل Pipeline در یک فایل خوانده می‌شود؛ برای آموزش بهتر است.
- ثبت Handlerها با Scan اسمبلی است؛ Command جدید نیاز به تغییر DI ندارد.

**هزینه‌ها**

- Handlerها با Reflection صدا زده می‌شوند: کمی کندتر از یک Delegate مستقیم. برای این پروژه اندازه‌گیری نشده، اما هزینه در حد چند میکروثانیه است.
- اگر روزی پکیج کامل خواستیم (Notification، Stream، Open Behavior)، باید خودمان اضافه کنیم.

## جایگزین‌ها

1. **MediatR 12.5.0** — Apache-2.0، اما نسخه بدون پشتیبانی آینده.
2. **MediatR 13 با لایسنس تجاری** — هزینه و ریسک حقوقی برای پروژه آموزشی.
3. **فراخوانی مستقیم Handler در Endpoint** — ساده، اما Pipeline (Validation/Logging) تکرار می‌شود.

## زمان بازبینی

Phase 15 (تست و CI). اگر تعداد Request از ۱۰۰ گذشت یا Notification لازم شد، تصمیم دوباره بررسی می‌شود.
