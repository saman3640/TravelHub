# Observability — Log، Metric و Trace

## ۱. سه ستون

| ستون | پرسش | ابزار در TravelHub |
| --- | --- | --- |
| Log | چه اتفاقی افتاد؟ | Serilog → OTLP → Elasticsearch → Kibana |
| Metric | چقدر و با چه سرعتی؟ | OpenTelemetry Metrics → Collector → Prometheus → Grafana |
| Trace | کدام مسیر و کجا کند بود؟ | OpenTelemetry Tracing → Collector → Tempo → Grafana |

Log بدون Trace فقط متن است. Trace بدون Metric فقط یک نمونه است. این سه با یک `TraceId` مشترک به هم وصل می‌شوند.

## ۲. Structured Logging با Serilog

`BuildingBlocks.Observability` در `AddTravelHubObservability` این‌ها را تنظیم می‌کند:

- خروجی Console با قالب `[HH:mm:ss LVL] Message trace=... span=...` و `CultureInfo.InvariantCulture`.
- `Enrich.WithSpan()` از `Serilog.Enrichers.Span` تا `TraceId` و `SpanId` فعالیت فعلی `System.Diagnostics.Activity` به هر Log اضافه شود. این همان شناسه‌ای است که در Tempo و در هدر `traceparent` بین سرویس‌ها می‌رود.
- وقتی `Observability:Enabled=true` باشد، `WriteTo.OpenTelemetry` لاگ‌ها را با پروتکل gRPC به Collector می‌فرستد. Collector آن‌ها را در Index `travelhub-logs` در Elasticsearch می‌نویسد.

لاگ نباید Token، Password یا مبلغ حساس را ثبت کند؛ این قاعده در کل پروژه رعایت شده است.

## ۳. Tracing با OpenTelemetry

- **Auto-instrumentation:** `AddAspNetCoreInstrumentation` برای هر درخواست HTTP یک Span می‌سازد، `AddHttpClientInstrumentation` برای تماس‌های خروجی، و `AddSource("MassTransit")` برای Publish/Consume پیام‌ها. Context با استاندارد W3C (`traceparent`) در هدر HTTP و در Headerهای RabbitMQ منتقل می‌شود.
- **Span دستی:** `TravelHubDiagnostics.ActivitySource` با نام `TravelHub`. در `CreateReservationHandler` یک Span به نام `reservation.create` با Tagهای `tenant.id` و `reservation.code` ساخته می‌شود. در `PaymentCompletedConsumer` هم `payment.completed.apply` ثبت می‌شود.
- **Sampling:** `TraceIdRatioBasedSampler` با `Observability:SamplingRatio` (پیش‌فرض ۱.۰). در تولید با ترافیک بالا این عدد را کم کنید.

نمونه‌ی یک Trace واقعی که در این فاز دیده شد:

```
GET /health (organization) 3044ms
GET /api/tenants/ (organization) 37ms → 401
```

## ۴. Metrics

- متر `TravelHub` سه Counter دارد:
  - `travelhub.reservations.created` (Tag: `tenant.id`)
  - `travelhub.reservations.status_changes` (Tag: `status`)
  - `travelhub.payments.completed` (Tag: `tenant.id`)
- Auto-instrumentation متریک‌های HTTP (`http_server_request_duration_seconds_*`)، HttpClient و Runtime دات‌نت (`process_runtime_dotnet_*`) را اضافه می‌کند.
- Collector با `resource_to_telemetry_conversion` ویژگی‌های Resource مثل `service.name` را به Label تبدیل می‌کند؛ برای همین Queryهای Grafana با `service_name="reservation"` کار می‌کنند.
- Prometheus نام‌ها را به شکل `travelhub_reservations_created_total` می‌بیند.

## ۵. معماری Collector

```
API / Gateway ──OTLP gRPC 4317──► otel-collector
                                     ├── traces  → Tempo (13200 روی Host)
                                     ├── metrics → Prometheus scrape (8889)
                                     └── logs    → Elasticsearch (travelhub-logs) → Kibana
```

