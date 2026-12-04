# Nhật ký hội thoại — Giai đoạn D2 (Pipe_Web)

> Giai đoạn D1 (D1.1 → D1.12) xem `ConversationLog_D1.md`.

## 1. Bảng tiến độ

| # | Task | Nội dung | File chính | Trạng thái |
|:--:|:--|:---|:---|:--:|
| 1 | **D2.1** | Top Charts (public): bảng xếp hạng game bán chạy bằng Dapper + DataTables | `Models/Dtos/TopChartItemDto.cs`, `Data/Dapper/TopChartRepository.cs`, `Controllers/TopChartsController.cs`, `Views/TopCharts/Index.cshtml`, `Program.cs`, `_Layout.cshtml`, `site.css` | ✅ |
| 2 | **D2.2** | Store nâng cao: tìm kiếm, lọc thể loại, sắp xếp, phân trang Skip/Take | `ViewModels/Store/StoreViewModel.cs`, `Controllers/HomeController.cs`, `Views/Home/Index.cshtml`, `Data/DbSeeder.cs`, `site.css` | ✅ |
| 3 | **D2.3** | Profile cá nhân + đổi mật khẩu, navbar dropdown | `Models/ViewModels/Profile/*`, `Controllers/ProfileController.cs`, `Views/Profile/*`, `Models/Entities/User.cs`, `Data/ApplicationDbContext.cs`, `Data/Migrations/...AddUserProfileFields.cs`, `_Layout.cshtml`, `site.css` | ✅ |
| 4 | **D2.4** | Review/Rating game (chỉ user đã mua), partial sao, HomeController.Detail | `Models/Entities/Review.cs`, `Models/ViewModels/Review/*`, `Controllers/ReviewController.cs`, `Views/Shared/_StarRating.cshtml`, `Views/Home/Detail.cshtml`, `Controllers/HomeController.cs`, `Data/ApplicationDbContext.cs`, `Data/Migrations/...AddReview.cs`, `site.css` | ✅ |

Ký hiệu: ✅ Hoàn thành · 🚧 Đang làm · ⏸️ Tạm dừng · ❌ Lỗi

---

## 2. Tóm tắt theo task

### D2.1 — Top Charts bằng Dapper + DataTables
- NuGet `Dapper 2.1.66`; `TopChartRepository` inject `IConfiguration`, dùng `SqlConnection` + `Query<TopChartItemDto>` với raw SQL và tham số `@Top` (chống injection).
- SQL: `SELECT TOP (@Top)` JOIN `OrderItems` / `Orders` / `Games`, lọc `Status = 'Completed'`, `SUM(Quantity)` và `SUM(Quantity * UnitPrice)`, `GROUP BY` game, sắp xếp số bán giảm dần.
- `TopChartsController.Index` public (không `[Authorize]`) → `/TopCharts`.
- View DataTables 2.3.4: Hạng, Ảnh, Tên, Doanh thu, Số lượng bán, Giá hiện tại, Xem; không sort cột ảnh/thao tác; `data-order` số cho các cột tiền/số lượng.
- Top 1–3: `.topchart-rank.gold/.silver/.bronze` + `bi-trophy-fill`.
- Navbar `TOP CHARTS` → `/TopCharts`; layout chính thêm `Styles` section.
- Test: rỗng → "Chưa có dữ liệu bán hàng"; mua Cyber Racer + Kingdom Builder (600k) → 2 dòng đúng doanh thu `400.000` / `200.000`; search "Cyber" còn 1 dòng; sort doanh thu asc/desc đúng; console 0 error.

### D2.4 — Review / Rating game
- Entity `Review` + migration `AddReview`: unique `(UserId, GameId)`, CHECK `Rating 1-5`, `User` Cascade, `Game` Restrict.
- `ReviewController` `[Authorize]`: `SubmitReview` kiểm tra đã mua (GameKeys + Order Completed) rồi upsert; `DeleteReview` chỉ owner.
- `HomeController.Detail` load Reviews + User, tính AverageRating, HasPurchased/HasReviewed, MyRating/MyContent; truyền qua `ViewBag.ReviewList`.
- Partial `_StarRating.cshtml` (@model double) render sao đầy/nửa/rỗng; Detail hiển thị avg cạnh giá và section đánh giá theo trạng thái (chưa mua / chưa login / đã review).
- Star input dùng radio + CSS row-reverse (không JS); modal Bootstrap xác nhận xóa.
- Test: chưa mua → thông báo cần mua; mua → form; submit 5 sao "Tuyệt vời!" → avg 5.0; player2 (chưa mua) không form nhưng thấy review; POST của player2 bị từ chối; sửa 3 sao → avg 3.0; xóa → empty state; anon → "Đăng nhập để đánh giá".

