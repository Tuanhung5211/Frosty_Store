# KỊCH BẢN QUAY VIDEO DEMO — PIPE WEB (5–7 phút)

> Mục tiêu: thể hiện đủ luồng nghiệp vụ + các điểm kỹ thuật: **VietQR EMVCo, Chart.js, Dapper, FluentValidation, phân quyền Cookie Auth**.
> Nhân vật: [Tên của bạn] · Thời lượng dự kiến: **7:00** · Độ phân giải đề xuất: 1080p, 30fps.

---

## Phần 1 — 0:00 – 0:45 | Giới thiệu (Slide + Mở VS)

**Cảnh 1.1 (slide, 0:00–0:20)**
- Slide 1: tên dự án **PIPE WEB — Game Store mô phỏng Steam**.
- Slide 2: công nghệ chính (hiện lần lượt):
  `ASP.NET Core MVC 10` · `EF Core Code First` · `SQL Server LocalDB` · `Cookie Auth` · `QRCoder + EMVCo/CRC16` · `Dapper` · `Chart.js` · `DataTables` · `FluentValidation`.

**Lời thoại**
> "Xin chào hội đồng. Em là [Tên]. Đồ án môn Lập trình Web .NET của em là **PIPE WEB** — một Game Store mô phỏng Steam. Dự án dùng ASP.NET Core MVC 10, EF Core Code First với SQL Server, phân quyền bằng Cookie Auth, và các thư viện nổi bật như QRCoder để sinh VietQR chuẩn EMVCo, Dapper cho bảng xếp hạng, Chart.js cho dashboard doanh thu và FluentValidation để kiểm tra dữ liệu đầu vào."

**Cảnh 1.2 (Visual Studio, 0:20–0:45)**
- Mở Solution Explorer, lần lượt trỏ vào:
  - `Main/Areas/Admin` (Controllers, Views/Shared/_AdminLayout)
  - `Main/Controllers` (9 controller: Home, Auth, Cart, Order, Wallet, Library, Profile, Review, TopCharts)
  - `Main/Models/Entities` (11 entity)
  - `Main/Data/Migrations` (4 migrations), `Main/Validators`
  - `docs/ERD.md`, `docs/Architecture.md` (mở preview Mermaid nếu có)

**Lời thoại**
> "Cấu trúc solution được tách rõ theo Area Admin, tầng Controller, tầng Entity và các migration. Em cũng có riêng thư mục Validators cho FluentValidation và bộ tài liệu thiết kế trong thư mục docs."

---

## Phần 2 — 0:45 – 2:00 | Luồng Public (chưa đăng nhập)

**Cảnh 2.1 — Store (0:45–1:20)**
- Trình duyệt vào `http://localhost:xxxx/`. Zoom 125%.
- Trỏ vào thanh filter, số "11 tựa game", pagination (2 trang).

**Lời thoại**
> "Đây là trang chủ Store. Em đã nâng cấp từ 6 game cứng thành một Store thật: tìm kiếm theo tên, lọc theo thể loại, sắp xếp giá và phân trang. Ở backend em dùng `IQueryable` với `AsNoTracking`, `Skip/Take`, đếm tổng bằng `CountAsync` trước khi phân trang — đây là điểm thi quan trọng về LINQ và tối ưu EF Core."

**Hành động**
1. Gõ `Cyber` vào ô tìm kiếm → Enter → còn **1 game Cyber Racer**.
2. Bấm "Xóa bộ lọc".
3. Chọn Genre `Nhập vai` → Tìm kiếm → hiện 5 game đúng thể loại.
4. Chọn Sort `Giá tăng dần` → game **Pixel Warrior 100.000 ₫** đứng đầu.
5. Bấm link trang **2** → giữ nguyên filter trên URL (`?genreId=2&sortBy=price_asc&page=2`).

**Lời thoại**
> "Tìm 'Cyber' chỉ còn đúng một game. Lọc thể loại Nhập vai ra đúng 5 game. Sắp xếp giá tăng thì Pixel Warrior 100 nghìn đứng đầu. Đặc biệt, khi bấm sang trang 2, từ khóa, thể loại và kiểu sắp xếp vẫn được giữ nguyên trên URL nhờ các tag helper `asp-route-*`."

