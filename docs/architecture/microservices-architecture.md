# معماری Microservice

## ۱. چرا Microservice، و چرا با احتیاط

مسئله واقعی TravelHub این است:

- پرداخت و کیف پول باید **مستقل از رزرو** Deploy و تست شوند. یک باگ در نمایش رزرو نباید مسیر پول را ببندد.
- GSA و Platform نیاز به **محدوده داده جدا** دارند. مرز داده سخت‌گیرانه لازم است.
- بار جست‌وجوی پرواز و هتل بسیار بیشتر از بار پرداخت است و باید **جدا Scale** شود.

این‌ها دلایل واقعی‌اند. اگر این نیازها نبودند، یک Modular Monolith انتخاب بهتری بود: ساده‌تر برای Deploy، Debug و Transaction.

## ۲. ساختار هر سرویس (Clean Architecture)

```text
<Name>.Api             Endpoint، DI، Middleware، OpenAPI
      │
<Name>.Application     Command/Query، Handler، Validator، DTO
      │
<Name>.Domain          Aggregate، Value Object، Domain Event، Invariant
      ▲
<Name>.Infrastructure  EF Core، RabbitMQ، gRPC Client، Redis، MinIO
```

قاعده وابستگی: `Domain` به هیچ‌چیز وابسته نیست. `Application` فقط به `Domain` و به Abstractionهای خودش. `Infrastructure` پیاده‌سازی می‌کند. `Api` همه را به هم وصل می‌کند.

Architecture Test در Phase 4 این قاعده را به‌صورت خودکار بررسی می‌کند.

## ۳. الگوهای Cross-Cutting در BuildingBlocks

| پروژه | چه چیزی | چه زمانی ساخته می‌شود |
| --- | --- | --- |
| `BuildingBlocks.Domain` | Entity، AggregateRoot، ValueObject، DomainException، Guard | ✅ Phase 0 |
| `BuildingBlocks.Contracts` | `IIntegrationEvent` و قرارداد پیام‌های مشترک | ✅ Phase 0 |
| `BuildingBlocks.Application` | `ICommand`، `IQuery`، Result، Pipeline Behavior | Phase 4 |
| `BuildingBlocks.Infrastructure` | DbContext پایه، Outbox store، Clock | Phase 3 |
| `BuildingBlocks.Messaging` | MassTransit، Outbox/Inbox، Idempotent Consumer | Phase 8 |
| `BuildingBlocks.Observability` | OTEL، Serilog، CorrelationId | Phase 12 |
| `BuildingBlocks.Testing` | TestTimeProvider، Fixtureها | ✅ Phase 0 |

## ۴. Modular Monolith به‌عنوان نقطه شروع ذهنی

ما از روز اول سرویس‌ها را جدا می‌سازیم، اما هر سرویس را طوری می‌نویسیم که اگر لازم شد، دو سرویس در یک Process اجرا شوند. شرط این کار:

- هیچ کلاس دامنه‌ای بین دو سرویس مشترک نیست.
- ارتباط فقط از طریق Contract است (gRPC یا Event).
- هیچ سرویسی به DbContext سرویس دیگر ارجاع نمی‌دهد.

## ۵. چیزهایی که عمداً Microservice نشده‌اند

| مورد | تصمیم | دلیل |
| --- | --- | --- |
| Visa | داخل Reservation | چرخه عمر مشترک با رزرو، حجم پایین، بدون نیاز استقرار جدا |
| Reporting | فعلاً داخل سرویس‌های مالک داده | نیاز به منبع داده کامل دارد؛ باید از Event تغذیه شود |
| Audit Log | جدول داخل هر سرویس | Audit باید در همان Transaction تغییر نوشته شود؛ سرویس جدا باعث از دست رفتن رکورد می‌شود |
| ProviderSimulator | سرویس جدا | عمداً جدا است تا بتوان خطا و تأخیر آن را مستقل کنترل کرد |

## ۶. خطرهای شناخته‌شده

1. **Distributed Debugging سخت است** → با Observability (Phase 12) و CorrelationId جبران می‌شود.
2. **Transaction توزیع‌شده وجود ندارد** → با Saga، Outbox و Idempotency جبران می‌شود.
3. **تعداد سرویس‌ها هزینه نگهداری دارد** → تعداد سرویس‌ها حداقل نگه داشته می‌شود (۸ سرویس، نه ۱۵).
4. **Deploy پیچیده** → از Compose شروع می‌کنیم و Kubernetes آخر می‌آید (Phase 13، 14).
5. **Consistency لحظه‌ای نیست** → UI باید وضعیت `Pending` را نشان دهد، نه اینکه فرض کند همه‌چیز آنی است.

## ۷. معیار موفقیت معماری

- می‌توان Token یک Tenant را گرفت و ثابت کرد داده Tenant دیگر دیده نمی‌شود.
- می‌توان یک Consumer را خاموش کرد و ثابت کرد پیام گم نمی‌شود.
- می‌توان Provider را خراب کرد و ثابت کرد پول برمی‌گردد.
- می‌توان یک درخواست را در Grafana تا آخرین Consumer دنبال کرد.
