# TỔNG KẾT TIẾN ĐỘ DỰ ÁN PIPE_WEB (FROSTY STORE)

- **Đường dẫn:** `C:\Code_Projects\VS\BTL_LTTQ\Pipe_Web`
- **Cập nhật lần cuối:** 2026-12-02
- **Trạng thái build:** **0 error / 0 warning** (`dotnet build Main/Main.csproj`)
- **Server:** `http://localhost:7270` (`dotnet clean Main/Main.csproj && dotnet run --project Main/Main.csproj`)
- **CSDL:** SQL Server LocalDB `(localdb)\MSSQLLocalDB` → `Pipe_Web_DB` (**16 migration** đã apply; mới nhất `AddGameSaleScheduling → AddCartItems → AddFrostyWallet → AddRewardPoints`)
- **Kiểm tra tổng:** các trang Store, Admin Dashboard, TrackOrder đều 200 và **0 lỗi console**.
- **Luồng thanh toán kép:** hỗ trợ cả **Ví Frosty nội bộ** (trừ số dư, chốt `Completed`, cấp key ngay) lẫn **VietQR ngân hàng** (quét mã → xác nhận thủ công/Admin).

---

## 1. Hạ Tầng Kỹ Thuật & CSDL (Backend & Database)

- **Framework:** ASP.NET Core MVC (`net10.0`), EF Core 10, SQL Server (Pipe_Web_DB).
- **Giao diện:** Tailwind CSS v4 (CLI), **~57.5 KB** (`frosty.css` 57.462 bytes), container **1200px** responsive, dark-theme Noël.
- **Icon:** bộ `SteamIconHelper` **~45 SVG** dùng chung; đã loại bỏ hoàn toàn Lucide CDN và emoji.
- **Dynamic Metadata EF Core:** Cột JSON cho `ScreenshotsJson`, `SystemRequirementsJson`, `CapsuleTagsJson`; Reviews & Events tách bảng quan hệ `Review` / `EventItem` (seed 90 review / 60 event).
- **Identity & Guest Tracking:** Phân tách khách đăng nhập và khách lẻ bằng Cookie session `frosty_guest` (**30 ngày**, `HttpOnly`, `SameSite=Lax`); `Orders` có `GuestToken`, `CustomerEmail`, `PaidAt`.

### 1.1 Cấu trúc dự án

```text
Pipe_Web/
├── docs/FROSTY_STORE_AUDIT.md          # tài liệu này
├── Main/                               # dự án ASP.NET Core MVC chính
│   ├── Areas/Admin/Controllers/        # Dashboard, Game, GenreAdmin, OrderAdmin, SupportAdmin, TopUpAdmin
│   ├── Controllers/                    # Auth, Cart, Home(.cs + .Frosty.cs), Library, Order, ...
│   ├── Data/                           # ApplicationDbContext, DbSeeder, Migrations/, Dapper/
│   ├── Helpers/                        # LanguageHelper, SteamIconHelper, FrostyVietQRHelper, VietQrHelper
│   ├── Models/                         # Entities/, ViewModels/, Enums/, Frosty/
│   ├── Services/                       # Cart, Email, Notification, PDF, Excel, OrderCleanupBackgroundService ...
│   ├── Views/                          # _FrostyLayout + các view Bootstrap gốc
│   └── wwwroot/                        # css/frosty.css, js/{main,carousel,carousels,filter,order-modal,countdown,frosty-actions,reviews}.js
├── src/styles/main.css                 # source Tailwind v4 (@theme)
├── wwwroot/css/frosty.css              # output CLI → copy sang Main/wwwroot/css/
└── Pipe_Web.slnx
```

### 1.2 Migration & dữ liệu hiện tại