**Cảnh 2.2 — Top Charts (1:20–1:45)**
- Vào `/TopCharts`.

**Lời thoại**
> "Tiếp theo là Top Charts — bảng xếp hạng game bán chạy. Trang này em **không dùng EF Core**, mà dùng **Dapper** với câu SQL thuần: JOIN Games, OrderItems, Orders, lọc đơn Completed, `SUM(Quantity)` rồi `GROUP BY` game. Tham số `@Top` được truyền an toàn. Bảng dùng DataTables nên có search và sort ngay trên client."

**Hành động**
- Click cột "Doanh thu" (sort), gõ "Cyber" vào ô "Tìm game" → còn 1 dòng.

**Cảnh 2.3 — Detail + gợi ý đăng nhập (1:45–2:00)**
- Vào `/Home/Detail/1`.

**Lời thoại**
> "Trang chi tiết game hiển thị sao trung bình và danh sách đánh giá. Vì em chưa đăng nhập nên hệ thống hiện thông báo 'Đăng nhập để đánh giá' — đánh giá chỉ dành cho người đã mua game."

---

## Phần 3 — 2:00 – 4:00 | Luồng Player (login `player1`)

**Cảnh 3.1 — Đăng nhập (2:00–2:15)**
- Click "Đăng nhập" → `player1 / 123456` → tick **Ghi nhớ đăng nhập** → Đăng nhập.
- Trỏ vào navbar dropdown hiển thị `player1`.

**Lời thoại**
> "Em đăng nhập bằng tài khoản player1, mật khẩu 123456, tick 'Ghi nhớ đăng nhập'. Cookie Authentication được cấu hình 30 ngày và sliding expiration."

**Cảnh 3.2 — Mua game (2:15–3:05)**
1. Vào Store → Cyber Racer → Detail → đọc mô tả.
2. Bấm "Thêm vào giỏ hàng" → trỏ vào badge `Giỏ hàng (1)` tăng lên.
3. Vào `/Cart` → show tạm tính 200.000 ₫.
4. Bấm **"Tiến hành thanh toán"**.

**Lời thoại**
> "Giỏ hàng được lưu trong Session thông qua `ICartService`. Tại trang thanh toán, hệ thống tạo `Order` trạng thái Pending kèm `OrderItem`, đồng thời sinh mã QR và gửi email xác nhận. Em dùng thư viện QRCoder để dựng payload **VietQR theo chuẩn EMVCo**, có CRC16-CCITT — nên mã này quét được bằng app ngân hàng thật."

**Cảnh 3.3 — VietQR + xác nhận (3:05–3:25)**
- Zoom vào mã QR, payload (mở chi tiết `<details>` nếu có), chỉ vào `BankId 970436`.
- (Nếu có thể) quét bằng app ngân hàng.
- Bấm **"Tôi đã chuyển khoản thành công"**.

**Lời thoại**
> "Đây là mã QR VietQR của Vietcombank, BIN 970436. Sau khi quét, em bấm 'Tôi đã chuyển khoản thành công' để giả lập xác nhận. Trong một transaction, ví bị trừ 200 nghìn, đơn chuyển sang Completed và hệ thống sinh ra GameKey tương ứng — đảm bảo toàn vẹn dữ liệu."

**Cảnh 3.4 — Library (3:25–3:40)**
- Redirect tới `/Library` → hiện Cyber Racer + Key.
- Bấm "Xem Key" → copy key.

**Lời thoại**
> "Sau thanh toán, game xuất hiện trong Thư viện kèm key kích hoạt dạng GUID. Em bấm 'Xem Key' và copy được ngay."

**Cảnh 3.5 — Ví + lịch sử (3:40–4:00)**
- Vào `/Wallet` → nhập `500000` → bấm "Nạp tiền" → QR `TOPUP-...` → bấm xác nhận → số dư tăng (300k → 800k).
- Vào `/Order/History` → show đơn Completed + KPI.

