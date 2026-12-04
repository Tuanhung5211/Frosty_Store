# Nhật ký hội thoại — Giai đoạn D3 (Pipe_Web)

> D1: `ConversationLog_D1.md` · D2: `ConversationLog_D2.md`

## 1. Bảng tiến độ

| # | Task | Nội dung | File | Trạng thái |
|:--:|:--|:---|:---|:--:|
| 1 | **D3.1** | Tổng kết dự án: ERD, Architecture, SQL script, báo cáo tổng kết | `docs/ERD.md`, `docs/Architecture.md`, `docs/Pipe_Web_DB.sql`, `docs/BAO_CAO_TONG_KET.md`, log D3 | ✅ |
| 2 | **D3.1b** | Bổ sung FluentValidation cho Register & TopUp | `Main/Validators/*`, `Program.cs`, `AuthController.cs`, `WalletController.cs`, docs D3 | ✅ |
| 3 | **D3.2** | Kịch bản quay video demo 5–7 phút (6 phần + checklist + voice-over) | `docs/VIDEO_SCRIPT.md`, log D3 | ✅ |
| 4 | **D3.3** | Đóng gói dự án: README gốc + .gitignore + kiểm tra build/tài liệu | `README.md`, `.gitignore`, log D3 | ✅ |

---

## 2. Tóm tắt theo task

### D3.1 — Bộ tài liệu báo cáo cuối cùng
- `ERD.md`: Mermaid `erDiagram` — 11 bảng (Role, User, Wallet, TopUpRequest, Genre, Game, GameGenres, Order, OrderItem, GameKey, Review) với PK/FK/UK, CHECK `Rating 1..5`, unique `(UserId, GameId)`; kèm bảng OnDelete.
- `Architecture.md`: Mermaid `flowchart TD` — 6 subgraph (UI Razor, Controllers, Services, EF Core Data, SQL Server LocalDB, External). Có bảng luồng mua game / nạp tiền / review / Top Charts / Admin.
- `Pipe_Web_DB.sql`: sinh bằng `dotnet ef migrations script -p Main -o docs/Pipe_Web_DB.sql` — 6.662 bytes / 195 dòng, chứa CREATE TABLE.
- `BAO_CAO_TONG_KET.md`: 8 mục — giới thiệu, công nghệ, 14 chức năng (Public 4 / Player 6 / Admin 4), kiến trúc (link Architecture), DB (link ERD + 11 bảng), 8 điểm nổi bật, hướng dẫn chạy + 3 tài khoản test, hạn chế & hướng phát triển.

### D3.1b — FluentValidation
- Cài `FluentValidation` + `FluentValidation.DependencyInjectionExtensions` **12.2.0**.
- `RegisterRequestValidator`: username (3–50, `^[a-zA-Z0-9_]+$`), email, password (≥6 + chữ + số), confirm equal, fullName ≤100.
- `TopUpValidator`: `AbstractValidator<decimal>`, `InclusiveBetween(10000, 50000000)`.
- DI: `AddValidatorsFromAssemblyContaining<RegisterRequestValidator>()`; áp dụng trong `AuthController.Register` (copy lỗi vào `ModelState`) và `WalletController.CreateTopUp` (lỗi vào `TempData`).
- Test: `abc!` / `abcdef` bị từ chối; đăng ký hợp lệ OK; nạp 9.999 / 50.000.001 bị từ chối; 10.000 / 50.000.000 hợp lệ.
- Báo cáo + Architecture đã cập nhật để ghi nhận FluentValidation.

### D3.2 — Kịch bản video demo
- `docs/VIDEO_SCRIPT.md`: 6 mốc (0:00–7:00) gồm slide+VS, Public, Player, Review+Profile, Admin, tổng kết; mỗi mốc có cảnh, thao tác, lời thoại, kỹ thuật nhấn mạnh.
- Checklist chuẩn bị quay (reset DB, 3 tab, OBS/ScreenPal, Focus Assist, zoom, mic, QR thật) + lệnh SQL reset + voice-over liên tục 18 đoạn.
- Lưu ý: đổi lại mật khẩu player1 về `123456` sau khi quay; chuẩn bị đơn Pending cho phần Admin.

### D3.3 — Đóng gói dự án
- `README.md` ở gốc: mô tả, bảng công nghệ, yêu cầu (.NET 10 SDK / LocalDB / VS 2022+), lệnh chạy, 3 tài khoản test, 14 chức năng, cây thư mục, link tài liệu, lệnh build.
- `.gitignore`: loại `.vs`, `bin`, `obj`, file user/log/DB local.
- Kiểm tra: build `0 error / 0 warning`; `docs/` có đủ 14 file báo cáo/log/script.

---

## 3. Lỗi / vướng mắc

Không có lỗi code/build. Lúc test ban đầu, POST `/Auth/Register` trả 400 do script PowerShell
không dùng `WebRequestSession` (thiếu cookie antiforgery) — đã sửa test, không phải lỗi app.

---

## 4. Trạng thái toàn dự án

- [x] D1.1 → D1.12: Entity/DB, Auth, Store/Cart, Checkout/VietQR/Email, Wallet, Library, Order History, Admin Dashboard, Admin CRUD
- [x] D2.1 → D2.4: Top Charts (Dapper), Store nâng cao, Profile/ChangePassword, Review/Rating
- [x] D3.1: Tài liệu tổng kết (ERD, Architecture, SQL script, báo cáo)
- [x] D3.1b: FluentValidation 12.2.0 cho form Đăng ký & Nạp tiền
- [x] D3.2: Kịch bản quay video demo (docs/VIDEO_SCRIPT.md)
- [x] D3.3: Đóng gói dự án (README.md + .gitignore), sẵn sàng nộp bài
