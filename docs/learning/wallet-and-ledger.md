# Wallet، Ledger و پرداخت

این سند می‌گوید پول در TravelHub چطور حرکت می‌کند، چرا هر تغییر دو خط دارد، و چرا تکرار یک درخواست پول را دو بار جابه‌جا نمی‌کند. کد: `src/Services/Wallet`.

## 1. دو چیز که نباید قاطی شوند

| مفهوم | چه چیزی است | در کد |
| --- | --- | --- |
| Balance | عدد فعلی که کاربر می‌بیند | `Wallet.Available`، `Wallet.Held` |
| Ledger | تاریخچه‌ی تغییرات، فقط افزودنی | `Wallet.Entries`، جدول `wallet_ledger_entries` |
| Payment | تلاش برای گرفتن پول از درگاه | `Payment`، جدول `payments` |

موجودی همیشه از Ledger مشتق می‌شود. اگر این دو اختلاف داشتند، **Ledger درست است**. یک پرداخت هم به‌تنهایی موجودی را تغییر نمی‌دهد؛ Deposit ای که بعد از موفقیت می‌آید این کار را می‌کند. برای همین یک پرداخت ناموفق هیچ ردی در Ledger ندارد.

## 2. هر تراکنش دو خط دارد

```text
Deposit 100 USD
  External    Debit   100
  Available   Credit  100

Transfer 40 USD
  Available   Debit    40
  External    Credit   40
```

جمع Debit هر Reference با جمع Credit همان Reference برابر است. تست `Given_a_ledger_When_it_is_checked_Then_every_reference_balances` همین را برای همه‌ی Referenceها چک می‌کند.

چرا دو خط؟ چون یک خط فقط می‌گوید «موجودی عوض شد». دو خط می‌گوید **از کجا به کجا**. حسابداری، حسابرسی و رفع اختلاف به همین نیاز دارد.

## 3. چرا `decimal` و نه `double`

`double` عدد را در مبنای دو ذخیره می‌کند و `0.1 + 0.2` می‌شود `0.30000000000000004`. برای پول فاجعه است. `decimal` در مبنای ده است و خطای نمایش ندارد. ستون هم `numeric(18,2)` است، نه `double precision`.

## 4. Available و Held

```text
Available = پولی که آزاد است
Held      = پولی که برای یک رزرو نگه داشته شده
Total     = Available + Held
```

`Hold` پول را از Available به Held می‌برد (نه بیرون). `ReleaseHold` برمی‌گرداند. `Withdraw` پول را از Available بیرون می‌برد.

## 5. Idempotency: چرا Header

اگر کلاینت Timeout بخورد، نمی‌داند درخواست انجام شده یا نه. بدون Idempotency، تلاش دوباره دو Deposit می‌سازد.

```http
POST /api/wallets/{id}/deposits
Idempotency-Key: 7f1c2a...
```

قواعد:

1. کلید **الزامی** است (`idempotency.key_required`). درخواست پولی بدون کلید رد می‌شود.
2. کلید + همان Body → همان پاسخ قبلی؛ پول تکان نمی‌خورد.
3. کلید + Body متفاوت → `409 idempotency.key_conflict`؛ این اشتباه کلاینت است.
4. اگر عملیات شکست بخورد، رکورد کلید حذف می‌شود تا تلاش بعدی ممکن باشد.

چه کسی داور است؟ **دیتابیس.** جدول `idempotency_records` یک Unique Index روی `(scope, key)` دارد:

```csharp
builder.HasIndex(record => new { record.Scope, record.Key }).IsUnique();
```

رکورد **قبل** از عملیات نوشته می‌شود. دو درخواست هم‌زمان: یکی Insert می‌کند، دیگری در دیتابیس می‌بازد و پاسخ برنده را می‌خواند. قفل در حافظه‌ی برنامه با چند Instance کار نمی‌کند.

## 6. Reversal: اصلاح با رکورد جدید

Ledger دست‌نخورده است. برای برگرداندن یک Deposit:

```text
Available   Debit   100   reference: reversal:deposit:1
External    Credit  100   reference: reversal:deposit:1
```

- اصل و برگشت هر دو می‌مانند.
- برگشت دوم `409 wallet.already_reversed`.
- اگر پول خرج شده باشد، `400 wallet.insufficient_funds`. موجودی منفی معنا ندارد.

## 7. پرداخت

```text
POST /api/payments  → Payment (Pending)
                     ↓ IPaymentProvider.ChargeAsync
                     ↓ RecordAttempt
              Succeeded / Failed (نه تغییر موجودی)
```

`SimulatedPaymentProvider` قطعی است: مبلغی که به `.99` تمام شود رد می‌شود. برای تست مسیر شکست بدون شبکه.

`Payment.RecordAttempt` فقط در حالت `Pending` کار می‌کند؛ یک Callback دیرهنگام نمی‌تواند نتیجه را عوض کند.

## 8. هم‌زمانی

هر Wallet ستون `xmin` دارد (ADR و Phase 3). دو درخواست که یک Wallet را هم‌زمان تغییر دهند: دومی `409 wallet.concurrency_conflict` می‌گیرد. **هیچ Retry خودکار روی پول نیست**؛ کلاینت باید دوباره بخواند و تصمیم بگیرد.

انتقال دو Wallet در یک `SaveChanges` است، پس هر دو یا هیچ‌کدام.

## 9. بدهی یا محدودیت

1. انتقال بین Platform، GSA و Tenant فعلاً فقط بین Walletهای همین سرویس است. انتقال بین سرویس‌ها به Outbox/Saga نیاز دارد (Phase 8 و 9).
2. نرخ تبدیل ارز (Multi-currency) پیاده نشده؛ `Money.Add` با ارز متفاوت خطا می‌دهد.
3. `Idempotency-Key` برای Hold/Release لازم نیست؛ این دو بار تکرار، موجودی را خراب نمی‌کنند (Hold دوبار → دو Hold، که می‌تواند اشتباه باشد). Phase 17 بازبینی شود.

## 10. تمرین

1. یک Deposit با کلید `k1` بزن، بعد همان را تکرار کن. Ledger باید ۲ خط داشته باشد، نه ۴.
2. همان `k1` را با مبلغ دیگر بفرست. باید `409` بگیری.
3. Deposit 100 بزن، 60 Hold کن، بعد Reversal بزن. باید `400 insufficient_funds` بگیری.
