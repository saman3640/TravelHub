# ADR-004 — پیام‌رسانی: RabbitMQ + MassTransit و تصمیم Licensing

- **وضعیت:** پذیرفته (نسخه در Phase 8 تأیید شد: MassTransit **8.5.12**)
- **تاریخ:** 2026-12-12
- **بازبینی:** 2026-12-31 (پایان پشتیبانی اعلام‌شده v8)

## زمینه

نیازها:

- انتشار رویداد بین سرویس‌ها با تحمل خطا (Reservation → Payment → Wallet → Notification).
- Saga با State Machine برای رزرو.
- Retry، Dead Letter Queue، Outbox و Inbox.
- تضمین «حداقل یک بار» تحویل + Consumer مقاوم در برابر تکرار.

همچنین پرامپت اصلی می‌گوید Licensing و وضعیت نگهداری Package باید قبل از انتخاب بررسی شود. بررسی انجام‌شده (دسامبر 2026):

| Package | نسخه آزاد | نسخه تجاری | یادداشت |
| --- | --- | --- | --- |
| MediatR | تا **12.5.0** (Apache-2.0) | 13+ (RPL-1.5 یا لایسنس Lucky Penny؛ رایگان زیر ۵ میلیون دلار درآمد) | نیاز به ثبت License Key در نسخه‌های جدید |
| MassTransit | خط **v8** (Apache-2.0) | 9+ (Massient، اشتراکی) | پشتیبانی v8 تا 2026-12-31 اعلام شده |
| AutoMapper | تا v14 | 15+ | در این پروژه استفاده نمی‌شود (Mapping دستی) |
| FluentAssertions | خط v7 (Apache-2.0) | 8+ (Xceed) | تصمیم: از `Assert` خود xUnit استفاده می‌کنیم |

منابع: صفحه لایسنس Lucky Penny و صفحه لایسنس Massient، به‌همراه مخزن MassTransit (Apache-2.0 برای v8).

## تصمیم

1. Broker اصلی: **RabbitMQ** با **MassTransit 8.x** (Apache-2.0).
2. Mediator داخلی: **MediatR 12.5.0** با یک Abstraction نازک (`ICommandHandler`/`IQueryHandler` در `BuildingBlocks.Application`) تا اگر لایسنس اجازه نداد، فقط Abstraction پیاده‌سازی عوض شود.
3. الگوهای الزامی: **Outbox** (نوشتن پیام در همان Transaction) و **Inbox** (ثبت `MessageId` مصرف‌شده).
4. Exchange از نوع `topic`، Routing Key نسخه‌دار، DLX برای پیام سمی.
5. Kafka فقط در یک آزمایش مقایسه‌ای مستقل و خارج از مسیر اصلی.

## پیامدها

**مثبت:** بدون هزینه لایسنس، بالغ و مستند، پشتیبانی کامل Saga/Outbox/Retry، سازگاری با .NET 10.

**منفی (قیمت):**

- MassTransit v8 پشتیبانی رسمی خود را در پایان 2026 از دست می‌دهد. ریسک امنیتی/نگهداری واقعی است.
- MediatR 12.5.0 دیگر Patch نمی‌گیرد.

**برنامه کاهش ریسک:**

1. Abstraction برای Mediator → مهاجرت به نسخه جدید یا پیاده‌سازی داخلی فقط تغییر Register است.
2. Messaging Abstraction در `BuildingBlocks.Messaging` → مهاجرت به MassTransit 9 یا Rebus/Wolverine محدود به یک پروژه است.
3. بازبینی اجباری در تاریخ 2026-12-31 (در `PROJECT_STATUS.md` ثبت شده).

## جایگزین‌ها

| جایگزین | مزیت | دلیل رد |
| --- | --- | --- |
| MassTransit 9 با لایسنس تجاری | پشتیبانی و نسخه جدید | پروژه آموزشی است؛ پرداخت اشتراک ماهانه توجیه ندارد |
| Rebus | OSS، سبک | اکوسیستم و مستندات Saga کمتر از MassTransit |
| Wolverine | OSS، مدرن | جدیدتر؛ برای آموزش Saga، MassTransit مستندتر است |
| پیاده‌سازی دستی روی RabbitMQ.Client | بدون وابستگی | Outbox/Saga/Retry را باید از صفر بنویسیم؛ با هدف آموزشی تناقض دارد |
| Kafka به‌جای RabbitMQ | Throughput بالا، Log پایدار | برای پیام‌های Command/Saga کم‌حجم و Routing پیچیده، RabbitMQ مناسب‌تر است؛ Kafka در Compose آموزشی سنگین است |
