# Transaction و Concurrency در دیتابیس

این مستند رفتار واقعی Phase 3 را توضیح می‌دهد.

## 1. مرز Transaction

- یک `SaveChangesAsync` = یک Transaction.
- مرز Aggregate = مرز Transaction. در Phase 3، هر Repository فقط یک Aggregate را ذخیره می‌کند.
- بین سرویس‌ها Transaction مشترک وجود ندارد. برای هماهنگی: Saga + Outbox (Phase 8 و 9).

## 2. Optimistic Concurrency با `xmin`

```csharp
builder.UseXminAsConcurrencyToken();   // src/BuildingBlocks/BuildingBlocks.Persistence
```

PostgreSQL یک ستون مخفی `xmin` در هر ردیف دارد: شناسه‌ی آخرین Transaction که ردیف را نوشته است.

- EF Core این ستون را در `WHERE` می‌گذارد.
- اگر ردیف بین خواندن و نوشتن تغییر کرده باشد، `UPDATE` صفر ردیف را می‌زند.
- EF Core استثنای `DbUpdateConcurrencyException` می‌دهد.

مزیت: بدون ستون اضافه، بدون Trigger، بدون Lock روی خواندن.

## 3. تست واقعی

`tests/IntegrationTests/TravelHub.Api.IntegrationTests/WalletConcurrencyTests.cs`

مراحل:

1. کیف پول با موجودی ۱۰۰ ساخته می‌شود.
2. دو Context جدا همان ردیف را می‌خوانند.
3. Context اول ۱۰ واریز می‌کند و موفق می‌شود.
4. Context دوم ۲۰ واریز می‌کند → `DbUpdateConcurrencyException`.
5. خواندن نهایی: موجودی ۱۱۰ است، نه ۱۳۰.

این همان «Lost Update» است که بدون Concurrency Token رخ می‌دهد.

## 4. واکنش API

`src/Services/Wallet/Wallet.Api/ConcurrencyExceptionHandler.cs`

```json
{
  "status": 409,
  "title": "Concurrent modification",
  "code": "wallet.concurrency_conflict"
}
```

قاعده: عملیات مالی را خودکار Retry نکن. کلاینت باید موجودی جدید را بخواند و تصمیم بگیرد. Retry خودکار روی پول می‌تواند دو بار برداشت کند.

## 5. Pessimistic Concurrency (کجا لازم است؟)

`SELECT ... FOR UPDATE` وقتی مناسب است که:

- تصمیم به خواندن مقدار فعلی وابسته است و نرخ تعارض بالا است،
- یا تعداد ردیف‌های درگیر زیاد است و Retry گران می‌شود.

در این پروژه فعلاً Optimistic کافی است. اگر نرخ تعارض در Wallet بالا رفت، در Phase 6 با اندازه‌گیری بررسی می‌شود.

## 6. Idempotency (Phase 6)

Concurrency Token از Lost Update جلوگیری می‌کند، اما از **تکرار** درخواست جلوگیری نمی‌کند: اگر کلاینت `POST /deposits` را دو بار بفرستد، دو واریز ثبت می‌شود. راه‌حل: جدول `IdempotencyRecords` با کلید یکتا. به Phase 6 موکول شد.

## 7. ترتیب و شکست

- اگر `SaveChangesAsync` شکست بخورد، همه تغییرهای آن Context برمی‌گردند.
- Domain Eventها پس از ذخیره پاک می‌شوند (Phase 8 Outbox).
- در Phase 3، Repository خودش `SaveChangesAsync` را صدا می‌زند. در Phase 4 یک `IUnitOfWork` و Pipeline Behavior این کار را مرکزی می‌کند.
