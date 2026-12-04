# 20 CÂU HỎI HỘI ĐỒNG + TRẢ LỜI MẪU

> PIPE WEB — Game Store ASP.NET Core MVC. Mỗi trả lời đọc trong ~30 giây.
> Cập nhật sau D6.1 (đã fix 3 Critical + 5 High); chỉ file `docs/`, không dùng để sửa code.

---

## NHÓM 1 — KỸ THUẬT (câu 1–10)

### 1. Em dùng công nghệ gì?
ASP.NET Core MVC 10, EF Core 10 Code First với SQL Server LocalDB, xác thực Cookie Auth. Ngoài ra có Dapper (Top Charts), FluentValidation, QRCoder sinh VietQR, MailKit gửi email, Chart.js và DataTables, xuất báo cáo bằng ClosedXML (Excel) và QuestPDF (PDF). Không dùng SkiaSharp — QR do QRCoder trực tiếp trả PNG.

### 2. Code First là gì? Có bao nhiêu migration?
Code First là viết Entity C# trước, rồi `dotnet ef migrations add` và `database update` để EF sinh bảng. Dự án có **8 migration**: InitialCreate, AddTopUpRequest, AddUserProfileFields, AddReview, AddWishlist, AddNotification, AddSupportTicket, AddUserSecurityStamp. `DbSeeder` chạy idempotent lúc khởi động.

### 3. Phân quyền thế nào? Player vào `/Admin` được không?
Dùng Cookie Authentication với claim `NameIdentifier`, `Name`, `Role`. Toàn bộ controller trong Area Admin có `[Authorize(Roles = "Admin")]`. Nếu player gõ trực tiếp `/Admin/...`, middleware chuyển tới `/Auth/AccessDenied` (403) dù link ADMIN không hiển thị trên navbar.

### 4. Tại sao dùng Dapper ở Top Charts?
Top Charts là một truy vấn đọc thuần: JOIN ba bảng, lọc đơn `Completed`, `SUM(Quantity)` rồi `GROUP BY` game. Em viết raw SQL với tham số `@Top`, không nối chuỗi — tối ưu và đúng yêu cầu môn học về Dapper. Các luồng ghi vẫn dùng EF Core.

### 5. VietQR có quét thật được không?
Có. Em tự dựng payload TLV theo chuẩn EMVCo/VietQR và tính CRC16-CCITT (đã đối chiếu kết quả `8665`). Mã dùng BIN Vietcombank `970436`, nội dung là mã đơn/TOPUP-Id nên quét bằng app ngân hàng sẽ hiện đúng thông tin.

### 6. FluentValidation dùng ở đâu?
Dùng ở 3 form: **Register** (username, email, mật khẩu mạnh), **TopUp** (10.000–50.000.000) và **SupportTicket** (subject, message, category). Đăng ký qua `AddValidatorsFromAssemblyContaining`. Riêng ChangePassword dùng Data Annotations + `[Compare]`; dữ liệu còn lại có thêm unique index và CHECK ở DB.

### 7. `AsNoTracking` để làm gì?
Tắt change tracking của EF cho truy vấn chỉ đọc → giảm RAM và tăng tốc. Em dùng cho Store, Library, Order History, TopUpAdmin, danh sách review… Các action cần `SaveChanges` thì không dùng.

### 8. Anti-forgery token là gì?
Là cơ chế chống CSRF: View render `@Html.AntiForgeryToken()`, Controller POST có `[ValidateAntiForgeryToken]`. Em kiểm tra toàn bộ 29 action POST đều có attribute này. Thiếu token thì ASP.NET trả 400.

### 9. Transaction dùng ở đâu? Hai tab cùng thanh toán thì sao?
Dùng ở thanh toán, nạp tiền và duyệt/từ chối TopUp. Câu lệnh `UPDATE ... WHERE Status = 'Pending'` chạy trong transaction, rồi kiểm tra `rowsAffected`. Hai tab bấm cùng lúc: chỉ tab đầu tiên có `rowsAffected = 1`, tab kia nhận `0` → báo "Đơn đã được xử lý"; ví không bị trừ hai lần.

### 10. SecurityStamp là gì?
Là cột trong bảng `Users` chứa giá trị GUID, được xoay mỗi lần đổi mật khẩu. Cookie mang claim `SecurityStamp`; middleware so claim với DB ở mỗi request. Khác nhau thì `SignOut` và chuyển về `/Auth/Login`. Đổi mật khẩu ở máy A thì máy B tự động mất phiên.

---

## NHÓM 2 — NGHIỆP VỤ (câu 11–15)

### 11. Luồng mua game như thế nào?
Store → Detail → thêm vào giỏ (Session) → Checkout tạo đơn `Pending` kèm QR VietQR → SimulatePayment trừ ví, sinh `GameKey`, đổi `Completed` → Library hiển thị key để copy. Đồng thời ghi Notification và gửi email xác nhận.

### 12. Tại sao cần Admin duyệt nạp tiền?
Vì tiền thật: user tạo yêu cầu `Pending`, chuyển khoản, Admin đối chiếu sao kê rồi bấm Duyệt mới cộng ví — tránh trường hợp tự tạo QR rồi tự xác nhận. Trong bản demo vẫn giữ nút "Tôi đã chuyển khoản" để chạy nhanh, có ghi chú rõ trong UI.

