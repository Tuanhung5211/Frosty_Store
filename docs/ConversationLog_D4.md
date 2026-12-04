# Nhật ký hội thoại — Giai đoạn D4 (Pipe_Web)

> D1: `ConversationLog_D1.md` · D2: `ConversationLog_D2.md` · D3: `ConversationLog_D3.md`

## 1. Bảng tiến độ

| # | Task | Nội dung | File | Trạng thái |
|:--:|:--|:---|:---|:--:|
| 1 | **D4.1** | Wishlist: thêm/xóa/xem game yêu thích | `Models/Entities/Wishlist.cs`, `Controllers/WishlistController.cs`, `Views/Wishlist/Index.cshtml`, `Data/ApplicationDbContext.cs`, `Data/Migrations/...AddWishlist.cs`, `Views/Home/Detail.cshtml`, `_Layout.cshtml`, `site.css` | ✅ |
| 2 | **D4.2** | Notification: bell navbar + service + trang danh sách | `Models/Entities/Notification.cs`, `Services/NotificationService.cs`, `Controllers/NotificationController.cs`, `Views/Notification/Index.cshtml`, `Data/Migrations/...AddNotification.cs`, `OrderController.cs`, `WalletController.cs`, `_Layout.cshtml`, `site.css` | ✅ |
| 3 | **D4.3** | Admin thêm Game: upload ảnh bìa + chọn nhiều thể loại | `ViewModels/Admin/GameCreateViewModel.cs`, `Areas/Admin/Controllers/GameController.cs`, `Areas/Admin/Views/Game/Create.cshtml`, `Areas/Admin/Views/Game/Index.cshtml`, `site.css` | ✅ |
| 4 | **D4.4** | Admin: CRUD Thể loại + Duyệt nạp tiền | `Areas/Admin/Controllers/TopUpAdminController.cs`, `GenreAdminController.cs`, `Areas/Admin/Views/TopUpAdmin/Index.cshtml`, `Areas/Admin/Views/GenreAdmin/*`, `_AdminLayout.cshtml`, `Views/Wallet/Index.cshtml`, `site.css` | ✅ |
| 5 | **D4.5** | Support Form + Admin Support + About/News | `Models/Entities/SupportTicket.cs`, `Models/ViewModels/Support/SupportTicketViewModel.cs`, `Validators/SupportTicketValidator.cs`, `Controllers/SupportController.cs`, `PageController.cs`, `Views/Support/Index.cshtml`, `Views/Page/*`, `Areas/Admin/Controllers/SupportAdminController.cs`, `Areas/Admin/Views/SupportAdmin/Index.cshtml`, `_Layout.cshtml`, `_AdminLayout.cshtml`, `site.css` | ✅ |

---

## 2. Tóm tắt theo task

### D4.1 — Wishlist
- Entity `Wishlist` + migration `AddWishlist`: unique `(UserId, GameId)`, User/Game đều Cascade.
- `WishlistController` `[Authorize]`: `Index` (Include Game), `Toggle` (thêm/xóa, giữ `returnUrl`), `Remove`.
- `HomeController.Detail` truyền `ViewBag.IsWishlisted`; nút trên Detail đổi icon/chữ theo trạng thái.
- Navbar: link "YÊU THÍCH" chỉ hiện khi đăng nhập; trang `/Wishlist` grid 3 cột + empty state.
- CSS `.btn-wishlist(.active)` đỏ `#ff4d4d`, `.wishlist-card`.
- Test: anon bị chặn; toggle thêm → icon đỏ + text "Đã yêu thích"; `/Wishlist` thấy game; Remove → empty; toggle lặp lại đúng.