| Migration | Nội dung |
|---|---|
| `20261116152615_InitialCreate` | Schema nền tảng (Games, Users, Roles, Orders, OrderItems, GameKeys, Wishlist, Review, ...) |
| `...AddUserProfileFields / AddReview / AddWishlist / AddNotification / AddSupportTicket / AddUserSecurityStamp / AddLoginLockout` | Hồ sơ, đánh giá, yêu thích, thông báo, ticket, bảo mật & khóa đăng nhập |
| `20261125144904_AddFrostyGuestFields` | GuestToken, CustomerEmail, PaidAt |
| `20261125151704_AddFrostyGameMetadata` | IsFrosty, FrostyKey, ScreenshotsJson, SystemRequirementsJson, CapsuleTagsJson, ... |
| `20261125154320_AddFrostyReviewsAndEvents` | Metadata review + entity EventItem |
| `20261128004719_AddGameSaleScheduling` | IsOnSale, SaleStartDate, SaleEndDate — **migration mới nhất thứ 13** |
| `20261128031147_AddCartItems` | Bảng `CartItems` (UserId, GuestToken, GameId, Quantity, AddedAt) — giỏ hàng Frosty lưu CSDL |
| `20261201062908_AddFrostyWallet` | `Users.WalletBalance` (decimal 18,2, default 0) — ví Frosty |
| `20261202125058_AddRewardPoints` | `Users.RewardPoints` (int) — điểm thưởng 100/10.000đ |

| Bảng | Số bản ghi |
|---|---:|
| Games | 41 (trong đó **30 game Frosty**) |
| Users | 10 |
| Orders / OrderItems / GameKeys | 3 / 7 / 6 |
| Reviews / EventItems | 90 / 60 |
| Migrations | **16** |

> Nguồn dữ liệu storefront là **`Pipe_Web_DB`**, không còn mock tĩnh trong C#: `LoadGamesAsync()` dùng `AsNoTracking()`, lọc `IsFrosty && !IsDeleted && Status == "Approved"` rồi map sang `GameModel`.

---

## 2. Luồng Thanh Toán & Nghiệp Vụ Mua Bán (Closed Order Loop)

- **Đặt hàng VietQR:** Sinh QR Quick Link MB Bank kèm mã đơn `FS...` (`FrostyVietQRHelper.GenerateOrderCode()/BuildQrUrl()`), khởi tạo `Order` & `OrderItems` trong `BeginTransactionAsync()`.
- **Xác nhận & Cấp Key tự động:** Endpoint `POST /Home/CheckPayment?orderCode=...` + nút "Tôi đã chuyển khoản", tự động chuyển `PendingPayment → Completed`, ghi `PaidAt`, sinh `GameKey` dạng `FS-XXXX-YYYY` và đưa vào Library.
- **Multi-item Cart Checkout:** `DatHangRequest.GameIds: List<string>` — gửi danh sách `GameIds[]`, tạo **1 Order** + **N OrderItem**, `TotalAmount` = tổng giá hiệu lực.
- **Auto-Cancel BackgroundService:** `OrderCleanupBackgroundService` (`PeriodicTimer` 1 phút) chuyển đơn `PendingPayment` quá 15 phút sang `Cancelled`; đăng ký qua `AddHostedService<>()`.
- **Cart lưu CSDL (Cart Audit):** `CartController.AddAjax/RemoveAjax/UpdateQuantityAjax` dùng EF Core (`AsNoTracking` khi đọc), hỗ trợ user đăng nhập lẫn guest `frosty_guest`; game đã có → tăng số lượng (tối đa 10). `HomeController.Frosty.Cart()` đọc `CartItems` + `Game.EffectivePrice`, `TotalAmount = Σ(EffectivePrice × Quantity)`. `CheckPayment` xóa sạch giỏ sau khi cấp key. Badge header `#cartCount` cũng đọc từ DB. **Session `CartService` cũ đã bị gỡ**: mọi luồng giỏ (Frosty lẫn Bootstrap legacy) dùng chung bảng `CartItems`. E2E: thêm 2 game (429.500₫) → đổi số lượng (592.000₫) → xóa 1 (162.500₫) → checkout 2 game → thanh toán: đơn `Completed`, 2 key trong Library, giỏ về 0, **0 lỗi console**.
- **Ví Frosty (Wallet):** `Users.WalletBalance` (default 0, đồng bộ hai chiều với bảng `Wallets` khi nạp tiền/thanh toán) hiển thị trên header `💰 ...đ` và trong modal đặt hàng. Option "Thanh toán bằng Ví Frosty" trong `DatHang`: kiểm tra đăng nhập + số dư ≥ tổng → trừ tiền, đơn `Completed` + `PaidAt`, cấp GameKey ngay, xóa giỏ, response `WalletPaid=true` → JS redirect `/Home/Profile` **không qua VietQR**. E2E: số dư 1.000.000₫ → mua 162.500₫ → còn 837.500₫ (cả 2 bảng), 1 key, giỏ 0, redirect Profile, 0 lỗi console; trường hợp thiếu số dư trả 400 + thông báo local hóa.
- **Dedicated Admin Area:** area route `{area:exists}/{controller=Dashboard}/{action=Index}/{id?}` + `_AdminLayout.cshtml` riêng: sidebar fixed **240px** dark Steam với 5 mục Dashboard / Đơn hàng / Game & Sale / Duyệt Nạp Ví / Quay lại Store (icon SVG, badges nạp tiền/ticket), top bar có user/chip ADMIN, dropdown ngôn ngữ và đăng xuất; main content `calc(100% - 240px)` không overflow. Dashboard lấy số liệu thật: 6 KPI (doanh thu, 3 trạng thái đơn, **41 game phát hành / 29 game đang Sale**) + Top 5 game. Store header có badge "Trang Admin" (icon key SVG) khi `User.IsInRole("Admin")`. E2E `/Admin`, `/Admin/Game`, chuyển VI↔EN: 0 lỗi console.

