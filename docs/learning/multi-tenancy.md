# Multi-tenancy: جداسازی داده‌ی مشتری‌ها

TravelHub یک پلتفرم B2B است: هر آژانس سفر (Tenant) باید فقط داده‌ی خودش را ببیند. یک اشتباه در این بخش، نشت داده‌ی یک مشتری به مشتری دیگر است؛ بدترین نوع باگ در محصولات B2B.

## 1. سه سطح

```text
Platform  ──►  GSA  ──►  Tenant  ──►  کاربر Tenant
(کل پلتفرم)   (نمایندگی)  (آژانس)      (کارمند آژانس)
```

| سطح | در توکن | نمونه Permission |
| --- | --- | --- |
| Platform | بدون `tenant_id` | `platform.manage_gsas` |
| GSA | `gsa_id` | `gsa.manage_tenants` |
| Tenant | `tenant_id` | `tenant.read`، `reservation.create` |

## 2. کدام مدل؟

سه راه شناخته‌شده وجود دارد:

| مدل | توضیح | در این پروژه |
| --- | --- | --- |
| Database per tenant | یک دیتابیس برای هر مشتری | نه؛ برای این اندازه گران است |
| Schema per tenant | یک Schema برای هر مشتری | نه |
| Shared database + TenantId | یک جدول، فیلتر روی TenantId | **بله** |

دلیل: تعداد Tenantها زیاد است و بیشترشان کوچک‌اند. یک دیتابیس با ستون `tenant_id` و Index ساده‌تر است. هزینه‌اش این است که **هر Query باید فیلتر داشته باشد**؛ یک Query بدون فیلتر، همه‌ی مشتری‌ها را برمی‌گرداند.

## 3. سه لایه دفاع

هیچ‌کدام به‌تنهایی کافی نیست:

### لایه ۱ — Claim

`tenant_id` فقط از توکن می‌آید. کاربر نمی‌تواند آن را در Body یا Query عوض کند.

### لایه ۲ — فیلتر Route

```csharp
tenants.MapGet("/{tenantId:guid}", GetTenant)
    .RequireAuthorization(Permissions.TenantRead)
    .AddEndpointFilter<TenantIsolationFilter>();
```

`TenantIsolationFilter` مقدار Route را با Claim مقایسه می‌کند. اختلاف → **404**، نه 403. چرا؟ چون 403 می‌گوید «این رکورد وجود دارد، ولی مال تو نیست» و همین برای شناسایی داده کافی است.

### لایه ۳ — بررسی در Handler

Route همیشه کافی نیست. در `GET /api/reservations/{id}` شناسه، شناسه‌ی Reservation است نه Tenant. پس Scope به Command/Query می‌رود و Handler قبل از هر تغییر بررسی می‌کند:

```csharp
reservation.EnsureTenant(request.TenantId);   // 404 اگر Tenant دیگر باشد
reservation.Cancel(request.Reason, clock);
```

ترتیب مهم است: **قبل از** تغییر. اگر بعد از `Cancel` بررسی شود، داده خراب شده است.

## 4. لیست‌ها

`GET /api/reservations` بدون `tenantId` در حالت عادی همه‌ی رکوردها را می‌دهد. Endpoint این را می‌بندد:

```csharp
var scope = user.Resolve(tenantId);   // کاربر Tenant: همیشه Tenant خودش
```

`TenantScope.Resolve` سه حالت دارد:

| توکن | درخواست | نتیجه |
| --- | --- | --- |
| Platform | `tenantId=B` | `B` |
| Tenant A | خالی | `A` |
| Tenant A | `tenantId=B` | `404 tenant.not_found` |
| بدون Tenant و بدون Platform | خالی | `403 tenant.forbidden` |

## 5. IDOR

**IDOR (Insecure Direct Object Reference):** کاربر شناسه‌ی یک رکورد متعلق به دیگری را در URL می‌گذارد و آن را می‌گیرد. تنها دفاع، بررسی مالکیت در سرور است؛ پنهان کردن شناسه در UI دفاع نیست.

تست واقعی در `tests/IntegrationTests/TravelHub.Api.IntegrationTests/AuthorizationTests.cs`:

```text
پلتفرم رزرو Tenant A را می‌سازد
کاربر Tenant B با همان id درخواست می‌دهد
→ 404 reservation.not_found
```

## 6. چه چیزی هنوز جدا نیست

1. **Wallet** هنوز فقط Permission دارد، نه بررسی مالک. کیف پول `OwnerId` دارد و باید در فاز ۶ با همان الگو بررسی شود.
2. **Organization list** فقط برای Platform است. برای GSA به فیلتر `gsa_id` نیاز دارد.
3. **Queryهای Repository** فیلتر Tenant را به‌صورت پیش‌فرض ندارند. راه‌حل بلندمدت: Global Query Filter در EF Core با `ITenantContext`. عمداً در فاز ۵ انجام نشد تا رفتار صریح بماند؛ در فاز ۱۳ (Docker و سخت‌سازی) بازبینی شود.

## 7. تمرین

1. با کاربر `agent@travelhub.test` یک رزرو بساز. سپس `tenantId` را در Body عوض کن. باید `404` بگیری.
2. یک Policy جدید `tenant.export` بساز و فقط به یک کاربر بده.
3. تست IDOR را برای `cancel` بنویس و ببین بدون تغییر کد سبز می‌شود یا نه. (باید سبز شود، چون بررسی در Handler است.)
