# Nhật ký hội thoại & tiến độ — Pipe_Web (Day 1)

**Sinh viên thực hiện:** _(điền tên)_
**Ngày:** 2026-11-16
**Công nghệ:** ASP.NET Core MVC (.NET 10.0.401) · EF Core 10.0.12 · SQL Server LocalDB

---

## 1. Bảng tiến độ

| STT | Task | Nội dung chính | File thay đổi | Trạng thái |
|:---:|:---|:---|:---|:---:|
| 0 | Khảo sát | Chuyển session làm việc vào `Pipe_Web`, đọc cấu trúc project | — | ✅ |
| 1 | **D1.1** | Cài EF Core, tạo 8 Entity + `ApplicationDbContext`, connection string, DI | `Main.csproj`, `appsettings.json`, `Program.cs`, `Models/Entities/*.cs` (8), `Data/ApplicationDbContext.cs` | ✅ |
| 2 | **D1.2** | Migration `InitialCreate`, tạo DB `Pipe_Web_DB`, seeding 2 Role / 3 User / 3 Wallet / 3 Genre / 6 Game | `Data/Migrations/` (3), `Data/DbSeeder.cs`, `Program.cs` | ✅ |
| 3 | **D1.3** | Layout dark theme Steam-like, bootstrap-icons, ảnh placeholder, trang chủ grid 6 game | `libman.json`, `_Layout.cshtml`, `_Layout.cshtml.css`, `site.css`, `HomeController.cs`, `Home/Index.cshtml`, `images/games/*` | ✅ |
| 4 | **D1.4** | Cookie Authentication: đăng nhập / đăng ký / đăng xuất, claims, RememberMe 30 ngày | `Controllers/AuthController.cs`, `ViewModels/Auth/*` (2), `Views/Auth/*` (3), `Program.cs`, `_Layout.cshtml`, `site.css` | ✅ |
| 5 | **D1.5** | Trang chi tiết game + giỏ hàng lưu Session, badge số lượng trên navbar | `Models/CartItem.cs`, `Services/ICartService.cs`, `Services/CartService.cs`, `Controllers/CartController.cs`, `Views/Home/Detail.cshtml`, `Views/Cart/Index.cshtml`, `Program.cs`, `HomeController.cs`, `_Layout.cshtml`, `Home/Index.cshtml`, `site.css` | ✅ |
| 6 | **D1.6** | Thanh toán: tạo Order/OrderItem, sinh VietQR, gửi email xác nhận (MailKit) | `Helpers/VietQrHelper.cs`, `Services/IEmailService.cs`, `Services/EmailService.cs`, `Controllers/OrderController.cs`, `ViewModels/Order/CheckoutSuccessViewModel.cs`, `Views/Order/CheckoutSuccess.cshtml`, `Program.cs`, `appsettings.json`, `Views/Cart/Index.cshtml`, `site.css` | ✅ |
| 7 | **D1.7** | Hoàn tất thanh toán: trừ ví, sinh GameKey, Status=Completed, QR chuẩn EMVCo + CRC16 | `Helpers/VietQrHelper.cs`, `Controllers/OrderController.cs`, `ViewModels/Order/CheckoutSuccessViewModel.cs`, `Views/Order/CheckoutSuccess.cshtml`, `appsettings.json`, `site.css`, `Main.csproj` | ✅ |
| 8 | **D1.8** | Trang Thư viện: game đã mua + modal xem/copy GameKey, navbar "THƯ VIỆN" | `ViewModels/Library/*` (2), `Controllers/LibraryController.cs`, `Views/Library/Index.cshtml`, `Controllers/OrderController.cs`, `_Layout.cshtml`, `site.css` | ✅ |
| 9 | **D1.9** | Ví điện tử: nạp tiền VietQR, xác nhận cộng số dư, lịch sử giao dịch, navbar "VÍ" | `Models/Entities/TopUpRequest.cs`, `Data/ApplicationDbContext.cs`, `Data/Migrations/*_AddTopUpRequest*`, `ViewModels/Wallet/*` (2), `Controllers/WalletController.cs`, `Views/Wallet/*` (2), `_Layout.cshtml`, `site.css` | ✅ |
| 10 | **D1.10** | Lịch sử đơn hàng: KPI tổng đơn/chi tiêu/hoàn tất, bảng đơn + modal chi tiết, navbar "ĐƠN HÀNG" | `ViewModels/Order/OrderHistoryItemViewModel.cs` (+ `OrderHistoryItemDetail`), `ViewModels/Order/OrderHistoryViewModel.cs`, `Controllers/OrderController.cs`, `Views/Order/History.cshtml`, `_Layout.cshtml`, `site.css` | ✅ |
| 11 | **D1.11** | Admin Dashboard: Area + phân quyền Role Admin, 3 KPI, biểu đồ doanh thu Chart.js (Ngày/Tháng/Năm) | `wwwroot/lib/chartjs/chart.umd.min.js`, `ViewModels/Admin/DashboardViewModel.cs`, `Areas/Admin/Controllers/DashboardController.cs`, `Areas/Admin/Views/_ViewImports.cshtml`, `_ViewStart.cshtml`, `Shared/_AdminLayout.cshtml`, `Dashboard/Index.cshtml`, `Program.cs`, `_Layout.cshtml`, `site.css` | ✅ |
| 12 | **D1.12** | Admin CRUD: Quản lý Game (ẩn/hiện, sửa giá/status) + Quản lý Đơn hàng (đổi trạng thái), bảng DataTables | `wwwroot/lib/datatables/*`, `ViewModels/Admin/GameEditViewModel.cs`, `Areas/Admin/Controllers/GameController.cs`, `OrderAdminController.cs`, `Views/Game/Index.cshtml`, `Game/Edit.cshtml`, `Views/OrderAdmin/Index.cshtml`, `_AdminLayout.cshtml`, `site.css` | ✅ |

