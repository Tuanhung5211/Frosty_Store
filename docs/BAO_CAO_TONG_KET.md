# BÁO CÁO TỔNG KẾT ĐỒ ÁN — PIPE WEB

> Game Store ASP.NET Core MVC · Giai đoạn D1 + D2 (16 task) · Cập nhật: 17/11/2026

---

## 1. Giới thiệu dự án

**PIPE WEB** là cửa hàng bán game trực tuyến mô phỏng mô hình Steam, được xây dựng bằng ASP.NET Core MVC với mục tiêu thể hiện đầy đủ các kiến thức môn học: Entity Framework Core Code First, LINQ, phân quyền, Session, thanh toán mô phỏng, Dapper, và các thư viện front-end hiện đại.

**Phạm vi:**
- **Player**: duyệt cửa hàng, tìm kiếm/lọc/sắp xếp/phân trang, mua game bằng ví, nạp tiền qua VietQR, quản lý thư viện key, lịch sử đơn hàng, profile, đổi mật khẩu, đánh giá game, xem Top Charts.
- **Admin Mini**: Area riêng biệt, phân quyền theo Role, dashboard doanh thu Chart.js, quản lý game (ẩn/hiện, sửa) và quản lý đơn hàng (đổi trạng thái).

**Không thuộc phạm vi**: cổng thanh toán thật, role Publisher, đăng game mới từ Admin, CI/CD.

---

## 2. Công nghệ sử dụng

| Thành phần | Công nghệ / Phiên bản | Mục đích |
|---|---|---|
| Framework | ASP.NET Core MVC 10 (.NET 10) | Kiến trúc MVC, routing, DI, Cookie Auth |
| ORM | EF Core 10.0.12 (Code First, Fluent API) | 11 entity, 4 migrations, seeding |
| CSDL | SQL Server LocalDB — `Pipe_Web_DB` | Lưu trữ toàn bộ dữ liệu |
| Xác thực | Cookie Authentication + `IPasswordHasher<User>` (ASP.NET Identity) | Đăng nhập, phân quyền Admin/Player |
| QR thanh toán | QRCoder 1.8.1 + EMVCo TLV + CRC16-CCITT | Sinh mã VietQR quét được bằng app ngân hàng |
| Email | MailKit 4.18.2 | Gửi email xác nhận đơn hàng (cấu hình được bật/tắt) |
| Truy vấn tối ưu | Dapper 2.1.66 | Top Charts — raw SQL `SELECT TOP (@Top)`, JOIN/GROUP BY |
| Xuất báo cáo | ClosedXML 0.105.1, QuestPDF 2026.9.2 | File `.xlsx` và `.pdf` từ Dashboard Admin |
| Biểu đồ | Chart.js 4.6.1 (local) | Doanh thu Ngày / Tháng / Năm |
| Bảng dữ liệu | DataTables 2.3.4 (local) | Admin Game/Order, Top Charts |
| Giao diện | Bootstrap 5 dark theme + Bootstrap Icons | Layout Store và Admin |
| Validation | Data Annotations + **FluentValidation 12.2.0** + kiểm tra nghiệp vụ | FluentValidation cho Register & TopUp; unique index/CHECK ở DB; chống trùng review |

---

## 3. Danh sách 14 chức năng

### 3.1. Public (4)

| # | Chức năng | Task |
|:--:|---|---|
| 1 | Trang chủ / Store: tìm kiếm, lọc thể loại, sắp xếp giá, phân trang `Skip/Take` | D2.2 |
| 2 | Chi tiết game + sao trung bình + đánh giá (xem danh sách) | D2.4 |
| 3 | Top Charts: bảng xếp hạng game bán chạy (Dapper + DataTables) | D2.1 |
| 4 | Đăng ký / Đăng nhập / Đăng xuất / AccessDenied | D1.4 |

### 3.2. Player (6)

| # | Chức năng | Task |
|:--:|---|---|
| 5 | Giỏ hàng bằng Session (thêm/xóa/cập nhật) | D1.5 |
| 6 | Thanh toán: tạo Order/OrderItem, VietQR, email xác nhận, `SimulatePayment` | D1.6–D1.7 |
| 7 | Thư viện `GameKey` (xem/copy key) | D1.8 |
| 8 | Ví điện tử: nạp tiền VietQR, lịch sử giao dịch, trừ tiền khi mua | D1.9 |
| 9 | Lịch sử đơn hàng: KPI + bảng + modal chi tiết | D1.10 |
| 10 | Profile cá nhân + đổi mật khẩu + navbar dropdown | D2.3 |

