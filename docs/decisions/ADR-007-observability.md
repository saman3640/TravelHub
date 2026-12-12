# ADR-007 — مشاهده‌پذیری: OpenTelemetry + Prometheus/Grafana + ELK

- **وضعیت:** پذیرفته
- **تاریخ:** 2026-12-12
- **بازبینی:** Phase 12

## زمینه

با ۸ سرویس، RabbitMQ و Saga، پیدا کردن «کجا کند شد» یا «کجا شکست خورد» با لاگ‌های پراکنده ممکن نیست. سه نوع داده لازم است و سه نوع داده متفاوت‌اند:

| نوع | پاسخ چه سؤالی | هزینه |
| --- | --- | --- |
| Log | چه اتفاقی افتاد و چرا؟ | حجم بالا |
| Metric | چقدر و چند وقت یک‌بار؟ | کم، ولی بدون جزئیات |
| Trace | یک درخواست از کجا تا کجا رفت و کجا کند/خطا شد؟ | متوسط، نیاز به Propagation |

## تصمیم

1. **OpenTelemetry** به‌عنوان لایه ابزارگذاری مشترک (SDK در همه سرویس‌ها، در `BuildingBlocks.Observability`).
2. **OTLP Collector** به‌عنوان نقطه دریافت؛ سرویس‌ها به Collector می‌فرستند، نه مستقیم به Backend.
3. **Tempo/Jaeger** برای Trace (انتخاب نهایی در Phase 12 بر اساس سبک بودن در Compose).
4. **Prometheus + Grafana** برای Metric و داشبورد.
5. **Serilog → Elasticsearch → Kibana** برای لاگ ساختاریافته.
6. **CorrelationId** در Gateway تولید و در HTTP، gRPC و RabbitMQ منتقل می‌شود.

## پیامدها

**مثبت:** یک Trace کامل برای سناریو رزرو، داشبورد واقعی برای Queue Depth و Error Rate، جست‌وجوی لاگ.

**منفی:** سه ابزار سنگین در Compose (RAM بالا)، نیاز به Propation دستی در RabbitMQ headers، خطر ثبت داده حساس در لاگ.

**کاهش هزینه:** Elasticsearch در Compose با پروفایل `observability` بالا می‌آید؛ لاگ حساس با Serilog Destructuring Policy حذف می‌شود.

## جایگزین‌ها

| جایگزین | دلیل رد |
| --- | --- |
| فقط Serilog به فایل | Trace و Metric ندارد؛ با ۸ سرویس کافی نیست |
| فقط Elasticsearch APM | وابستگی به یک Agent خاص؛ آموزش OTEL عمومی‌تر است |
| SaaS (Datadog/New Relic) | هزینه و وابستگی بیرونی؛ محیط آموزشی باید کامل لوکال باشد |

## قاعده امنیتی

هیچ Token، Password، شماره کارت یا محتوای مدرک ویزا در Log، Span Attribute یا Metric Tag ثبت نمی‌شود. نام فایل مجاز است، محتوا نه.