### D4.2 — Notification
- Entity `Notification` + migration `AddNotification` (Title 200, Content 500, Type 50, Link 500, User Cascade).
- `INotificationService`/`NotificationService` (Scoped): create, recent, unread count, mark read/all.
- Tạo thông báo sau khi commit: `SimulatePayment` → "Thanh toán thành công" (`/Library`); `SimulateTopUp` → "Nạp tiền thành công" (`/Wallet`).
- Navbar bell dropdown: badge unread, 5 thông báo gần nhất + thời gian tương đối, "Xem tất cả".
- Trang `/Notification`: card theo Type, đánh dấu đã đọc từng cái / tất cả, empty state.
- Test: thanh toán → badge 1; nạp 500k → badge 2; MarkRead → 1; MarkAllRead → 0; list đủ 2 thông báo.
- Chưa có thông báo tự động cho "game wishlist đang sale" (chưa có job nền).

### D4.3 — Admin thêm Game mới
- `GameCreateViewModel` với `IFormFile CoverImage`, `SelectedGenreIds`, `AllGenres`; validation Title/Price/Description.
- `Admin/GameController` inject `IWebHostEnvironment`, thêm `Create` GET/POST: validate ảnh (jpg/jpeg/png/webp, ≤5MB), lưu `wwwroot/images/games/{Guid}{ext}`, gán nhiều Genre (N-N), PublisherId = admin.
- View Create dùng `multipart/form-data`, checkbox thể loại + preview ảnh JS; Index có nút "Thêm Game mới".
- `ResolveWebRootPath()` xử lý trường hợp chạy exe từ thư mục `bin` (WebRootPath null).
- Test: upload jpg + 2 genre → DB +1 game, GameGenres +2 dòng, Store thấy game, file tồn tại; upload .txt bị chặn.

### D4.4 — Admin CRUD Thể loại + Duyệt nạp tiền
- `TopUpAdminController`: `Index(status)` lọc Pending/Completed/Rejected; `Approve` (transaction cộng ví + Completed + notification), `Reject` (Rejected + lý do + notification).
- View DataTables + badge trạng thái + nút Duyệt/Từ chối (prompt lý do); sidebar có badge đỏ số Pending.
- `GenreAdminController`: CRUD, chặn trùng tên, chỉ xóa genre chưa có game.
- Views GenreAdmin Index/Create/Edit; Wallet/Index thêm ghi chú "thực tế phải chờ Admin duyệt".
- Test: nạp 100k → duyệt → ví 600k + Completed; nạp 200k → từ chối "Sai nội dung" → Rejected, ví không đổi; tạo/xóa "Thể thao" OK; xóa "Hành động" báo lỗi.

### D4.5 — Support + About/News
- `SupportTicket` (UserId nullable → SetNull) + migration `AddSupportTicket`; `SupportTicketViewModel` + `SupportTicketValidator` (FluentValidation).
- `SupportController`: gửi ticket cho cả khách vãng lai, lịch sử cho user đã đăng nhập; form + 4 FAQ.
- `SupportAdminController`: DataTables + `Resolve(id, adminNote)`; sidebar badge số ticket Open.
- `PageController`: `About` / `News` tĩnh (4 bài, mỗi bài `<details>`); navbar dropdown "THÊM".
- Test: anon gửi ticket (UserId NULL); player1 gửi + thấy lịch sử; admin thấy 2 ticket + Resolve; player1 thấy Resolved + AdminNote; About/News đúng; dropdown THÊM có 3 link.

---

## 3. Lỗi / vướng mắc

Không có lỗi build/runtime.

---

## 4. Trạng thái toàn dự án

- [x] D1.1 → D1.12, D2.1 → D2.4, D3.1 → D3.3
- [x] D4.1 — Wishlist (danh sách game yêu thích)
- [x] D4.2 — Notification (chuông thông báo thanh toán/nạp tiền)
- [x] D4.3 — Admin thêm Game mới (upload ảnh + chọn thể loại)
- [x] D4.4 — Admin CRUD Thể loại + Duyệt nạp tiền (TopUp Approval)
- [x] D4.5 — Support Form + About/News (trang cuối cùng)
