# Phase 12 — Observability

**وضعیت:** ✅ کامل — با Stack واقعی Docker تست شد (با بدهی‌های ثبت‌شده)
**پیش‌نیاز:** Phase 8 (برای Trace یک مسیر رزرو کامل)
**تاریخ:** 2026-12-15

## 1. هدف آموزشی

تفاوت Log، Metric و Trace. Structured Logging با Serilog، Distributed Tracing با OpenTelemetry، Correlation بین سرویس‌ها و RabbitMQ، و Pipeline استاندارد Collector → Backend.

## 2. مسئله کسب‌وکار

یک درخواست رزرو از Gateway به Reservation، Wallet، Payment و RabbitMQ می‌رود. وقتی کندی یا خطا رخ می‌دهد، Logهای پراکنده کافی نیست: باید بدانیم کدام Span کند بود، نرخ خطا چقدر است و همان TraceId در Log کجاست.

## 3. معماری و تصمیم‌ها

1. **Serilog برای Log ساختاریافته.** `Serilog.AspNetCore` 10.0.0 (سازگار با Microsoft.Extensions 10؛ نسخه 11 به Extensions 11 وابسته است و با Pin فعلی پروژه نمی‌خواند). خروجی Console با `TraceId`/`SpanId` از `Serilog.Enrichers.Span` 3.1.0 و ارسال OTLP با `Serilog.Sinks.OpenTelemetry` 4.3.1.
2. **OpenTelemetry 1.22.0** برای Trace و Metric: `OpenTelemetry.Extensions.Hosting`، `Exporter.OpenTelemetryProtocol`، `Instrumentation.AspNetCore`، `Instrumentation.Http`، `Instrumentation.Runtime` (همه Stable). بسته‌ی Prometheus Exporter فقط Beta بود؛ استفاده نشد و Prometheus از Collector می‌خواند.
3. **یک ActivitySource و یک Meter مشترک:** `TravelHubDiagnostics` با نام `TravelHub`. Span دستی `reservation.create` در `CreateReservationHandler` و `payment.completed.apply` در `PaymentCompletedConsumer`.
4. **سه Counter کسب‌وکاری:** `travelhub.reservations.created`، `travelhub.reservations.status_changes` (Tag: status) و `travelhub.payments.completed`.
5. **Auto-instrumentation:** ASP.NET Core، HttpClient، Runtime و `AddSource("MassTransit")`. Context با W3C `traceparent` در HTTP و Headerهای RabbitMQ منتقل می‌شود.
6. **Collector مرکزی:** `otel/opentelemetry-collector-contrib:0.115.1` با Receiver OTLP (4317/4318)، Exporterهای Tempo (Trace)، Prometheus (Metric روی 8889) و Elasticsearch (Log در Index `travelhub-logs`). `resource_to_telemetry_conversion` فعال است تا `service_name` در Prometheus Label شود.
7. **Backendها:** Tempo 2.6.1 (Trace، Host Port 13200 چون 3200–3355 در Windows Excluded است)، Prometheus v3.1.0، Grafana 11.4.0 با Datasource و سه Dashboard Provisioned، Kibana 8.17.0.
8. **`Observability:Enabled=false` پیش‌فرض.** در این حالت فقط Log Console هست و هیچ Exporter شبکه‌ای شروع نمی‌شود؛ تست‌ها به Collector وابسته نیستند. با `true` تلمتری OTLP فعال می‌شود.
9. **Sampling با `TraceIdRatioBasedSampler`** و `Observability:SamplingRatio` (پیش‌فرض ۱.۰).

## 4. کارهای انجام‌شده (فایل به فایل)

### BuildingBlocks.Observability (پروژه جدید)

| فایل | توضیح |
| --- | --- |
| `ObservabilityOptions.cs` | Enabled، OtlpEndpoint، SamplingRatio |
| `TravelHubDiagnostics.cs` | ActivitySource و Meter مشترک |
| `TravelHubMetrics.cs` | سه Counter کسب‌وکاری |
| `ObservabilityExtensions.cs` | Serilog + OpenTelemetry (Trace/Metric/OTLP) با `AddTravelHubObservability` |

### سرویس‌ها

- `Organization.Api`، `Reservation.Api`، `Wallet.Api`، `Identity.Api`، `TravelHub.Gateway`: فراخوانی `AddTravelHubObservability("<service>")` و بخش `Observability` در `appsettings.json`.
- `Reservation.Application`: Span `reservation.create` و Counter ساخت/تغییر وضعیت رزرو.
- `Reservation.Api/Messaging/PaymentCompletedConsumer.cs`: Span `payment.completed.apply` و Counter پرداخت.

### زیرساخت

- `docker-compose.yml`: سرویس‌های `otel-collector`، `tempo`، `prometheus`، `grafana`، `kibana` + Volumeها.
- `deploy/otel/collector-config.yaml`، `deploy/tempo/tempo.yaml`، `deploy/prometheus/prometheus.yml`.
- `deploy/grafana/provisioning/...` و سه Dashboard: `reservation.json`، `payment.json`، `infrastructure.json`.

