# گزارش نهایی بازبینی معماری، امنیت و Performance — TravelHub

**تاریخ:** 2026-12-16 · **شاخه:** `develop` · **فاز:** Phase 17 — Final Review

این گزارش نتیجه‌ی بازبینی نهایی پروژه است. هر ادعا با کد، تست یا خروجی واقعی بررسی شده و شکاف‌های باقی‌مانده صادقانه ثبت شده‌اند.

---

## ۱. خلاصه اجرایی

TravelHub یک سیستم رزرو سفر با معماری Microservice، Database-per-Service، پیام‌رسانی ناهمگام (Outbox/Inbox)، Saga، دفتر کل مالی دوطرفه، Gateway، Observability و پنل Blazor Admin است.

در این فاز دو شکاف امنیتی واقعی بسته شد:

1. **IDOR کیف پول:** قبلاً هر توکنی با دانستن `walletId` می‌توانست موجودی را ببیند یا عملیات مالی انجام دهد. اکنون `WalletEndpoints` مالکیت را با `TenantScope` بررسی می‌کند و هر کیف پول بیرون از محدوده Tenant را `404` می‌دهد.
2. **IDOR پرداخت:** ساخت، لیست و خواندن پرداخت هم به Tenant توکن محدود شد. قبلاً `tenantId` از Query/Body بدون مقایسه با Claim استفاده می‌شد.

هر دو با تست یکپارچه روی PostgreSQL واقعی قفل شدند (`WalletPaymentTests`). اسکریپت E2E و Runbook هم با مدل جدید مالکیت هم‌راستا شدند.

**وضعیت کلی:** پروژه برای نمایش و مصاحبه آماده است، اما چند بدهی شناخته‌شده (به‌ویژه اتصال Saga به جریان واقعی، قفل Outbox و کلید امضای توسعه) باید قبل از استفاده‌ی Production بسته شوند.

---

## ۲. شواهد Build و Test

| بررسی | نتیجه |
| --- | --- |
| `dotnet build TravelHub.sln --nologo -v q` | موفق — 0 Warning، 0 Error |
| تست کامل (`dotnet test`) | 172 Passed، 0 Failed (107 Unit + 65 Integration) |
| تست‌های جدید IDOR | 2 تست (کیف پول و پرداخت) + 8 تست موجود `WalletPaymentTests` = 10 سبز |
| بسته‌های آسیب‌پذیر | در بازبینی قبلی (قبل از افزودن Radzen) صفر بود؛ اجرای مجدد در این فاز به‌دلیل Timeout شبکه کامل نشد و باید در CI بررسی شود |
| تست روی زیرساخت واقعی | Redis، RustFS و Elasticsearch در تست‌های Integration واقعی |
| اجرای زنده | Gateway روی kind، پنل Admin، رزرو و SEO در Phase 16 بررسی شد |

> این اعداد بعد از تغییرات Phase 17 به‌دست آمده‌اند. اجرای مجدد تست‌ها برای تأیید نهایی در گزارش فاز ثبت شده است.

---

## ۳. بازبینی معماری و مرز سرویس‌ها

| معیار | یافته | وضعیت |
| --- | --- | --- |
| جداسازی لایه‌ها | Domain به Infrastructure وابسته نیست؛ Api فقط `ISender` را صدا می‌زند؛ پاسخ‌ها View هستند؛ 6 Architecture Test و `NamingConventionTests` | ✅ |
| Database-per-Service | سه DbContext و سه Migration مستقل؛ هیچ Join یا Query مستقیم بین دیتابیس‌ها نیست | ✅ |
| مرز سرویس‌ها | Identity، Organization، Reservation (شامل Visa)، Wallet، Gateway؛ قرارداد رویدادها در `BuildingBlocks.Contracts` و قفل‌شده با `ContractTests` | ✅ |
| ارتباط Sync | Gateway → یک سرویس؛ gRPC فقط برای پرس‌وجوی داخلی (Balance/Tenant)؛ زنجیره‌ی Sync عمیق وجود ندارد | ✅ |
| ارتباط Async | RabbitMQ + MassTransit؛ Outbox در Wallet و Inbox در Reservation؛ `PaymentCompletedIntegrationEvent` مسیر واقعی پرداخت → تأیید رزرو | ✅ |
| حذف کد تکراری | `TenantScope` مشترک جای بررسی‌های دستی Tenant را در Reservation، Wallet و Payment گرفت؛ الگوی `IdempotentOperation` مشترک Deposit/Withdraw/Reverse/Transfer/Payment است | ✅ |
| وابستگی نامناسب | Endpointها `DbContext` یا Repository را مستقیم نمی‌گیرند؛ `TimeProvider` در مسیرهای دامنه تزریق می‌شود | ✅ (به‌جز Saga) |

