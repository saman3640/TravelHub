# گزارش بازبینی کد و وضعیت پروژه TravelHub

**تاریخ:** 2026-12-16 · **شاخه:** `develop` · **آخرین کامیت:** `8bfd0d0` (docs(phase-13))

---

## 1. خلاصه اجرایی

| مورد | نتیجه بررسی |
| --- | --- |
| فازهای ۰ تا ۱۳ | پیاده شده و در `planning/` با وضعیت «کامل» ثبت شده است |
| فازهای ۱۴ تا ۱۷ | فقط سند برنامه دارند (`⬜ شروع نشده`)؛ هیچ کد/منیفستی وجود ندارد |
| Build کل Solution | ✅ موفق — 0 Warning، 0 Error (39 پروژه) |
| تست کامل | ✅ 158 تست سبز (101 Unit + 57 Integration)، 0 Fail، 0 Skip |
| اجرای واقعی | ✅ 16 سرویس Compose بالا (15 `healthy` + Consul با پاسخ سالم)، Gateway روی `18088`، سناریوهای ۱ و ۲ موفق |
| یافته مهم | Runbook با توکن GSA برای ساخت Tenant خطای `403` میدهد (جزئیات یافته ۱) |
| تغییرات Commit نشده | 4 فایل تغییریافته در working tree وجود دارد (جزئیات یافته ۳) |
| امنیت بستهها | ✅ `dotnet list package --vulnerable --include-transitive`: بدون آسیبپذیری |

---

## 2. وضعیت فازها بر اساس `planning/`

| فاز | وضعیت سند | خروجی موجود در کد |
| --- | --- | --- |
| 0 — Environment & Architecture | ✅ کامل | Solution، ADRها، مستندات معماری، BuildingBlocks پایه |
| 1 — Domain Modeling | ✅ کامل | Aggregateهای Tenant/Gsa/Wallet/Reservation، Money/Currency، Invariantها |
| 2 — ASP.NET Core & REST API | ✅ کامل | 3 API، DTO/ProblemDetails/CorrelationId، endpointها |
| 3 — Persistence | ✅ کامل | 3 DbContext، Migration، xmin، تست روی PostgreSQL |
| 4 — Clean Architecture & CQRS | ✅ کامل | Mediator داخلی، Command/Query/Handler، 6 Architecture Test |
| 5 — Identity & Authorization | ✅ کامل | JWT، 8 Permission، Tenant Isolation، Refresh Rotation |
| 6 — Wallet & Payment | ✅ کامل | Ledger دوطرفه، Idempotency دیتابیسی، Reversal، Payment Simulator |
| 7 — Network Communications | ✅ کامل | gRPC (Unary/Streaming/Bidi)، WebSocket، SignalR، SocketLab |
| 8 — Messaging | ✅ کامل | RabbitMQ + MassTransit 8.5.12، Outbox/Inbox |
| 9 — Saga | ✅ کامل (با بدهی) | State Machine 6 حالته + تست Harness؛ هنوز از API راه نیفتاده |
| 10 — Gateway & Discovery | ✅ کامل (با بدهی) | YARP 2.3.0، Consul provider، Rate Limiting |
| 11 — Cache/Storage/Search | ✅ کامل (با بدهی) | Redis، RustFS (S3)، Elasticsearch + تست سرویس واقعی |
| 12 — Observability | ✅ کامل (با بدهی) | Serilog، OpenTelemetry، Collector/Tempo/Prometheus/Grafana/Kibana |
| 13 — Docker Compose | ✅ (بدون علامت رسمی کامل) | Dockerfile چندمرحلهای، 16 سرویس، Profileها، migrate-on-startup، Runbook |
| 14 — Kubernetes | ⬜ شروع نشده | پوشههای `deploy/kubernetes/` و `deploy/helm/` و مستند `kubernetes.md` وجود ندارند |
| 15 — Testing & CI/CD | ⬜ شروع نشده | `.github/workflows/` خالی است، `.gitlab-ci.yml` وجود ندارد |
| 16 — Blazor Admin | ⬜ شروع نشده | `src/Clients/Admin.Web` وجود ندارد |
| 17 — Final Review | ⬜ شروع نشده | `docs/architecture/final-review.md` وجود ندارد |

---

## 3. آنچه انجام شده است

