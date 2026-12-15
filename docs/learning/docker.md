# Docker و Docker Compose

## ۱. چرا Container؟

هر سرویس با همه‌ی وابستگی‌هایش (Runtime، کتابخانه‌ها، تنظیمات) در یک Image بسته می‌شود. روی هر ماشینی که Docker دارد، همان Image یکسان اجرا می‌شود. در Compose، چند Container روی یک شبکه‌ی داخلی کنار هم می‌نشینند و با نام سرویس هم را پیدا می‌کنند.

## ۲. Multi-stage Build

فایل `deploy/docker/Dockerfile` برای همه‌ی چهار API و Gateway استفاده می‌شود؛ فقط `PROJECT` و `ASSEMBLY` فرق می‌کند.

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build   # مرحله ۱: SDK بزرگ
RUN dotnet restore ...
RUN dotnet publish ... -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime # مرحله ۲: فقط Runtime
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["sh", "-c", "exec dotnet \"$ASSEMBLY\""]
```

- SDK فقط در مرحله‌ی Build است. Image نهایی فقط Runtime و DLLها را دارد؛ نه کامپایلر و نه فایل‌های سورس.
- `-c Release` بهینه‌سازی IL را روشن می‌کند.
- `/p:UseAppHost=false` فایل اجرایی Native را حذف می‌کند؛ `dotnet <dll>` کافی است.
- `USER $APP_UID` با کاربر غیر Root اجرا می‌شود (کاربر `app` در Image رسمی ASP.NET).
- `curl` فقط برای Health Check نصب می‌شود و لیست apt پاک می‌شود.

### یک Dockerfile برای پنج سرویس

```bash
docker build -f deploy/docker/Dockerfile \
  --build-arg PROJECT=src/Services/Wallet/Wallet.Api/Wallet.Api.csproj \
  --build-arg ASSEMBLY=Wallet.Api.dll \
  -t travelhub/wallet:local .
```

## ۳. Layer Cache و BuildKit

- `# syntax=docker/dockerfile:1` برای BuildKit است. کش NuGet با `--mount=type=cache` در Build موازی پنج سرویس باعث خطای هم‌زمانی روی فایل موقت شد (`Could not find file ...hqk`)؛ برای پایداری حذف شد. برای Build سریع‌تر می‌توان بعداً با Build سریالی (`COMPOSE_PARALLEL_LIMIT=1`) یا Registry Cache اضافه‌اش کرد.
- دستورهایی که کم تغییر می‌کنند بالاتر می‌آیند. فعلاً `COPY src/ ./src/` کل سورس را می‌آورد؛ اگر فقط یک سرویس عوض شود، کش Restore برای همه‌ی Imageها می‌شکند. مرحله‌ی بعدی برای Build سریع‌تر: اول فقط فایل‌های `.csproj` کپی شوند، `dotnet restore` اجرا شود، بعد سورس کپی شود.
- `.dockerignore` جلوی فرستادن `bin/`، `obj/`، `.git/`، `tests/` و مستندات به Build Context را می‌گیرد؛ Context کوچک‌تر یعنی Build سریع‌تر.

## ۴. Container Networking

در Compose هر سرویس یک نام DNS دارد. سرویس‌ها به‌جای `localhost` نام سرویس را می‌گذارند:

| سرویس | از داخل Container |
| --- | --- |
| PostgreSQL | `postgres:5432` |
| RabbitMQ | `rabbitmq:5672` |
| Redis | `redis:6379` |
| RustFS (S3) | `rustfs:9000` |
| Elasticsearch | `elasticsearch:9200` |
| OTel Collector | `otel-collector:4317` |

از بیرون (Host) همان سرویس‌ها با Port Mapping در دسترس‌اند: Gateway روی `http://localhost:18088`، Postgres روی `55432` (تا با PostgreSQL محلی روی `5432` تعارض نکند)، Redis روی `6379` و ... .

## ۵. Configuration با Environment Variable

.NET Configuration نام Sectionها را با `__` به Env Variable نگاشت می‌کند:

```
ConnectionStrings__Organization = Host=postgres;Port=5432;Database=travelhub_organization;Username=travelhub;Password=travelhub
RabbitMq__Host = rabbitmq
Redis__Enabled = true
```

- هیچ رمزی در `appsettings.json` نیست؛ Compose مقادیر را از `.env` می‌خواند (`${POSTGRES_PASSWORD:-travelhub}`).
- `.env.example` الگو است و `.env` در `.gitignore` است.
- `Database__MigrateOnStartup=true` باعث می‌شود هر API در استارتاپ Migrationهای EF Core خودش را اجرا کند.

## ۶. Health Check و ترتیب شروع

هر Container یک Health Check دارد. برای سرویس‌هایی که ابزار داخلی ندارند، از ابزار همان Image استفاده شد:

| سرویس | Health Check |
| --- | --- |
| PostgreSQL | `pg_isready` |
| RabbitMQ | `rabbitmq-diagnostics -q ping` |
| Redis | `redis-cli ping` |
| RustFS | `curl /minio/health/live` |
| Elasticsearch / Kibana / APIها | `curl` روی Endpoint سلامت |
| Prometheus / Tempo | `wget --spider` |
| Collector | `otelcol-contrib validate --config=...` (Image هیچ Shell یا curl ندارد) |

در Compose، سرویس‌ها با `depends_on: condition: service_healthy` منتظر می‌مانند. Gateway فقط وقتی شروع می‌شود که چهار API سالم باشند؛ Reservation منتظر Postgres، RabbitMQ و RustFS است.

## ۷. Volume

داده‌ای که باید بعد از `docker compose down` بماند در Volume است:

- `travelhub-postgres-data` → دیتابیس‌ها
- `travelhub-rustfs-data` → مدارک ویزا
- `travelhub-elasticsearch-data` → ایندکس‌ها
- `travelhub-tempo-data`، `travelhub-prometheus-data`، `travelhub-grafana-data`

`docker compose down` Containerها و شبکه را حذف می‌کند ولی Volumeها می‌مانند. `docker compose down -v` Volumeها را هم پاک می‌کند (همه‌ی داده از بین می‌رود).

## ۸. Profile برای سرویس‌های سنگین

Elasticsearch، Kibana، Tempo، Collector، Prometheus و Grafana در Profile به نام `observability` هستند. بدون Profile فقط Stack اصلی بالا می‌آید:

```bash
docker compose up -d                      # سرویس‌ها + Postgres + RabbitMQ + Redis + RustFS + Consul
docker compose --profile observability up -d   # به‌علاوه Observability Stack
```

## ۹. دستورهای روزمره

```bash
docker compose ps
docker compose logs -f reservation
docker compose up -d --build
docker compose down
docker compose down -v
docker compose config
docker stats --no-stream
```

## ۱۰. تمرین

1. `docker images` را ببین و حجم Imageهای `travelhub/*` را با `mcr.microsoft.com/dotnet/sdk:10.0` مقایسه کن.
2. یک سرویس را با Env Variable `ASPNETCORE_ENVIRONMENT=Development` اجرا کن و تفاوت Log را ببین.
3. `docker compose up -d postgres` را اجرا کن و از Host با `psql -h localhost -p 55432 -U travelhub` وصل شو.
4. یک Container را `docker kill` کن و ببین `restart` یا Gateway چگونه رفتار می‌کند.
