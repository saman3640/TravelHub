# Service Discovery با Consul

وقتی Instanceهای یک سرویس عوض می‌شوند (Deploy، Scale، Crash)، آدرس ثابت در فایل تنظیمات جواب نمی‌دهد. Service Registry می‌گوید الان کدام Instanceها زنده‌اند.

## 1. دو نقش Consul

| نقش | چه کسی | چه کاری |
| --- | --- | --- |
| ثبت‌کننده | هر سرویس | خودش را در Consul ثبت می‌کند و Health Check می‌دهد |
| کشف‌کننده | Gateway | از Consul می‌پرسد کدام Instanceها سالم‌اند |

کد ثبت در `src/BuildingBlocks/BuildingBlocks.ServiceDiscovery/ConsulServiceRegistration.cs` است و Gateway در `ConsulProxyConfigProvider` می‌پرسد.

## 2. ثبت سرویس

هنگام شروع، سرویس `PUT /v1/agent/service/register` را صدا می‌زند:

```json
{
  "ID": "wallet-wallet-8080",
  "Name": "wallet",
  "Address": "wallet",
  "Port": 8080,
  "Check": {
    "HTTP": "http://wallet:8080/health",
    "Interval": "10s",
    "Timeout": "3s",
    "DeregisterCriticalServiceAfter": "1m"
  }
}
```

نقاط مهم:

1. **Health Check از سمت Consul می‌آید.** Consul هر ۱۰ ثانیه `/health` را صدا می‌زند. سه بار خطا → Instance از `passing=true` خارج می‌شود. پس Gateway دیگر آن را نمی‌بیند.
2. **همه‌ی APIها `/health` دارند** (`app.MapHealthChecks("/health")`).
3. **اگر Consul پایین باشد، سرویس نباید بالا نیاید:** خطای ثبت فقط Log می‌شود.
4. **هنگام خاموش شدن** سرویس `PUT /v1/agent/service/deregister/{id}` را صدا می‌زند تا Consul منتظر Timeout نماند.

## 3. فعال‌سازی

پیش‌فرض `Consul:Enabled = false` است تا تست‌ها و اجرای محلی بدون Consul کار کنند. در محیط واقعی:

```bash
Consul__Enabled=true
Consul__Address=http://consul:8500
Service__Address=wallet
Service__Port=8080
```

نام سرویس‌ها باید با `Gateway:Services[].Name` یکی باشد: `identity`، `organization`، `reservation`، `wallet`.

## 4. Consul در Compose

```yaml
consul:
  image: hashicorp/consul:1.21
  command: agent -dev -client=0.0.0.0 -ui
  ports: ["8500:8500"]
```

`-dev` برای آموزش است: یک Node، بدون ذخیره‌سازی دائمی و بدون ACL. برای محیط واقعی باید Agent Server با Volume و ACL راه‌اندازی شود.

UI در `http://localhost:8500/ui` سرویس‌ها و وضعیت Health Check را نشان می‌دهد.

## 5. Consul در برابر Service Discovery بومی Kubernetes

| موضوع | Consul | Kubernetes |
| --- | --- | --- |
| کشف | DNS یا HTTP API | DNS سرویس و EndpointSlice |
| Health Check | HTTP/TCP/Script | Readiness Probe |
| چند محیط | هر جا (VM، Bare Metal) | فقط داخل Cluster |
| Load Balancing | Gateway یا Client | kube-proxy / Ingress |

در Kubernetes نیازی به Consul نیست؛ Service Discovery بومی دارد. این در ADR و `PROJECT_STATUS.md` به‌عنوان ریسک ثبت شده است.

## 6. چرا کتابخانه Consul استفاده نشد

Consul یک HTTP API ساده دارد. ثبت و حذف دو درخواست `PUT` است و پرسش سلامت یک `GET`. یک `HttpClient` و `System.Text.Json` کافی است؛ وابستگی اضافه و وضعیت Licensing آن لازم نمی‌شود. اگر Featureهای پیشرفته (Session، KV، Lock) لازم شد، کتابخانه‌ی رسمی جایگزین می‌شود.

## 7. تست

- `GatewayTests` با یک Handler ساختگی، پاسخ `/v1/health/service/...` را کنترل می‌کند: دو Instance سالم → دو Destination؛ یک Instance → یکی؛ و تست ثبت/حذف، درخواست‌های `register` و `deregister` را بررسی می‌کند.
- تست با Consul واقعی اجرا نشد چون Docker Hub در این محیط مسدود است.

## 8. تمرین

1. `docker compose up -d consul` و در UI سلامت سرویس‌ها را ببین.
2. یک سرویس را بکش و ببین بعد از `DeregisterCriticalServiceAfter` یا Health Checkهای ناموفق، از لیست `passing` حذف می‌شود.
3. `/health` را در یک API عوض کن تا مسیر غلط بدهد و رفتار Consul را ببین.