**Lời thoại**
> "Ví điện tử hỗ trợ nạp tiền qua VietQR. `TopUpValidator` của FluentValidation chặn số tiền ngoài khoảng 10.000 đến 50.000.000 — em có thể thử nhập 9.999 để thấy thông báo lỗi. Sau khi xác nhận, số dư tăng và lịch sử giao dịch ghi trạng thái Completed. Trang Lịch sử đơn hàng thì có 3 KPI: tổng đơn, tổng chi tiêu và số đơn hoàn tất."

> 💡 *Nếu muốn lịch sử có đúng 2 đơn như kịch bản gốc, lặp lại bước mua với Pixel Warrior (100.000 ₫) trước khi vào phần Review.*

---

## Phần 4 — 4:00 – 5:00 | Review + Profile

**Cảnh 4.1 — Đánh giá (4:00–4:25)**
- Vào Detail Cyber Racer → kéo xuống "Đánh giá từ người chơi" → vì đã mua nên hiện form.
- Chọn **5 sao**, gõ `Tuyệt vời!` → Gửi đánh giá → F5.

**Lời thoại**
> "Vì player1 đã mua Cyber Racer nên form đánh giá xuất hiện. Em chấm 5 sao, nhận xét 'Tuyệt vời!'. Ở server, `SubmitReview` kiểm tra lại GameKey thuộc đơn Completed rồi mới lưu — chặn người chưa mua gọi trực tiếp API. Unique index trên (UserId, GameId) giúp mỗi người chỉ có một đánh giá, còn có thể sửa hoặc xóa. Sau khi refresh, sao trung bình cập nhật thành 5.0/5."

**Cảnh 4.2 — Profile + đổi mật khẩu (4:25–5:00)**
- Vào `/Profile` → đổi FullName thành `Player One (demo)` → Lưu → F5 thấy tên mới.
- Bấm "Đổi mật khẩu" → `123456 → 654321` → xác nhận.
- Đăng xuất qua dropdown → login lại bằng `player1 / 654321`.

**Lời thoại**
> "Trang Profile cho phép sửa email, họ tên, quốc gia; email được kiểm tra trùng trừ chính user hiện tại. Tiếp theo em đổi mật khẩu bằng cách verify mật khẩu cũ qua PasswordHasher rồi hash mật khẩu mới. Sau khi đăng xuất, đăng nhập bằng mật khẩu mới thành công — chứng tỏ luồng đổi mật khẩu chạy đúng. Nhớ đổi lại về 123456 sau khi quay để hội đồng đăng nhập được."

---

## Phần 5 — 5:00 – 6:30 | Luồng Admin

**Chuẩn bị trong cảnh (5:00–5:10):** đăng xuất, đăng nhập `admin / 123456`.
> 💡 Để demo đổi trạng thái, chuẩn bị sẵn 1 đơn Pending: đăng nhập `player2`, thêm game vào giỏ, bấm thanh toán **nhưng không bấm xác nhận chuyển khoản**.

**Cảnh 5.1 — Dashboard (5:10–5:40)**
- Click link **ADMIN** trên navbar → `/Admin`.
- Trỏ 3 thẻ KPI.

**Lời thoại**
> "Link ADMIN chỉ hiện với role Admin nhờ `User.IsInRole`. Area Admin có layout riêng và controller được bảo vệ bằng `[Authorize(Roles = 'Admin')]`. Dashboard có 3 KPI: tổng doanh thu tính trên đơn Completed, tổng số đơn và tổng số người chơi."

**Cảnh 5.2 — Chart.js (5:40–5:55)**
- Click [Ngày] → [Tháng] → [Năm], trỏ trục và tooltip.

**Lời thoại**
> "Biểu đồ dùng Chart.js 4. Mỗi lần bấm Ngày, Tháng, Năm, trình duyệt gọi AJAX tới `GetRevenueData?type=...`; server trả JSON 7, 12 hoặc 5 điểm tương ứng rồi `chart.update()`. Đây là góc độ kinh tế của dự án."

**Cảnh 5.3 — Quản lý Game (5:55–6:10)**
- Vào `/Admin/Game` → DataTables → bấm "Ẩn" Kingdom Builder → xác nhận.
- Mở tab Store → game biến mất → quay lại Admin bấm "Hiện".