### 13. Wishlist khác Library thế nào?
Wishlist là danh sách **muốn mua**, chưa trả tiền: thêm/xóa tùy ý. Library là danh sách **đã sở hữu**: chứa `GameKey` từ đơn `Completed`, giữ lại ngay cả khi game sau đó bị Admin ẩn.

### 14. Xuất Excel/PDF dùng để làm gì?
Admin bấm nút trên Dashboard để tải báo cáo doanh thu theo khoảng Ngày/Tháng/Năm. Excel dùng **ClosedXML** (có tiêu đề, tổng tiền, dòng TỔNG CỘNG, format `#,##0`); PDF dùng **QuestPDF** Community (A4, bảng đơn, chân trang số trang).

### 15. Notification hoạt động ra sao?
Bảng `Notifications` lưu `UserId`, `Title`, `Content`, `Type`, `Link`, `IsRead`. Service tạo bản ghi sau các sự kiện thanh toán/nạp tiền/duyệt. Layout inject service và render badge số chưa đọc cùng 5 thông báo gần nhất trong dropdown chuông; trang `/Notification` xem đầy đủ và đánh dấu đã đọc.

---

## NHÓM 3 — TÌNH HUỐNG KHÓ (câu 16–20)

### 16. Hai Admin cùng duyệt một TopUp thì sao?
Cả hai đều thấy dòng `Pending`, nhưng `UPDATE ... WHERE Status = 'Pending'` chỉ thành công với một người. Admin còn lại nhận `rowsAffected = 0` → rollback + báo "đã được xử lý bởi quản trị viên khác". Ví user chỉ được cộng đúng một lần.

### 17. User có 200k, mua 2 game 200k ở 2 tab?
Tương tự: mỗi đơn được xử lý bằng conditional update trong transaction. Đơn thứ nhất trừ ví còn 0; đơn thứ hai không đạt điều kiện `Pending` hoặc bị chặn ở bước kiểm tra số dư → báo lỗi. Wallet không bao giờ âm.

### 18. Game bị ẩn có còn hiện trong Library không?
Có, và đó là quyết định thiết kế: user đã trả tiền thì phải giữ quyền truy cập key mãi, giống Steam. Ngược lại, Store và Detail đã chặn game `IsDeleted` hoặc `Draft` để không bán tiếp.

### 19. Em xử lý concurrency bằng cách nào?
Optimistic Concurrency: `ExecuteUpdateAsync` với điều kiện `Status = 'Pending'` + kiểm tra `rowsAffected`. Bằng 1 là thắng, bằng 0 là thua → rollback và báo lỗi. Không dùng `UPDLOCK` nên tránh được deadlock khi nhiều người cùng thao tác.

### 20. Nếu thêm được một tính năng nữa, em chọn gì?
Em chọn **Voucher/Coupon**: thêm Entity `Coupon`, nhập mã ở Checkout và giảm `TotalAmount`. Tính năng này thể hiện rõ góc độ kinh tế của đồ án, tốn ít code (Controller + View + một bước kiểm tra khi tính tiền).

---

## PHỤ LỤC — CÂU HỎI HIỂM

**Sao không dùng ASP.NET Identity có sẵn?**
Thầy yêu cầu tự cài đặt để hiểu bản chất cookie, claim và phân quyền. Em vẫn đi theo pattern của Identity: hash mật khẩu bằng `PasswordHasher<User>`, có `SecurityStamp`, claim `Role` và kiểm tra quyền bằng attribute.

**Nếu mất kết nối giữa transaction thì sao?**
Transaction được khai báo `await using`, nên khi exception hoặc kết thúc scope mà chưa `Commit`, hệ thống tự `Dispose` → rollback. User thấy thông báo lỗi và tiền không bị trừ; email/notification vì thế được đặt sau khi commit.

**Sao chọn SQL Server thay vì MySQL?**
SQL Server LocalDB có sẵn trong môi trường học và là phần thầy hướng dẫn. Nếu đổi sang provider khác, chỉ cần thay NuGet provider và chuỗi kết nối; Entity và Fluent API giữ nguyên.

**Có Unit Test không?**
Chưa có Unit Test — đồ án tập trung vào chức năng, bảo mật và demo. Em kiểm thử thủ công các kịch bản quan trọng: 2 tab đồng thời, chặn `Completed → Pending`, game Draft trả 404, đổi mật khẩu revoke session, validation và xuất file.

---

## Gợi ý trả lời khi bị hỏi "còn hạn chế gì?"

> Dạ, em có ghi nhận một số điểm Medium/Low sau audit: game đã ẩn vẫn xuất hiện trong lịch sử bán và Top Charts, dashboard gom dữ liệu bằng LINQ trên RAM, cookie chưa đặt `SecurePolicy = Always`, và upload ảnh mới kiểm tra phần mở rộng. Các điểm này không ảnh hưởng luồng demo và được liệt kê ở mục 10 của báo cáo tổng kết.
