# Báo cáo rà soát logic & code thừa — lần 2 (sau D8.2)

> **Không có thay đổi code.** Báo cáo này chỉ đọc và phân tích.
> Phạm vi: Controllers (Player + Admin), Services, ViewModels, một số View, test project.
> Đã đối chiếu với các lỗi đã fix ở D6.1 / D7.1 / D7.2 / D7.3 / D8.1.1 để tránh lặp lại.

## Tổng quan

| Mức | Số lượng |
|---|---|
| 🟠 HIGH (nên sửa) | 2 |
| 🟡 MEDIUM (cân nhắc) | 7 |
| 🟢 LOW (bỏ qua được) | 4 |

Không phát hiện lỗi 🔴 CRITICAL mới ở luồng tiền sau các bản vá D6.1/D7.2.

---

## 🟠 HIGH

### H1. File ảnh được lưu trước khi validate ModelState
**File**: `Main/Areas/Admin/Controllers/GameController.cs:97-102` và `:107`

```csharp
// dòng 97-100: ghi file xuống wwwroot
await using (var stream = new FileStream(filePath, FileMode.Create))
    await uploadStream.CopyToAsync(stream);
// dòng 107: mới kiểm tra ModelState.IsValid
```

**Kịch bản**: Admin upload ảnh hợp lệ nhưng để trống `Title` (hoặc `Price` sai) → file ảnh vẫn được ghi vào `wwwroot/images/games/`, sau đó View trả lỗi → **file rác** không có game nào dùng.

**Gợi ý**: dời khối ghi file xuống **sau** `if (!ModelState.IsValid) return View(model);`, hoặc nếu validation fail thì `File.Delete(filePath)`.

---

### H2. Email sau thanh toán vẫn nói "Chờ thanh toán"
**File**: `Main/Services/EmailService.cs:99` và `:102-103`

`BuildHtmlBody` hardcode:
- `Trạng thái: Chờ thanh toán`
- `Vui lòng quét mã QR ... Đơn hàng sẽ được xử lý sau khi nhận được tiền.`

Hàm `SendOrderConfirmationAsync` được gọi ở **2 nơi**:
- `OrderController.cs:114` (lúc Checkout — đúng)
- `OrderController.cs:269` (sau `SimulatePayment` — **sai nội dung**)

**Kịch bản**: Bật SMTP, thanh toán xong → user nhận email vẫn bảo quét QR/chờ tiền dù đơn đã `Completed` và đã có key.

**Gợi ý**: thêm tham số `bool isPaid` (hoặc `string status`) vào `SendOrderConfirmationAsync`/`BuildHtmlBody`; nhánh đã thanh toán ghi "Đã thanh toán — Key có trong Thư viện".

---

## 🟡 MEDIUM

### M1. GenreAdmin không validate độ dài trước khi lưu
**File**: `Main/Areas/Admin/Controllers/GenreAdminController.cs:40-62` (Create) và `:86-112` (Edit)

`Genre.Name` bị giới hạn `HasMaxLength(100)`, `Description` 500 trong DbContext, nhưng action nhận `string` thô, không kiểm tra độ dài → chuỗi >100 ký tự gây `DbUpdateException` → **HTTP 500** thay vì thông báo lỗi.

**Gợi ý**: thêm `if (name.Length > 100 || (description?.Length ?? 0) > 500) { TempData["Error"]=...; return View(...); }`.

### M2. Draft game vẫn vào được giỏ hàng / wishlist
**File**: `Main/Controllers/CartController.cs:60` (`!g.IsDeleted`), `Main/Controllers/WishlistController.cs:52` (`!g.IsDeleted`)

Thiếu `g.Status == "Approved"`. Checkout đã re-validate (D6.1) nên không mua được, nhưng UI vẫn cho thêm game Draft vào giỏ/ưu thích → người dùng bối rối.

**Gợi ý**: thêm điều kiện `&& g.Status == "Approved"` ở cả hai chỗ (đồng nhất với `HomeController.Index/Detail`).

### M3. Checkout bỏ qua game không hợp lệ nhưng không báo cho user
**File**: `Main/Controllers/OrderController.cs:78-91` (`validCart`)

Khi một số game trong giỏ bị ẩn/Draft, D6.1 lọc bỏ chúng và vẫn tạo đơn; `TempData` chỉ báo lỗi khi **toàn bộ** giỏ hỏng. User không biết mình bị mất món.

**Gợi ý**: nếu `validCart.Count < cart.Count`, thêm `TempData["Warning"]` kiểu "Đã bỏ qua N game không còn bán".

### M4. Hai nguồn tính khoảng thời gian cho chart và export
**File**: `DashboardController.cs:104-123` (`GetDateRange`) và `:125-150` (`BuildRevenueAsync`)

Cùng logic switch `day|month|year` được viết **hai lần**. Dễ lệch nếu sau này đổi khoảng (ví dụ chart đổi 7→14 ngày nhưng export vẫn 7).