**Lời thoại**
> "Quản lý Game dùng DataTables. Bấm ẩn Kingdom Builder là xóa mềm qua cờ `IsDeleted`; quay lại Store game đó biến mất ngay lập tức. Bấm 'Sửa' thì có form chỉnh giá, giá khuyến mãi và trạng thái."

**Cảnh 5.4 — Quản lý đơn + phân quyền (6:10–6:30)**
- Vào `/Admin/OrderAdmin` → chọn đơn Pending → đổi sang `Completed` → Save → badge xanh.
- (Optional) Đăng xuất, login player1, gõ `/Admin` → trang **AccessDenied**.

**Lời thoại**
> "Ở trang Quản lý Đơn hàng, admin đổi trạng thái đơn Pending sang Completed và badge đổi sang màu xanh. Lưu ý thao tác này chỉ đổi Status, không trừ ví hay sinh key, đúng yêu cầu đề bài. Cuối cùng, nếu player1 cố truy cập trực tiếp `/Admin`, hệ thống chuyển tới trang AccessDenied — phân quyền hoạt động ở cả link lẫn URL trực tiếp."

---

## Phần 6 — 6:30 – 7:00 | Tổng kết

**Cảnh 6.1 (slide)**
- Slide tóm tắt 14 chức năng: **Public 4 · Player 6 · Admin 4**.
- Slide "Điểm nổi bật":
  - Góc độ kinh tế: **Dashboard doanh thu Chart.js** + **Top Charts bằng Dapper**.
  - **VietQR EMVCo + CRC16-CCITT** quét được app ngân hàng thật.
  - **FluentValidation 12.2.0** cho Register & TopUp.
  - **Cookie Auth + Area Admin** phân quyền Admin/Player.
  - Seeding idempotent, 4 migrations, DataTables dark theme.

**Lời thoại**
> "Tóm lại dự án có 14 chức năng, chia thành 3 nhóm: Public 4, Player 6 và Admin 4. Em nhấn mạnh hai góc độ: kinh tế với dashboard doanh thu và Top Charts, và kỹ thuật với VietQR chuẩn EMVCo quét được thật, truy vấn Dapper tách biệt EF Core, FluentValidation và phân quyền Cookie Auth. Em xin cảm ơn hội đồng đã lắng ng!"

---

## Chuẩn bị trước khi quay

- [ ] Khởi động lại app (đảm bảo DB sạch, không có dữ liệu test rác).
- [ ] Reset DB: `Orders/OrderItems/GameKeys/Reviews = 0`, `TopUpRequests = 0`, ví `admin=0, player1=500k, player2=200k`.
- [ ] Kiểm tra tài khoản test: `admin/123456`, `player1/123456`, `player2/123456`.
- [ ] Mở sẵn 3 tab: VS (code), Chrome (web), Slide (giới thiệu).
- [ ] Đóng các cửa sổ không liên quan (Facebook, Zalo, email...).
- [ ] Bật chế độ Focus trên Windows (Win + A → Focus).
- [ ] Dùng OBS Studio hoặc ScreenPal (miễn phí) để quay.
- [ ] Zoom trình duyệt lên 125–150% để chữ to, dễ đọc.
- [ ] Thu âm bằng mic ngoài (nếu có) để giọng rõ hơn.
- [ ] Tắt thông báo Windows (Win + A → Focus Assist → Priority only).
- [ ] Nếu quay được quét QR thật bằng app ngân hàng (Vietcombank BIN 970436) → cực kỳ ấn tượng, hãy chuẩn bị sẵn.
- [ ] Chuẩn bị sẵn 1 đơn Pending của player2 để demo đổi trạng thái ở phần Admin.
- [ ] **Sau khi quay**: đổi mật khẩu player1 từ `654321` về `123456`, email/FillName về ban đầu để hội đồng đăng nhập được.

### Lệnh reset DB nhanh (SQL Server LocalDB)