### 2.1 Vòng lặp khép kín

```text
Chọn game / Giỏ hàng → [data-open-order] → Modal VietQR → POST /Home/DatHang
  → Order(PendingPayment) + N OrderItem + QR + frosty_guest cookie
  → Quét QR → "Tôi đã chuyển khoản" → POST /Home/CheckPayment
  → Order(Completed) + GameKey(FS-XXXX-YYYY) → Library → /Home/Profile
  → (quá 15 phút chưa trả) → BackgroundService → Cancelled
```

### 2.2 Integrity & snapshot giá

- `OrderItem.UnitPrice` lưu **giá tại thời điểm đặt hàng** (`game.EffectivePrice`) — chặn gian lận khi sale hết hạn; `DatHang` rollback khi `DbUpdateException`.
- Admin có thể đổi trạng thái đơn `FS...` trong Area Admin; Library/Review chỉ công nhận key thuộc đơn `Completed`.

**Kiểm chứng:** đơn thử `FS28082651` chốt `UnitPrice = TotalAmount = 513.500₫` đúng giá sale hiệu lực (đã dọn sau test). Tra cứu `FS25215859` → `Completed`, 662.000₫, 4 key.

---

## 3. Quản Lý Giảm Giá & Hẹn Giờ Sale (Sale Scheduling)

- **Property Tính toán NotMapped:** `IsSaleActive`, `EffectivePrice`, `EffectiveDiscountPercent` tự động áp dụng giá thực tế theo mốc thời gian (`DateTime.Now`).
- **Form Admin Quản lý Sale:** `EditGameDiscount` (GET/POST) + `GameDiscountViewModel` — chỉnh % giảm (**preview giá realtime bằng JS**), bật/tắt `IsOnSale`, chọn `SaleStartDate` / `SaleEndDate` bằng `datetime-local` (Giờ/Ngày/Tháng/Năm). Tự tính `SalePrice = Price × (1 − %/100)`; kiểm tra `End > Start`; danh sách Admin có cột "Giảm giá" + nút "Giảm giá".
- **UI Countdown Timer:** `countdown.js` cập nhật mỗi giây trên `Index.cshtml` và `Detail.cshtml`: **"Ưu đãi kết thúc sau: XX ngày YY giờ ZZ phút"** (VI/EN), đồng bộ với carousel khi chuyển slide. Hết hạn → ẩn badge/giá gạch, hiện giá gốc thuần.

> **Lưu ý múi giờ:** `datetime-local` được hiểu là giờ-local của server (máy hiện tại UTC+7), khớp `DateTime.Now`. Nhập UTC trực tiếp vào DB sẽ lệch 7 giờ. Để trống cả 2 ô = sale chạy vĩnh viễn.