- Collector: `otel/opentelemetry-collector-contrib:0.115.1` با کانفیگ `deploy/otel/collector-config.yaml`.
- Tempo: `grafana/tempo:2.6.1` با کانفیگ `deploy/tempo/tempo.yaml` و ذخیره‌سازی Local.
- Prometheus: `prom/prometheus:v3.1.0` که فقط Collector را Scrape می‌کند (`deploy/prometheus/prometheus.yml`).
- Grafana: `grafana/grafana:11.4.0` با Datasourceهای Provisioned (Prometheus و Tempo) و سه Dashboard در پوشه TravelHub.
- Kibana: `kibana:8.17.0` روی همان Elasticsearch.

**پورت‌ها:** Tempo روی Host پورت `13200` است، چون بازه‌ی `3200–3355` در Windows این ماشین Excluded است. داخل شبکه‌ی Compose همان `tempo:3200` است.

## ۶. Dashboardها

| Dashboard | پنل‌ها |
| --- | --- |
| Reservation | نرخ ساخت رزرو، تغییر وضعیت به تفکیک Status، درخواست HTTP به تفکیک Route، نرخ خطای 5xx |
| Payment | نرخ پرداخت تکمیل‌شده، درخواست‌های Wallet، خطای 5xx کیف پول |
| Infrastructure | درخواست و خطا به تفکیک سرویس، حجم Heap GC، تعداد Threadهای ThreadPool |

فایل‌ها: `deploy/grafana/dashboards/*.json` (Provisioning خودکار، بدون کلیک دستی).

## ۷. اجرا و بررسی

```bash
docker compose up -d elasticsearch redis rustfs tempo otel-collector prometheus grafana kibana

# یک API با تلمتری روشن
Observability__Enabled=true \
Observability__OtlpEndpoint=http://localhost:4317 \
ASPNETCORE_URLS=http://127.0.0.1:18080 \
dotnet run --project src/Services/Organization/Organization.Api --no-launch-profile

curl http://127.0.0.1:18080/health

# Metric در Prometheus
curl "http://localhost:9090/api/v1/query?query=http_server_request_duration_seconds_count"

# Trace در Tempo
curl "http://localhost:13200/api/search?tags=service.name%3Dorganization"

# Log در Elasticsearch
curl "http://localhost:9200/travelhub-logs/_count"
```

نتیجه‌ی واقعی این فاز: Traceهای `GET /health` و `GET /api/tenants/` در Tempo، متریک‌های `http_server_request_duration_seconds_count` در Prometheus، و لاگ‌های ساختاریافته در Index `travelhub-logs` دیده شدند.

## ۸. چرا Collector و نه Exporter مستقیم؟

اگر هر سرویس مستقیم به Tempo/Prometheus/Elasticsearch بفرستد، هر سرویس باید چند Exporter و Config جدا داشته باشد. با Collector:

- سرویس‌ها فقط یک Endpoint (OTLP) می‌شناسند.
- تغییر Backend (مثلاً Jaeger به‌جای Tempo) فقط کانفیگ Collector را عوض می‌کند.
- Batching، Retry و Sampling مرکزی می‌شود.

## ۹. بدهی و قدم بعد

- Alerting (Alertmanager) و SLO تعریف نشده.
- Instrumentation برای EF Core و Redis اضافه نشده (فقط HTTP/HttpClient/Runtime/MassTransit).
- Tempo ذخیره‌سازی Local دارد؛ در تولید Object Storage لازم است.
- Kibana Index Pattern به‌صورت خودکار ساخته نمی‌شود؛ یک بار در UI بسازید.
- Sampling پیش‌فرض ۱.۰ است؛ برای تولید کم شود.

## ۱۰. تمرین

1. در Grafana یک رزرو بساز و پنل `Reservations created` را ببین.
2. در Tempo روی Trace کلیک کن و Spanهای `reservation.create` و `payment.completed.apply` را پیدا کن.
3. `TraceId` یک لاگ در Kibana را در Tempo جست‌وجو کن.
4. `Observability:SamplingRatio=0.1` کن و ببین تعداد Traceها کم می‌شود.
