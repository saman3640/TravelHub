# TravelHub

پلتفرم توزیع و رزرو خدمات سفر برای کسب‌وکارها (B2B). آژانس‌های مسافرتی، GSA و کاربران آن‌ها از طریق این پلتفرم پرواز، هتل، ویزا و کیف پول را مدیریت می‌کنند.

> وضعیت فعلی: **Phase 0 تا Phase 16 کامل شده‌اند** (سرویس‌های API، Gateway، Kubernetes، Testing/CI و پنل Blazor Admin). وضعیت دقیق در [PROJECT_STATUS.md](PROJECT_STATUS.md) است.

## مدل سازمانی

```text
Platform
   └── GSA (General Sales Agent)
          └── Tenant (آژانس مسافرتی)
                 └── User
```

هر سطح داده، کیف پول و دسترسی خودش را دارد. یک Tenant هرگز داده Tenant دیگر را نمی‌بیند.

## فناوری‌ها (هدف نهایی پروژه)

| لایه | فناوری |
| --- | --- |
| Runtime | .NET 10 / C# 14 |
| API | ASP.NET Core Minimal APIs، gRPC، WebSocket، SignalR |
| داده | PostgreSQL + EF Core (Database per Service) |
| پیام | RabbitMQ + MassTransit، Outbox / Inbox، Saga |
| امنیت | OpenIddict (OAuth 2.0 / OpenID Connect)، JWT، Policy-based Authorization |
| Gateway | YARP + Consul |
| Cache | Redis |
| جست‌وجو و لاگ | Elasticsearch + Kibana + Serilog |
| فایل | MinIO (S3 compatible) |
| مشاهده‌پذیری | OpenTelemetry + Prometheus + Grafana |
| استقرار | Docker Compose، سپس Kubernetes + Helm |
| آزمون | xUnit، Testcontainers، Architecture Tests |
| CI/CD | GitLab CI |

## شروع سریع

```bash
# بررسی محیط
dotnet --version        # باید 10.0.x باشد
docker --version

# Build و Unit Test
dotnet build TravelHub.sln
dotnet test TravelHub.sln

# اجرای کل محیط (از Phase 13 به بعد)
# docker compose up -d --build

# اجرای پنل مدیریت (Gateway روی 18088 باید بالا باشد)
dotnet run --project src/Clients/Admin.Web/Admin.Web.csproj --urls http://127.0.0.1:5180
```

## ساختار مخزن

```text
src/BuildingBlocks/   کد مشترک بین سرویس‌ها (Domain، Contracts، Testing)
src/Services/         Microserviceها (هر فاز اضافه می‌شود)
src/Clients/          Blazor Admin Panel
tests/                Unit، Integration، Architecture، End-to-End
deploy/               Docker، Compose، Kubernetes، Helm، monitoring
docs/architecture/    مستندات معماری (فارسی)
docs/learning/        مستندات آموزشی هر فناوری (فارسی)
docs/decisions/       ADRها
docs/scenarios/       سناریوهای کسب‌وکار
planning/             برنامه فازها و گزارش کار هر فاز
```

## برای ادامه‌دهنده پروژه

1. [planning/plan.md](planning/plan.md) را بخوان. ترتیب فازها و قواعد کار در آن است.
2. [PROJECT_STATUS.md](PROJECT_STATUS.md) را بخوان. می‌فهمی کجا متوقف شده‌ایم.
3. گزارش فاز جاری را در `planning/phase-XX-*.md` بخوان.

## مستندات معماری

- [نمای کلی سیستم](docs/architecture/system-overview.md)
- [مدل دامنه](docs/architecture/domain-model.md)
- [آموزش DDD](docs/learning/ddd.md)
- [نقشه Context](docs/architecture/context-map.md)
- [مرز سرویس‌ها](docs/architecture/service-boundaries.md)
- [مالکیت داده](docs/architecture/database-ownership.md)
- [معماری ارتباطات](docs/architecture/communication-architecture.md)
- [معماری امنیت](docs/architecture/security-architecture.md)
- [معماری استقرار](docs/architecture/deployment-architecture.md)
- [گزارش بازبینی نهایی و بدهی‌ها](docs/architecture/final-review.md)
- [راهنمای مصاحبه و ۱۰ سؤال کلیدی](docs/interview/README.md)
- [تصمیم‌های معماری (ADR)](docs/decisions/README.md)