```sql
DELETE FROM GameKeys;
DELETE FROM OrderItems;
DELETE FROM Orders;
DELETE FROM Reviews;
DELETE FROM TopUpRequests;
UPDATE Wallets SET Balance = 500000 WHERE UserId = 2;  -- player1
UPDATE Wallets SET Balance = 200000 WHERE UserId = 3;  -- player2
UPDATE Wallets SET Balance = 0      WHERE UserId = 1;  -- admin
```

---

## Lời thoại mẫu (Voice-over liên tục — đọc theo mốc thời gian)

**[0:00]** "Xin chào hội đồng. Em là [Tên]. Đồ án môn Lập trình Web .NET của em là PIPE WEB — một Game Store mô phỏng Steam."

**[0:12]** "Dự án dùng ASP.NET Core MVC 10, EF Core Code First với SQL Server LocalDB, phân quyền bằng Cookie Auth, và các thư viện nổi bật: QRCoder sinh VietQR chuẩn EMVCo, Dapper cho bảng xếp hạng, Chart.js cho dashboard, DataTables cho bảng admin, và FluentValidation cho khâu kiểm tra dữ liệu."

**[0:30]** "Cấu trúc solution được tách rõ theo Area Admin, tầng Controller, 11 entity, 4 migration và thư mục Validators riêng."

**[0:50]** "Đây là trang chủ Store. Em nâng cấp từ 6 game cứng thành Store thật: tìm kiếm, lọc thể loại, sắp xếp và phân trang. Backend dùng IQueryable với AsNoTracking và Skip/Take — đây là điểm nhấn về LINQ và tối ưu truy vấn."

**[1:10]** "Tìm 'Cyber' còn đúng một game. Lọc Nhập vai ra 5 game. Sort giá tăng thì Pixel Warrior 100 nghìn đứng đầu. Sang trang 2, bộ lọc vẫn được giữ nguyên trên URL."

**[1:30]** "Top Charts dùng Dapper, không dùng EF Core: câu SQL JOIN ba bảng, lọc đơn Completed, SUM số lượng rồi GROUP BY game. Bảng DataTables cho phép search và sort ngay trên client."

**[1:50]** "Trang chi tiết có sao trung bình. Chưa đăng nhập thì chỉ thấy lời nhắc 'Đăng nhập để đánh giá' — đúng yêu cầu chỉ user đã mua mới được review."

**[2:05]** "Em đăng nhập player1, mật khẩu 123456, tick ghi nhớ đăng nhập. Cookie sống 30 ngày và có sliding expiration."

**[2:25]** "Vào Cyber Racer, bấm thêm vào giỏ — badge trên navbar tăng lên 1. Giỏ hàng lưu trong Session qua ICartService. Trang giỏ hiện tạm tính 200 nghìn."

**[2:50]** "Bấm Tiến hành thanh toán: hệ thống tạo đơn Pending, sinh mã QR VietQR theo chuẩn EMVCo có CRC16-CCITT, và gửi email xác nhận. Payload dùng BIN ngân hàng 970436 nên quét được bằng app thật."

**[3:15]** "Em bấm 'Tôi đã chuyển khoản thành công'. Trong một transaction, ví trừ 200 nghìn, đơn chuyển Completed và GameKey được sinh ra. Game lập tức xuất hiện trong Thư viện, em bấm Xem Key và copy được key dạng GUID."

**[3:45]** "Sang ví: nhập 500 nghìn rồi nạp tiền. Nếu nhập 9.999, FluentValidation sẽ chặn với thông báo 'Số tiền nạp phải từ 10.000 đến 50.000.000'. Sau xác nhận, số dư tăng. Trang Lịch sử đơn hàng có 3 KPI tổng đơn, chi tiêu và đơn hoàn tất."

**[4:05]** "Quay lại Cyber Racer: vì đã mua nên form đánh giá xuất hiện. Em chấm 5 sao, viết 'Tuyệt vời!'. Server kiểm tra lại GameKey thuộc đơn Completed trước khi lưu; unique index đảm bảo mỗi user chỉ một review cho mỗi game. Refresh lại: sao trung bình là 5.0/5."

