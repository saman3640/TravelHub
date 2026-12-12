# Phase 7 — Network Communications (gRPC، WebSocket، SignalR، TCP)

**وضعیت:** ⬜ شروع نشده
**پیش‌نیاز:** Phase 2 (برای بخش gRPC: Phase 5)

## هدف آموزشی

تفاوت واقعی REST، gRPC، WebSocket، SignalR و TCP Socket در لایه شبکه، Serialization، Streaming، Error Handling و Performance.

## دامنه کار

- `TravelHub.Grpc.Contracts` با `.proto` (Tenant، Wallet Balance، Reservation Status)
- gRPC Server در Organization و Wallet، gRPC Client در Reservation
- Unary + Server Streaming + Bidirectional Streaming
- Deadline و Cancellation
- WebSocket خام در `Reservation.Api` (وضعیت رزرو لحظه‌ای)
- SignalR Hub با Group به ازای هر Tenant
- `SocketLab` مستقل: Length-Prefixed Framing، Partial Read، چند پیام در یک Connection
- مستندات: `grpc.md`، `grpc-streaming.md`، `websocket.md`، `signalr.md`، `tcp-socket.md`، `rest-grpc-websocket-tcp-comparison.md`

## معیار خروج

- چهار روش ارتباطی قابل اجرا و قابل مقایسه
- Benchmark فقط با عدد واقعی اجراشده گزارش شود

## فاز بعدی

[Phase 8 — Messaging](phase-08-messaging.md)
