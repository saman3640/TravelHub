# برنامه اجرای TravelHub

این فایل مرجع اصلی برای هر Agent یا توسعه‌دهنده‌ای است که پروژه را ادامه می‌دهد.

- [PROJECT_STATUS.md](../PROJECT_STATUS.md) → الان کجاییم؟
- [LEARNING_PROGRESS.md](../LEARNING_PROGRESS.md) → چه چیزی آموزش داده شده؟

---

## 1. قواعد کار (برای همه فازها، الزامی)

1. **هر فاز یک فایل گزارش دارد:** `planning/phase-XX-<نام>.md`. فقط فاز جاری و فازهای گذشته گزارش دارند. گزارش هر فاز شامل: هدف، تصمیم‌ها، فایل‌های ساخته‌شده، دستورهای اجراشده، نتیجه Build/Test، کامیت‌ها، کارهای باقی‌مانده.
2. **تعریف «تمام‌شده»:** Build سبز + تست مربوطه سبز + مستند فارسی + قابل مشاهده در یک سناریوی واقعی (تعریف کامل در بخش 28 پرامپت اصلی پروژه).
3. **هیچ فاز را نصفه رها نکن.** اگر وقت تمام شد، وضعیت را در `PROJECT_STATUS.md` و فایل فاز بنویس تا نفر بعد ادامه دهد.
4. **قبل از افزودن Package:** سازگاری با .NET 10، نسخه پایدار، وضعیت نگهداری و **Licensing** را بررسی کن. نسخه فقط در `Directory.Packages.props` ثبت می‌شود.
5. **قبل از هر تکنولوژی جدید:** یک مستند در `docs/learning/` بنویس که به کد واقعی همان فاز ارجاع بدهد.
6. **هر تصمیم معماری مهم** یک ADR در `docs/decisions/` می‌گیرد.
7. **زبان:** کد انگلیسی، مستندات فارسی. اصطلاح انگلیسی را در کنار معادل فارسی بنویس.
8. **کامیت کوچک و معنادار** با فرمت `<type>(<scope>): <subject>` (مثل `feat(wallet): add double-entry ledger`). یک کامیت برای یک تغییر منطقی.
9. **فایل‌های موجود را بدون خواندن بازنویسی نکن.** تغییر مخرب نده.
10. **هیچ Secret واقعی در Git نگذار.** فقط `.env.example`.

---

## 2. جدول فازها

| فاز | نام | خروجی اصلی | وضعیت |
| --- | --- | --- | --- |
| 0 | Environment & Architecture Planning | مستندات معماری، ADR، Solution پایه | ✅ کامل |
| 1 | Domain Modeling | Aggregate و Value Objectهای واقعی + Unit Test | ✅ کامل |
| 2 | ASP.NET Core & REST API | Organization / Reservation / Wallet API | ✅ کامل |
| 3 | Persistence | EF Core + PostgreSQL + Migration | ✅ کامل |
| 4 | Clean Architecture & CQRS | لایه‌بندی نهایی، Command/Query | ✅ کامل |
| 5 | Identity & Authorization | JWT، Claim، Policy، Tenant Isolation | ✅ کامل |
| 6 | Wallet & Payment | Ledger، Idempotency، Payment Simulator | ✅ کامل |
| 7 | Network Communications | gRPC، WebSocket، SignalR، SocketLab | ✅ کامل |
| 8 | Messaging | RabbitMQ، MassTransit، Outbox/Inbox | ✅ کامل |
| 9 | Saga | Reservation State Machine + Compensation | ✅ کامل |
| 10 | Gateway & Discovery | YARP، Consul | ✅ کامل |
| 11 | Cache & Storage & Search | Redis، MinIO، Elasticsearch | ✅ کامل |
| 12 | Observability | OpenTelemetry، Prometheus، Grafana، Kibana | ✅ کامل |
| 13 | Docker Compose | محیط کامل با Health Check | ✅ |
| 14 | Kubernetes | Manifest و Helm | ✅ کامل |
| 15 | Testing & CI/CD | Testcontainers، Pipeline | ✅ کامل |
| 16 | Blazor Admin | پنل مدیریتی متصل به API | ✅ کامل |
| 17 | Final Review | گزارش نهایی، Performance، امنیت | ✅ کامل |

---

## 3. ترتیب و وابستگی فازها

