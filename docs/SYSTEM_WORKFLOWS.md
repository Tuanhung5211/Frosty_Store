# SYSTEM WORKFLOWS — Architecture & Workflow Audit (PIPE WEB / FROSTY STORE)

Tài liệu rà soát kiến trúc kỹ thuật, mô hình dữ liệu và các luồng nghiệp vụ cốt lõi của hệ thống **PIPE WEB (Frosty Store)** tại `Main/`.

---

## 1. Tổng quan Hạ tầng Kỹ thuật & Dữ liệu (Tech Stack & Data Map)

### 1.1. Công nghệ & Package chính (`Main/Main.csproj`, `package.json`)

| Lớp kiến trúc | Công nghệ / Thư viện | Phiên bản / Ghi chú |
|---|---|---|
| **Web Framework** | ASP.NET Core MVC | `.NET 10.0` (`net10.0`) |
| **ORM & Truy vấn** | Entity Framework Core (SQL Server) | `Microsoft.EntityFrameworkCore.SqlServer` `10.0.12` |
| **Micro-ORM** | Dapper | `2.1.66` (tối ưu truy vấn bảng xếp hạng `TopChartRepository`) |
| **Validation** | FluentValidation + Data Annotations | `FluentValidation.DependencyInjectionExtensions` `12.2.0` |
| **Thanh toán QR** | QRCoder | `1.8.1` + `FrostyVietQRHelper` / `VietQrHelper` (EMVCo + CRC16) |
| **Email** | MailKit | `4.18.2` (`EmailService`) |
| **Xuất báo cáo** | ClosedXML & QuestPDF | ClosedXML `0.105.1` (Excel), QuestPDF `2026.9.2` (PDF) |
| **Frontend CSS** | Tailwind CSS v4 + Bootstrap 5 | `@tailwindcss/cli` `4.3.5`, `tailwindcss` `4.1.0`, `vite` `7.0.0` |
| **AI Engine** | Gemini API + Local Rule Fallback | `AiService` (`HttpClient` gọi Gemini, tự fallback offline qua EF Core/Regex) |

### 1.2. Thống kê quy mô dữ liệu & Lược đồ CSDL

- **EF Core Migrations:** **23** migration trong `Main/Data/Migrations/` (từ `20261116152615_InitialCreate.cs` đến `20261204163557_SyncWalletBalances.cs`).
- **Entities (`Main/Models/Entities/` — 18 bảng):**
  - *Tài khoản & Ví:* `User`, `Role`, `Wallet`, `TopUpRequest`, `Notification`
  - *Sản phẩm & Khám phá:* `Game`, `Genre`, `EventItem`, `Wishlist`, `Review`, `ReviewVote`
  - *Thương mại & Sở hữu:* `CartItem`, `Order`, `OrderItem`, `GameKey`, `LibraryItem`
  - *Hỗ trợ khách hàng:* `SupportTicket`, `SupportTicketMessage`
- **Dữ liệu Seed (`Main/Data/DbSeeder.cs` & `Main/Data/SeedData/`):**
  - `steam-samples.json`: **149** bản ghi game mẫu Steam (`SeedSteamSamplesAsync`).
  - `SeedFrostyGamesAsync`: **11** game Frosty Store + `SeedExtraGamesAsync` (**5** game) + `SeedFrostyTabFillersAsync` (**19** game bổ sung: 7 `hot`, 6 `new`, 6 `sale`) + `SeedBaseDataAsync`.
  - `steam-reviews.json`: **146** bản ghi review mẫu Steam (`SeedSteamReviewsAsync`), cùng các review Frosty (`SeedFrostyReviewsAndEventsAsync`).

---

## 2. Tổng hợp các Luồng Nghiệp vụ Chính (Core Business Workflows)

### 2.1. Luồng Trải nghiệm Storefront & Media (Steam UI/UX)

