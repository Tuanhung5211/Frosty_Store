using Main.Data;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using System.Globalization;

namespace Main.Services
{
    public interface IPdfReportService
    {
        Task<byte[]> ExportRevenueAsync(string type, DateTime fromDate, DateTime toDate);
    }

    public class PdfReportService : IPdfReportService
    {
        private readonly ApplicationDbContext _context;

        public PdfReportService(ApplicationDbContext context)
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

            using var stream = new MemoryStream();

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1.2f, Unit.Centimetre);
                    page.PageColor(Colors.White);
                    page.DefaultTextStyle(text => text.FontSize(9).FontColor(Colors.Grey.Darken3));

                    page.Header().Column(column =>
                    {
                        column.Item().AlignCenter().Text("BÁO CÁO DOANH THU - FROSTY STORE")
                            .FontSize(18).Bold().FontColor(Colors.Blue.Darken2);

                        column.Item().AlignCenter().Text(
                                $"Từ ngày: {fromDate:dd/MM/yyyy} - Đến ngày: {toDate:dd/MM/yyyy}")
                            .FontSize(10);

                        column.Item().AlignCenter().Text(
                                $"Tổng doanh thu: {totalRevenue.ToString("N0", vi)} VNĐ")
                            .FontSize(12).Bold().FontColor(Colors.Red.Medium);

                        column.Item().PaddingVertical(6).BorderBottom(1)
                            .BorderColor(Colors.Grey.Lighten1);
                    });

                    page.Content().Column(column =>
                    {
                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(2); // Mã đơn
                                columns.RelativeColumn(2); // Ngày tạo
                                columns.RelativeColumn(3); // Khách hàng
                                columns.RelativeColumn(1); // Số lượng
                                columns.RelativeColumn(2); // Tổng tiền
                                columns.RelativeColumn(2); // Trạng thái
                            });

                            table.Header(header =>
                            {
                                header.Cell().Background(Colors.Grey.Lighten2).Padding(4)
                                    .Text("Mã đơn").Bold();
                                header.Cell().Background(Colors.Grey.Lighten2).Padding(4)
                                    .Text("Ngày tạo").Bold();
                                header.Cell().Background(Colors.Grey.Lighten2).Padding(4)
                                    .Text("Khách hàng").Bold();
                                header.Cell().Background(Colors.Grey.Lighten2).Padding(4)
                                    .Text("SL").Bold();
                                header.Cell().Background(Colors.Grey.Lighten2).Padding(4)
                                    .Text("Tổng tiền (VNĐ)").Bold();
                                header.Cell().Background(Colors.Grey.Lighten2).Padding(4)
                                    .Text("Trạng thái").Bold();
                            });

                            foreach (var order in orders)
                            {
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2)
                                    .Padding(4).Text(order.OrderCode);
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2)
                                    .Padding(4).Text(order.CreatedAt.ToString("dd/MM/yyyy HH:mm"));
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2)
                                    .Padding(4).Text(order.User.FullName);
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2)
                                    .Padding(4).Text(order.OrderItems.Sum(oi => oi.Quantity).ToString());
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2)
                                    .Padding(4).Text(order.TotalAmount.ToString("N0", vi));
                                table.Cell().BorderBottom(1).BorderColor(Colors.Grey.Lighten2)
                                    .Padding(4).Text(order.Status);
                            }
                        });

                        column.Item().PaddingTop(10).Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(4);
                                columns.RelativeColumn(2);
                            });

                            table.Cell().BorderTop(1).BorderColor(Colors.Grey.Darken1)
                                .Padding(4).Text("TỔNG CỘNG").Bold();
                            table.Cell().BorderTop(1).BorderColor(Colors.Grey.Darken1)
                                .Padding(4).Text($"{totalRevenue.ToString("N0", vi)} VNĐ").Bold()
                                .FontColor(Colors.Red.Medium);
                        });
                    });

                    page.Footer().AlignCenter().Text(text =>
                    {
                        text.Span("Trang ");
                        text.CurrentPageNumber();
                        text.Span(" / ");
                        text.TotalPages();
                    });
                });
            }).GeneratePdf(stream);

            return stream.ToArray();
        }
    }
}
