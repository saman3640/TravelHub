# gRPC در TravelHub

gRPC یک قرارداد است، نه یک فرمت JSON. قرارداد در `.proto` نوشته می‌شود، کد سرور و کلاینت از آن ساخته می‌شود، و داده با Protobuf روی HTTP/2 رد و بدل می‌شود.

## 1. کجا استفاده شد

```text
TravelHub.Grpc.Contracts         ← .proto ها (منبع حقیقت)
  organization.proto  → TenantDirectory  (Organization.Api)
  wallet.proto        → WalletLedger     (Wallet.Api)
```

سرورها در `Organization.Api/Grpc/TenantGrpcService.cs` و `Wallet.Api/Grpc/WalletGrpcService.cs` هستند. کلاینت در تست‌ها با `GrpcChannel` ساخته می‌شود و همان کد تولیدشده را صدا می‌زند.

## 2. سه نوع Call

| نوع | در پروژه | چه وقت |
| --- | --- | --- |
| Unary | `GetTenant`، `GetBalance` | یک درخواست، یک پاسخ |
| Server streaming | `StreamTenants`، `WatchBalance` | سرور چند پاسخ پشت سر هم می‌فرستد |
| Bidirectional | `CheckTransfers` | هر دو طرف جریان دارند |

### Unary

```csharp
var reply = await client.GetBalanceAsync(new GetBalanceRequest { WalletId = id });
```

### Server streaming

```csharp
using var call = client.WatchBalance(new WatchBalanceRequest { WalletId = id, MaxUpdates = 100 });

await foreach (var balance in call.ResponseStream.ReadAllAsync(cancellationToken))
{
    Console.WriteLine(balance.Available);
}
```

سرور تا وقتی کلاینت `Cancel` نکند یا Deadline تمام نشود، باز می‌ماند. اگر مقدار عوض نشده باشد چیزی نمی‌فرستد، پس کیف پول بی‌حرکت ترافیک ندارد.

### Bidirectional

```csharp
using var call = client.CheckTransfers();

await call.RequestStream.WriteAsync(first);
await call.RequestStream.WriteAsync(second);
await call.RequestStream.CompleteAsync();

while (await call.ResponseStream.MoveNext(ct)) { ... }
```

هر درخواست یک پاسخ می‌گیرد، به همان ترتیب. در پروژه این فقط **Dry Run** است: هیچ پولی جابه‌جا نمی‌شود. انتقال واقعی از Endpoint یکتای idempotent می‌آید، چون یک Stream قرارداد Idempotency ندارد.

## 3. پول روی سیم

Protobuf نوع `decimal` ندارد. `double` هم برای پول ممنوع است. پس مبلغ به‌صورت **رشته** فرستاده می‌شود:

```proto
message BalanceReply {
  string available = 2;   // "150.00"
}
```

سرور با `CultureInfo.InvariantCulture` فرمت می‌کند تا در سرور با تنظیمات فارسی هم نقطه اعشار بماند. تست این را با `Assert.Equal("150.00", reply.Available)` قفل می‌کند.

## 4. Deadline و Cancellation

- `ServerCallContext.CancellationToken` در همه‌ی حلقه‌ها چک می‌شود.
- کلاینت باید Deadline بدهد؛ بدون آن یک Stream می‌تواند بی‌نهایت باز بماند.

```csharp
var deadline = DateTime.UtcNow.AddSeconds(5);
await client.StreamTenantsAsync(request, deadline: deadline);
```

## 5. خطا

gRPC کد خطای خودش دارد: `InvalidArgument`، `NotFound`، `PermissionDenied`، `Unavailable`. در پروژه:

- `tenant_id` نامعتبر → `InvalidArgument`.
- `DomainException` در `CheckTransfers` به پاسخ `accepted=false` تبدیل می‌شود، چون خطای یک آیتم در یک Stream نباید کل Stream را قطع کند.

## 6. gRPC در برابر REST

| موضوع | REST/JSON | gRPC |
| --- | --- | --- |
| قرارداد | OpenAPI (اختیاری) | `.proto` (اجباری و نسخه‌دار) |
| فرمت | متن، بزرگ‌تر | باینری، کوچک‌تر |
| پروتکل | HTTP/1.1 یا 2 | HTTP/2 |
| مرورگر | مستقیم | نه، نیاز به gRPC-Web |
| Streaming | WebSocket/SSE جدا | در خود قرارداد |
| Debug | curl و خواندن | ابزار مثل grpcurl |

تصمیم پروژه (ADR-003): API بیرونی REST، ارتباط داخلی gRPC.

## 7. امنیت: بدهی فعلی

سرویس‌های gRPC در این فاز **Authorization ندارند**. فرض این است که فقط در شبکه‌ی داخلی هستند. این برای محیط واقعی کافی نیست:

1. در Phase 10 (Gateway) باید gRPC پشت Gateway بسته شود.
2. یک Interceptor باید توکن سرویس را از Metadata بخواند و Permission را چک کند.

این بدهی در گزارش فاز ثبت شده است.

## 8. تست

`tests/IntegrationTests/.../GrpcTests.cs` چهار تست دارد: Unary، Server Streaming، Bidirectional (دو درخواست، یک رد و یک قبول) و Stream دایرکتوری Tenant. تست‌ها روی `TestServer` اجرا می‌شوند، پس gRPC واقعی است، فقط پورت باز نیست.

## 9. تمرین

1. `PageSize` را در `StreamTenants` صفر بفرست و ببین مقدار پیش‌فرض ۵۰ می‌شود.
2. یک Deadline یک‌ثانیه‌ای به `WatchBalance` بده و exception را ببین.
3. یک Field جدید به `TenantReply` اضافه کن و ببین کد هر دو طرف خودکار ساخته می‌شود.
