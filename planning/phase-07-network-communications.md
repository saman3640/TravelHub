# Phase 7 — Network Communications (gRPC، WebSocket، SignalR، TCP)

**وضعیت:** ✅ کامل
**پیش‌نیاز:** Phase 2 (برای بخش gRPC: Phase 5)
**تاریخ:** 2026-12-15

## 1. هدف آموزشی

تفاوت واقعی REST، gRPC، WebSocket، SignalR و TCP Socket در لایه شبکه، Serialization، Streaming، Error Handling و Performance.

## 2. مسئله کسب‌وکار

سرویس Reservation برای خواندن دایرکتوری Tenant و موجودی Wallet به سرویس‌های دیگر وابسته است؛ این ارتباط داخلی نباید JSON سنگین و Endpoint عمومی باشد. کاربر پنل هم باید تغییر وضعیت یک رزرو را بدون Refresh ببیند. در نهایت باید فهمید TCP خام چه مسئله‌ای دارد که HTTP حل می‌کند.

## 3. معماری و تصمیم‌ها

1. **قرارداد gRPC در پروژه جدا.** `TravelHub.Grpc.Contracts` فقط `.proto` و کد تولیدشده دارد. سرور در Organization و Wallet، کلاینت در سرویس مصرف‌کننده یا تست.
2. **سه نوع Call واقعی:** Unary (`GetTenant`، `GetBalance`)، Server Streaming (`StreamTenants`، `WatchBalance`) و Bidirectional (`CheckTransfers`).
3. **Bidirectional فقط Dry Run.** یک Stream قرارداد Idempotency ندارد، پس `CheckTransfers` هیچ پولی جابه‌جا نمی‌کند و فقط `accepted`/`reason` برمی‌گرداند (ADR-003).
4. **پول روی Protobuf رشته است.** Protobuf نوع `decimal` ندارد و `double` برای پول ممنوع است. سرور با `InvariantCulture` فرمت می‌کند.
5. **WebSocket خام برای وضعیت رزرو.** `GET /ws/reservations/{reservationId}` هر ثانیه یک JSON با همان شکل REST می‌فرستد (`JsonSerializerDefaults.Web`).
6. **WebSocket باید Close frame را بخواند.** بدون یک حلقه‌ی خواندن موازی، سرور Close کلاینت را نمی‌بیند و Handshake بستن هرگز تمام نمی‌شود. سرور یک Monitor task دارد و بستن با `CloseOutputAsync` و Timeout دو ثانیه انجام می‌شود.
7. **SignalR با Group به ازای Tenant.** `ReservationHub` کاربر را در `tenant:{tenantId}` عضو می‌کند؛ `SubscribeTenant` فقط Tenant خود کاربر یا اپراتور Platform را اجازه می‌دهد.
8. **Handler فقط `IReservationNotifier` را می‌شناسد.** `NoOpReservationNotifier` پیش‌فرض Application است و API آن را با `SignalRReservationNotifier` عوض می‌کند. Domain و Application به SignalR وابسته نیستند.
9. **gRPC فعلاً بدون Authorization است** (فقط شبکه داخلی فرض شده). بدهی ثبت شد.
10. **SocketLab مستقل** با Length-Prefixed Framing (۴ بایت Big-Endian + UTF-8) و سقف طول.

## 4. کارهای انجام‌شده (فایل به فایل)

### Contracts

| فایل | توضیح |
| --- | --- |
| `src/Contracts/TravelHub.Grpc.Contracts/Protos/organization.proto` | `TenantDirectory`: `GetTenant`، `StreamTenants` |
| `src/Contracts/TravelHub.Grpc.Contracts/Protos/wallet.proto` | `WalletLedger`: `GetBalance`، `WatchBalance`، `CheckTransfers` |
| `src/Contracts/TravelHub.Grpc.Contracts/TravelHub.Grpc.Contracts.csproj` | `Grpc.Tools` با `GrpcServices=Both` |

### Organization.Api

- `Grpc/TenantGrpcService.cs`: Unary با `InvalidArgument` برای شناسه نامعتبر، Server Streaming با `PageSize` پیش‌فرض ۵۰ و بررسی CancellationToken.
- `Program.cs`: `AddGrpc()` و `MapGrpcService<TenantGrpcService>()`.

### Wallet.Api

- `Grpc/WalletGrpcService.cs`: `GetBalance`، `WatchBalance` (فقط وقتی مقدار عوض شود می‌فرستد) و `CheckTransfers` (هر درخواست یک پاسخ؛ `DomainException` به `accepted=false` تبدیل می‌شود).
- `Program.cs`: `AddGrpc()` و `MapGrpcService<WalletGrpcService>()`.

### Reservation.Api و Reservation.Application

