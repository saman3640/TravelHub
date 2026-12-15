# MassTransit در TravelHub

MassTransit روی RabbitMQ یک لایه‌ی قرارداد می‌گذارد: Consumer، Retry، DLQ، Endpoint، Topology و Context را مدیریت می‌کند. کد در `src/BuildingBlocks/BuildingBlocks.Messaging/`.

## 1. قرارداد پیام

در `BuildingBlocks.Contracts`:

```csharp
public sealed record PaymentCompletedIntegrationEvent(
    Guid EventId,
    Guid PaymentId,
    Guid TenantId,
    decimal Amount,
    string Currency,
    string? Reference,
    string ProviderReference,
    DateTimeOffset OccurredOn) : IIntegrationEvent
{
    public string Source => "wallet";
}
```

قاعده: یک پیام منتشرشده را تغییر شکسته نده. نسخه جدید بساز (`PaymentCompletedV2`).

## 2. Consumer

در `Reservation.Api/Messaging/PaymentCompletedConsumer.cs`:

```csharp
public sealed class PaymentCompletedConsumer(
    IReservationRepository repository,
    IReservationNotifier notifier,
    TimeProvider clock) : IConsumer<PaymentCompletedIntegrationEvent>
{
    public async Task Consume(ConsumeContext<PaymentCompletedIntegrationEvent> context)
    {
        var message = context.Message;
        // پیدا کردن رزرو با Reference، بررسی وضعیت Pending، MarkConfirmed و Save
    }
}
```

Consumer در لایه‌ی API است تا Application به MassTransit وابسته نباشد.

## 3. ثبت و اتصال

```csharp
builder.Services.AddTravelHubMessaging(builder.Configuration, bus =>
{
    bus.AddConsumer<PaymentCompletedConsumer>();
});
```

`AddTravelHubMessaging` در `BuildingBlocks.Messaging`:

| Transport | زمان استفاده |
| --- | --- |
| `RabbitMq` | حالت واقعی؛ پیش‌فرض |
| `InMemory` | تست‌ها؛ همان Pipeline بدون Broker |
| `None` | خاموش کردن پیام‌رسانی |

`ConfigureEndpoints` برای هر Consumer یک Queue می‌سازد. Retry و فیلتر Inbox روی هر دو Transport یکسان است.

## 4. Publisher

Wallet از `IPublishEndpoint` مستقیم در Handler استفاده نمی‌کند. پیام را در Outbox می‌نویسد و `OutboxDispatcher` بعداً منتشر می‌کند. دلیل: اگر Broker قطع باشد، تراکنش دیتابیس نباید شکست بخورد.

## 5. تست با Transport حافظه

```csharp
using var scope = factory.Services.CreateScope();
var publisher = scope.ServiceProvider.GetRequiredService<IPublishEndpoint>();
await publisher.Publish(message);
```

در `MessagingTests` این کار انجام می‌شود و بعد با Poll کردن API، وضعیت `Confirmed` دیده می‌شود. Broker واقعی در این محیط اجرا نشد (Docker Hub مسدود است) و این بدهی ثبت شده است.

## 6. نسخه و Licensing

MassTransit **8.5.12** آخرین نسخه‌ی خط 8 است (Apache-2.0). نسخه 9 تجاری است. جزئیات در [ADR-004](../decisions/ADR-004-messaging.md).

## 7. تمرین

1. `Transport` را `RabbitMq` کن و بدون بالا بودن RabbitMQ سرویس را اجرا کن؛ خطا را ببین.
2. یک Consumer دوم برای همان پیام اضافه کن؛ ببین MassTransit برای هر کدام Queue جدا می‌سازد.
3. در Consumer یک `throw new InvalidOperationException()` بگذار و Retry را در Log ببین.
