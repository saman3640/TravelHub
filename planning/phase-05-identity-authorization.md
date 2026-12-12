# Phase 5 — Identity & Authorization

**وضعیت:** ⬜ شروع نشده
**پیش‌نیاز:** Phase 4

## هدف آموزشی

OAuth 2.0، OpenID Connect، JWT (Claims، Expiration، Refresh Token Rotation)، ASP.NET Core Identity، Policy-based و Resource-based Authorization، Multi-tenancy، Hierarchical Permissions، IDOR.

## دامنه کار

- `Identity.Api` با OpenIddict (Authorization Code + PKCE، Client Credentials برای سرویس‌ها)
- `Organization.Domain` نقش‌ها و Permissionها
- Permission Evaluation Service: `User` → `TenantMembership` → `GSA` → `Platform`
- Policyها: `Platform.ManageGSAs`، `GSA.ManageTenants`، `Tenant.CreateReservations` و ...
- Tenant Isolation در Query (فیلتر اجباری روی TenantId)
- تست مجاز / غیرمجاز برای هر سطح + تست IDOR
- مستند `docs/learning/oauth2-openid-connect.md`، `multi-tenancy.md`، `hierarchical-authorization.md`

## معیار خروج

- تغییر `tenantId` در URL باعث 403/404 می‌شود، نه دسترسی
- سرویس‌های دیگر با Client Credentials توکن می‌گیرند

## فاز بعدی

[Phase 6 — Wallet & Payment](phase-06-wallet-payment.md)
