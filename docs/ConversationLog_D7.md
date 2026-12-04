# Nhật ký hội thoại — Giai đoạn D7 (Pipe_Web)

> D1–D6: xem các `ConversationLog_D*.md` tương ứng.

## 1. Bảng tiến độ

| # | Task | Nội dung | File | Trạng thái |
|:--:|:--|:---|:---|:--:|
| 1 | **D7.1** | Index (đã có sẵn) + custom 404/500 + fix `.Result` trong View | `Program.cs`, `HomeController.cs`, `Views/Shared/NotFound.cshtml`, `Views/Shared/Error.cshtml`, `_Layout.cshtml`, `site.css` | ✅ |
| 2 | **D7.2** | Login lockout: 5 lần sai → khóa 15 phút | `Models/Entities/User.cs`, `Controllers/AuthController.cs`, migration `AddLoginLockout` | ✅ |
| 3 | **D7.3** | Upload magic bytes + Cart price re-validate UI | `Services/IImageValidator.cs`, `Services/ImageValidator.cs`, `Areas/Admin/Controllers/GameController.cs`, `Models/ViewModels/Cart/*`, `Controllers/CartController.cs`, `Views/Cart/Index.cshtml` | ✅ |

## 2. Tóm tắt
- **A**: `Username`, `Email`, `OrderCode` đã có unique index từ trước → không tạo migration.
- **B**: `UseStatusCodePagesWithReExecute("/Home/NotFoundPage")`; action `NotFoundPage`; view 404/500 dark theme tiếng Việt; CSS `.error-page`, `.error-code`.
- **C**: `_Layout.cshtml` dùng `@await` thay `.Result` (2 chỗ) cho NotificationService.
- Build 3 lần đều 0/0. Test 404 trả đúng status 404 + giao diện custom; `/Home/Error` hiển thị trang 500; layout vẫn render đúng sau khi chuyển await.

## 3. Lỗi / vướng mắc
- Test bằng PowerShell đọc file HTML cần `-Encoding UTF8`, nếu không tiếng Việt bị sai khi so khớp.

## 4. Trạng thái toàn dự án
- [x] D1 → D6 (toàn bộ code, tài liệu, audit và fix Critical/High)
- [x] D7.1 — hardening nhanh: index (có sẵn), 404/500, async layout
- [x] D7.2 — Login lockout (5 sai → khóa 15 phút, fix HIGH #9)
- [x] D7.3 — Magic bytes upload + Cart hiển thị giá hiện tại (fix 2 HIGH còn lại)
- [ ] Medium/Low còn lại (SecurePolicy, index bổ sung cho Orders/Status, content-type upload...) — theo dõi sau.