### تست

- `tests/UnitTests/BuildingBlocks.UnitTests/ObservabilityTests.cs`: دیده شدن Counter با `MeterListener` و ثبت Span با Tag با `ActivityListener`.

## 5. دستورها و نتیجه Build/Test

```bash
dotnet build TravelHub.sln -v q --nologo     # Build succeeded، 0 Warning

TRAVELHUB_TEST_DB="Host=127.0.0.1;Port=55433;Database=travelhub_test;Username=travelhub" \
TRAVELHUB_TEST_REDIS="localhost:6379" \
TRAVELHUB_TEST_MINIO="localhost:9000" \
TRAVELHUB_TEST_ELASTICSEARCH="http://localhost:9200" \
  dotnet test TravelHub.sln --no-build --nologo -v q
```

نتیجه: **۱۳۹ تست سبز** — Unit: 82، Integration: 57.

بررسی واقعی Stack:

```bash
docker compose up -d elasticsearch redis rustfs tempo otel-collector prometheus grafana kibana
Observability__Enabled=true ASPNETCORE_URLS=http://127.0.0.1:18080 \
  dotnet run --project src/Services/Organization/Organization.Api --no-launch-profile
curl http://127.0.0.1:18080/health
curl "http://localhost:13200/api/search?tags=service.name%3Dorganization"   # ۲ Trace
curl "http://localhost:9090/api/v1/query?query=http_server_request_duration_seconds_count"  # داده دارد
curl "http://localhost:9200/travelhub-logs/_count"                          # لاگ‌ها ذخیره شدند
curl "http://localhost:3000/api/search?query=TravelHub"                     # ۳ Dashboard
```

اشتباه‌های میانه‌ی کار:

1. `Serilog.AspNetCore` 11.0.1 به `Microsoft.Extensions.*` 11.0.0 وابسته بود و با Pin 10.0.16 خطای NU1109 می‌داد؛ به 10.0.0 تغییر کرد.
2. `WithSpan()` در Namespace `Serilog.Enrichers.Span` است، نه `Serilog`.
3. CA1305 برای `WriteTo.Console` با `formatProvider: CultureInfo.InvariantCulture` رفع شد.
4. پورت‌های 3200 و 3201 در Windows Excluded بودند؛ Tempo روی 13200 منتقل شد.
5. `dotnet run` با launchProfile پورت‌های 6078/6079 را می‌گرفت؛ با `--no-launch-profile` و `ASPNETCORE_URLS` اجرا شد.
6. Prometheus اول خالی بود چون Scrape قبل از رسیدن متریک‌ها انجام شده بود؛ با Scrape بعدی داده آمد.

## 6. کامیت‌ها

| کامیت | موضوع |
| --- | --- |
| `feat(observability): add serilog and opentelemetry pipeline` | BuildingBlocks.Observability + اتصال پنج سرویس + متریک/اسپن |
| `feat(observability): add collector, tempo, prometheus, grafana and kibana` | Compose + کانفیگ‌ها + سه Dashboard |
| `test(observability): cover metrics and activity source` | تست‌ها |
| `docs(phase-12): add observability guide with phase report` | مستندات + گزارش |

## 7. مستندات آموزشی

- [observability.md](../docs/learning/observability.md)

## 8. بدهی فنی

1. **Alerting و SLO** (Alertmanager) تعریف نشده.
2. **Instrumentation برای EF Core، Redis و MinIO** اضافه نشده؛ فقط HTTP/HttpClient/Runtime/MassTransit.
3. **Tempo ذخیره‌سازی Local** دارد؛ در تولید Object Storage و Retention لازم است.
4. **Kibana Index Pattern** خودکار ساخته نمی‌شود؛ یک بار دستی در UI.
5. **Sampling پیش‌فرض ۱.۰** است؛ برای تولید باید کم شود.
6. **Collector `debug` Exporter** روشن است و Log پرحجم تولید می‌کند؛ در تولید خاموش شود.
7. **Trace کامل Gateway → Reservation → Wallet → Payment** به‌صورت خودکار تست نشد؛ فقط Trace سرویس Organization با Stack واقعی دیده شد. مسیر کامل به اجرای همه سرویس‌ها و RabbitMQ نیاز دارد.
8. **Kibana و Grafana احراز هویت ساده** دارند (admin/admin و Anonymous Viewer)؛ فقط برای محیط محلی.
9. **`Observability:Enabled=false` در appsettings** یعنی در Compose باید با Env روشن شود.

## 9. شروع فاز بعد

Phase 13 — Docker Compose: Dockerfile چندمرحله‌ای، Health Check، Volume و اجرای کامل سرویس‌ها. جزئیات: `planning/phase-13-docker-compose.md`.