- `Realtime/ReservationSocketEndpoints.cs`: WebSocket خام با Monitor برای Close، بستن تمیز با Timeout و ارسال `{ code }` در صورت `DomainException`.
- `Realtime/ReservationHub.cs` و `Realtime/SignalRReservationNotifier.cs`.
- `Reservation.Application/Abstractions/IReservationNotifier.cs` و `NoOpReservationNotifier.cs`: Interface و پیاده‌سازی پیش‌فرض در فایل‌های جدا.
- `Handlers/ReservationHandlers.cs`: اعلان تغییر وضعیت بعد از Confirm/Cancel/Fail.
- `Program.cs`: `AddSignalR()`، `UseWebSockets()`، `MapHub` و `MapReservationSocketEndpoints()`.

### SocketLab

- `src/Labs/SocketLab/LengthPrefixedProtocol.cs`: `Encode`/`Decode` با Remainder و سقف طول.
- `src/Labs/SocketLab/Program.cs`: سرور و کلاینتی که سه Frame را در یک Write می‌فرستد.

### تست

- `tests/UnitTests/SocketLab.UnitTests`: ۵ تست Framing (Round-trip، چند Frame در یک Read، نصف Frame، طول منفی، پیام بزرگ).
- `tests/IntegrationTests/.../GrpcTests.cs`: ۴ تست (Unary، Server Streaming، Bidirectional، Stream دایرکتوری).
- `tests/IntegrationTests/.../RealtimeTests.cs`: ۳ تست (WebSocket، SignalR Group، Negotiate).
- `tests/IntegrationTests/.../PostgresTestGroup.cs`: یک Fixture مشترک با Collection تا تست‌های موازی جدول‌ها را هم‌زمان Truncate نکنند.

## 5. دستورها و نتیجه Build/Test

```bash
dotnet build TravelHub.sln -v q --nologo     # Build succeeded، 0 Warning

TRAVELHUB_TEST_DB="Host=127.0.0.1;Port=55433;Database=travelhub_test;Username=travelhub" \
  dotnet test TravelHub.sln --nologo -v q
```

نتیجه: **۱۱۳ تست سبز** — Unit: 6 + 9 + 14 + 19 + 6 + 5 + 8 = 67، Integration: 46 (روی PostgreSQL).

دو مشکل در میانه‌ی کار:

1. تست WebSocket شکست خورد چون JSON با PascalCase سریال می‌شد؛ با `JsonSerializerDefaults.Web` حل شد.
2. سپس کل تست‌ها Hang کرد: سرور Close frame کلاینت را نمی‌خواند. با Monitor task و `CloseOutputAsync` با Timeout و `Abort` در صورت شکست حل شد.

## 6. کامیت‌ها

| کامیت | موضوع |
| --- | --- |
| `feat(grpc): add contracts and grpc servers for tenant and wallet` | Contracts + Organization + Wallet |
| `feat(realtime): add websocket status stream and signalr tenant hub` | Reservation |
| `feat(labs): add length-prefixed socket lab` | SocketLab |
| `test(network): cover grpc, realtime and framing` | تست‌ها |
| `docs(phase-7): add network guides and phase report` | مستندات |

## 7. مستندات تولیدشده

- [x] `docs/learning/grpc.md` (شامل Streaming، Deadline و مقایسه با REST)
- [x] `docs/learning/websocket.md` (شامل SignalR و Group)
- [x] `docs/learning/tcp-socket.md` (شامل Framing و SocketLab)
- [x] این گزارش + به‌روزرسانی `plan.md`، `PROJECT_STATUS.md`، `LEARNING_PROGRESS.md`

## 8. کارهای باقی‌مانده / بدهی فنی

1. **gRPC بدون Authorization.** یک Interceptor برای Metadata لازم است؛ در Phase 10 پشت Gateway هم بسته شود.
2. **WebSocket خام وضعیت را Poll می‌کند** (هر ثانیه یک Query). راه‌حل: Push از Handler مثل SignalR.
3. **SignalR Backplane ندارد.** بین چند Instance کار نمی‌کند؛ Redis در Phase 11.
4. **Reconnect و Backoff کلاینت** نوشته نشده است.
5. **gRPC Client در سرویس‌ها استفاده نشده.** فقط تست‌ها کلاینت واقعی دارند؛ اتصال Reservation به Wallet در Phase 9 (Saga) می‌آید.
6. **Benchmark واقعی Network اجرا نشد** (Docker Hub در این محیط مسدود است). هیچ عددی گزارش نشده است.

## 9. راهنمای شروع فاز بعد

Phase 8: RabbitMQ، MassTransit، Outbox/Inbox. جزئیات: `planning/phase-08-messaging.md`.