**Gợi ý**: `BuildRevenueAsync` gọi `GetDateRange(type, out _)` thay vì tự switch.

### M5. Tham số `type` của report service không được dùng
**File**: `Main/Services/ExcelReportService.cs:10,22`, `Main/Services/PdfReportService.cs:12,24`

`ExportRevenueAsync(string type, fromDate, toDate)` nhận `type` nhưng **không đọc giá trị đó** — khoảng thời gian do Controller tính sẵn. Tham số là code thừa, gây hiểu nhầm khi đọc/test.

**Gợi ý**: bỏ `type` khỏi interface + implementation + 3 chỗ gọi, hoặc dùng nó để tự tính khoảng trong service.

### M6. `ICartService.GetTotalAmount()` là dead code
**File**: `Main/Services/ICartService.cs:16`, `Main/Services/CartService.cs:83`

Không có lời gọi nào trong `Main/` (đã grep). Layout và Cart view tự tính `Sum`.

**Gợi ý**: xóa khỏi interface/impl, hoặc dùng lại trong `Views/Shared/_Layout.cshtml` để không nhân bản công thức tính tổng.

### M7. Sidebar Admin query DB đồng bộ trên mỗi request
**File**: `Main/Areas/Admin/Views/Shared/_AdminLayout.cshtml:1,16-17`

Inject `ApplicationDbContext` và gọi `DbContext.TopUpRequests.Count(...)`, `SupportTickets.Count(...)` (sync, chặn thread) trong View. Đây không phải `.Result` nhưng vẫn là sync-over-async tiềm ẩn và tạo 2 query cho **mọi** trang Admin.

**Gợi ý**: inject `INotificationService` mở rộng (`GetPendingCountsAsync`) hoặc dùng `await` trong view; tốt nhất là cache badge.

---

## 🟢 LOW

### L1. `GameEditViewModel.CoverImagePath` thừa ở form sửa
**File**: `Main/Views/Game/Edit.cshtml:10` (`<input type="hidden" asp-for="CoverImagePath" />`) + `GameEditViewModel.cs:30`

`GameController.Edit` POST (`GameController.cs:244-248`) **không đọc** `CoverImagePath`. Hidden field và property chỉ để đó.

**Gợi ý**: xóa hidden input + property, hoặc implement đổi ảnh trong Edit (khi đó cần thêm upload UI).

### L2. Reject ghi đè mô tả gốc của TopUp
**File**: `Main/Areas/Admin/Controllers/TopUpAdminController.cs:113`

`topUp.Description = reason` làm mất nội dung gốc `"Nạp tiền vào ví"`. Không sai nghiệp vụ nhưng khó đối soát sau này.

**Gợi ý**: thêm cột `RejectReason` riêng hoặc nối `Description + " | Từ chối: " + reason`.

### L3. Số lượng thêm vào giỏ không bị giới hạn
**File**: `Main/Services/CartService.cs:37-42`

`AddToCart(game, quantity)` chỉ clamp `quantity <= 0 → 1`, không có max. Có thể POST nhiều lần để `Quantity` rất lớn (dù Checkout vẫn trừ ví đúng theo số lượng).

**Gợi ý**: clamp `quantity` tối đa 10–20.

### L4. `SupportAdminController.Resolve` cho phép resolve lại ticket đã xử lý
**File**: `Main/Areas/Admin/Controllers/SupportAdminController.cs:36-47`

Không kiểm tra `Status == "Open"`, gọi lại sẽ ghi đè `AdminNote` và `ResolvedAt`.

**Gợi ý**: nếu `Status == "Resolved"` thì báo "Đã xử lý trước đó" và redirect.

---

## ✅ Các điểm đã ổn (không cần sửa)

- Tiền: conditional UPDATE + `rowsAffected` ở thanh toán/nạp tiền/duyệt TopUp (D6.1) — không thấy double-spend.
- Lockout 5 lần sai/15 phút (D7.2), reset khi hết hạn — logic nhất quán.
- Magic bytes upload (D7.3 + D8.1.1) — 36/36 test pass.
- IDOR: mọi query user-scoped đều lọc theo claim `NameIdentifier`.
- Antiforgery: 29/29 action POST có `[ValidateAntiForgeryToken]`.
- Area Admin: mọi controller đều `[Authorize(Roles = "Admin")]`.
- Index `Username/Email/OrderCode` đã có; migration đầy đủ.

## Đề xuất thứ tự xử lý (nếu làm tiếp)

1. **H1** (file rác khi validation fail) — ~10 phút.
2. **H2** (email sau thanh toán) — ~20 phút.
3. **M1 + M2** (500 và Draft game) — ~20 phút.
4. **M4 + M5 + M6** (gộp logic/ xóa code thừa) — ~30 phút.
5. M3, M7, L1–L4 — tùy chọn.

> **Lưu ý**: báo cáo này không kèm thay đổi code; mọi file Main giữ nguyên trạng thái sau D8.1.1.
