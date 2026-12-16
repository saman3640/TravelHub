# تصمیم‌های معماری (ADR)

> **ADR (Architecture Decision Record):** یک سند کوتاه که می‌گوید «چه تصمیمی گرفتیم، چرا، و چه هزینه‌ای دارد». هدفش این است که شش ماه بعد یادت بماند چرا این‌طور نوشتی.

## قالب

هر ADR این بخش‌ها را دارد: وضعیت، زمینه، تصمیم، پیامدها، جایگزین‌ها، زمان بازبینی.

## فهرست

| شماره | عنوان | وضعیت |
| --- | --- | --- |
| [ADR-001](ADR-001-architecture-style.md) | سبک معماری: Microservice + Clean Architecture + DDD | پذیرفته |
| [ADR-002](ADR-002-database-ownership.md) | مالکیت داده: Database per Service | پذیرفته |
| [ADR-003](ADR-003-rest-vs-grpc.md) | REST یا gRPC: کجا کدام | پذیرفته |
| [ADR-004](ADR-004-messaging.md) | پیام‌رسانی: RabbitMQ + MassTransit، و تصمیم Licensing | پذیرفته |
| [ADR-005](ADR-005-authentication.md) | احراز هویت: OpenIddict | جایگزین‌شده با ADR-010 |
| [ADR-006](ADR-006-caching.md) | Cache: Redis با Cache Aside | پذیرفته |
| [ADR-007](ADR-007-observability.md) | مشاهده‌پذیری: OpenTelemetry + Prometheus/Grafana + ELK | پذیرفته |
| [ADR-008](ADR-008-shared-kernel-money.md) | `Money` و `Currency` به‌عنوان Shared Kernel | پذیرفته |
| [ADR-009](ADR-009-in-process-mediator.md) | Mediator داخلی به‌جای MediatR | پذیرفته |
| [ADR-010](ADR-010-token-service.md) | سرویس توکن: JWT + Identity.Api به‌جای OpenIddict کامل | پذیرفته |
| [ADR-011](ADR-011-kubernetes-service-discovery.md) | Service Discovery در Kubernetes: DNS بومی به‌جای Consul | پذیرفته |
| [ADR-012](ADR-012-blazor-admin.md) | پنل مدیریت Blazor، Radzen، توکن طراحی، دو تم و SEO | پذیرفته |

## وضعیت‌های ممکن

- **پیشنهادی:** در حال بررسی
- **پذیرفته:** تصمیم گرفته شد و اجرا می‌شود
- **جایگزین‌شده:** با ADR جدیدتر عوض شد
- **رد شده:** بررسی شد و کنار گذاشته شد

## قاعده‌ها

1. هر ADR پس از پذیرش ویرایش نمی‌شود؛ اگر تصمیم عوض شد، ADR جدید نوشته می‌شود و قدیمی «جایگزین‌شده» علامت می‌خورد.
2. ADR باید با کد یا مستند مرتبط لینک داشته باشد.
3. هر ADR باید «قیمت تصمیم» را بگوید، نه فقط مزیت‌ها.