**شکاف معماری:** Saga هنوز به‌صورت کامل به جریان واقعی متصل نیست (State در حافظه، بدون Worker واقعی Availability/Payment/Supplier و بدون Consumer Refund در Wallet). این بزرگ‌ترین بدهی معماری پروژه است.

---

## ۴. بازبینی امنیت

### ۴.۱ OWASP Top 10

| ریسک | کنترل‌های موجود | شاهد | وضعیت |
| --- | --- | --- | --- |
| A01 Broken Access Control | Policy برای هر Endpoint، `TenantScope`، `TenantIsolationFilter`، بررسی مالکیت در Handler، و اکنون بررسی مالکیت در Wallet/Payment | `AuthorizationTests`، تست‌های جدید `WalletPaymentTests` | ✅ برای REST · ⚠️ gRPC داخلی Authorization ندارد |
| A02 Cryptographic Failures | رمز با PBKDF2-SHA256، مقایسه‌ی زمان‌ثابت Secret، JWT امضاشده، توسعه‌ی مبتنی بر کلید | `Security.UnitTests`، `IdentityApiTests` | ⚠️ کلید امضای توسعه در `appsettings.json` است (فقط برای dev) |
| A03 Injection | EF Core Parameterized، بدون SQL رشته‌ای، FluentValidation، DTO صریح | تست‌های Validation و Integration | ✅ |
| A04 Insecure Design | ADRها، Idempotency دیتابیسی، Saga، Rate Limit، Outbox/Inbox | تست‌های Wallet، Gateway، Saga | ✅ (با بدهی Saga) |
| A05 Security Misconfiguration | Config از Environment، `.env` بیرون از Git، CORS محدود در Gateway | `docker-compose.yml`، `deploy/`، `.env.example` | ⚠️ مقادیر توسعه در appsettings؛ محافظ Production برای رد کردن کلید پیش‌فرض وجود ندارد |
| A06 Vulnerable Components | `dotnet list package --vulnerable --include-transitive` در CI و بازبینی قبلی صفر بود | بازبینی مجدد در این فاز Timeout شد؛ نیاز به اجرای موفق در CI | ⚠️ |
| A07 Identification Failures | Refresh Token Rotation، ابطال در استفاده‌ی مجدد، Policy در هر درخواست | `IdentityApiTests`، `Security.UnitTests` | ✅ (با بدهی Refresh Token در حافظه) |
| A08 Integrity Failures | بررسی Issuer/Audience/Signature/Lifetime، Permission از Claim + Policy | `JwtAccessTokenTests` | ✅ |
| A09 Logging Failures | Structured Logging، عدم ثبت Token/Password در Handlerها، Audit Hooks | بازبینی کد `Log*` و `GatewayApiClient` | ⚠️ Audit Log کامل در Backend وجود ندارد؛ Alerting/SLO ندارد |
| A10 SSRF | Providerها Simulator داخلی هستند و URL دلخواه کاربر فراخوانی نمی‌شود | `SimulatedPaymentProvider`، ProviderSimulator | ✅ محدود به دامنه‌ی فعلی |

### ۴.۲ Secretها و لاگ‌های حساس

