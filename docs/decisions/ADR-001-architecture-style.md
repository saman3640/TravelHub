# ADR-001 — سبک معماری: Microservice + Clean Architecture + DDD

- **وضعیت:** پذیرفته
- **تاریخ:** 2026-12-12
- **بازبینی:** پس از Phase 9

## زمینه

TravelHub باید هم آموزش باشد و هم شبیه یک سامانه سازمانی واقعی. نیازهای واقعی:

1. کیف پول و پرداخت باید مستقل از رزرو تست و Deploy شوند. باگ در نمایش رزرو نباید مسیر پول را بشکند.
2. مرز داده بین Platform/GSA/Tenant باید سخت و قابل اثبات باشد.
3. جست‌وجوی پرواز/هتل بار بسیار بیشتری از پرداخت دارد و باید جدا Scale شود.
4. پروژه باید Saga، Outbox، Idempotency و Eventual Consistency را واقعاً نشان دهد. این‌ها در یک Monolith بی‌معنی هستند.

همچنین باید بخشی از پرامپت اصلی رعایت شود: مرز Microservice بر اساس مسئولیت کسب‌وکار، نه به ازای هر Entity.

## تصمیم

1. معماری **Microservice** با ۸ سرویس: Identity، Organization، Reservation (شامل Visa)، Wallet، Payment، Notification، ProviderSimulator، Gateway.
2. هر سرویس با **Clean Architecture** در چهار پروژه: `Domain`، `Application`، `Infrastructure`، `Api`.
3. مدل دامنه با **DDD تاکتیکی**: Aggregate، Value Object، Domain Event، Invariant. پرهیز از Anemic Model.
4. توسعه **تدریجی**: ابتدا Domain، بعد API، بعد Persistence. ساخت یک‌جای همه سرویس‌ها ممنوع.

## پیامدها

**مثبت:** استقلال استقرار و مقیاس، مرز داده قابل اثبات، امکان نمایش واقعی Saga و Event، آمادگی برای Kubernetes.

**منفی (قیمت):** Debug سخت‌تر، نبود Transaction توزیع‌شده (نیاز به Saga/Outbox)، هزینه DevOps، امکان ناسازگاری لحظه‌ای داده که UI باید تحمل کند.

**کاهش هزینه:** Observability از Phase 12، Compose از Phase 13، تعداد سرویس‌ها حداقل.

## جایگزین‌هایی که بررسی شد

| جایگزین | مزیت | چرا انتخاب نشد |
| --- | --- | --- |
| Modular Monolith | ساده‌تر، Transaction ساده، Deploy آسان | نیاز به نمایش Saga/Event/استقلال پرداخت و مرز داده سخت را برآورده نمی‌کند |
| Monolith کلاسیک لایه‌ای | سریع‌ترین شروع | مرز Tenant و مالکیت داده قابل تضمین نیست؛ مقیاس‌پذیری انتخابی ندارد |
| Serverless Function به ازای عملیات | مقیاس خودکار | مدل دامنه غنی و Ledger با Cold start و محدودیت اجرا جور نیست |

## یادداشت آموزشی

اگر در مصاحبه پرسیده شد «چرا از اول Microservice؟»، پاسخ صادقانه: نیازهای ۱ تا ۴ بالا واقعی‌اند، ولی برای یک تیم کوچک و دامنه نامعلوم، Modular Monolith انتخاب درست‌تری است. این پروژه آگاهانه Microservice را انتخاب می‌کند تا مفاهیم توزیع‌شده آموزش داده شود.