```text
Phase 0 ──► Phase 1 ──► Phase 4 (لایه‌بندی) ──► Phase 2 ──► Phase 3
                                              │
              Phase 5 ──► Phase 6 ──► Phase 8 ──► Phase 9
                                     │
              Phase 7 (مستقل، بعد از Phase 2) ─┘
                                     │
              Phase 10 ──► Phase 11 ──► Phase 12 ──► Phase 13 ──► Phase 14
                                     │
              Phase 15 (پایان هر فاز هم بخشی از آن تکمیل می‌شود)
                                     │
                              Phase 16 ──► Phase 17
```

نکته: ترتیب دقیق مقدس نیست. اما هر فاز به فاز قبل وابسته است مگر در همان جدول ذکر شده باشد. Phase 7 (SocketLab) مستقل است و می‌تواند زودتر انجام شود.

---

## 4. قواعد کیفیت کد (خلاصه پرامپت اصلی)

- Nullable Reference Types فعال (در `Directory.Build.props`).
- Business Logic در Endpoint یا Controller نوشته نمی‌شود.
- `Domain` به `Infrastructure` وابسته نمی‌شود.
- API موجودیت EF Core را مستقیم برنمی‌گرداند (همیشه DTO/Response).
- مبلغ مالی فقط `decimal` با Currency مشخص.
- `CancellationToken` در مسیرهای async منتقل می‌شود.
- لاگ نباید Token، Password و داده مالی حساس ثبت کند.

---

## 5. ساختار گزارش هر فاز

هر فایل `phase-XX-*.md` این بخش‌ها را دارد:

```text
1. هدف آموزشی
2. مسئله کسب‌وکار
3. معماری و تصمیم‌ها
4. کارهای انجام‌شده (فایل به فایل)
5. دستورهای اجرا و نتیجه Build/Test
6. کامیت‌ها
7. مستندات تولیدشده
8. کارهای باقی‌مانده / بدهی فنی
9. راهنمای شروع فاز بعد
```

---

## 6. وضعیت فعلی (آخرین به‌روزرسانی: 2026-12-16)

Phase 0 تا Phase 17 کامل شدند.

- گزارش Phase 0: [phase-00-environment-and-architecture.md](phase-00-environment-and-architecture.md)
- گزارش Phase 1: [phase-01-domain-modeling.md](phase-01-domain-modeling.md)
- گزارش Phase 2: [phase-02-aspnet-rest-api.md](phase-02-aspnet-rest-api.md)
- گزارش Phase 3: [phase-03-persistence.md](phase-03-persistence.md)
- گزارش Phase 4: [phase-04-clean-architecture-cqrs.md](phase-04-clean-architecture-cqrs.md)
- گزارش Phase 5: [phase-05-identity-authorization.md](phase-05-identity-authorization.md)
- گزارش Phase 13: [phase-13-docker-compose.md](phase-13-docker-compose.md)
- گزارش Phase 14: [phase-14-kubernetes.md](phase-14-kubernetes.md)
- گزارش Phase 15: [phase-15-testing-cicd.md](phase-15-testing-cicd.md)
- گزارش Phase 16: [phase-16-blazor-admin.md](phase-16-blazor-admin.md)
- گزارش Phase 17: [phase-17-final-review.md](phase-17-final-review.md)

Build سبز (0 Warning) و 172 تست سبز (107 Unit و 65 Integration؛ شامل 3 تست روی Redis/RustFS/Elasticsearch واقعی). گزارش نهایی و بدهی‌ها در [docs/architecture/final-review.md](../docs/architecture/final-review.md) و راهنمای مصاحبه در [docs/interview/README.md](../docs/interview/README.md) است.

- گزارش Phase 6: [phase-06-wallet-payment.md](phase-06-wallet-payment.md)
- گزارش Phase 7: [phase-07-network-communications.md](phase-07-network-communications.md)
- گزارش Phase 8: [phase-08-messaging.md](phase-08-messaging.md)
- گزارش Phase 9: [phase-09-saga.md](phase-09-saga.md)
- گزارش Phase 10: [phase-10-gateway-discovery.md](phase-10-gateway-discovery.md)
- گزارش Phase 11: [phase-11-cache-storage-search.md](phase-11-cache-storage-search.md)
- گزارش Phase 12: [phase-12-observability.md](phase-12-observability.md)
- گزارش Phase 13: [phase-13-docker-compose.md](phase-13-docker-compose.md)
