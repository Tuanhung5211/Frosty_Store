# Nhật ký hội thoại — Giai đoạn D6 (Pipe_Web)

> D1–D5: xem các `ConversationLog_D*.md` tương ứng.

## 1. Bảng tiến độ

| # | Task | Nội dung | File | Trạng thái |
|:--:|:--|:---|:---|:--:|
| 1 | **D6.0** | Logic audit: 29 issues (3 Critical, 8 High, 12 Medium, 6 Low) | `docs/AgentResults_D6.txt`, `docs/UserPrompts_D6.txt` | ✅ |
| 2 | **D6.1** | Fix 3 Critical + 5 High (KHÔNG sửa Medium/Low) | `OrderController.cs`, `WalletController.cs`, `TopUpAdminController.cs`, `OrderAdminController.cs`, `HomeController.cs`, `AuthController.cs`, `ProfileController.cs`, `Program.cs`, `User.cs`, `ApplicationDbContext.cs`, migration `AddUserSecurityStamp` | ✅ |

---

## 2. Tóm tắt theo task

### D6.0 — Audit
- Chỉ báo cáo, không sửa code. Phát hiện 3 race condition ở luồng tiền, 8 High, 12 Medium, 6 Low.

### D6.1 — Fix 8 issues
- **Critical**: `ExecuteUpdateAsync(... WHERE Status='Pending')` + `rowsAffected` trong transaction cho thanh toán, nạp tiền, admin duyệt/từ chối.
- **High**: chặn `Completed→Pending`; Checkout re-validate game & giá từ DB; Detail chỉ game `Approved`; notification ra khỏi transaction (tránh rollback sau commit); `SecurityStamp` + middleware revoke cookie khi đổi mật khẩu.
- Test concurrency: 2 request đồng thời chỉ trừ/cộng 1 lần (ví 500k→300k→400k→600k, keys=1, notification=1/phiên bản).

---

## 3. Lỗi / vướng mắc
- Migration `AddUserSecurityStamp` với `defaultValueSql: NEWID()` để cột nullable nên DB cũ vẫn NULL → đã UPDATE thủ công bằng `CONVERT(varchar(36), NEWID())`; Register/DbSeeder giờ gán rõ.
- Build lần đầu lỗi CS1061 `HttpContext.SignOutAsync` → thiếu `using Microsoft.AspNetCore.Authentication`.

---

## 4. Trạng thái toàn dự án
- [x] D1.1 → D1.12, D2.1 → D2.4, D3.1 → D3.3, D4.1 → D4.5, D5.1 → D5.2
- [x] D6.0 audit + D6.1 fix 8 issue ưu tiên
- [ ] Medium/Low còn lại (wishlist/topcharts game ẩn, index DB, SecurePolicy, content-type upload, catch nuốt lỗi...) — ghi nhận là hạn chế, không sửa theo yêu cầu.
