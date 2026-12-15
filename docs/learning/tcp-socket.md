# TCP Socket و Framing

TCP یک **جریان بایت** است، نه صف پیام. این جمله مهم‌ترین درس این بخش است. کد در `src/Labs/SocketLab`.

## 1. مسئله

فرض کن کلاینت می‌نویسد:

```text
"hello" + "second frame"
```

سرور ممکن است در یک `Read` این‌ها را بگیرد:

- نصف `"hello"`
- یا `"hello"` و نصف پیام دوم
- یا هر دو کامل

TCP هیچ مرزی از پیام را حفظ نمی‌کند. اگر کد سرور فرض کند هر `Read` یک پیام است، پیام‌ها می‌شکنند.

## 2. راه‌حل: Length Prefix

```text
+--------+------------------+
| 4 byte | N byte payload   |
| length | UTF-8            |
+--------+------------------+
```

- طول **قبل** از بدنه می‌آید تا خواننده بداند چند بایت لازم دارد.
- طول big-endian است تا مستقل از معماری باشد.
- حداکثر طول مشخص است (`MaxPayloadBytes`) تا یک Length دروغین حافظه را نخورد.

`LengthPrefixedProtocol.Decode` هر چه Frame کامل دارد برمی‌گرداند و **باقی‌مانده** را برای Read بعدی نگه می‌دارد:

```csharp
var messages = LengthPrefixedProtocol.Decode(buffer, out var remainder);
```

## 3. سه حالتی که تست شده‌اند

| حالت | تست |
| --- | --- |
| یک Frame کامل | round-trip |
| سه Frame در یک Read | همه برمی‌گردند |
| نصف Frame | `remainder` نگه می‌دارد و بعد کامل می‌شود |
| طول منفی | `InvalidDataException` |
| پیام بزرگ‌تر از سقف | `ArgumentException` در Encode |

## 4. اجرای دمو

```bash
dotnet run --project src/Labs/SocketLab
```

خروجی:

```text
[server] frame 1: hello
[server] frame 2: second frame
[server] frame 3: third frame
[client] received 3 frames
```

کلاینت سه Frame را در **یک Write** می‌فرستد تا نشان دهد مرز Read با مرز پیام یکی نیست.

## 5. خطاهای رایج

1. **خواندن یک‌باره:** `Read` را یک بار صدا زدن و فرض کامل بودن.
2. **Nagle و Buffer:** داده کوچک ممکن است جمع شود؛ به مرز Read اعتماد نکن.
3. **Endianness:** اگر طول را native بنویسی، روی معماری دیگر خراب می‌شود.
4. **بستن ناگهانی:** `Read` صفر یعنی Close، نه پیام خالی.
5. **بی‌نهایت بودن پیام:** بدون سقف طول، یک مهاجم با یک عدد بزرگ حافظه را پر می‌کند.

## 6. چرا HTTP این را حل می‌کند

HTTP/1.1 خودش `Content-Length` یا `chunked` دارد؛ HTTP/2 Frame دارد. وقتی از REST یا gRPC استفاده می‌کنی، این لایه را کسی دیگر درست پیاده کرده. Socket خام فقط وقتی لازم است که پروتکل خودت را می‌سازی (بازی، ابزار داخلی، دستگاه صنعتی).

## 7. تمرین

1. در `Program.cs` یکی از سه Frame را حذف کن و ببین سرور منتظر می‌ماند. دلیلش را توضیح بده.
2. یک Frame با طول ۱۰ و بدنه‌ی ۵ بایت بساز و رفتار `Decode` را ببین.
3. یک Counter برای تعداد Read اضافه کن؛ ببین با یک Write چند Read رخ می‌دهد.
