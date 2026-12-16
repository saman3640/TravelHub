# Runbook — اجرا و سناریوها

## ۱. شروع کامل

```bash
cp .env.example .env        # اختیاری؛ مقادیر پیش‌فرض محلی امن هستند
docker compose --profile observability up -d --build
docker compose --profile observability ps
```

انتظار: همه‌ی Containerها `Up ... (healthy)` باشند. بار اول Build چند دقیقه طول می‌کشد.

بررسی سلامت Gateway:

```bash
curl -s http://localhost:18088/health
```

**پورت‌ها روی Host**

| سرویس | آدرس |
| --- | --- |
| Gateway | `http://localhost:18088` |
| PostgreSQL | `localhost:55432` (کاربر `travelhub`، رمز از `.env`) |
| RabbitMQ Management | `http://localhost:15672` (`travelhub` / `travelhub`) |
| Consul UI | `http://localhost:8500/ui` |
| Redis | `localhost:6379` |
| RustFS Console | `http://localhost:9001` |
| Elasticsearch | `http://localhost:9200` |
| Tempo | `http://localhost:13200` |
| Prometheus | `http://localhost:9090` |
| Grafana | `http://localhost:3000` (admin/admin) |
| Kibana | `http://localhost:5601` |

> پورت 9200 و Tempo فقط وقتی در Profile `observability` هستند بالا می‌آیند. اگر روی سیستم PostgreSQL محلی دارید، تعارضی نیست چون Postgres Container روی `55432` است.

## ۲. متغیرهای `.env`

| متغیر | پیش‌فرض | کاربرد |
| --- | --- | --- |
| `COMPOSE_PROFILES` | خالی | `observability` برای روشن کردن Stack تلمتری |
| `POSTGRES_PASSWORD` | `travelhub` | رمز کاربر `travelhub` در PostgreSQL Container |
| `RABBITMQ_PASSWORD` | `travelhub` | رمز RabbitMQ |
| `RUSTFS_ACCESS_KEY` / `RUSTFS_SECRET_KEY` | `travelhub` / `travelhub-secret` | کلیدهای S3 |
| `TRAVELHUB_SIGNING_KEY` | dev key | کلید امضای JWT؛ باید در Identity و همه‌ی APIها یکی باشد |
| `TRAVELHUB_DEMO_PASSWORD` | `TravelHub!2026` | رمز کاربران نمونه‌ی Identity |
| `OBSERVABILITY_ENABLED` | `false` | ارسال Log/Trace/Metric با OTLP |
| `SEARCH_ENABLED` | `false` | Index و جست‌وجوی Elasticsearch |
| `GRAFANA_ADMIN_PASSWORD` | `admin` | رمز admin در Grafana |

برای استفاده از PostgreSQL محلی خودتان به‌جای Container، Connection String را در Env سرویس‌ها با Host/Port/Password خودتان عوض کنید. رمز واقعی را در `.env` یا Env بگذارید، نه در Git.

## ۳. سناریوی ۱ — رزرو موفق و پرداخت موفق (از بیرون)

همه‌ی درخواست‌ها از Gateway (`http://localhost:18088`) می‌روند.

```bash
GW=http://localhost:18088

# 1) توکن اپراتور پلتفرم (ساخت GSA و فعال‌سازی)
ADMIN=$(curl -s -X POST "$GW/identity/token" \
  -d "grant_type=password&username=admin@travelhub.test&password=TravelHub!2026" | jq -r .access_token)

# 2) توکن مدیر GSA (ساخت Tenant)
GSA=$(curl -s -X POST "$GW/identity/token" \
  -d "grant_type=password&username=gsa@travelhub.test&password=TravelHub!2026" | jq -r .access_token)

# 3) توکن کاربر Tenant (کیف پول، رزرو و پرداخت)
AGENT=$(curl -s -X POST "$GW/identity/token" \
  -d "grant_type=password&username=agent@travelhub.test&password=TravelHub!2026" | jq -r .access_token)

# 4) ساخت GSA
GSA_ID=$(curl -s -X POST "$GW/api/gsas" -H "Authorization: Bearer $ADMIN" \
  -H "Content-Type: application/json" \
  -d '{"name":"Tehran GSA","code":"GSA-RUN-01"}' | jq -r .id)

# 5) ساخت Tenant زیر GSA و فعال‌سازی آن
TENANT_ID=$(curl -s -X POST "$GW/api/gsas/$GSA_ID/tenants" -H "Authorization: Bearer $ADMIN" \
  -H "Content-Type: application/json" \
  -d '{"code":"TEHRAN-RUN-01","name":"Tehran Travel","contact":{"email":"ops@example.com","phone":"+989121234567","address":"Tehran"}}' | jq -r .id)
curl -s -X POST "$GW/api/tenants/$TENANT_ID/activate" -H "Authorization: Bearer $ADMIN"

# 6) ساخت کیف پول برای Tenant نمونه‌ی agent و شارژ آن
# توکن agent فقط به کیف پول Tenant خودش دسترسی دارد.
WALLET_ID=$(curl -s -X POST "$GW/api/wallets" -H "Authorization: Bearer $AGENT" \
  -H "Content-Type: application/json" \
  -d "{\"ownerId\":\"11111111-1111-1111-1111-111111111111\",\"ownerType\":1,\"currency\":\"USD\"}" | jq -r .id)
curl -s -X POST "$GW/api/wallets/$WALLET_ID/deposits" -H "Authorization: Bearer $AGENT" \
  -H "Content-Type: application/json" -H "Idempotency-Key: $(uuidgen 2>/dev/null || echo run-1)" \
  -d '{"amount":500,"currency":"USD","reference":"BANK-RUN-01"}'

# 7) ساخت رزرو با کد RUN-100
RES_ID=$(curl -s -X POST "$GW/api/reservations" -H "Authorization: Bearer $AGENT" \
  -H "Content-Type: application/json" \
  -d '{"tenantId":"11111111-1111-1111-1111-111111111111","code":"RUN-100","customerEmail":"guest@example.com","items":[{"description":"Flight","start":"2026-05-01T08:00:00Z","end":"2026-05-01T10:00:00Z","amount":100,"currency":"USD"}]}' | jq -r .id)

# 8) پرداخت موفق با Reference برابر کد رزرو
curl -s -X POST "$GW/api/payments" -H "Authorization: Bearer $AGENT" \
  -H "Content-Type: application/json" -H "Idempotency-Key: $(uuidgen 2>/dev/null || echo pay-1)" \
  -d '{"tenantId":"11111111-1111-1111-1111-111111111111","amount":100,"currency":"USD","reference":"RUN-100"}'

# 9) چند ثانیه صبر و خواندن رزرو: باید Confirmed باشد
sleep 3
curl -s "$GW/api/reservations/$RES_ID" -H "Authorization: Bearer $AGENT"
```

