# Phase 6 — Wallet & Payment

**وضعیت:** ⬜ شروع نشده
**پیش‌نیاز:** Phase 5

## هدف آموزشی

Double-entry Ledger، تفاوت Wallet Balance و Ledger، Available و Pending Balance، `decimal` در برابر `double`، Idempotency، Reversal و Compensating Entry، Concurrency و Atomicity.

## دامنه کار

- `Wallet.Domain`: `Wallet`، `LedgerAccount`، `LedgerEntry`، `Money`، `Currency`
- `Payment` جدا از `Wallet` (Provider، PaymentAttempt، Status)
- Payment Simulator (بدون درگاه واقعی)
- `IdempotencyRecord` با Unique Index روی `(TenantId, IdempotencyKey)`
- Transfer بین سطوح: Platform → GSA → Tenant
- Multi-currency با نرخ تبدیل Configurable
- تست: موجودی کافی، انتقال غیرمجاز، تکرار درخواست، دو انتقال هم‌زمان، Reversal
- مستند `docs/learning/wallet-and-ledger.md`

## معیار خروج

- جمع Debit و Credit در هر تراکنش برابر است
- تکرار همان Idempotency Key موجودی را دو بار تغییر نمی‌دهد

## فاز بعدی

[Phase 7 — Network Communications](phase-07-network-communications.md)
