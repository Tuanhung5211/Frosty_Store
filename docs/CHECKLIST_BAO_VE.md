# Checklist bảo vệ đồ án PIPE WEB

> Dùng khi chuẩn bị nộp bài và trình bày trước hội đồng. Cập nhật sau D6.1 (đã fix 3 Critical + 5 High).

## 1. Hồ sơ cần nộp

| File | Nội dung | Trạng thái |
|---|---|---|
| `README.md` | Giới thiệu, công nghệ, hướng dẫn chạy, tài khoản test | ✅ |
| `docs/BAO_CAO_TONG_KET.md` | Báo cáo tổng kết + mục 9 (Concurrency) + mục 10 (Hạn chế) | ✅ |
| `docs/ERD.md` | Sơ đồ ERD Mermaid — 11 bảng (có `SecurityStamp`, `Wishlists`, `Notifications`, `SupportTickets`) | ✅ |
| `docs/Architecture.md` | Sơ đồ kiến trúc Mermaid | ✅ |
| `docs/Pipe_Web_DB.sql` | Script SQL đầy đủ (đã sinh lại sau D6.1, gồm `AddUserSecurityStamp`) | ✅ |
| `docs/VIDEO_SCRIPT.md` | Kịch bản 7 phút + phụ lục demo concurrency & revoke session | ✅ |
| `docs/AgentResults_D1..D6.txt` | Nhật ký triển khai theo task | ✅ |
| `docs/ConversationLog_D1..D6.md` | Nhật ký hội thoại / tiến độ | ✅ |

## 2. Kiểm tra kỹ thuật trước khi quay

- [ ] `dotnet build Main/Main.csproj` → **0 error / 0 warning**
- [ ] `dotnet ef database update -p Main` chạy sạch (DB trống hoặc đã seed)
- [ ] DB sạch: `Orders / GameKeys / OrderItems / Notifications / TopUpRequests / Reviews / Wishlists / SupportTickets = 0`
- [ ] Ví: `admin = 0`, `player1 = 500.000`, `player2 = 200.000`
- [ ] 11 game, 3 thể loại, 3 user (mật khẩu `123456`)
- [ ] Tất cả tài khoản test đăng nhập được: `admin`, `player1`, `player2`
- [ ] `SecurityStamp` của 3 user không NULL (kiểm tra bằng SQL nếu cần)

## 3. Luồng demo chính (7 phút)

- [ ] **0:00–0:45** Slide + VS: solution, Areas/Admin, Controllers, Entities, Data/Migrations, Validators
- [ ] **0:45–2:00** Public: Store search/lọc/sort/phân trang → Top Charts (Dapper) → Detail (chưa login)
- [ ] **2:00–4:00** Player: login → mua game → VietQR → Library copy key → Wallet nạp tiền → History
- [ ] **4:00–5:00** Review 5 sao → Profile đổi thông tin + đổi mật khẩu (nhớ đổi lại `123456`)
- [ ] **5:00–6:30** Admin: Dashboard KPI + Chart.js → quản lý Game → duyệt TopUp → quản lý đơn → CRUD thể loại → Support
- [ ] **6:30–7:00** Slide tổng kết: 14 chức năng (4/6/4), góc độ kinh tế, kỹ thuật nổi bật

## 4. Phân cảnh "ăn điểm" (chọn 1 nếu có thời gian)

- [ ] **Chống double-spend**: 2 tab bấm thanh toán cùng lúc → ví chỉ trừ 1 lần, 1 key
- [ ] **Thu hồi session**: đổi mật khẩu ở tab A → tab B tự động về trang Login
- [ ] **Phân quyền**: player1 gõ `/Admin` → AccessDenied
- [ ] **VietQR thật**: quét mã bằng app ngân hàng (BIN 970436) — nếu chuẩn bị được

## 5. Câu trả lời nhanh cho câu hỏi thường gặp

| Câu hỏi | Trả lời ngắn |
|---|---|
| Sao dùng Dapper mà không dùng EF hết? | Top Charts là query đọc thuần, tách riêng để tối ưu và đúng yêu cầu môn; vẫn dùng chung connection string |
| Chống mua trùng / trừ ví 2 lần thế nào? | Conditional UPDATE `WHERE Status='Pending'` + `rowsAffected` trong transaction (optimistic concurrency) |
| Đổi mật khẩu có bị lộ cookie cũ không? | Không: xoay `SecurityStamp`, middleware so DB mỗi request, cookie cũ tự SignOut |
| Game ẩn có còn bán không? | Không: Checkout re-validate `!IsDeleted && Status='Approved'`; Store/Detail cũng lọc |
| Admin đổi Completed→Pending được không? | Không (Đã chặn sau audit) |
| Còn hạn chế gì? | Xem mục 10 của `BAO_CAO_TONG_KET.md` (Medium/Low, không ảnh hưởng demo) |

## 6. Sau khi quay

- [ ] Đổi mật khẩu `player1` về `123456` nếu trong video có đổi sang `654321`
- [ ] Restore email/fullName nếu trong video có sửa
- [ ] Chạy lại script reset DB trong `VIDEO_SCRIPT.md`
- [ ] Tắt máy chủ `Main.exe`, đóng OBS, lưu video vào thư mục nộp bài
