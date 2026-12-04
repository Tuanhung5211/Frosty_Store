using ClosedXML.Excel;
using Main.Data;
using Microsoft.EntityFrameworkCore;
using System.Globalization;

namespace Main.Services
{
    public interface IExcelReportService
    {
        Task<byte[]> ExportRevenueAsync(string type, DateTime fromDate, DateTime toDate);
    }

    public class ExcelReportService : IExcelReportService
    {
        private readonly ApplicationDbContext _context;

        public ExcelReportService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<byte[]> ExportRevenueAsync(string type, DateTime fromDate, DateTime toDate)
        {
            var orders = await _context.Orders
                .AsNoTracking()
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Game)
                .Where(o => o.Status == "Completed"
                            && o.CreatedAt >= fromDate
                            && o.CreatedAt < toDate)
                .OrderByDescending(o => o.CreatedAt)
                .ToListAsync();

            var vi = CultureInfo.GetCultureInfo("vi-VN");
            var totalRevenue = orders.Sum(o => o.TotalAmount);

            using var workbook = new XLWorkbook();
            var sheet = workbook.AddWorksheet("Doanh thu");

            // Dòng 1: tiêu đề
            sheet.Range("A1:F1").Merge();
            var title = sheet.Cell(1, 1);
            title.Value = "BÁO CÁO DOANH THU - FROSTY STORE";
            title.Style.Font.Bold = true;
            title.Style.Font.FontSize = 16;
            title.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Dòng 2: khoảng thời gian
            sheet.Range("A2:F2").Merge();
            var period = sheet.Cell(2, 1);
            period.Value = $"Từ ngày: {fromDate:dd/MM/yyyy} - Đến ngày: {toDate:dd/MM/yyyy}";
            period.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Dòng 3: tổng doanh thu
            sheet.Range("A3:F3").Merge();
            var total = sheet.Cell(3, 1);
            total.Value = $"Tổng doanh thu: {totalRevenue.ToString("N0", vi)} VNĐ";
            total.Style.Font.Bold = true;
            total.Style.Font.FontColor = XLColor.Red;
            total.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            // Dòng 4 để trống; dòng 5: header
            string[] headers =
            {
                "Mã đơn", "Ngày tạo", "Khách hàng", "Số lượng game", "Tổng tiền (VNĐ)", "Trạng thái"
            };

            for (var col = 1; col <= headers.Length; col++)
            {
                var cell = sheet.Cell(5, col);
                cell.Value = headers[col - 1];
                cell.Style.Font.Bold = true;
                cell.Style.Fill.BackgroundColor = XLColor.LightGray;
                cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            }

            var row = 6;

            foreach (var order in orders)
            {
                sheet.Cell(row, 1).Value = order.OrderCode;
                sheet.Cell(row, 2).Value = order.CreatedAt.ToString("dd/MM/yyyy HH:mm");
                sheet.Cell(row, 3).Value = order.User.FullName;
                sheet.Cell(row, 4).Value = order.OrderItems.Sum(oi => oi.Quantity);

                var amountCell = sheet.Cell(row, 5);
                amountCell.Value = (double)order.TotalAmount;
                amountCell.Style.NumberFormat.Format = "#,##0";

                sheet.Cell(row, 6).Value = order.Status;

                row++;
            }

            // Dòng tổng cộng
            sheet.Range(row, 1, row, 4).Merge();
            var grandTotalLabel = sheet.Cell(row, 1);
            grandTotalLabel.Value = "TỔNG CỘNG";
            grandTotalLabel.Style.Font.Bold = true;
            grandTotalLabel.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

            var grandTotal = sheet.Cell(row, 5);
            grandTotal.Value = (double)totalRevenue;
            grandTotal.Style.NumberFormat.Format = "#,##0";
            grandTotal.Style.Font.Bold = true;

            sheet.Cell(row, 6).Value = $"{orders.Count} đơn";

            sheet.Columns().AdjustToContents();

            using var stream = new MemoryStream();
            workbook.SaveAs(stream);

            return stream.ToArray();
        }
    }
}