Ký hiệu: ✅ Hoàn thành · 🚧 Đang làm · ⏸️ Tạm dừng · ❌ Lỗi

---

## 2. Tóm tắt theo task

### D1.1 — Khởi tạo Code First
- Package: `Microsoft.EntityFrameworkCore.SqlServer`, `.Design`, `.Tools` (10.0.12).
- Entity: `Role`, `User`, `Wallet`, `Game`, `Genre`, `Order`, `OrderItem`, `GameKey`.
- Quan hệ: `User 1-1 Wallet`, `User 1-n Order`, `Order 1-n OrderItem`, `Order 1-n GameKey`,
  `Game n-n Genre` (bảng `GameGenres`).
- Tiền tệ: `decimal(18,2)` cho `Price`, `SalePrice`, `TotalAmount`, `UnitPrice`, `Balance`.
- Chưa chạy migration (đúng yêu cầu).

### D1.2 — Migration & Seeding
- `dotnet ef migrations add InitialCreate -p Main -o Data/Migrations` → 3 file trong `Data/Migrations/`.
- `dotnet ef database update -p Main` → tạo `Pipe_Web_DB` (10 bảng).
- `DbSeeder.SeedAsync()` gọi trong `Program.cs`, idempotent qua `if (await context.Roles.AnyAsync()) return;`.
- Mật khẩu `123456` hash bằng `PasswordHasher<User>`.

### D1.3 — Layout Dark Theme
- Bảng màu: nền `#1b2838`, navbar `#171a21`, chữ `#c7d5e0`, nhấn `#66c0f4`, nút `#5c7e10`.
- Navbar: logo `PIPE WEB`, menu `STORE / TOP CHARTS / THỐNG KÊ`, phải có `Đăng nhập` + `Giỏ hàng`.
- Trang chủ: `HomeController.Index` async đọc 6 game kèm `Genres` → grid 3 cột, giá định dạng VNĐ (`200.000 ₫`).

### D1.4 — Cookie Authentication
- `AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(...)`:
  Login `/Auth/Login` · Logout `/Auth/Logout` · Denied `/Auth/AccessDenied` · 30 ngày · sliding.