- در `.gitignore` فایل `.env` حذف شده و فقط `.env.example` در Git است.
- مقادیر `SigningKey` و `DemoPassword` در `appsettings.json` فقط برای اجرای محلی هستند و در Compose/K8s با Secret/Env override می‌شوند.
- بازبینی `Log*` در کد سرویس‌ها و `GatewayApiClient` نشان داد Token، Password یا Authorization Header ثبت نمی‌شود.
- **ریسک باقی‌مانده:** اگر کسی `appsettings.json` را بدون override در محیط واقعی اجرا کند، کلید امضای توسعه فعال می‌شود. توصیه: در Startup محیط غیرDevelopment با کلید پیش‌فرض یا کوتاه، برنامه را متوقف کند.

### ۴.۳ IDOR — یافته‌ی بسته‌شده

قبل از اصلاح:

```text
GET /api/wallets/{walletId}          با توکن هر Tenant → 200 (افشای موجودی)
POST /api/wallets/{walletId}/deposits با توکن هر Tenant → 200 (تغییر موجودی)
GET /api/payments?tenantId={other}    با توکن هر Tenant → 200 (افشای پرداخت‌ها)
POST /api/payments با tenantId دیگر   → 201 (ایجاد پرداخت برای Tenant دیگر)
```

بعد از اصلاح:

- `WalletEndpoints`: `Create`, `List`, `Get`, `ListEntries`, `Deposit`, `Withdraw`, `ReverseDeposit`, `Hold`, `ReleaseHold`, `Transfer` همه از `TenantScope` استفاده می‌کنند. Transfer هر دو طرف را بررسی می‌کند.
- `PaymentEndpoints`: `Create`, `List`, `Get` به Tenant توکن محدود شدند.
- پاسخ به منبع بیرون از محدوده `404 wallet.not_found` یا `404 payment.not_found` است تا وجود منبع لو نرود.
- Operator پلتفرم (`platform.manage_gsas`) همچنان می‌تواند هر Tenant را با درخواست صریح مدیریت کند.
- **هزینه‌ی Performance:** در Endpointهای Wallet یک خواندن اضافه برای بررسی مالکیت انجام می‌شود. این تصمیم امنیتی آگاهانه است و در آینده می‌توان بررسی را داخل Query/Repository با فیلتر Tenant انجام داد تا یک Round-trip کمتر شود.

---

## ۵. بازبینی Performance

| موضوع | یافته | اقدام / توصیه |
| --- | --- | --- |
| Indexها | `gsas.code` یکتا، `tenants.gsa_id`، `(tenant_id, email)`، `(TenantId, Code)` و `(TenantId, Status)` رزرو، `(OwnerId, OwnerType, Currency)` کیف پول، `(wallet_id, Reference)` Ledger، `(TenantId, Status)` پرداخت، `(Scope, Key)` Idempotency، `(ProcessedOn, NextAttemptOn)` Outbox | ✅ Indexهای اصلی وجود دارند |
| N+1 | در Handlerها Query داخل حلقه وجود ندارد؛ Loadها با `AsNoTracking` برای خواندن و `Include`/Owned Mapping برای Ledger | ✅ در مسیرهای اصلی |
| Paging | `ListWalletsAsync` و `ListPaymentsAsync` ابتدا همه‌ی ردیف‌ها را از دیتابیس می‌خوانند و بعد در حافظه صفحه‌بندی می‌کنند؛ لیست کیف پول کل Ledger هر کیف پول را هم بارگذاری می‌کند | ⚠️ بدهی Performance: انتقال `Skip/Take` و `Count` به دیتابیس (به‌خصوص برای داده‌ی زیاد) |
| Cache | Cache Aside برای `GetTenantQuery` با TTL پنج دقیقه و Invalidation در تغییرات Tenant؛ قفل per-key برای Cache Stampede؛ خطای Redis غیرکشنده | ✅ |
| Outbox | Dispatcher با Backoff؛ ولی بدون `SKIP LOCKED` و Claiming، با چند Replica ممکن است Publish تکراری رخ دهد؛ پاک‌سازی قدیمی‌ها وجود ندارد | ⚠️ بدهی: Inbox اثر تکراری را خنثی می‌کند ولی ترافیک اضافه می‌شود |
| Concurrency | `xmin` روی Wallet و `409 wallet.concurrency_conflict`؛ Reservation Concurrency Token ندارد | ⚠️ بدهی Reservation |
| Search | Index Best-Effort بعد از تغییر رزرو؛ در دسترس نبودن Elasticsearch مسیر اصلی را Fail نمی‌کند؛ نتیجه به 20 مورد محدود است | ⚠️ بدهی: Outbox/Retry و صفحه‌بندی |
| اندازه‌گیری | Benchmark یا Load Test واقعی انجام نشده است | در گزارش به‌عنوان کار باقی‌مانده ثبت شد |

