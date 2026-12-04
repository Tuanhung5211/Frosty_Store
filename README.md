# PIPE WEB — Game Store

PIPE WEB là cửa hàng bán game trực tuyến mô phỏng mô hình Steam, xây dựng bằng ASP.NET Core MVC với đầy đủ luồng Player (mua game, ví, thư viện key, đánh giá) và khu vực Admin (dashboard doanh thu, quản lý game và đơn hàng). Đồ án môn **Lập trình Web .NET**.

---

## Công nghệ sử dụng

| Thành phần | Công nghệ |
|---|---|
| Framework | ASP.NET Core MVC 10 (.NET 10) |
| ORM | EF Core 10 — Code First, Fluent API |
| Cơ sở dữ liệu | SQL Server LocalDB (`Pipe_Web_DB`) |
| Xác thực / Phân quyền | Cookie Authentication + `IPasswordHasher<User>`, Area Admin theo Role |
| Validation | Data Annotations + FluentValidation 12.2.0 |
| QR thanh toán | QRCoder 1.8.1 — VietQR chuẩn EMVCo + CRC16-CCITT |
| Email | MailKit 4.18.2 |
| Truy vấn tối ưu | Dapper 2.1.66 (trang Top Charts) |
| Giao diện | Bootstrap 5 dark theme, Bootstrap Icons |
| Biểu đồ / Bảng | Chart.js 4.6.1, DataTables 2.3.4 (lưu local) |

---

## Yêu cầu hệ thống

- **.NET SDK 10.x**
- **SQL Server LocalDB** (`(localdb)\mssqllocaldb`) — đi kèm Visual Studio / SQL Server Express LocalDB
- **Visual Studio 2022+** (hoặc VS Code + .NET CLI)
- *(Tùy chọn)* Gmail App Password nếu muốn bật gửi email thật

---

## Hướng dẫn chạy

```bash
git clone <repo>
cd Pipe_Web
dotnet ef database update -p Main
dotnet run --project Main
```

Sau đó mở trình duyệt tại địa chỉ in ra trên console (mặc định `http://localhost:5000` hoặc cổng trong `Main/Properties/launchSettings.json`).

> Database và dữ liệu mẫu được tạo tự động qua EF Core migrations + `DbSeeder` (chạy idempotent lúc khởi động ứng dụng).

### Tài khoản test

| Username | Email | Mật khẩu | Role | Ví |
|---|---|---|---|---|
| `admin` | admin@pipe.com | `123456` | Admin | 0 ₫ |
| `player1` | player1@pipe.com | `123456` | Player | 500.000 ₫ |
| `player2` | player2@pipe.com | `123456` | Player | 200.000 ₫ |

---

## Chức năng chính

| Nhóm | Chức năng |
|---|---|
| **Public (4)** | Store (tìm kiếm / lọc thể loại / sắp xếp / phân trang), Chi tiết game + review, Top Charts (Dapper), Đăng ký & đăng nhập |
| **Player (6)** | Giỏ hàng Session, Thanh toán VietQR + email, Thư viện GameKey, Ví & nạp tiền, Lịch sử đơn hàng, Profile & đổi mật khẩu |
| **Admin (4)** | Area + phân quyền, Dashboard Chart.js, Quản lý Game, Quản lý Đơn hàng |

---

## Cấu trúc thư mục

```text
Pipe_Web/
├── Main/                       # ASP.NET Core MVC project
│   ├── Areas/Admin/            # Khu vực quản trị (Controllers, Views, Layout)
│   ├── Controllers/            # Home, Auth, Cart, Order, Wallet, Library, Profile, Review, TopCharts
│   ├── Data/                   # ApplicationDbContext, DbSeeder, Migrations, Dapper/
│   ├── Helpers/                # VietQrHelper (EMVCo + CRC16)
│   ├── Models/Entities/        # 11 entity
│   ├── Models/ViewModels/      # ViewModel theo tính năng
│   ├── Services/               # CartService, EmailService
│   ├── Validators/             # FluentValidation validators
│   ├── Views/                  # Razor .cshtml
│   └── wwwroot/                # CSS, images, lib (bootstrap, chart.js, datatables)
├── docs/                       # Báo cáo, ERD, Architecture, SQL script, kịch bản demo, log
├── Pipe_Web.slnx               # Solution
└── README.md
```

---

## Tài liệu

| Tài liệu | Nội dung |
|---|---|
| [BAO_CAO_TONG_KET.md](docs/BAO_CAO_TONG_KET.md) | Báo cáo tổng kết dự án |
| [ERD.md](docs/ERD.md) | Sơ đồ thực thể-quan hệ (Mermaid) |
| [Architecture.md](docs/Architecture.md) | Kiến trúc hệ thống (Mermaid) |
| [Pipe_Web_DB.sql](docs/Pipe_Web_DB.sql) | Script SQL tạo schema |
| [VIDEO_SCRIPT.md](docs/VIDEO_SCRIPT.md) | Kịch bản quay video demo 7 phút |
| [ConversationLog_D1.md](docs/ConversationLog_D1.md) · [D2](docs/ConversationLog_D2.md) · [D3](docs/ConversationLog_D3.md) | Nhật ký triển khai theo task |

---

## Build

```bash
dotnet build Main/Main.csproj
```

Kết quả kỳ vọng: **0 warning, 0 error**.