- `IPasswordHasher<User>` đăng ký DI, dùng `HashPassword` / `VerifyHashedPassword`.
- Login: `Include(Role)` → verify hash → claims `NameIdentifier` / `Name` / `Role` → `SignInAsync`.
- Register: chặn trùng Username/Email, tạo `Wallet` 0đ, gán Role `Player`, đăng nhập luôn.
- Logout: `SignOutAsync` qua form **POST** + antiforgery.
- Navbar đổi theo trạng thái: `Đăng nhập` ⟷ `tên user` + `Đăng xuất`.

### D1.5 — Trang chi tiết + Giỏ hàng (Session)
- `AddSession()` + `UseSession()` (đặt trước `UseRouting`), `CartService` đăng ký `Scoped`.
- Giỏ lưu ở Session key `PIPE_CART` dạng JSON (`System.Text.Json`), không đụng DB.
- `AddToCart` cộng dồn `Quantity`; đơn giá lấy `SalePrice ?? Price`.
- `HomeController.Detail(id)` → `AsNoTracking().Include(Genres)`, trả `NotFound()` khi thiếu/`IsDeleted`.
- Navbar hiện `Giỏ hàng (N)` nhờ `@inject ICartService`; `TempData` hiển thị thông báo thêm/xóa.

### D1.6 — Checkout + VietQR + Email
- Package: `QRCoder 1.8.1`, `SkiaSharp 4.156.1`, `MailKit 4.18.2`.
- `VietQrHelper.GenerateQrCode()` → `PngByteQRCode`, payload `VIETQR|BankId|STK|ChủTK|SốTiền|NộiDung` (demo).
- `OrderController.Checkout` (`[Authorize]`): tạo `Order` + `OrderItem` → save → `ClearCart()` → QR base64 → `Task.Run` gửi mail.
- `EmailService`: MailKit `SmtpClient`, đọc cấu hình `Smtp` trong `appsettings.json`; nếu `Enabled=false` thì chỉ log warning.
- Trang `CheckoutSuccess` hiển thị mã đơn, tổng tiền, ảnh QR (`data:image/png;base64,...`).

### D1.7 — Hoàn tất thanh toán + QR EMVCo
- `VietQrHelper` viết lại theo **EMVCo TLV**: `00`, `01`, `38` (NAPAS GUID + BIN + STK + `QRIBFTTA`), `53=704`, `54`, `58=VN`, `62`, `63=CRC`.
- CRC16-CCITT-FALSE (poly `0x1021`, init `0xFFFF`) — đã đối chiếu test vector `"123456789"` → `29B1`.
- Gỡ `SkiaSharp` + `SkiaSharp.NativeAssets.Linux.NoDependencies`.
- `SimulatePayment`: check `Status != Pending` → chặn; check ví; `BeginTransactionAsync` → trừ ví → `Completed` → sinh `GameKey` (`Sold`) → commit; lỗi thì rollback.
- Test: player1 500k mua 200k → ví 300k, 1 GameKey; player2 200k mua 400k → báo lỗi, đơn vẫn `Pending`.

### D1.8 — Trang Thư viện (Library)
- `LibraryController.Index` (`[Authorize]`): lấy `GameKey` qua `Order.UserId` + `Status = "Completed"`, group theo `GameId`.
- `Include(Order).ThenInclude(OrderItems)` → một query, lần mua đầu tiên quyết định `PurchasedAt`/`PurchasePrice`.
- View: header "Thư viện của tôi (N game)", trạng thái rỗng, grid `game-card` 3 cột, modal Bootstrap mỗi game + nút Copy (`navigator.clipboard`, fallback `textarea`).
- `SimulatePayment` redirect `/Library/Index`; navbar thêm "THƯ VIỆN" trước "TOP CHARTS" (chỉ khi đăng nhập).
- Test: player1 mua 200k → ví 300k, Order `Completed`, 1 key hiển thị đúng trong modal; player2 → thông báo chưa sở hữu game.