---

## ۶. سناریوهای شکست (15 مورد)

این جدول رفتار مورد انتظار و شواهد واقعی هر سناریو را نشان می‌دهد. وضعیت «تست‌شده» یعنی تست خودکار یا اجرای واقعی دارد؛ «طراحی‌شده» یعنی کد مسیر را پوشش می‌دهد ولی تست اختصاصی شکست ندارد.

| # | سناریو | رفتار مورد انتظار | شاهد | وضعیت |
| --- | --- | --- | --- | --- |
| 1 | Provider پرداخت مبلغ را رد می‌کند (`.99`) | پرداخت `Failed`، رزرو `Pending` می‌ماند، رویداد موفق منتشر نمی‌شود | `Given_an_amount_ending_in_99...` + سناریوی E2E 2 | ✅ تست‌شده |
| 2 | Retry درخواست مالی با همان Idempotency-Key | یک اثر مالی، همان پاسخ ذخیره‌شده؛ کلید با Body متفاوت `409` | تست‌های `WalletPaymentTests` | ✅ تست‌شده |
| 3 | دو درخواست هم‌زمان روی یک کیف پول | یکی موفق، دیگری `409 wallet.concurrency_conflict` (xmin) | `WalletConcurrencyTests` | ✅ تست‌شده |
| 4 | موجودی کافی نیست یا Hold/Release | `wallet.insufficient_funds` و عدم تغییر Ledger | تست‌های `Wallet.UnitTests` و Integration | ✅ تست‌شده |
| 5 | خطای Supplier بعد از پرداخت موفق | Saga یک `RefundPaymentCommand` می‌فرستد، به `Compensating` می‌رود و بعد از `PaymentRefunded` رزرو `Failed` می‌شود | `ReservationSagaTests` (Test Harness) | ⚠️ Saga تست شده؛ Consumer واقعی Refund در Wallet وجود ندارد |
| 6 | Timeout پاسخ Supplier | بعد از ۳۰ ثانیه Timeout، همان مسیر Refund و Failed | `ReservationSagaTests` با پیام Timeout | ⚠️ پیام مستقیم تست شده؛ Delayed Exchange واقعی RabbitMQ تست نشده |
| 7 | پیام تکراری (SupplierFailed/Booked دوباره) | در `Compensating`/`Confirmed`/`Failed` نادیده گرفته می‌شود؛ Refund دوم ساخته نمی‌شود | `ReservationSagaTests` | ✅ تست‌شده |
| 8 | پیام تکراری RabbitMQ در Consumer | Inbox با کلید یکتای `(MessageId, Consumer)` مانع اعمال دوباره می‌شود | `MessagingTests` | ✅ تست‌شده |
| 9 | قطع RabbitMQ هنگام ثبت پرداخت | Outbox در همان SaveChanges نوشته می‌شود؛ Dispatcher بعداً با Backoff می‌فرستد | `MessagingTests` (Outbox dispatch) | ⚠️ طراحی و تست منطق؛ قطع واقعی Broker تست نشده |
| 10 | قطع PostgreSQL یا Redis | Readiness دیتابیس Fail می‌شود؛ Redis اختیاری است و Cache به Memory برمی‌گردد بدون Fail شدن درخواست | `HealthEndpointTests`، `CacheAndStorageTests` | ⚠️ Health و Cache تست شده؛ قطع واقعی دیتابیس در Chaos Test تست نشده |
| 11 | قطع Elasticsearch | جست‌وجو Fail می‌شود ولی Create/Confirm/Cancel رزرو موفق می‌ماند (Index Best-Effort) | تست‌های Search + کد | ✅ طراحی و تست واحد؛ Chaos قطع سرویس تست نشده |
| 12 | قطع Object Storage یا فایل نامعتبر | `503 storage.disabled` یا `400` برای نوع/حجم/امضای فایل نامعتبر | `ReservationDocumentsTests`، `DocumentRulesTests` | ✅ تست‌شده |
| 13 | انقضای Access Token / استفاده‌ی مجدد Refresh Token | توکن تازه صادر می‌شود؛ استفاده‌ی دوباره از Refresh قدیمی رد و خانواده ابطال می‌شود | `IdentityApiTests` | ✅ تست‌شده (Refresh Token در حافظه است؛ Revocation List پایدار ندارد) |
| 14 | درخواست به Tenant دیگر (IDOR) | `404` بدون افشای وجود منبع | `AuthorizationTests` + تست‌های جدید Wallet/Payment | ✅ تست‌شده |
| 15 | Rate Limit / از دست رفتن یک Instance پشت Gateway | سیاست‌های fixed/sliding/concurrency پاسخ `429`؛ Gateway Instance ناسالم را از RoundRobin حذف می‌کند | `Gateway.UnitTests` | ✅ تست‌شده |