### 3.3. Admin (4)

| # | Chức năng | Task |
|:--:|---|---|
| 11 | Area Admin + phân quyền `[Authorize(Roles = "Admin")]` + route area | D1.11 |
| 12 | Dashboard: 3 KPI + biểu đồ doanh thu Chart.js (Ngày/Tháng/Năm) | D1.11 |
| 13 | Quản lý Game: DataTables, ẩn/hiện (xóa mềm), sửa giá/status | D1.12 |
| 14 | Quản lý Đơn hàng: DataTables, đổi trạng thái Pending/Completed/Cancelled | D1.12 |

> Bổ sung: gửi/ sửa / xóa review có kiểm tra quyền "đã mua game" (D2.4).

---

## 4. Kiến trúc hệ thống

Xem chi tiết: [`Architecture.md`](Architecture.md) — sơ đồ Mermaid `flowchart TD` mô tả UI → Controller → Services/Data → SQL Server LocalDB cùng các hệ thống bên ngoài (SMTP Gmail, app ngân hàng VietQR).

**Tóm tắt 5 lớp:**
1. **UI**: Razor `.cshtml` + Bootstrap 5 dark, Chart.js, DataTables.
2. **Controller**: 9 controller Player/Public + 3 controller trong Area Admin.
3. **Service**: `CartService` (Session), `EmailService` (MailKit), `VietQrHelper` (EMVCo), `TopChartRepository` (Dapper), `PasswordHasher<User>`.
4. **Data**: `ApplicationDbContext` (EF Core), `DbSeeder`, 4 migrations.
5. **DB/External**: SQL Server LocalDB; SMTP Gmail, app ngân hàng VietQR.

---

## 5. Thiết kế Database

Xem chi tiết: [`ERD.md`](ERD.md) — sơ đồ Mermaid `erDiagram` với PK/FK, 1-1, 1-N, N-N.

| # | Bảng | Vai trò | Quan hệ chính |
|:--:|---|---|---|
| 1 | `Roles` | Admin / Player | 1-N → `Users` |
| 2 | `Users` | Tài khoản, profile, `JoinedAt` | N-1 `Roles`, 1-1 `Wallets`, 1-N `Orders`/`TopUpRequests`/`Reviews` |
| 3 | `Wallets` | Số dư (decimal 18,2) | 1-1 với `Users` (Cascade) |
| 4 | `TopUpRequests` | Yêu cầu nạp tiền + trạng thái | N-1 `Users` |
| 5 | `Genres` | Thể loại | N-N `Games` qua `GameGenres` |
| 6 | `Games` | Sản phẩm, giá, xóa mềm, PublisherId scalar | N-N `Genres`, 1-N `OrderItems`/`GameKeys`/`Reviews` |
| 7 | `GameGenres` | Bảng trung gian N-N, PK composite | FK → `Games`, `Genres` |
| 8 | `Orders` | Đơn hàng, tổng tiền, trạng thái | N-1 `Users`, 1-N `OrderItems`/`GameKeys` |
| 9 | `OrderItems` | Chi tiết đơn (GameId, Quantity, UnitPrice) | N-1 `Orders`, `Games` |
| 10 | `GameKeys` | Key game cấp sau thanh toán (`Sold`) | N-1 `Games`, `Orders` (nullable, SetNull) |
| 11 | `Reviews` | Đánh giá 1–5 sao, nhận xét | N-1 `Users`/`Games`, **unique (UserId, GameId)**, CHECK rating 1–5 |

Script SQL đầy đủ: [`Pipe_Web_DB.sql`](Pipe_Web_DB.sql).

---

## 6. Các điểm nổi bật

