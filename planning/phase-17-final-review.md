# Phase 17 — Final Review

**وضعیت:** ✅ کامل
**پیش‌نیاز:** همه فازها

## ۱. هدف آموزشی

Code Review سازمانی، تحلیل Risk، بررسی Performance و امنیت، و آماده‌سازی برای مصاحبه فنی.

## ۲. مسئله کسب‌وکار

قبل از تحویل پروژه باید مطمئن شود:

- داده‌ی مالی هر Tenant فقط برای خودش قابل دسترسی است.
- سرویس‌ها در برابر خطای Provider، پیام تکراری، Timeout و قطع وابستگی‌ها رفتار مشخص دارند.
- معماری و تصمیم‌ها قابل دفاع در مصاحبه و قابل ادامه‌ی توسعه هستند.
- بدهی‌های فنی صادقانه ثبت شده‌اند تا تصویر واقعی از پروژه وجود داشته باشد.

## ۳. معماری و تصمیم‌ها

- بازبینی معماری تأیید کرد مرز سرویس‌ها، Database-per-Service، CQRS و رویدادهای قراردادی رعایت شده‌اند.
- **رفع IDOR کیف پول و پرداخت:** همه‌ی Endpointهای Wallet و Payment به `TenantScope` محدود شدند:
  - کیف پول: Create/List/Get/Entries/Deposit/Withdraw/Reverse/Hold/Release/Transfer. در Transfer مالکیت مبدأ و مقصد بررسی می‌شود.
  - پرداخت: Create/List/Get.
  - منبع بیرون از محدوده‌ی Tenant پاسخ `404` می‌گیرد تا وجودش لو نرود.
  - Operator پلتفرم همچنان می‌تواند با درخواست صریح هر Tenant را مدیریت کند.
- E2E (`tests/e2e/scenarios.sh`) و Runbook با مدل مالکیت جدید هم‌راستا شدند (کیف پول برای Tenant نمونه‌ی `agent` ساخته می‌شود).
- تصمیم: بررسی مالکیت در Endpoint با یک خواندن اضافه انجام می‌شود؛ به‌عنوان هزینه‌ی امنیتی ثبت و مسیر بهینه‌سازی آینده در گزارش نهایی ذکر شد.
- بدهی‌های باقی‌مانده (Saga واقعی، Outbox `SKIP LOCKED`، gRPC بدون Authorization، کلید توسعه، Paging در حافظه، ...) در `docs/architecture/final-review.md` اولویت‌بندی شدند.

## ۴. کارهای انجام‌شده

1. **`src/Services/Wallet/Wallet.Api/Endpoints/WalletEndpoints.cs`** — افزودن `ClaimsPrincipal` و `RequireWalletAccessAsync`؛ محدود کردن ساخت/لیست/خواندن/عملیات مالی به Tenant توکن؛ بررسی دو طرف Transfer.
2. **`src/Services/Wallet/Wallet.Api/Endpoints/PaymentEndpoints.cs`** — محدود کردن Create/List/Get به Tenant توکن؛ پاسخ `404` برای پرداخت بیرون از محدوده.
3. **`tests/IntegrationTests/TravelHub.Api.IntegrationTests/WalletPaymentTests.cs`** — دو تست IDOR جدید:
   - توکن Tenant A روی کیف پول Tenant B (خواندن، Deposit، لیست) → `404` و لیست فقط کیف پول‌های خودش.
   - توکن Tenant B روی پرداخت Tenant A (خواندن، لیست، ساخت) → `404`.
4. **`tests/e2e/scenarios.sh`** و **`docs/operations/runbook.md`** — هم‌راستاسازی ساخت کیف پول با Tenant توکن agent.
5. **`docs/architecture/final-review.md`** — گزارش نهایی: خلاصه اجرایی، شواهد Build/Test، بازبینی معماری، OWASP Top 10، Secret/لاگ/IDOR، Performance، جدول ۱۵ سناریوی شکست، ثبت ریسک و بدهی، چک‌لیست Definition of Done و آمادگی مصاحبه.
6. **`docs/interview/README.md`** — راهنمای مصاحبه، توضیح دو دقیقه‌ای پروژه، ترتیب دمو، موضوع‌ها و نکات صداقت.
7. **`docs/interview/10-questions.md`** — ده سؤال کلیدی با پاسخ کوتاه، نکته‌ی عمیق و فایل مرجع.

## ۵. دستورهای اجرا و نتیجه Build/Test

```bash
# Build و تست متمرکز روی تغییرات
dotnet build src/Services/Wallet/Wallet.Api/Wallet.Api.csproj --nologo -v q
# → Build succeeded, 0 Warning, 0 Error

dotnet build tests/IntegrationTests/TravelHub.Api.IntegrationTests/TravelHub.Api.IntegrationTests.csproj --nologo -v q
# → Build succeeded, 0 Warning, 0 Error

dotnet test tests/IntegrationTests/TravelHub.Api.IntegrationTests/TravelHub.Api.IntegrationTests.csproj \
  --no-build --filter "FullyQualifiedName~WalletPaymentTests"
# → Passed! 10 Passed, 0 Failed

# Build و تست کل Solution در پایان فاز
dotnet build TravelHub.sln --nologo -v q
# → Build succeeded, 0 Warning, 0 Error

dotnet test TravelHub.sln --no-build --nologo -v q
# → 172 Passed, 0 Failed (107 Unit + 65 Integration)
```

**نکته:** `dotnet list TravelHub.sln package --vulnerable --include-transitive` در این اجرا به‌دلیل Timeout شبکه کامل نشد؛ در CI باید اجرا شود. بازبینی قبلی (قبل از افزودن Radzen) صفر آسیب‌پذیری داشت.

## ۶. کامیت‌ها

- `fix(wallet): enforce tenant ownership on wallet and payment endpoints`
- `docs(phase-17): add final review report and interview guide`

## ۷. مستندات تولیدشده

- `docs/architecture/final-review.md`
- `docs/interview/README.md`
- `docs/interview/10-questions.md`
- به‌روزرسانی `planning/plan.md`، `PROJECT_STATUS.md`، `LEARNING_PROGRESS.md` و `README.md`

## ۸. کارهای باقی‌مانده / بدهی فنی

اولویت بالا (قبل از Production):

- اتصال Saga به جریان واقعی، State پایدار EF، Workerها و Consumer Idempotent Refund در Wallet.
- Claiming یا `FOR UPDATE SKIP LOCKED` در OutboxDispatcher و پاک‌سازی Outbox/Inbox.
- Authorization برای gRPC داخلی.
- توقف Startup در محیط غیرDevelopment با کلید امضای پیش‌فرض.

اولویت متوسط: Concurrency Token رزرو، Paging در دیتابیس برای Wallet/Payment، Outbox/Retry و Paging برای Search، Redis Backplane برای SignalR، هشدار/SLO و Instrumentation EF/Redis، استقرار Admin.Web در Compose/K8s، تکمیل Audit Log و مدل Visa Request.

جزئیات کامل در جدول بخش ۷ `docs/architecture/final-review.md` است.

## ۹. راهنمای ادامه

پروژه در `planning/plan.md` به‌صورت کامل (Phase 0 تا 17) ثبت شده است. برای ادامه‌ی حرفه‌ای پروژه، بدهی‌های اولویت بالا را به‌صورت فازهای جدید `Phase 18+` تعریف کن و طبق همان قواعد هر فاز (Build سبز، تست، مستند، ADR در صورت تصمیم معماری) پیش برو.
