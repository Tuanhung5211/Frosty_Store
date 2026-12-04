# Nhật ký hội thoại — Giai đoạn D5 (Pipe_Web)

> D1–D4: xem các `ConversationLog_D*.md` tương ứng.

## 1. Bảng tiến độ

| # | Task | Nội dung | File | Trạng thái |
|:--:|:--|:---|:---|:--:|
| 1 | **D5.1** | Xuất báo cáo doanh thu Excel bằng ClosedXML | `Services/ExcelReportService.cs`, `Areas/Admin/Controllers/DashboardController.cs`, `Areas/Admin/Views/Dashboard/Index.cshtml`, `Program.cs` | ✅ |
| 2 | **D5.2** | Xuất báo cáo doanh thu PDF bằng QuestPDF | `Services/PdfReportService.cs`, `Program.cs`, `Areas/Admin/Controllers/DashboardController.cs`, `Areas/Admin/Views/Dashboard/Index.cshtml` | ✅ |

---

## 2. Tóm tắt theo task

### D5.1 — Export Excel
- Cài `ClosedXML 0.105.1`; `IExcelReportService` / `ExcelReportService` inject `ApplicationDbContext`.
- Query đơn `Completed` trong khoảng `fromDate..toDate`, `Include(User)`, `Include(OrderItems).ThenInclude(Game)`.
- Workbook: tiêu đề merge A1:F1, khoảng thời gian A2:F2, tổng doanh thu A3:F3 (đỏ), header dòng 5, dữ liệu từ dòng 6, dòng "TỔNG CỘNG", format `#,##0`.
- `DashboardController.ExportExcel(type=day|month|year)` trả file `.xlsx`; nút trên Dashboard đổi `type` theo khoảng biểu đồ đang chọn.
- Test: file 6.987 bytes (PK zip), chứa đúng tiêu đề / tổng 300.000 / 2 mã đơn / TỔNG CỘNG; day & year đều 200; anon → Login.

### D5.2 — Export PDF
- Cài `QuestPDF 2026.9.2`, license Community trong `Program.cs`.
- `PdfReportService`: query giống Excel, tạo PDF A4 với header (tiêu đề, thời gian, tổng doanh thu), bảng 6 cột, dòng TỔNG CỘNG, footer số trang.
- `DashboardController.ExportPdf(type)` dùng chung `GetDateRange` với ExportExcel; trả `application/pdf`.
- Dashboard có thêm nút "Xuất PDF" (btn-danger), JS đổi `type` theo khoảng đang chọn.
- Test: file 30.484 bytes, signature `%PDF-`, cấu trúc `/Type /Pages` + `/Font` + `/Contents`; day/year 200; anon → Login.

---

## 3. Lỗi / vướng mắc

Không có lỗi build/runtime. Lưu ý: tệp tải về trong test được đặt trong thư mục tạm **bên trong workspace** rồi xóa, tuân thủ giới hạn ghi file.

---

## 4. Trạng thái toàn dự án

- [x] D1.1 → D1.12, D2.1 → D2.4, D3.1 → D3.3, D4.1 → D4.5
- [x] **D5.1** — Xuất báo cáo doanh thu ra Excel (ClosedXML)
- [x] **D5.2** — Xuất báo cáo doanh thu ra PDF (QuestPDF)
- [x] **D6.0** — Logic audit (29 issues: 3 Critical, 8 High, 12 Medium, 6 Low)
- [x] **D6.1** — Fix 3 Critical + 5 High (race condition, OrderAdmin, Checkout, Detail, notification, cookie revoke)