**جمع‌بندی:** ۹ سناریو تست‌شده، ۶ سناریو طراحی‌شده با شکاف تست Chaos یا بدهی پیاده‌سازی. هیچ‌کدام به‌عنوان «تست Chaos کامل» ادعا نمی‌شوند.

---

## ۷. ثبت ریسک و بدهی‌های باقی‌مانده

| اولویت | ریسک | اثر | توصیه |
| --- | --- | --- | --- |
| بالا | Saga به جریان واقعی وصل نیست؛ State در حافظه؛ Refund Consumer در Wallet نیست | پرداخت موفق و خطای Supplier در Production بدون Compensation واقعی می‌ماند | اتصال initiation، Workerها، State پایدار EF و Consumer Idempotent Refund |
| بالا | OutboxDispatcher بدون `SKIP LOCKED` | Publish تکراری با چند Replica | Claiming یا `FOR UPDATE SKIP LOCKED` + پاک‌سازی |
| بالا | gRPC داخلی Authorization ندارد | هر کسی داخل شبکه می‌تواند Balance/Tenant را بخواند | Client Credentials یا mTLS و Policy |
| بالا | کلید امضای توسعه در appsettings | خطر استفاده‌ی تصادفی در Production | توقف Startup در محیط غیرDevelopment با کلید پیش‌فرض |
| متوسط | Reservation Concurrency Token ندارد | دو Confirm هم‌زمان روی وضعیت قدیمی | افزودن `xmin` و تست هم‌زمانی |
| متوسط | Paging در حافظه در Wallet/Payment | مصرف حافظه و تأخیر با داده‌ی زیاد | انتقال Paging به Query دیتابیس |
| متوسط | Search بدون Outbox/Retry و بدون Paging | Index ناهمگام یا ناقص | استفاده از Outbox و صفحه‌بندی |
| متوسط | SignalR بدون Backplane | Realtime بین چند Replica کامل کار نمی‌کند | Redis Backplane |
| متوسط | Observability بدون Alert/SLO و Instrumentation EF/Redis | تشخیص کندی Query سخت | افزودن Metric/Alert و SLO |
| متوسط | Admin.Web در Compose/K8s نیست؛ Audit/Visa مدل کامل ندارد | پنل فقط محلی اجرا می‌شود | استقرار Admin پشت Gateway و تکمیل Endpointها |
| پایین | Gateway بدون احراز هویت/Retry/Circuit Breaker | Resilience محدود در ترافیک واقعی | افزودن Policy و Health-aware Retry |
| پایین | Revocation List پایدار برای Refresh Token نیست | ابطال فوری در چند Instance تضمینی نیست | Store پایدار Token و Revocation |