| Thành phần | Frontend (`wwwroot/js/`, `Views/`) | Backend (`Controllers/`) | Cơ chế xử lý & Phản hồi UI |
|---|---|---|---|
| **Hero Carousel & Hover Trailer** | `carousel.js`, `hover-preview.js`, `Index.cshtml` | `HomeController.Frosty.cs` (`LoadGamesAsync`) | Tự động trượt slide; khi hover vào card/row sẽ phóng to nhẹ (`scale(1.03)`), phát trailer (`<video>` hoặc YouTube embed tắt tiếng) và hiện `#steamHoverCard` (tên 1 dòng `...`, mô tả giới hạn 4 dòng, đánh giá, tags). |
| **Video Memory** | `video-memory.js` (`window.FrostyVideoMemory`) | Không cần backend (`sessionStorage`) | Lưu/khôi phục vị trí phát (`currentTime`) dưới key `frosty:trailer-time` (tối đa 80 entry). `bind(video, key)` tự `resume` khi `loadedmetadata` và lưu mỗi `1000ms` hoặc khi `pause`. |
| **Discovery Queue & Wishlist** | `discovery.js`, `frosty-actions.js` | `HomeController.Frosty.cs` (`GetDiscoveryQueueAsync`), `WishlistController.cs` | Duyệt từng game chưa sở hữu/chưa bỏ qua trong hàng khám phá; bấm Wishlist gọi `POST /Wishlist/AddAjax`, cập nhật `#wishlistCount` và toast. |
| **More Like This (Đề xuất tương tự)** | `Detail.cshtml` (`Model.SimilarGames`) | `HomeController.Frosty.cs` (`Detail`) | Tính điểm tương đồng với game hiện tại theo công thức `Score = tagOverlap * 2 + genreOverlap * 3`, sắp xếp giảm dần theo `Score`, `IsSpecialOffer`, `EffectiveDiscountPercent`, `IsSpotlight`, lấy tối đa 8 game kèm thống kê review. |

---

### 2.2. Luồng Thanh toán & An toàn Giao dịch (Checkout & Money Engine)

```mermaid
flowchart TD
    A["Cart.cshtml: Xác nhận điều khoản + Chọn VietQR / Wallet / Split"] --> B["POST /Home/DatHang (IdempotencyKey + AcceptTerms)"]
    B --> C{"Kiểm tra IdempotencyKey?"}
    C -- "Đã tồn tại & chưa Cancelled" --> D["Trả về Order hiện có (chống trùng đơn)"]
    C -- "Chưa có / Đơn cũ Cancelled" --> E["BeginTransaction + Snapshot CartItem.UnitPrice"]
    E --> F{"UseWallet / PayByWallet?"}
    F -- Có --> G["Trừ WalletBalance (User & Wallet)"]
    F -- Không --> H["WalletAmount = 0"]
    G --> I{"WalletAmount >= Total?"}
    H --> I
    I -- "Đủ (Wallet)" --> J["OrderFulfillmentService.CompleteAsync -> Commit"]
    I -- "Thiếu / VietQR (Split hoặc VietQR)" --> K["Tạo Order PendingPayment + Trả mã VietQR"]
    K --> L["POST /api/payment/webhook (Header: X-Frosty-Signature)"]
    L --> M["PaymentWebhookHelper.VerifySignature (HMAC-SHA256)"]
    M -- Hợp lệ --> N["CompleteAsync: Key FS-XXXX-XXXX-XXXX-XXXX + LibraryItem + RewardPoints + Xóa Cart"]
    N --> O["Order/Receipt (Hóa đơn biên nhận)"]
```