- **معماری و دامنه:** جداسازی Database-per-Service، Shared Kernel مالی، Ledger دوطرفه با `decimal(19,4)`، Invariantها داخل Aggregate، `TimeProvider` در مسیر دامنه.
- **API و امنیت:** Endpointها فقط `ISender` را صدا میزنند؛ پاسخها View هستند؛ احراز هویت JWT با Policy و فیلتر Tenant؛ اختلاف Tenant به `404` تبدیل میشود.
- **زیرساخت:** PostgreSQL (سه دیتابیس)، RabbitMQ، Redis، RustFS، Elasticsearch، Consul، و استک Observability — همگی در Compose و در اجرای جاری سالماند.
- **جریانهای ناهمگام:** Outbox در Wallet، Inbox در Reservation، Consumer تأیید رزرو بعد از پرداخت، Saga جداگانه (فقط در تستها).
- **تست:** Unit + Integration + Architecture + Gateway + Saga + Real-infrastructure (Redis/RustFS/Elasticsearch).
- **مستندات:** 19 فایل `planning/` (plan.md + 18 گزارش فاز)، ADRها، راهنماهای `docs/learning/` و `docs/operations/runbook.md`.

---

## 4. آنچه باقی مانده است

### 4.1 فازهای کاملاً شروع نشده (14–17)

1. **Phase 14 — Kubernetes:** Manifest، Helm، Probeها، HPA، مقایسه Consul با Service Discovery بومی K8s.
2. **Phase 15 — Testing & CI/CD:** Testcontainers، Contract Test، E2E خودکار، Pipeline (هیچ workflowای وجود ندارد).
3. **Phase 16 — Blazor Admin:** پنل مدیریتی پشت Gateway، SignalR، جداسازی Tenant در UI.
4. **Phase 17 — Final Review:** OWASP، Performance/N+1، 15 سناریوی شکست، مستند نهایی و مصاحبه.

### 4.2 بدهیهای ثبتشده در گزارشهای فازها

- Saga: State در حافظه، بدون Worker واقعی، بدون Consumer Refund در Wallet، تضمین Idempotency Refund وجود ندارد (Phase 9).
- OutboxDispatcher: بدون `SKIP LOCKED`، دو Instance ممکن است یک ردیف را دو بار Publish کند؛ پاکسازی Outbox/Inbox وجود ندارد (Phase 8).
- Reservation فاقد Concurrency Token است؛ Confirm همزمان روی وضعیت قدیمی تصمیم میگیرد (Phase 3/9).
- مالکیت Wallet با Claim توکن بررسی نمیشود (Phase 5/6) — IDOR بالقوه.
- جستوجو: Index Best-Effort بدون Outbox/Retry، `size=20` بدون صفحهبندی، Index بهصورت تنبل ساخته میشود (Phase 11).
- گرنت `password` منسوخ، Refresh Token در حافظه، Revocation List وجود ندارد، کلید امضا در appsettings (Phases 5/12).
- gRPC بدون Authorization، SignalR بدون Backplane، Gateway بدون احراز هویت/Retry/Circuit Breaker (Phases 7/10).
- Observability: Alerting/SLO ندارد، instrumentation EF/Redis/MinIO وجود ندارد، Sampling=1.0، Collector `debug` exporter روشن (Phase 12).

---

## 5. یافتههای Code Review