### D1.9 — Ví điện tử (nạp tiền + lịch sử)
- Entity `TopUpRequest` (`Amount decimal(18,2)`, `Status`, `CreatedAt`, `CompletedAt?`), FK `User` **Cascade**, migration `AddTopUpRequest`.
- `WalletController` (`[Authorize]`): `Index` (số dư + 20 giao dịch mới nhất), `CreateTopUp` (validate `10.000–50.000.000`, tạo `Pending` + QR `TOPUP-{Id}`), `SimulateTopUp` (transaction cộng ví → `Completed`), `Payment(id)` (xem lại QR `Pending`, còn lại 404).
- Views: `Wallet/Index` (card gradient số dư, form + 3 nút nhanh, bảng `.transaction-table` badge xanh/vàng) và `Wallet/TopUpQr` (tái dùng `.checkout-card`/`.qr-box`, nhấn mạnh nội dung CK).
- Navbar "VÍ" (`bi-wallet2`) giữa THƯ VIỆN và TOP CHARTS.
- Test: player2 200k nạp 500k → **700.000**, lịch sử `TOPUP-1` Completed; nạp 5.000 → chặn với lỗi "tối thiểu 10.000"; `Payment` của đơn Completed → 404.

### D1.10 — Lịch sử đơn hàng
- `OrderController.History` (`[HttpGet]`): `Orders.Include(OrderItems).ThenInclude(Game)` của user, `CreatedAt desc`; `TotalSpent` chỉ cộng đơn `Completed`.
- `ItemCount` = tổng `Quantity`; view 3 KPI (`col-md-4`), bảng `.transaction-table`, badge xanh/vàng/đỏ, modal chi tiết đặt **ngoài** `<table>`.
- Navbar "ĐƠN HÀNG" (`bi-receipt`) sau VÍ; CSS `.order-kpi*`.
- Test: player1 chưa có đơn → thông báo rỗng; mua 200k + thanh toán → KPI `1 / 200.000 ₫ / 1`, modal đúng "Cyber Racer"; thêm 1 đơn Pending → `2 / 200.000 ₫ / 1`.

### D1.11 — Admin Dashboard + Chart.js
- Area Admin: `DashboardController` `[Area("Admin")]` + `[Authorize(Roles = "Admin")]`; route `{area:exists}/{controller=Dashboard}/{action=Index}/{id?}` đặt **trước** default → `/Admin` và `/Admin/Dashboard` đều vào dashboard.
- KPI: doanh thu (`Completed`), tổng đơn, tổng Player; `GetRevenueData(type=day|month|year)` → JSON `{ labels, data }` 7/12/5 điểm.
- `Chart.js 4.6.1` local (`wwwroot/lib/chartjs/chart.umd.min.js`), line chart + nút Ngày/Tháng/Năm gọi AJAX.
- `_AdminLayout`: sidebar 250px, header logout; navbar chính thêm "ADMIN" (`bi-shield-lock`) chỉ với role Admin.
- Test: admin KPI `1.000.000 ₫ / 5 / 2`, day `sum=100.000`, month `600.000`, year `1.000.000`; player1 → `AccessDenied`; anon → `Login`.
- Lỗi đã sửa: Area thiếu `_ViewImports.cshtml` → tag helper không render (link/logout hỏng).

### D1.12 — Admin CRUD: Quản lý Game & Đơn hàng (DataTables)
- `DataTables 2.3.4` local (`wwwroot/lib/datatables/dataTables.min.js` + `.min.css`), dùng jQuery sẵn có.
- `GameEditViewModel` (Title/Price/SalePrice/Description/Status) + `GameController`: `Index` (kèm `Genres`), `ToggleDelete` (đảo `IsDeleted`), `Edit` GET/POST (whitelist `Approved|Draft`).
- `OrderAdminController`: `Index` (`Include(User)`, `Include(OrderItems)`), `UpdateStatus` chỉ nhận `Pending|Completed|Cancelled`; **chỉ đổi `Status`** (không trừ ví, không sinh key).
- Views: bảng DataTables cho Game/Đơn hàng, form Edit có ảnh bìa; sidebar link thật `/Admin/Game`, `/Admin/OrderAdmin` + active theo controller.
- Test: ẩn game → mất khỏi Store, hiện lại → quay về; giá `200.000 → 250.000` → Store đổi → restore; đơn `Pending → Completed` badge vàng → xanh; status lạ bị từ chối; player1 → `AccessDenied`.
- Lỗi đã sửa: input giá render `value="200000.00"` → thêm `asp-format="{0:0.##}"`.

