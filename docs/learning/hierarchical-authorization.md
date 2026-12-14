# مجوزدهی سلسله‌مراتبی (Hierarchical Authorization)

احراز هویت می‌گوید «تو کی هستی». مجوزدهی می‌گوید «چه کاری می‌توانی بکنی، روی کدام داده».

## 1. سه مدل رایج

| مدل | نمونه | مشکل |
| --- | --- | --- |
| Role-based (RBAC) | `Admin`, `Agent` | با رشد نقش‌ها، انفجار Role |
| Permission-based | `reservation.create` | نگاشت Role → Permission لازم است |
| Resource-based | «فقط مالک این رزرو» | به داده نیاز دارد، نه فقط توکن |

این پروژه **Permission-based** را با یک سلسله‌مراتب ترکیب می‌کند: Permissionها نام سطح دارند، و سطح، دامنه‌ی داده را تعیین می‌کند.

## 2. Permission در کد

```csharp
public const string ReservationCreate = "reservation.create";
```

نام Policy همان نام Permission است:

```csharp
authorization.AddPolicy(permission, policy => policy
    .RequireAuthenticatedUser()
    .RequireClaim(TravelHubClaims.Permission, permission));
```

Endpoint فقط این را می‌نویسد:

```csharp
reservations.MapPost("/", Create)
    .RequireAuthorization(Permissions.ReservationCreate);
```

مزیت: یک رشته، سه جا (توکن، Policy، Route) و هیچ نگاشت جداگانه‌ای که از قلم بیفتد.

## 3. سلسله‌مراتب

```text
platform.manage_gsas   ← کل پلتفرم
gsa.manage_tenants     ← یک GSA
tenant.read            ← یک Tenant
tenant.manage_users
reservation.read
reservation.create
wallet.read
wallet.operate
```

قاعده: **Permission بالاتر، Permission پایین‌تر را به‌طور خودکار نمی‌دهد.** یک Platform Operator که فقط `platform.manage_gsas` دارد، نمی‌تواند رزرو بسازد. این عمدی است: Least Privilege. اگر نیاز بود، Permissionها صریح داده می‌شوند.

## 4. چند سطح در یک درخواست

برای ساخت رزرو، سه سؤال جدا:

1. آیا کاربر `reservation.create` دارد؟ → Policy
2. آیا Tenant داخل Body مال خودش است؟ → `TenantScope.Resolve`
3. آیا این رزرو مال همان Tenant است؟ → `EnsureTenant` در Handler

سه لایه، سه نوع خطا:

| شکست | پاسخ | چه چیزی لو می‌رود |
| --- | --- | --- |
| بدون توکن | `401` | هیچ |
| بدون Permission | `403` | اینکه این عملیات وجود دارد |
| Tenant دیگر | `404` | هیچ |

## 5. تست کردن مجوزها

سه ابزار:

1. **Unit Test** روی `ClaimsPrincipal` (`tests/UnitTests/Security.UnitTests`). سریع، بدون HTTP.
2. **بررسی واقعی توکن**: صدور، امضا، انقضا، دستکاری یک حرف.
3. **Integration Test** با `TestAuthHandler`: همان Policy و همان فیلتر، فقط امضا جعلی است.

```csharp
using var request = new HttpRequestMessage(HttpMethod.Get, $"/api/reservations/{id}");
request.WithIdentity(tenantB, Permissions.ReservationRead);
```

`TestAuthHandler` پیش‌فرض، Platform با همه‌ی Permissionهاست؛ برای همین تست‌های قدیمی بدون تغییر سبز ماندند.

## 6. اشتباه‌های رایج

1. **بررسی نقش در Endpoint:** `if (user.IsInRole("Admin"))` دوباره و دوباره تکرار می‌شود و یکی از آن‌ها فراموش می‌شود. Policy این را یک‌جا می‌کند.
2. **اعتماد به ورودی کلاینت برای Tenant:** `tenantId` از Body فقط وقتی معتبر است که با Claim مقایسه شود.
3. **403 برای داده‌ی دیگران:** وجود رکورد را لو می‌دهد. 404 بده.
4. **Permission در UI:** پنهان کردن دکمه، مجوز نیست. سرور همیشه باید بررسی کند.

## 7. تمرین

1. `Permissions.WalletOperate` را از کاربر `agent` در `appsettings.json` بردار و ببین Deposit چه می‌شود (`403`).
2. یک Policy بساز که هم `tenant.read` و هم `tenant.manage_users` بخواهد و روی یک Endpoint امتحان کن.
3. تستی بنویس که کاربر Tenant A رزرو Tenant B را `cancel` کند و انتظار `404` داشته باشد.
