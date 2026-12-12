# Phase 1 — Domain Modeling

**وضعیت:** ⬜ شروع نشده
**پیش‌نیاز:** Phase 0

## هدف آموزشی

DDD در عمل: Aggregate، Aggregate Root، Value Object، Invariant، Domain Event، و تفاوت Entity و Value Object. همچنین شناخت Anemic Domain Model و دلیل پرهیز از آن.

## مسئله کسب‌وکار

قواعد سازمانی (Platform → GSA → Tenant) و قواعد مالی (موجودی، انتقال، برگشت) باید در جایی زندگی کنند که نتوان دور زد. اگر این قواعد در Service یا Controller بنشینند، هر مسیر جدید می‌تواند آن‌ها را نقض کند.

## دامنه کار

- پروژه‌های `Organization.Domain`، `Wallet.Domain`، `Reservation.Domain`
- Aggregateها: `Gsa`، `Tenant`، `OrganizationUser`، `Wallet` (با `LedgerEntry`)، `Reservation`
- Value Objectها: `Money`، `Currency`، `TenantCode`، `ContactInfo`، `DateRange`
- Domain Eventها: `TenantCreated`، `WalletCreated`، `FundsTransferred`، `ReservationRequested`
- Invariantها: مبلغ مثبت، Currency اجباری، موجودی کافی، عدم تغییر رکورد مالی، سلسله‌مراتب مجاز
- Unit Test برای همه Invariantها (مسیر مجاز و غیرمجاز)

## خارج از دامنه

API، EF Core، Database، Massaging، Message Broker.

## معیار خروج

- `dotnet build` و `dotnet test` سبز
- مستند `docs/learning/ddd.md` با ارجاع به کلاس‌های واقعی
- گزارش در `planning/phase-01-domain-modeling.md`

## فاز بعدی

[Phase 2 — ASP.NET Core & REST API](phase-02-aspnet-rest-api.md)