---

## 3. Lỗi / vướng mắc đã gặp

| # | Vấn đề | Cách xử lý |
|:--:|:---|:---|
| 1 | `dotnet ef database update --no-build` báo *"No migrations were found"* | Build lại project rồi chạy `update` |
| 2 | Máy chưa có LibMan CLI | Tải `bootstrap-icons@1.11.0` thủ công về đúng path trong `libman.json` |
| 3 | `Invoke-WebRequest` lỗi NonInteractive (PowerShell 5.1) | Thêm `-UseBasicParsing` |
| 4 | `$home` là biến read-only của PowerShell | Đổi tên biến thành `$resp` |
| 5 | `CS0246 CartItem` ở `ICartService` (D1.5) | Thêm `using Main.Models;` |
| 6 | MailKit 5.0.0 đổi API `SendAsync` → `CS1503` (D1.6) | Hạ xuống MailKit `4.18.2` |
| 7 | Base64 QR trong HTML bị encode `+` → `&#x2B;` khi test | Không phải lỗi app; test dùng `WebUtility.HtmlDecode` |
| 8 | Script PowerShell tính CRC16 ra sai (`D2F3` thay vì `8665`) | `-shl` trên `[byte]` bị tràn 8-bit → dùng `[int]$b -shl 8` |
| 9 | `Contains(...)` tiếng Việt trong test trả về `False` dù trang hiển thị đúng (D1.9) | Razor HTML-encode ký tự tiếng Việt thành numeric entity (`S&#x1ED1;...`) → assert bằng `WebUtility.HtmlDecode` |
| 10 | Bản ghi nạp tiền đầu tiên có `Id = 0` → mã `TOPUP-0` (D1.9) | `DBCC CHECKIDENT ... RESEED 0` trên bảng chưa từng có dòng khiến dòng đầu = 0; DB thật (seed 1) bắt đầu từ 1, không phải lỗi app |
| 11 | Area Admin render `asp-area/asp-controller/asp-action` thô, link Dashboard + form Logout hỏng (D1.11) | Area thiếu `_ViewImports.cshtml` → thêm file với `@addTagHelper *, Microsoft.AspNetCore.Mvc.TagHelpers` |
| 12 | Ô giá trong `Game/Edit` hiện `200000.00` (D1.12) | `decimal` render theo invariant → thêm `asp-format="{0:0.##}"` cho `Price`/`SalePrice` |

---

## 4. Bước tiếp theo (dự kiến)

- [x] Trang chi tiết game (`HomeController.Detail`)
- [x] Giỏ hàng bằng Session
- [x] Thanh toán: tạo `Order`/`OrderItem` + VietQR + email xác nhận
- [x] QR chuẩn EMVCo/VietQR + CRC16-CCITT (đã verify) + gỡ SkiaSharp
- [x] `SimulatePayment`: trừ `Wallet`, `Order.Status = "Completed"`, sinh `GameKey` (`Sold`) trong transaction
- [x] **D1.8** — Trang thư viện `/Library/Index`: liệt kê `GameKey` đã mua (join `Game`), modal xem/copy key, redirect sau thanh toán
- [x] **D1.9** — Ví điện tử: nạp tiền qua VietQR (`TopUpRequest` + transaction), lịch sử giao dịch, navbar "VÍ"
- [x] **D1.10** — Lịch sử đơn hàng: KPI tổng đơn / tổng chi tiêu / đơn hoàn tất, modal chi tiết từng đơn
- [x] **D1.11** — Admin Dashboard: Area + `[Authorize(Roles="Admin")]`, 3 KPI, biểu đồ doanh thu Chart.js, navbar ADMIN
- [x] **D1.12** — Admin CRUD: Quản lý Game (ẩn/hiện, sửa) + Quản lý Đơn hàng (đổi trạng thái) với DataTables
- [ ] Nút thanh toán lại cho đơn `Pending` ngay từ trang Lịch sử (hiện chỉ xem được chi tiết)
- [ ] Cấu hình SMTP thật (điền Gmail App Password vào `appsettings.json`)