**Kiểm chứng:** hẹn `frostbound` 790.000₫ → 35% = 513.500₫ qua form Admin → trước giờ: 790.000₫; trong khung giờ: 513.500₫ + badge + countdown; sau giờ: về 790.000₫. Đã khôi phục cấu hình demo vĩnh viễn 80% / 158.000₫.

---

## 4. Giao Diện Người Dùng & Trải Nghiệm Steam 1200px (UI/UX Refinement)

- **Special Offers Grid:** Chuẩn **8 card (2 hàng × 4 cột)**.
- **Tabbed Game Lists:** Đầy đủ **10 game/tab** (Popular New Releases, Top Sellers, Christmas Specials) kết hợp dải xem trước **Preview Panel sticky** và thanh cuộn dark-theme `.steam-scroll`.
- **Tra cứu đơn hàng Khách lẻ (`/Home/TrackOrder`):** Không cần đăng nhập, nhập cặp `OrderCode + CustomerEmail` (không phân biệt hoa/thường) → xem trạng thái, tổng tiền, ngày đặt/thanh toán, danh sách game; **Game Key chỉ hiện khi `Completed`**.
- **Admin Dashboard Analytics:** **6 KPI** (doanh thu đơn `Completed`, hoàn tất, hủy, chờ thanh toán, game phát hành, game đang Sale) + bảng **Top 5 game bán chạy** từ `OrderItems` của đơn hoàn tất; giữ biểu đồ doanh thu và xuất Excel/PDF.
- **Gợi ý cá nhân hóa (Recommended For You):** `HomeController.Frosty.GetRecommendedGamesAsync()` lấy game đã mua `Completed` / đã lưu Wishlist (UserId hoặc GuestToken), thống kê tần suất tag từ `CapsuleTagsJson` + `Genres` thành Tag Preference Dictionary, chấm điểm các game Frosty chưa tương tác theo số tag trùng và lấy top 6; người dùng mới fallback theo ưu đãi/spotlight/% giảm. Section 6 card ngay dưới Hero, tag trùng được highlight, nút "MUA NGAY" / "XEM CHI TIẾT". Đã chuyển thành carousel ngang (mũi tên + chấm) kiểu Steam.
- **Discovery carousels (theo tham khảo Steam Store):** "Your Personal Calendar" (5 cột ngày × 2 ảnh), "Because You Played …", "Discovery Queue", "Under 200.000₫" (lọc `EffectivePrice ≤ 200k`) và danh mục 6 ảnh tile. Dùng `carousels.js` cho mũi tên/chấm điều hướng; `no-scrollbar` + scroll-snap feel; icon SVG Steam helper ở tất cả điều khiển.
- **Discovery Queue (Hàng khám phá của bạn):** `GetDiscoveryQueueAsync()` chọn 10 game Frosty chưa mua/chưa lưu, ưu tiên tag tương đồng, lưu danh sách đã xem vào cookie `frosty_discovery_seen` 7 ngày; `discovery.js` duyệt từng game một (Next / Wishlist / Ignore), Ignore lưu `localStorage` và ẩn game khỏi mọi dải gợi ý.
- **Points Shop (Cửa hàng điểm thưởng):** `Users.RewardPoints` cộng 100 điểm / 10.000đ khi đơn hoàn tất (VietQR lẫn ví); `/Home/PointsShop` hiển thị số điểm và 3 item (khung avatar/avatar động/hình nền) đổi bằng điểm, lưu đồ dùng trong `localStorage`.
- **Header trạng thái guest (theo ảnh Steam mặc định):** khi chưa đăng nhập chỉ hiện "Tải Launcher · đăng nhập · Ngôn ngữ ▾" (menu tiếng Việt/English), ẩn avatar/ví/chuông thông báo/badge Admin; nav 4 mục gồm THÔNG TIN, subnav có "Khuyến nghị", nút thẻ quà xanh dương và nút search xanh dương. Khi đăng nhập hiện lại tên user thật, ví, thông báo và badge Admin.

### 4.1 Layout & tương tác