### D2.3 — Profile cá nhân + Đổi mật khẩu
- `User` thêm `Country?`, `JoinedAt`, `UpdatedAt?`; migration `AddUserProfileFields` (Country nvarchar(100) NULL, JoinedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME(), UpdatedAt datetime2 NULL); DbContext config.
- `ProfileController` `[Authorize]`: `Index` GET/POST (Email format + unique trừ chính user, FullName required, cập nhật Email/FullName/Country/UpdatedAt), `ChangePassword` GET/POST (verify OldPassword, hash mới, UpdatedAt).
- View Index: card readonly (avatar, username, ngày tham gia, ví, email, họ tên, quốc gia) + form chỉnh sửa; ChangePassword: 3 input password + link Quay lại.
- Navbar: dropdown user với Thông tin cá nhân / Đổi mật khẩu / divider / Đăng xuất (form POST).
- Test: anon → Login; player1 xem profile; đổi email `player1_new`; email trùng admin → "Email đã được sử dụng"; sai old password → "Mật khẩu hiện tại không đúng"; new == old → "Mật khẩu mới phải khác"; đổi `123456→654321`, login cũ bị từ chối, login mới OK; restore `123456`.

### D2.2 — Store: tìm kiếm / lọc / sắp xếp / phân trang
- `StoreViewModel`: `Games`, `Genres`, `Keyword`, `GenreId`, `SortBy`, `Page`, `PageSize = 6`, `TotalPages`, `TotalGames`, `HasFilter`.
- `HomeController.Index(keyword, genreId, sortBy, page = 1)`: query `AsNoTracking + Include(Genres)` lọc `!IsDeleted && Status == "Approved"`, thêm `Title.Contains`, `Genres.Any`, `CountAsync` trước khi `Skip/Take`.
- Sort: `newest` (Id desc), `price_asc`, `price_desc`; chuẩn hoá `page` trong `[1, TotalPages]`.
- View: filter bar GET (search / thể loại / sắp xếp / Tìm kiếm / Xóa bộ lọc), dòng "Tìm thấy X game với từ khóa 'Y'", grid 3 cột, phân trang giữ filter bằng `asp-route-*`.
- `DbSeeder`: tách `SeedBaseDataAsync` + `SeedExtraGamesAsync` (idempotent theo Title), thêm 5 game → **11 game / 2 trang**.
- Test: mặc định 6 game + 2 trang; `keyword=Cyber` → 1; `genreId=2` → 5; `price_asc` → Pixel Warrior (100k) đầu; `price_desc` → Kingdom Builder (400k) đầu; trang 2 + link giữ `keyword`, `sortBy`, `genreId`; không khớp → thông báo rỗng.

---

## 3. Lỗi / vướng mắc đã gặp

| # | Vấn đề | Cách xử lý |
|:--:|:---|:---|
| 1 | SQL Server không có `LIMIT` | Dùng `SELECT TOP (@Top)` đúng cú pháp T-SQL, vẫn tham số hoá |
| 2 | Sort theo text "400.000 ₫" sai thứ tự | Thêm `data-order` dạng số nguyên vào `td` cho Doanh thu / Số lượng / Giá |
| 3 | Layout chính chưa render section `Styles` | Thêm `@await RenderSectionAsync("Styles", required: false)` vào `_Layout.cshtml` |
| 4 | `$home` là biến read-only của PowerShell (lặp lại ở D2.2) | Đổi tên biến test thành `$storeRoot` |
| 5 | Assert link phân trang chứa `&amp;` báo `False` | Razor xuất `&amp;` trong HTML; test đã `HtmlDecode` nhưng regex còn so `&amp;` → kiểm tra lại với `&`, link thực tế đúng |
| 6 | Thêm cột mới vào `User` cần migration | Thêm `Country?`, `JoinedAt`, `UpdatedAt?` vào entity + DbContext + migration `AddUserProfileFields` (default `SYSUTCDATETIME()` cho dòng cũ) |
| 7 | Dropdown navbar Bootstrap cần dark theme | Thêm `.site-header .dropdown-menu/.dropdown-item/.dropdown-divider` vào `site.css` |
| 8 | `ApplicationDbContext` thiếu `DbSet<TopUpRequests>` sau edit | Khôi phục `TopUpRequests` DbSet (bị thay thế nhầm bởi `Reviews`) |
| 9 | Unique index / CHECK constraint cho Review | Migration `AddReview`: `IX_Reviews_UserId_GameId` unique + `CK_Reviews_Rating` check constraint |

Không có lỗi build/runtime trong các task này.

---

## 4. Bước tiếp theo (dự kiến)

- [x] **D2.1** — Top Charts public (Dapper + DataTables)
- [x] **D2.2** — Store nâng cao: tìm kiếm, lọc thể loại, sắp xếp, phân trang (11 game / 2 trang)
- [x] **D2.3** — Profile cá nhân + đổi mật khẩu, navbar dropdown
- [x] **D2.4** — Review/Rating game (chỉ user đã mua), sao trung bình, partial _StarRating
- [ ] Trang "THỐNG KÊ" còn link tĩnh trên navbar
- [ ] Nút thanh toán lại cho đơn `Pending` từ trang Lịch sử
- [ ] Cấu hình SMTP thật (điền Gmail App Password vào `appsettings.json`)
- [ ] Ẩn game khỏi Top Charts hoặc xử lý nút "Xem" khi game bị ẩn
