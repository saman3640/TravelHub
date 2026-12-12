# Phase 15 — Testing & CI/CD

**وضعیت:** ⬜ شروع نشده
**پیش‌نیاز:** Phase 9 (و همه فازهای قبل)

## هدف آموزشی

هرم تست، Testcontainers، WireMock، Contract Test، Architecture Test، Growth of test suite و Pipeline واقعی.

## دامنه کار

- تکمیل Unit، Integration، API، Contract، Saga، Authorization، Concurrency
- End-to-End برای سناریو رزرو موفق و شکست
- `tests/ArchitectureTests`: قواعد لایه‌ها و نام‌گذاری
- `.gitlab-ci.yml`: Restore → Build → Unit → Integration → Architecture → Docker → Publish → Deploy
- مقایسه GitHub Actions در مستند
- مستند `docs/learning/testing-strategy.md`، `cicd.md`

## معیار خروج

- Pipeline سبز و همه تست‌ها در آن اجرا می‌شوند

## فاز بعدی

[Phase 16 — Blazor Admin](phase-16-blazor-admin.md)
