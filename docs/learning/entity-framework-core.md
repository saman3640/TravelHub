# EF Core 10 در TravelHub

این مستند به کد واقعی Phase 3 ارجاع می‌دهد.

## 1. ساختار

```text
src/Services/<Service>/<Service>.Infrastructure/
  <Service>DbContext.cs              ← یک Context برای هر سرویس
  Configurations/*.cs                ← IEntityTypeConfiguration
  Persistence/*Repository.cs         ← اینترفیس + پیاده‌سازی EF
  <Service>PersistenceExtensions.cs  ← AddDbContext + ثبت Repository
  <Service>DbContextFactory.cs       ← فقط برای dotnet ef
  Migrations/                        ← Migration سرویس
src/BuildingBlocks/BuildingBlocks.Persistence/
  MoneyMapping.cs                    ← نگاشت مشترک پول
  UintRowVersion.cs                  ← xmin مشترک
```

## 2. چرا Value Object با Owned Type؟

| گزینه | نتیجه |
| --- | --- |
| جدول جدا برای `Money` | Join بی‌دلیل، شناسه مصنوعی، نقض مفهوم Value Object |
| سه ستون ساده در همان جدول (`OwnsOne`) | بدون Join، بدون Id، اتمیک با ردیف والد |
| نگه‌داشتن `decimal` خالی | ارز گم می‌شود و `Money` دیگر مفهوم نیست |

انتخاب پروژه: `OwnsOne` برای `Available`، `Held`، `TotalPrice`، `Price` و `Period`. کد: `WalletConfiguration` و `ReservationConfiguration`.

`Currency` با Value Converter به یک ستون `char(3)` تبدیل می‌شود:

```csharp
property.HasConversion(currency => currency.Code, code => Currency.From(code))
```

## 3. شناسه Strongly Typed

`TenantId` یک `record struct` است. نگاشت:

```csharp
builder.Property(tenant => tenant.Id)
    .HasConversion(id => id.Value, value => new TenantId(value))
    .ValueGeneratedNever();
```

`ValueGeneratedNever` مهم است: شناسه را دامنه می‌سازد، نه دیتابیس.

## 4. نکته‌ای که تست‌ها پیدا کردند

دو خط Ledger با **یک نمونه‌ی مشترک** `Money` ساخته می‌شدند. EF Core یک نمونه را یک Owned Entity می‌بیند؛ ردیف دوم بدون ستون‌های پول Insert شد و PostgreSQL خطای `null value in column "amount"` داد.

درس: هر Owned Entity باید نمونه‌ی خودش را داشته باشد. راه‌حل در دامنه: `Wallet.Copy(amount)` — کد در `Wallet.RecordPair` و `TransferTo`.

## 5. Migration

```bash
dotnet ef migrations add InitialCreate \
  --project src/Services/Wallet/Wallet.Infrastructure \
  --startup-project src/Services/Wallet/Wallet.Infrastructure \
  --output-dir Migrations
```

- ابزار در `dotnet-tools.json` قفل شده است (`dotnet tool restore`).
- هر Context یک فایل تاریخچه‌ی جدا دارد (`__wallet_migrations`) تا در تست، سه سرویس بتوانند یک دیتابیس بگیرند.
- Migrationها با `dotnet ef` ساخته می‌شوند، اما اجرای آن‌ها در محیط واقعی Job جدا است (Phase 13).

## 6. Indexهای واقعی

| جدول | Index | چرا |
| --- | --- | --- |
| `gsas` | `ux_gsas_code` (unique) | کد تکراری معنا ندارد |
| `organization_users` | `ux_organization_users_tenant_email` | ایمیل در یک Tenant یکتاست |
| `wallets` | `ux_wallets_owner_currency` | دو کیف پول برای یک مالک، موجودی را تقسیم می‌کند |
| `wallet_ledger_entries` | `ix_..._wallet_reference` | گزارش یک عملیات با Reference |
| `reservations` | `ux_reservations_tenant_code` | کد رزرو در Tenant یکتاست |
| `reservations` | `ix_reservations_tenant_status` | لیست وضعیت یک Tenant |

نکته: در `HasIndex` نام **Property** نوشته می‌شود، نه نام ستون. `HasIndex("wallet_id", "reference")` خطا داد چون ستون `reference` است و Property اسمش `Reference` است.

## 7. تست با PostgreSQL واقعی

```bash
docker compose up -d postgres
export TRAVELHUB_TEST_DB="Host=localhost;Port=5432;Database=travelhub_test;Username=travelhub;Password=travelhub"
dotnet test TravelHub.sln
```

- اگر `TRAVELHUB_TEST_DB` تنظیم نشود، تست‌ها Skip می‌شوند و دلیل را نشان می‌دهند (`PostgresFactAttribute`).
- `TRAVELHUB_TESTCONTAINERS=true` مسیر Testcontainers را فعال می‌کند (نیاز به دسترسی به Docker Hub).
- Fixture اول Migration را اجرا می‌کند، بعد جدول‌ها را `TRUNCATE` می‌کند تا اجرای دوباره با Unique Index تعارض نداشته باشد.

## 8. چیزهایی که این فاز یاد داد

1. Provider InMemory رفتار PostgreSQL را شبیه‌سازی نمی‌کند: xmin، Unique Index با Collation، و `timestamp with time zone` را ندارد.
2. `HasColumnName` و `HasPrecision` در Namespace `Microsoft.EntityFrameworkCore` هستند؛ `using` آن‌ها فراموش می‌شود.
3. `AddDbContext` یک `DbContextOptionsBuilder` غیرجنریک می‌دهد؛ متد کمکی باید همان امضا را داشته باشد.
4. کلید Connection را در تست با `builder.UseSetting("ConnectionStrings:...", value)` بده؛ `ConfigureAppConfiguration` روی WebApplicationBuilder اثر قابل پیش‌بینی ندارد.