- **Snapshot giá giỏ hàng (`CartItem.UnitPrice`):** Khi checkout trong `HomeController.Frosty.cs` (`DatHang`), hệ thống ưu tiên `CartItem.UnitPrice > 0 ? row.UnitPrice : row.Game.EffectivePrice` để chốt đúng giá tại thời điểm đưa vào giỏ.
- **Split Payment (Ví Frosty + VietQR):** Cho phép áp dụng số dư ví hiện có (`walletApplied = Math.Min(walletUser.WalletBalance, total)`). Nếu ví trả đủ 100% (`PaymentMethod = "Wallet"`), đơn hoàn tất ngay trong transaction; nếu ví chỉ trả một phần (`PaymentMethod = "Split"`), phần còn lại `total - walletApplied` được tạo mã VietQR.
- **ACID Transaction & Idempotency Key:** Mở `BeginTransactionAsync()`, kiểm tra cặp `(UserId, IdempotencyKey)` (index filtered `[IdempotencyKey] IS NOT NULL` trong `ApplicationDbContext`) để chống tạo trùng đơn khi người dùng double-click.
- **Webhook IPN (`PaymentWebhookController` — `POST /api/payment/webhook`):** Đọc raw body, xác thực chữ ký `X-Frosty-Signature` bằng HMAC-SHA256 (`PaymentWebhookHelper.VerifySignature`), kiểm tra số tiền còn lại `TotalAmount - WalletAmount`, ghi mã giao dịch `TXN:...` vào `Order.Note` và gọi `OrderFulfillmentService.CompleteAsync`.
- **Cấp quyền & Hóa đơn (`OrderFulfillmentService.CompleteAsync`):**
  - Sinh key định dạng `FS-XXXX-XXXX-XXXX-XXXX` (`GameKeys`, trạng thái `Active`).
  - Cấp quyền sở hữu trực tiếp vào bảng `LibraryItems` (`LibraryService.GrantOrderAsync`).
  - Dọn sạch `CartItems` của user/guest.
  - Cộng điểm thưởng `RewardPoints`: `100` điểm cho mỗi `10.000đ` (`PointsFor`), ghi nhận `Order.RewardPointsAwarded` (idempotent, chỉ cộng 1 lần).
  - Lưu vết pháp lý `Order.TermsAcceptedAt` (UTC) và chuyển hướng tới `Order/Receipt`.

---

### 2.3. Luồng Quản trị Đơn & Refund/Revoke (Admin Governance)

| Luồng | Thành phần xử lý | Hành động trên CSDL |
|---|---|---|
| **Tự động hủy đơn quá hạn 15 phút** | `OrderCleanupBackgroundService` (chạy mỗi 1 phút, `OrderTtl = 15 phút`) | Quét đơn `PendingPayment` có `CreatedAt < DateTime.UtcNow - 15 phút`. Gọi `OrderFulfillmentService.CancelPendingAsync(order)` trong transaction: nếu `WalletAmount > 0` thì hoàn lại tiền vào `User.WalletBalance` và `Wallet.Balance`, đổi trạng thái sang `Cancelled`, ghi `RefundedAt`. |
| **Admin Hủy / Hoàn tiền (`Completed -> Cancelled`)** | `OrderAdminController` / `SupportAdminController.RefundRelatedOrder` → `OrderFulfillmentService.RefundAsync` | 1. Đổi toàn bộ `GameKeys` của đơn sang `Status = "Revoked"` (giữ bản ghi đối soát).<br>2. Xóa các bản ghi `LibraryItems` thuộc `(UserId, OrderId)` khỏi thư viện.<br>3. Hoàn `WalletAmount` vào ví (`User` & `Wallet`).<br>4. Trừ lại `RewardPointsAwarded` với clamp `Math.Max(0, user.RewardPoints - order.RewardPointsAwarded)` chống điểm âm.<br>5. Đặt `Status = "Cancelled"` và `RefundedAt = DateTime.UtcNow`. |

---

### 2.4. Luồng Phân hệ Hỗ trợ Khách hàng (Support System Engine)

- **Gửi Ticket (`SupportController.Index` POST):**
  - Yêu cầu đăng nhập, validate bằng `SupportTicketViewModel` (`FluentValidation`), phân loại `Category` / `Priority`, liên kết `OrderCode` (kiểm tra đúng chủ sở hữu đơn hàng).
  - Hỗ trợ đính kèm ảnh minh họa (`.jpg`, `.jpeg`, `.png`, `.webp`, tối đa **5MB**, kiểm tra định dạng thực qua `IImageValidator`).
