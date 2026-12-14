# OAuth 2.0 و JWT در TravelHub

این سند می‌گوید توکن از کجا می‌آید، چه چیزی داخلش است و هر سرویس چطور آن را می‌خواند. کد مرجع: `src/BuildingBlocks/BuildingBlocks.Security` و `src/Services/Identity/Identity.Api`.

## 1. مسئله

یک API باز، هر کسی را قبول می‌کند. سه سؤال باید جواب داشته باشد:

1. **تو کی هستی؟** (Authentication) → توکن
2. **چه کاری می‌توانی بکنی؟** (Authorization) → Permission
3. **روی داده‌ی کدام مشتری؟** (Tenant Isolation) → Claim و فیلتر

## 2. جریان توکن

```text
Client ──POST /identity/token (grant_type=password)──► Identity.Api
                                                        │ بررسی رمز (PBKDF2)
                                                        │ ساخت Claim
                                                        ▼
Client ◄── access_token (JWT, 15 min) + refresh_token ──┘

Client ──GET /api/reservations (Authorization: Bearer …)──► Reservation.Api
                                                            │ امضا، Issuer، Audience، Exp
                                                            │ Policy: reservation.read
                                                            ▼
                                                         200 / 401 / 403
```

- **Access Token** کوتاه‌عمر است (۱۵ دقیقه). اگر دزدیده شود، پنجره‌ی سوءاستفاده کوچک است.
- **Refresh Token** بلندعمر است (۷ روز) و **یک بار** مصرف می‌شود. هر Refresh یک توکن جدید می‌دهد؛ استفاده‌ی دوباره از توکن قدیمی خطا می‌دهد.

## 3. داخل توکن چه چیزی است؟

```json
{
  "sub": "8f14e45f-…",
  "name": "Tenant Agent",
  "tenant_id": "11111111-1111-1111-1111-111111111111",
  "permission": ["tenant.read", "reservation.read", "reservation.create"],
  "scope": "tenant",
  "iss": "https://identity.travelhub.local",
  "aud": "travelhub.api",
  "exp": 1765800000
}
```

نکته‌های مهم:

1. **هیچ رمز و هیچ Secret داخل توکن نیست.** توکن امضا شده است، نه رمزنگاری‌شده؛ هر کسی می‌تواند محتوایش را بخواند. پس داده‌ی حساس در آن نمی‌گذاریم.
2. **یک Claim برای هر Permission.** اگر به‌جای چند Claim یک آرایه JSON بگذاریم، `HasClaim` کار نمی‌کند.
3. **`tenant_id` تصمیم امنیتی است.** سرور به آن اعتماد می‌کند، پس فقط Identity آن را می‌نویسد.

## 4. امضا و بررسی

`JwtOptions.CreateSigningKey` کلید HMAC را می‌سازد. اگر کلید کمتر از ۳۲ بایت باشد، **استارتاپ بالا نمی‌آید**؛ بهتر از یک کلید ضعیف در محیط تولید است.

```csharp
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(jwt =>
    {
        jwt.MapInboundClaims = false;       // sub و permission دست‌نخورده بمانند
        jwt.TokenValidationParameters = settings.CreateValidationParameters();
    });
```

`MapInboundClaims = false` را فراموش نکن. پیش‌فرض، `sub` را به یک نام بلند WS-Federation تبدیل می‌کند و بعد `GetSubject()` همیشه `null` می‌دهد. همین اشتباه در تست اول این فاز رخ داد و با یک تست واحد گرفته شد.

## 5. سه Grant

| Grant | برای چه | رمز کجا بررسی می‌شود |
| --- | --- | --- |
| `password` | دمو و ابزار داخلی | `ConfigurationUserDirectory` + `PasswordHasher` |
| `refresh_token` | تمدید نشست | `InMemoryRefreshTokenStore` (یک بار مصرف) |
| `client_credentials` | سرویس به سرویس | مقایسه‌ی Secret با `CryptographicOperations.FixedTimeEquals` |

نمونه‌ی درخواست:

```bash
curl -s -X POST http://localhost:5200/identity/token \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "grant_type=password&username=agent@travelhub.test&password=TravelHub!2026"
```

پاسخ خطا هم استاندارد OAuth است، نه Problem Details: `400` با `{"error":"invalid_grant"}`. کلاینت OAuth همین را انتظار دارد.

## 6. رمز عبور

`PasswordHasher` از **PBKDF2-SHA256** با ۱۰۰٬۰۰۰ تکرار و Salt تصادفی استفاده می‌کند. قالب ذخیره‌شده:

```text
pbkdf2-sha256$100000$<salt>$<hash>
```

تعداد تکرار داخل رشته ذخیره می‌شود تا بعداً بتوان الگوریتم را بدون شکستن رمزهای قدیمی عوض کرد. مقایسه با `FixedTimeEquals` انجام می‌شود تا زمان پاسخ، اطلاعات ندهد.

## 7. چه چیزی لاگ نمی‌شود

- رمز عبور، Refresh Token و کلید امضا هیچ‌جا لاگ نمی‌شوند.
- `LoggingBehavior` فقط نام Command و زمان اجرا را می‌نویسد.
- خطای ورود پیام یکسان دارد: «username or password is not correct». تفکیک «کاربر نیست» و «رمز غلط» به مهاجم می‌گوید کدام ایمیل وجود دارد.

## 8. بدهی شناخته‌شده

1. `password` grant در OAuth 2.1 منسوخ است. جایگزین در تولید: Authorization Code + PKCE.
2. توکن در حافظه است؛ چند نمونه (Instance) به Store مشترک نیاز دارد.
3. Revocation List وجود ندارد؛ توکن تا انقضا معتبر است. برای خروج فوری، عمر کوتاه تنها ابزار است.

## 9. تمرین

1. توکن بگیر و با `jwt.ms` یا یک Script محتوایش را بخوان. ببین رمز داخلش نیست.
2. یک درخواست با توکن Tenant دیگر به `GET /api/tenants/{id}` بزن. باید `404` بگیری، نه `403`.
3. مقدار `AccessTokenMinutes` را `0` کن و ببین درخواست بعدی `401` می‌شود.