1. **VietQR chuẩn EMVCo**: tựbuild TLV + CRC16-CCITT (đã verify CRC `8665` / payload `29B1`), mã QR quét được bằng app ngân hàng thật; `BankId = 970436`.
2. **Thanh toán có transaction**: `SimulatePayment` trừ ví, đổi `Order.Status = "Completed"` và sinh `GameKey` trong một transaction; `SimulateTopUp` cộng tiền và ghi `CompletedAt`.
3. **Biểu đồ doanh thu Chart.js**: API `GetRevenueData(type=day|month|year)` trả JSON 7/12/5 điểm, chuyển đổi bằng AJAX.
4. **Top Charts với Dapper**: raw SQL JOIN `Games`/`OrderItems`/`Orders`, `SUM(Quantity)`, `TOP (@Top)` — tách biệt hoàn toàn EF Core.
5. **Phân quyền Cookie Auth**: claim `NameIdentifier`/`Name`/`Role`; Area Admin riêng, `[Authorize(Roles = "Admin")]`; Player bị chặn tới `/Auth/AccessDenied`.
6. **Validation nhiều lớp**: **FluentValidation 12.2.0** (Register: username/email/mật khẩu mạnh; TopUp: 10.000–50.000.000) kết hợp Data Annotations, unique index DB, CHECK constraint và kiểm tra nghiệp vụ (số dư, đã mua mới review, trùng email, rating 1–5).
8. **Xuất báo cáo Excel/PDF**: `ClosedXML` tạo `.xlsx` và `QuestPDF` (Community) tạo `.pdf`, đều có tiêu đề, khoảng thời gian, tổng doanh thu, bảng đơn và dòng TỔNG CỘNG — phục vụ báo cáo kế toán.
8. **Seeding idempotent**: `DbSeeder` kiểm tra theo dữ liệu, chạy lại không nhân đôi; 11 game mẫu, 3 tài khoản, 3 thể loại.
9. **Giao diện dark theme nhất quán**: layout Player và Admin, CSS dùng chung biến màu, DataTables/Chart.js lưu local (không phụ thuộc CDN lúc chạy).

---

## 7. Hướng dẫn chạy

### Yêu cầu
- .NET SDK 10.x
- SQL Server LocalDB (`(localdb)\mssqllocaldb`)
- Tùy chọn: Gmail App Password nếu muốn gửi email thật (`Smtp:Enabled = true` trong `appsettings.json`)

### Các lệnh

```powershell
# 1. Restore + build
dotnet build Main/Main.csproj

# 2. Áp dụng migration (tạo DB nếu chưa có)
dotnet ef database update -p Main

# 3. Chạy ứng dụng
dotnet run --project Main
```

Truy cập: `http://localhost:5000` (hoặc cổng trong `Properties/launchSettings.json`).

### Tài khoản test

| Username | Email | Mật khẩu | Role | Ví |
|---|---|---|---|---|
| `admin` | admin@pipe.com | `123456` | Admin | 0 ₫ |
| `player1` | player1@pipe.com | `123456` | Player | 500.000 ₫ |
| `player2` | player2@pipe.com | `123456` | Player | 200.000 ₫ |

### Luồng demo gợi ý (quay video)
1. **Public**: `/` → tìm "Cyber" → lọc "Nhập vai" → sort giá tăng → trang 2 → `/TopCharts` → `/Home/Detail/1` (xem review).
2. **Player**: đăng nhập `player1` → mua 2 game → VietQR → "Giả lập thanh toán" → `/Library` copy key → `/Wallet` nạp tiền → `/Order/History` → `/Profile` đổi thông tin/mật khẩu → gửi review 5 sao.
3. **Admin**: đăng nhập `admin` → `/Admin` dashboard (bấm Ngày/Tháng/Năm) → `/Admin/Game` ẩn/sửa game → `/Admin/OrderAdmin` đổi trạng thái đơn.

---

## 8. Hạn chế & Hướng phát triển

**Hạn chế hiện tại**
- Chưa có entity **Publisher** (`Game.PublisherId` chỉ là scalar, chưa có FK/CRUD riêng).
- Thanh toán là **giả lập** (`SimulatePayment` / `SimulateTopUp`), chưa tích hợp VNPay / MoMo / PayPal.
- SMTP mặc định `Enabled = false`; cần điền Gmail App Password để gửi email thật.
- Chưa có **CI/CD**, chưa deploy; chạy LocalDB nên chỉ phù hợp máy dev.
- Admin chưa có chức năng thêm game / quản lý Genre / duyệt TopUpRequest.
- Game bị ẩn (`IsDeleted = true`) vẫn có thể xuất hiện trong lịch sử bán/Top Charts; nút "Xem" của bản ghi đó có thể trả 404.