**[4:35]** "Trang Profile cho sửa email, họ tên, quốc gia, có kiểm tra email trùng. Em đổi họ tên, lưu và refresh thấy tên mới. Tiếp theo đổi mật khẩu từ 123456 sang 654321: hệ thống verify mật khẩu cũ rồi hash mật khẩu mới. Đăng xuất và đăng nhập lại bằng mật khẩu mới — thành công."

**[5:05]** "Đăng xuất, đăng nhập admin. Link ADMIN chỉ hiện với role Admin. Area Admin có layout riêng và mọi controller đều mang thuộc tính Authorize với role Admin."

**[5:25]** "Dashboard có ba KPI. Biểu đồ Chart.js gọi AJAX tới GetRevenueData khi bấm Ngày, Tháng, Năm, trả về 7, 12 và 5 điểm tương ứng."

**[5:55]** "Quản lý Game dùng DataTables. Bấm ẩn Kingdom Builder là xóa mềm; quay lại Store game biến mất. Form Sửa cho phép đổi giá và trạng thái."

**[6:15]** "Quản lý Đơn hàng cho phép đổi Pending sang Completed, badge chuyển xanh. Thao tác này chỉ đổi Status, không trừ ví hay sinh key, đúng đề bài. Nếu player1 gõ trực tiếp /Admin thì bị chuyển tới AccessDenied."

**[6:40]** "Tóm lại dự án có 14 chức năng: Public 4, Player 6, Admin 4. Em nhấn mạnh góc độ kinh tế với dashboard doanh thu và Top Charts, cùng các điểm kỹ thuật VietQR EMVCo quét thật, Dapper, FluentValidation và phân quyền Cookie Auth. Em xin cảm ơn hội đồng đã lắng ng!"

---

## Phụ lục — Phân cảnh bổ sung sau D6.1 (nếu được hỏi về hardening)

> Có thể chèn vào **phút 4:35** (sau đổi mật khẩu) hoặc **phút 6:30** (trước slide tổng kết).
> Chọn một trong hai để giữ tổng thời lượng ~7 phút.

### Cảnh A — Demo chống double-spend (≈25 giây)

**Hành động**
- Mở 2 tab cùng đăng nhập `player1`, cùng mở trang xác nhận thanh toán của **một đơn Pending**.
- Bấm "Tôi đã chuyển khoản thành công" ở **cả 2 tab gần như đồng thời**.
- Vào `/Wallet` / `/Order/History`: ví chỉ trừ **một lần**, Thư viện chỉ có **1 key**.

**Lời thoại**
> "Sau audit em bổ sung xử lý tranh chấp: thanh toán, nạp tiền và duyệt nạp tiền đều dùng **Conditional UPDATE** với điều kiện `Status = 'Pending'` trong transaction. Hai request đến cùng lúc thì chỉ một được cập nhật; request còn lại nhận `rowsAffected = 0` và báo 'Đơn đã được xử lý'. Tiền vì thế không bị trừ hai lần — đây là optimistic concurrency, không cần khóa DB."

### Cảnh B — Demo thu hồi phiên đăng nhập (≈20 giây)

**Hành động**
- Đăng nhập `player1` ở 2 tab (A và B).
- Tab A: `/Profile/ChangePassword` đổi `123456 → 654321`.
- Tab B reload `/Profile` → tự động về trang **Đăng nhập**.
- Đăng nhập lại bằng `654321` → thành công (rồi đổi lại `123456` cho hội đồng).

**Lời thoại**
> "Khi đổi mật khẩu, hệ thống xoay `SecurityStamp` và ghi vào cookie. Middleware so khớp giá trị này với database ở mỗi request, nên mọi phiên cũ — kể cả tab khác — tự động bị đăng xuất."

### Nếu hội đồng hỏi "còn hạn chế gì?"

> "Em ghi nhận một số điểm Medium/Low chưa sửa: game đã ẩn vẫn xuất hiện trong lịch sử bán và Top Charts, dashboard group dữ liệu bằng LINQ trên RAM, cookie chưa đặt `SecurePolicy = Always`, và upload ảnh mới chỉ kiểm tra phần mở rộng. Các điểm này không ảnh hưởng luồng demo và được liệt kê trong mục 'Hạn chế đã biết' của báo cáo."