جزئیات بدهی‌های هر فاز در گزارش همان فاز در `planning/phase-XX-*.md` ثبت شده است.

---

## ۸. Definition of Done (چک‌لیست نهایی)

بر اساس بخش 28 پرامپت اصلی و شواهد پروژه:

- [x] معماری و مرز سرویس‌ها مستند و پیاده‌سازی شده است (`docs/architecture/`, ADR-001 تا ADR-012)
- [x] دامنه‌ی مالی با `decimal` و Currency مشخص و Ledger دوطرفه است
- [x] Nullable فعال است و Build کل Solution بدون Warning است
- [x] هر Command/Query از لایه‌ی Application و Handler عبور می‌کند و Endpoint به EF وابسته نیست
- [x] Database-per-Service با Migration مستقل و PostgreSQL واقعی
- [x] احراز هویت JWT، Policy-based Authorization و Tenant Isolation با تست IDOR (Reservation، Wallet، Payment)
- [x] Wallet/Payment با Idempotency دیتابیسی، Concurrency `xmin` و Reversal
- [x] RabbitMQ/MassTransit با Outbox/Inbox و Contract Test رویدادها
- [x] Saga با تست Harness و مستند سناریوی شکست (با بدهی اتصال واقعی)
- [x] YARP Gateway با Rate Limiting و Load Balancing
- [x] Redis Cache، Object Storage با Presigned URL، Elasticsearch با تست واقعی
- [x] Serilog + OpenTelemetry + Prometheus + Grafana + Tempo + Kibana
- [x] Docker Compose و Kubernetes/Helm با Probe، HPA و مستندات
- [x] تست‌های Unit، Integration، Architecture، Contract، Gateway، Saga و E2E خودکار
- [x] CI/CD تعریف‌شده (`.gitlab-ci.yml`) و مراحل آن محلی اجرا شده است
- [x] پنل Blazor Admin با Radzen، دو تم، Design Token، Gateway Client و SEO بخش عمومی
- [x] هر فاز گزارش فارسی و مستند آموزشی در `docs/learning/` دارد
- [x] هیچ Secret واقعی در Git نیست (فقط مقادیر توسعه و `.env.example`)
- [x] گزارش نهایی، بازبینی OWASP/Performance و 15 سناریوی شکست ثبت شد
- [x] `docs/interview/` با ۱۰ سؤال و پاسخ آماده است
- [ ] بدهی‌های اولویت بالا قبل از Production بسته شوند (در جدول بخش ۷)

---

## ۹. آمادگی برای مصاحبه

برای ارائه‌ی مؤثر در مصاحبه:

1. ابتدا معماری را در ۲ دقیقه توضیح بده و فقط روی دو یا سه تصمیم عمیق تمرکز کن (Ledger/Idempotency، Saga/Outbox، Tenant Isolation).
2. یک مثال واقعی از باگ و اصلاح بیاور: خطای ترجمه‌ی EF در لیست کیف پول، یا IDOR کیف پول/پرداخت که در همین فاز بسته شد.
3. درباره‌ی بدهی‌ها صادق باش و بگو چه چیزی را تست نکرده‌ای (مثلاً Chaos قطع RabbitMQ یا Delayed Exchange واقعی).
4. سؤال‌ها و پاسخ‌های آماده در [docs/interview/10-questions.md](../interview/10-questions.md) و راهنمای دمو در [docs/interview/README.md](../interview/README.md) است.