- **FAQ Nhanh & Accordion (`Views/Support/Index.cshtml`):** Hiển thị các câu hỏi thường gặp dạng đóng/mở giúp người dùng tự tra cứu trước khi tạo ticket.
- **Tương tác hai chiều User ↔ Admin & Thông báo:**
  - Tin nhắn hội thoại lưu trong `SupportTicketMessages` gắn `SupportTicketId`.
  - Khi Admin phản hồi hoặc xử lý hoàn tiền, `NotificationService` tạo thông báo hiển thị ở biểu tượng quả chuông trên header.
  - **Hoàn tiền & Hủy đơn nhanh trong Admin (`SupportAdminController.RefundRelatedOrder`):** Với ticket thuộc loại `RefundRequest` có `OrderCode` hợp lệ, Admin bấm 1 nút để gọi thẳng `RefundAsync` (nếu đơn `Completed`) hoặc `CancelPendingAsync` (nếu đơn `PendingPayment`), đồng thời ghi tin nhắn xác nhận vào ticket.

---

### 2.5. Luồng Trợ lý AI Thông minh (Frosty AI Assistant)

```mermaid
flowchart LR
    A["frosty-ai.js: Thu thập PageContext (Home/GameDetail/Cart/Library/Wishlist)"] --> B["Auto-detect PC Specs (WebGPU high-performance + WebGL2/WebGL)"]
    B --> C["POST /AiAssistant/... -> AiAssistantController -> AiService"]
    C --> D{"GeminiApi Key hợp lệ?"}
    D -- "Có & Phản hồi hợp lệ" --> E["Trả lời từ Gemini API (100% tiếng Việt)"]
    D -- "Thiếu key / Lỗi / Timeout" --> F["Fallback LocalRuleEngine (Regex + EF Core/SQL Server)"]
    E --> G["Hiển thị Chat Concierge / Tóm tắt Review (Ưu/Nhược/Kết luận) / Đánh giá cấu hình"]
    F --> G
```

- **Ngữ cảnh trang (`Page-Aware Context` trong `frosty-ai.js`):** Tự nhận diện `pageType` (`GameDetail`, `Cart`, `Library`, `Wishlist`, `Home`, `Other`) và trích xuất `gameId` (từ `[data-ai-tools]`, `meta[name="frosty-game-id"]` hoặc URL) để gửi kèm yêu cầu.
- **Tự động quét phần cứng (`autoDetectSpecs`):** Thử `navigator.gpu.requestAdapter({ powerPreference: 'high-performance' })` (WebGPU) và các ngữ cảnh WebGL2/WebGL (`high-performance`, `default`) để đọc `UNMASKED_RENDERER_WEBGL`, ưu tiên card đồ họa rời (`looksDiscrete`), làm sạch tên GPU (`cleanGpuName`) và ghép với `hardwareConcurrency` / `deviceMemory`.
- **Tóm tắt Đánh giá Cộng đồng (`AiService.SummarizeReviewsAsync`):** Nạp tối đa `MaxReviews = 10` review từ CSDL, chuẩn hóa thành 3 phần **Ưu điểm (`Pros`) / Nhược điểm (`Cons`) / Kết luận (`Conclusion`)** bằng 100% tiếng Việt (kể cả khi review gốc là tiếng Anh).
- **Kiến trúc Hybrid Engine:** Ưu tiên gọi **Gemini API** với dữ liệu thật từ SQL Server; khi API key là placeholder, mất mạng, timeout hoặc kết quả không đạt chuẩn sẽ tự động fallback sang **Local Rule Engine** (phân tích từ khóa thể loại, đối chiếu cấu hình tối thiểu/khuyến nghị và tổng hợp review cục bộ).
