# ADR-003 — REST یا gRPC: کجا کدام

- **وضعیت:** پذیرفته
- **تاریخ:** 2026-12-12
- **بازبینی:** Phase 7

## زمینه

همه ارتباطات همگام نباید REST باشند و نباید همه gRPC باشند. تفاوت واقعی:

- REST/JSON برای مرز عمومی، کش، دیباگ با curl و سازگاری با Browser بهتر است.
- gRPC روی HTTP/2، Protobuf باینری، Contract سخت‌گیرانه، Streaming و Deadline دارد؛ ولی در Browser (بدون gRPC-Web) و Debug دستی سخت‌تر است.

## تصمیم

| مسیر | انتخاب |
| --- | --- |
| Browser/Admin → Gateway → سرویس | **REST/JSON** |
| Reservation → Organization (Tenant، Permission) | **gRPC Unary** |
| Reservation → Wallet (موجودی، اعتبار) | **gRPC Unary با Deadline ۱ ثانیه** |
| نمایش جریان تغییرات بین سرویس‌ها | **gRPC Server/Client/Bidirectional Streaming** |
| تغییر وضعیت چندسرویسی | **Event (نه gRPC)** |

قواعد:

1. gRPC فقط داخل شبکه داخلی. هرگز مستقیماً به Browser (مگر gRPC-Web و با دلیل).
2. هر gRPC Call باید Deadline داشته باشد. بدون Deadline ممنوع.
3. gRPC برای Query و Command کوتاه؛ برای فرایند طولانی، Event.
4. قرارداد `.proto` نسخه‌دار است (`v1`)، فیلد شماره‌دار هرگز بازاستفاده نمی‌شود.

## پیامدها

**مثبت:** کارایی بهتر در مسیر پرتکرار داخلی، Contract شفاف، Streaming ممکن، Deadline واقعی برای Timeout.

**منفی:** دو سبک ارتباطی برای نگهداری، Code Generation در Build، Debug سخت‌تر، ابزار اضافه (grpcurl).

## جایگزین‌ها

| جایگزین | دلیل رد |
| --- | --- |
| همه REST | Streaming و Deadline استاندارد ندارد؛ Contract ضعیف‌تر |
| همه gRPC | Browser و ابزار عمومی محدود؛ کش HTTP از دست می‌رود |
| Message Broker برای همه ارتباطات | Query ساده همگام را ناهمگام می‌کند و پیچیدگی بی‌دلیل می‌آورد |

## چرا RabbitMQ جای gRPC را نمی‌گیرد؟

gRPC برای «الان بگو چقدر اعتبار دارم» است؛ جواب فوری لازم است. RabbitMQ برای «این اتفاق افتاد، هر کس لازم دارد بداند» است. جایگزین کردن یکی با دیگری یعنی یا Query را کند می‌کنیم یا Event را همگام می‌کنیم و تحمل خطا را از دست می‌دهیم.