مسیر پیام: Gateway → Reservation (Postgres) → RabbitMQ → Wallet (Payment + Outbox) → RabbitMQ `PaymentCompletedIntegrationEvent` → Reservation Consumer → وضعیت `Confirmed`، همراه با Index جست‌وجو (اگر `SEARCH_ENABLED=true` باشد).

## ۴. سناریوی ۲ — پرداخت ناموفق (از بیرون)

شبیه‌ساز پرداخت هر مبلغی را که به `.99` ختم شود رد می‌کند.

```bash
# رزرو جدید با کد RUN-200 و مبلغ 99.99
RES2=$(curl -s -X POST "$GW/api/reservations" -H "Authorization: Bearer $AGENT" \
  -H "Content-Type: application/json" \
  -d '{"tenantId":"11111111-1111-1111-1111-111111111111","code":"RUN-200","customerEmail":"guest2@example.com","items":[{"description":"Hotel","start":"2026-06-01T08:00:00Z","end":"2026-06-03T10:00:00Z","amount":99.99,"currency":"USD"}]}' | jq -r .id)

# پرداخت ناموفق
curl -s -X POST "$GW/api/payments" -H "Authorization: Bearer $AGENT" \
  -H "Content-Type: application/json" -H "Idempotency-Key: $(uuidgen 2>/dev/null || echo pay-2)" \
  -d '{"tenantId":"11111111-1111-1111-1111-111111111111","amount":99.99,"currency":"USD","reference":"RUN-200"}'
# پاسخ: status = Failed و پیام شبیه‌ساز

# رزرو باید Pending بماند و هیچ PaymentCompleted منتشر نشود
curl -s "$GW/api/reservations/$RES2" -H "Authorization: Bearer $AGENT"
```

مسیر خطای Provider در Saga (Refund و Failed) با تست‌های `ReservationSagaTests` پوشش داده شده است؛ Consumer واقعی Refund در Wallet هنوز بدهی Phase 9 است (بخش ۸ گزارش Phase 12/9).

## ۵. لاگ، تلمتری و عیب‌یابی

```bash
docker compose logs -f gateway reservation
docker compose ps
docker compose --profile observability ps

# Metric در Prometheus (بعد از OBSERVABILITY_ENABLED=true)
curl "http://localhost:9090/api/v1/query?query=http_server_request_duration_seconds_count"

# Trace در Tempo
curl "http://localhost:13200/api/search?tags=service.name%3Dreservation"

# Log در Elasticsearch
curl "http://localhost:9200/travelhub-logs/_count"
```

برای روشن کردن تلمتری در Compose، در `.env` مقدار `OBSERVABILITY_ENABLED=true` و `SEARCH_ENABLED=true` بگذارید و Stack را دوباره بالا بیاورید:

```bash
docker compose --profile observability up -d
```

**مشکل‌های رایج**

| نشانه | علت احتمالی | کار |
| --- | --- | --- |
| API در حالت `starting` می‌ماند | Migration یا اتصال به Postgres/RabbitMQ | `docker compose logs organization` |
| `401` از همه‌ی APIها | `TRAVELHUB_SIGNING_KEY` بین Identity و APIها یکی نیست | `.env` را یکسان کنید |
| `503 storage.disabled` | `Storage__Enabled` نیامده | Env سرویس Reservation را ببینید |
| Gateway `502` | سرویس مقصد Healthy نیست | `docker compose ps` |
| پورت Host اشغال است | PostgreSQL محلی روی 5432 یا سرویس دیگر | فقط پورت‌های Host را عوض کنید (داخل شبکه تغییری لازم نیست) |

## ۶. پاک‌سازی

```bash
docker compose --profile observability down        # Containerها می‌روند، داده می‌ماند
docker compose --profile observability down -v     # داده‌ی Volumeها هم پاک می‌شود
```

**هشدار:** `down -v` همه‌ی دیتابیس‌ها، Bucket مدارک و Indexها را حذف می‌کند.
