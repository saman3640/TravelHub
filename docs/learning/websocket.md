# WebSocket و SignalR

REST یک پاسخ برای یک درخواست می‌دهد. برای «وضعیت این رزرو همین حالا عوض شد» باید سرور بدون درخواست حرف بزند. دو راه در پروژه هست: WebSocket خام و SignalR.

## 1. WebSocket خام

مسیر: `GET /ws/reservations/{reservationId}` در `Reservation.Api/Realtime/ReservationSocketEndpoints.cs`.

```text
Client ──HTTP Upgrade: websocket──► Server    (101 Switching Protocols)
Client ◄──── Text frame (JSON) ───── Server    هر ثانیه
Client ──── Close frame ───────────► Server
```

کد سرور (خلاصه):

```csharp
using var socket = await context.WebSockets.AcceptWebSocketAsync();

// یک Task جدا Close frame کلاینت را می‌خواند و CancellationToken را فعال می‌کند.
var monitor = MonitorClientAsync(socket, stopping);

while (socket.State == WebSocketState.Open && !ct.IsCancellationRequested)
{
    var view = await sender.SendAsync(new GetReservationQuery(reservationId, tenantScope), ct);
    await socket.SendAsync(bytes, WebSocketMessageType.Text, true, ct);
    await Task.Delay(1000, ct);
}
```

چرا Monitor لازم است؟ اگر سرور فقط بنویسد و هیچ‌وقت `ReceiveAsync` صدا نزند، Close frame کلاینت را نمی‌بیند و `CloseAsync` کلاینت تا ابد منتظر جواب می‌ماند. در `finally` سرور با `CloseOutputAsync` و Timeout دو ثانیه می‌بندد و در صورت شکست `Abort` می‌کند.

نکته‌های مهم:

1. **یک Handshake، یک Connection.** برخلاف REST، هر پیام Header جدید ندارد. پس Authorization فقط در Handshake چک می‌شود.
2. **JSON همان شکل REST است** (`JsonSerializerDefaults.Web`). کلاینت نباید دو قرارداد یاد بگیرد.
3. **بستن تمیز** با Close frame و کد `NormalClosure`. اگر کلاینت برود، `RequestAborted` فعال می‌شود و Monitor هم Close را می‌بیند.
4. این Endpoint وضعیت را **Poll** می‌کند. برای یک دموی قابل فهم خوب است، ولی در تولید باید از رخداد استفاده شود (SignalR یا Broker).

محدودیت فعلی: هر ثانیه یک Query به دیتابیس. برای هزار Connection یعنی هزار Query در ثانیه. راه‌حل واقعی: Push از Handler.

## 2. SignalR

مسیر: `/hubs/reservations`، کلاس `ReservationHub`.

SignalR همان WebSocket است، به‌علاوه:

- انتخاب Transport (WebSocket، Server-Sent Events، Long Polling).
- مدیریت Connection و Reconnect.
- Group و ارسال به Group.
- فراخوانی متد از کلاینت به سرور و برعکس.

### Group به ازای هر Tenant

```csharp
public override async Task OnConnectedAsync()
{
    if (Context.User?.GetTenantId() is { } tenantId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, Group(tenantId));
    }
}
```

Group یک مرز امنیتی است: کاربر Tenant A عضو `tenant:A` است و پیام `tenant:B` را نمی‌گیرد. `SubscribeTenant` هم بررسی می‌کند که کاربر فقط Tenant خودش را بخواهد.

### ارسال از Handler

```csharp
hub.Clients.Group($"tenant:{tenantId}")
   .SendAsync("reservationChanged", view, cancellationToken);
```

Handler فقط `IReservationNotifier` را می‌شناسد. `NoOpReservationNotifier` پیش‌فرض است و `SignalRReservationNotifier` در API جای آن را می‌گیرد. پس Domain و Application به SignalR وابسته نیستند.

## 3. تست واقعی

`RealtimeTests` دو چیز را ثابت می‌کند:

1. WebSocket: Handshake قبول، یک Frame با `status: Pending` می‌رسد.
2. SignalR: کلاینت وصل می‌شود، `SubscribeTenant` می‌زند، رزرو Cancel می‌شود و رویداد `reservationChanged` با وضعیت `Cancelled` می‌رسد.

این تست بدون مرورگر و بدون پورت اجرا می‌شود، اما Pipeline واقعی SignalR را اجرا می‌کند.

## 4. کِی WebSocket، کِی Polling

| نیاز | راه |
| --- | --- |
| وضعیت هر ۳۰ ثانیه | Polling ساده |
| چت، تخته، وضعیت لحظه‌ای | WebSocket / SignalR |
| سرور به چند گروه | SignalR Group |
| فقط یک Direction و ساده | Server-Sent Events |

Polling ارزان‌تر برای سرور است اگر فاصله زیاد باشد. Push برای کاربر بهتر است.

## 5. بدهی

1. Reconnect و Backoff در کلاینت نوشته نشده (کلاینت نمونه در تست است).
2. Hub مقیاس‌پذیر بین چند Instance نیست: به **Backplane** (Redis) نیاز دارد. Phase 11.
3. WebSocket خام وضعیت را Poll می‌کند، نه Push.

## 6. تمرین

1. یک رزرو بساز و با یک ابزار WebSocket (مثل `websocat`) به `/ws/reservations/{id}` وصل شو.
2. رزرو را Cancel کن و ببین خط بعدی `Cancelled` است.
3. `SubscribeTenant` را با Tenant دیگر صدا بزن و `HubException` را ببین.