- `_FrostyLayout.cshtml` dùng chung cho `Home/Index`, `Detail`, `Wishlist`, `Cart`, `Profile`, `Support`, `TrackOrder`; các trang gốc dùng `_Layout` Bootstrap.
- Module JS: `main.js` (menu mobile, dropdown, trailer, snowflake), `carousel.js` (hero), `carousels.js` (mũi tên/chấm cho 4 dải discovery), `filter.js` (tab/search/hover preview), `order-modal.js` (fetch `/Home/DatHang`, QR, reset), `frosty-actions.js` (wishlist/cart AJAX + toast), `countdown.js`, `reviews.js` (lọc/sắp xếp/bỏ phiếu đánh giá). Icon dùng `SteamIconHelper` SVG — không còn Lucide/emoji.
- Navigation: link "Tra cứu đơn hàng" ở **subnav desktop, mobile nav và footer**.
- Responsive 375px: bảng System Requirements/Languages cuộn ngang, iframe trailer lazy-load; `asp-append-version="true"` cho CSS/JS.

**Kiểm chứng Dashboard đối chiếu DB:** doanh thu **1.017.500₫**, Completed **2**, Cancelled **1**, Pending **0**, Top 5 đúng thứ tự (Frostbound 2 key/lượt, Icebreaker, Snowfall, Winter Jest, Frosty Arena).

---

## 5. Đa Ngôn Ngữ & Bảo Mật (i18n & Security)

- **Hệ thống i18n (VI/EN):** `AddLocalization()` + `RequestLocalizationOptions` (`vi-VN` mặc định, `en-US`); providers **Cookie → QueryString → Accept-Language**, cookie `.AspNetCore.Culture` hạn **1 năm** (`HttpOnly`, `SameSite=Lax`) ghi qua `POST /Home/SetLanguage` (whitelist 2 culture). Header dùng **dropdown "Ngôn ngữ ▾"** với 2 lựa chọn Tiếng Việt / English — trạng thái guest chỉ hiện `đăng nhập · Ngôn ngữ`, auth hiện thêm tên user/ví/thông báo/badge Admin.
- **Từ khóa & phạm vi:** `Helpers/LanguageHelper.cs` với **275 cặp** Việt/Anh cho nav, section, nút, badge, modal VietQR, toast, countdown, trạng thái đơn, **thông báo lỗi/thành công của `DatHang` / `CheckPayment` / giỏ hàng**. JS nhận chuỗi qua `window.frostyStrings` (serialize an toàn bằng `JsonSerializer`).
- **Anti-CSRF & Data Integrity:** `[ValidateAntiForgeryToken]` cho mọi POST nhạy cảm: `DatHang`, `CheckPayment`, `TrackOrder`, `SendSupportTicket`, `Cart.AddAjax/RemoveAjax/UpdateQuantityAjax`, `EditGameDiscount` và form Admin. Layout Frosty render form token ẩn `#antiforgeryForm`; `frosty-actions.js` và `order-modal.js` gửi header `RequestVerificationToken` cho mọi fetch POST (kể cả guest); form có `@Html.AntiForgeryToken()`. `AsNoTracking()` cho truy vấn đọc; `asp-append-version="true"` tối ưu cache; transaction + rollback cho nghiệp vụ; whitelist culture/chặn redirect ngoài (`LocalRedirect`).

**Kiểm chứng i18n:** không có `Accept-Language` → VI (`Cửa hàng`, `Ưu đãi đặc biệt`); `?culture=en-US` → EN (`Store`, `Special Offers`, `BUY NOW`); sau POST `SetLanguage?culture=vi-VN` → VI kèm toast `Đã thêm vào giỏ hàng.`. Tất cả 0 lỗi console.

---

## Phạm vi ngoài Lab

- Chưa tích hợp webhook/IPN ngân hàng thật và đối soát giao dịch tự động; xác nhận thanh toán hiện do người dùng bấm nút "Tôi đã chuyển khoản" hoặc Admin duyệt.
- Nội dung dữ liệu (mô tả game, review, tin tức) vẫn lưu tiếng Việt trong DB; i18n mới chỉ áp dụng cho **UI chrome / label / toast / modal**.
