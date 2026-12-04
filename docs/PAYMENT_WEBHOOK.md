# Frosty Store — Payment Webhook (IPN)

Endpoint: `POST /api/payment/webhook`

## Xác thực

Mọi request phải có header:

```
X-Frosty-Signature: <HMAC-SHA256 hex của raw request body, key = Payment:WebhookSecret>
```

Nếu chữ ký sai hoặc thiếu → `401 Unauthorized`.

## Payload

```json
{
  "orderCode": "FS261204203453264",
  "amount": 513500,
  "transactionId": "SEPAY-20261204-0001",
  "status": "success"
}
```

- `amount` là số tiền QR còn lại (`TotalAmount - WalletAmount`).
- `status` chấp nhận: `success`, `completed`, `paid`.
- Có thể gửi lại cùng payload: hệ thống trả `alreadyCompleted: true`, không cộng điểm / sinh key / trừ tiền lần hai.

## Cấu hình secret

`appsettings.json`:

```json
"Payment": {
  "WebhookSecret": "..."
}
```

Production **không** dùng giá trị trong repo. Đặt biến môi trường:

```powershell
$env:Payment__WebhookSecret = "<chuỗi ngẫu nhiên >= 32 ký tự>"
```

hoặc dùng secret manager của nền tảng deploy. Ứng dụng sẽ cảnh báo trong log nếu secret thiếu/quá ngắn.

## Ví dụ ký và gửi (PowerShell)

```powershell
$body = '{"orderCode":"FS...","amount":513500,"transactionId":"TEST-001","status":"success"}'
$secret = $env:Payment__WebhookSecret
$hmac = [System.Security.Cryptography.HMACSHA256]::new([Text.Encoding]::UTF8.GetBytes($secret))
$sig = ([BitConverter]::ToString($hmac.ComputeHash([Text.Encoding]::UTF8.GetBytes($body)))).Replace('-','').ToLowerInvariant()

Invoke-WebRequest -Uri "http://localhost:7270/api/payment/webhook" `
  -Method Post -ContentType "application/json" -Body $body `
  -Headers @{ "X-Frosty-Signature" = $sig }
```

## Luồng xử lý

1. Xác thực HMAC trên raw body.
2. Tìm đơn theo `OrderCode`.
3. Từ chối đơn `Cancelled`.
4. Kiểm tra `amount >= TotalAmount - WalletAmount`.
5. Gọi `OrderFulfillmentService.CompleteAsync` (idempotent): Completed, PaidAt, cấp GameKey, Library, cộng điểm, xóa giỏ.
6. Ghi `TXN:<transactionId>` vào `Order.Note` (chỉ lần xử lý đầu).