| # | شدت | یافته | شاهد | پیشنهاد |
| --- | --- | --- | --- | --- |
| 1 | متوسط | Runbook سناریو ۱ با توکن GSA tenant میسازد ولی `/api/gsas/*` نیاز به `platform.manage_gsas` دارد → `403`. با اجرای زنده تأیید شد. | `docs/operations/runbook.md:65-80`, `OrganizationEndpoints.cs:21-34` | Runbook را به توکن admin اصلاح کن یا گروه جداگانه `/tenants` با `gsa.manage_tenants` و بررسی `gsaId` بساز. |
| 2 | متوسط | آمار مستندات قدیمی است: `139 تست (82 Unit + 57 Integration)` گفته شده ولی واقعی `158 (101 + 57)` است. جمع فاز ۱۳ هم اشتباه محاسبه شده. | `planning/plan.md:112`, `PROJECT_STATUS.md:14`, `phase-13:61` | اعداد را از خروجی واقعی `dotnet test` بهروزرسانی کن. |
| 3 | بالا | چهار فایل تغییر یافته و Commit نشدهاند؛ در Clone تازه از دست میروند. | `git status`: Identity `appsettings.json`، Program.cs سه API (migrate-on-startup) | تغییرات را بررسی و در یک Commit معنادار ثبت کن. |
| 4 | بالا | Saga به جریان واقعی متصل نیست: `CreateReservationHandler` رویداد `ReservationSubmitted` را منتشر نمیکند، Workerهای CheckAvailability/Authorize/Book/Refund وجود ندارند، State InMemory است و Wallet Consumer Refund ندارد. | `ReservationHandlers.cs:18-47`, `Reservation.Api/Program.cs`, `phase-9:66-74` | حداقل initiation و Workerها را بساز؛ State را با EF پایدار کن. |
| 5 | بالا | Wallet مالکیت را با Claim مقایسه نمیکند؛ هر توکنی با داشتن `walletId` میتواند عملیات مالی انجام دهد. | `WalletEndpoints.cs`, `phase-5:112`, `phase-6:102` | قبل از Handler، `OwnerId`/`TenantId` را با `TenantScope`/Claim بسنج. |
| 6 | متوسط | OutboxDispatcher ردیفها را قفل نمیکند؛ با چند Instance duplicate publish رخ میدهد (Inbox اثر را خنثی میکند ولی ترافیک اضافی است). | `OutboxDispatcher.cs:59-64`, `phase-8:113` | `FOR UPDATE SKIP LOCKED` یا claiming با `LockedBy`/`LockedUntil`. |
| 7 | متوسط | Saga از `DateTimeOffset.UtcNow` بهجای `TimeProvider` استفاده میکند و تستپذیری زمان را کاهش میدهد. | `ReservationSaga.cs:84,156-157` | `TimeProvider` را تزریق کن. |
| 8 | متوسط | اجرای تستها وابسته به Profile است: `docker compose up -d gateway` بدون `--profile observability` سرویسهای Elasticsearch/Kibana/Tempo و حتی Consul را متوقف میکند و ۲ تست RealInfrastructure شکست خوردند. | مشاهده زنده: ۲ Fail در اجرای اول، سپس 158/158 بعد از بالا آوردن Profile و Consul | Runbook را صریحتر کن؛ تستها را با Env در CI پوشش بده (Phase 15). |
| 9 | پایین | مقادیر دمو (SigningKey، DemoPassword، service secret) در `appsettings.json` ذخیرهاند. Env Compose آنها را override میکند ولی خطر کپی شدن به محیط واقعی وجود دارد. | `Identity.Api/appsettings.json:9,14,40` | فقط `.env.example` نگه دار و Secret Store معرفی کن. |
| 10 | پایین | متن گزارش فاز ۱۳ حاوی کلمات بیربط و زبانهای مخلوط است (قابل خواندن ولی غیرحرفهای). | `phase-13-docker-compose.md:7,15,61,81` | ویرایش و یکدستسازی فارسی. |

نکته مثبت: ساختار لایهها طبق قواعد `plan.md` است؛ از `DateTime.UtcNow` در کد دامنه استفاده نشده، Domain به Infrastructure وابسته نیست، Endpointها EF Core را در امضا ندارند، و مبلغ مالی `decimal` است. 6 Architecture Test و 0 Warning این را تأیید میکنند.

---

## 6. نتایج اجرا و تست (زنده)

```text
dotnet build TravelHub.sln                  → Build succeeded, 0 Warning, 0 Error (6m31s)
dotnet test TravelHub.sln --no-build        → 158 Passed, 0 Failed, 0 Skipped
  Wallet 19 | Organization 9 | Reservation 14 | BuildingBlocks 29
  SocketLab 5 | Security 8 | Architecture 6 | Gateway 6 | Saga 5
  Integration 57 (شامل 3 تست Redis/RustFS/Elasticsearch واقعی)
dotnet list package --vulnerable            → بدون آسیبپذیری
docker compose --profile observability ps   → 16 سرویس (15 healthy + Consul پاسخدهنده)
curl /health (Gateway, Prometheus, Grafana, Elasticsearch, Tempo, Kibana) → 200
SCENARIO1_OK (پرداخت 100 → Reservation Confirmed)
SCENARIO2_OK (پرداخت 99.99 → Failed، رزرو Pending)
```

اجرای اول تستها ۲ شکست خورد (`RealInfrastructureTests`: Elasticsearch و Object Storage) چون بالا آوردن Gateway بدون Profile، سرویسهای observability را متوقف کرده بود؛ پس از `docker compose --profile observability up -d` همه تستها سبز شدند.

---

## 7. توصیههای فوری (به ترتیب)

1. Commit کردن 4 فایل تغییر یافته.
2. اصلاح Runbook (توکن admin برای ساخت Tenant) و آمار تستها در `plan.md` / `PROJECT_STATUS.md`.
3. اعمال مالکیت Wallet در لایه امنیتی قبل از Phase 16.
4. اتصال Saga به API و ذخیره State پایدار + Consumer Refund.
5. سپس شروع Phase 14 (Kubernetes) طبق برنامه.
