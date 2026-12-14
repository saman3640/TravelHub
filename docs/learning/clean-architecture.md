# Clean Architecture در TravelHub

این مستند به کد Phase 4 ارجاع می‌دهد. هدف: نشان دادنِ مرز لایه‌ها با کد، نه با شکل پوشه.

## 1. لایه‌ها

```text
Api            → Application + Infrastructure (فقط برای Composition Root)
Application    → Domain + BuildingBlocks.Application
Infrastructure → Application (Interfaceها) + Domain + EF Core
Domain         → BuildingBlocks.Domain فقط
```

| لایه | چه چیزی دارد | چه چیزی ندارد |
| --- | --- | --- |
| Domain | Aggregate، Value Object، رخداد، قاعده | EF Core، HTTP، DTO، CancellationToken |
| Application | Command، Query، Handler، Validator، View، Interface Repository | DbContext، Controller، Endpoint |
| Infrastructure | DbContext، Mapping، Migration، پیاده‌سازی Repository | قاعده کسب‌وکار |
| Api | Endpoint، Request DTO، ثبت DI، Middleware | `SaveChanges`، Query دیتابیس، قاعده |

## 2. Direction of Dependencies

`Api → Application → Domain` و `Infrastructure → Application`. وابستگی هرگز برعکس نمی‌شود.

اثر عملی: `Organization.Application` هیچ `using Microsoft.EntityFrameworkCore` ندارد. اگر لازم شد، یعنی طراحی اشتباه است.

## 3. Interface در Application، پیاده‌سازی در Infrastructure

```csharp
// src/Services/Organization/Organization.Application/Abstractions/ITenantRepository.cs
public interface ITenantRepository
{
    Task<Tenant> GetByIdAsync(TenantId id, CancellationToken cancellationToken);
}
```

```csharp
// src/Services/Organization/Organization.Infrastructure/Persistence/OrganizationRepositories.cs
public sealed class TenantRepository(OrganizationDbContext context) : ITenantRepository
```

نتیجه: Handler بدون دیتابیس تست می‌شود (Mock یا Fake)، و تعویض EF Core با Dapper یک تغییر در Infrastructure است.

## 4. Composition Root

`Program.cs` تنها جایی است که همه لایه‌ها به هم وصل می‌شوند:

```csharp
builder.Services.AddOrganizationPersistence(builder.Configuration); // Infrastructure
builder.Services.AddOrganizationApplication();                      // Application
```

اگر این دو خط را جابه‌جا کنی، چیزی خراب نمی‌شود؛ چون لایه‌ها به هم وابسته نیستند، فقط Host به هر دو وابسته است.

## 5. تست معماری

`tests/UnitTests/Architecture.UnitTests/LayerBoundaryTests.cs`

| تست | چه چیزی را می‌گیرد |
| --- | --- |
| Domain بدون EF/AspNetCore/FluentValidation | ورود ORM یا Web به دامنه |
| Application بدون Infrastructure/Api | شکستن جهت وابستگی |
| Endpoint و Contract بدون `DbContext` | نشت نوع دیتابیس به قرارداد HTTP |
| Handler فقط در Namespace `.Handlers` | پیدا شدن دستی فایل‌ها |
| هر Command/Query دقیقاً یک Handler | Handler جاافتاده یا تکراری |
| Validator فقط در Namespace `.Validators` | پراکندگی قاعده ورودی |

این تست‌ها Reflection روی Assembly هستند و Package اضافه لازم ندارند.

## 6. خطاهای رایج که این فاز نشان داد

1. **Reference به Infrastructure در Application** با `ProjectReference` سریع رخ می‌دهد. تست معماری جلوی آن را می‌گیرد.
2. **نوع Response در Api و Application دوباره تعریف می‌شود.** تصمیم: Api فقط Request DTO دارد؛ پاسخ‌ها `View`های Application هستند. یک قرارداد، نه دو.
3. **Validation در دو جا.** `ValidationFilter` حذف شد؛ قاعده شکل داده فقط در Validatorهای Application است.