**Hướng phát triển**
- Thêm `Publisher` + CRUD Publisher và gắn FK thực cho `Game`.
- Tích hợp cổng thanh toán thật + webhook xác nhận, thay thế simulate.
- Nâng cấp validation lên FluentValidation; thêm unit test / integration test.
- Đổi LocalDB sang SQL Server Azure, thêm GitHub Actions CI/CD.
- Thêm cache (Redis) cho Top Charts và dashboard, signalR thông báo đơn hàng.

---

## 9. Xử lý tranh chấp (Concurrency)

Sau đợt audit D6.0 (phát hiện 3 lỗi Critical ở luồng tiền), dự án đã áp dụng pattern **Optimistic Concurrency** thay vì khóa DB cứng:

- Thanh toán (`SimulatePayment`) / Nạp tiền (`SimulateTopUp`) / Duyệt TopUp (`Approve`, `Reject`) đều dùng **Conditional UPDATE**:

```csharp
var rowsAffected = await _context.Orders
    .Where(o => o.Id == id && o.Status == "Pending")
    .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, "Completed"));

if (rowsAffected == 0) { /* báo "Đơn đã được xử lý" */ }
```

- Câu lệnh UPDATE chạy **bên trong transaction**; chỉ một request đầu tiên thỏa điều kiện `Status = 'Pending'` được cập nhật. Request đồng thời còn lại nhận `rowsAffected = 0` → rollback và báo lỗi *"Đơn đã được xử lý"* / *"Giao dịch đã được xử lý"*.
- Ví chỉ được trừ/cộng **sau khi** `rowsAffected == 1`, nên không có tình trạng double-spend hay cộng tiền 2 lần.
- **Không dùng `UPDLOCK`/lock DB** — đây là optimistic concurrency dựa trên điều kiện trạng thái.
- Notification được **tách ra ngoài transaction**: nếu gửi thông báo thất bại, giao dịch đã commit không bị rollback (chỉ ghi log lỗi).
- **SecurityStamp**: mỗi User có một `SecurityStamp`; khi đổi mật khẩu, giá trị này được rotate, cookie cũ chứa stamp cũ bị middleware so khớp và tự động `SignOut` → mọi phiên đăng nhập cũ bị vô hiệu hóa.

> Kết quả kiểm thử: 2 request thanh toán/nạp tiền/duyệt đồng thời → ví thay đổi đúng **1 lần**, `GameKeys = 1`, mỗi luồng có đúng **1 notification**.

---

## 10. Hạn chế đã biết (sau D6.1)

Các issue **Medium/Low** từ audit D6.0 được ghi nhận là hạn chế, **không sửa** để giữ ổn định trước bảo vệ:

| Hạn chế | Tác động |
|---|---|
| Game bị ẩn (`IsDeleted`) vẫn hiện trong Wishlist & Top Charts | Nút "Xem" có thể trả 404 |
| Dashboard `BuildRevenueAsync` group bằng LINQ trên RAM | Dữ liệu lớn sẽ chậm; nên `GROUP BY` trong SQL |
| Thiếu index trên `Orders(Status, CreatedAt)`, `GameKeys(OrderId)`, `OrderItems(GameId)` | Query chậm khi nhiều dữ liệu |
| Cookie chưa đặt `SecurePolicy = Always` | Chỉ phù hợp dev/localhost |
| Upload ảnh chỉ validate extension theo tên file | Chưa kiểm tra magic bytes/content-type |
| Một vài `catch (Exception)` chưa log (TopUpAdmin) | Khó debug khi lỗi |
| Chưa có custom 404 page | Trang lỗi dùng mặc định framework |
| Hiện thị `CreatedAt` theo UTC, chưa đổi sang UTC+7 | Giờ hiển thị lệch 7h so với VN |

Nguyên nhân không sửa: nằm ngoài phạm vi ưu tiên D6.1 (chỉ fix 3 Critical + 5 High); có thể bổ sung ở giai đoạn maintenance.

