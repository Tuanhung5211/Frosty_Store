using Main.Data;
using Main.Models.ViewModels.Admin;
using Main.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Main.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IExcelReportService _excelReportService;
        private readonly IPdfReportService _pdfReportService;

        public DashboardController(
            ApplicationDbContext context,
            IExcelReportService excelReportService,
            IPdfReportService pdfReportService)
        {
            _context = context;
            _excelReportService = excelReportService;
            _pdfReportService = pdfReportService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(DateTime? fromDate = null, DateTime? toDate = null, string groupBy = "day")
        {
            NormalizeDateRange(ref fromDate, ref toDate, out var startUtc, out var endExclusiveUtc);
            groupBy = NormalizeGroupBy(groupBy);

            var ordersQuery = _context.Orders.AsNoTracking();
            if (startUtc.HasValue)
            {
                ordersQuery = ordersQuery.Where(o => o.CreatedAt >= startUtc.Value);
            }
            if (endExclusiveUtc.HasValue)
            {
                ordersQuery = ordersQuery.Where(o => o.CreatedAt < endExclusiveUtc.Value);
            }

            var ordersSnapshot = await ordersQuery
                .Select(o => new
                {
                    o.Id,
                    o.Status,
                    o.TotalAmount,
                    o.WalletAmount,
                    o.RefundedAt
                })
                .ToListAsync();

            var completedOrders = ordersSnapshot
                .Where(o => string.Equals(o.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                .ToList();
            var pendingOrders = ordersSnapshot
                .Where(o => string.Equals(o.Status, "PendingPayment", StringComparison.OrdinalIgnoreCase))
                .ToList();
            var cancelledOrders = ordersSnapshot
                .Where(o => string.Equals(o.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                .ToList();
            var refundedOrders = cancelledOrders
                .Where(o => o.RefundedAt.HasValue)
                .ToList();

            var totalRevenue = completedOrders.Sum(o => o.TotalAmount);
            var walletRevenue = completedOrders.Sum(o => Math.Min(o.WalletAmount, o.TotalAmount));
            var vietQrRevenue = Math.Max(0m, totalRevenue - walletRevenue);
            var cancelledRevenue = cancelledOrders.Sum(o => o.TotalAmount);
            var refundedRevenue = refundedOrders.Sum(o => o.TotalAmount);
            var pendingRefundRequests = await _context.SupportTickets
                .AsNoTracking()
                .CountAsync(t => t.Category == "RefundRequest"
                                 && (t.Status == "Open" || t.Status == "InProgress"));
            var averageOrderValue = completedOrders.Count > 0
                ? Math.Round(totalRevenue / completedOrders.Count, 0, MidpointRounding.AwayFromZero)
                : 0m;

            var totalUsers = await _context.Users
                .AsNoTracking()
                .CountAsync(u => u.Role.Name == "Player");

            var games = await _context.Games
                .AsNoTracking()
                .Where(g => !g.IsDeleted && g.Status == "Approved")
                .Select(g => new
                {
                    g.Id,
                    g.Title,
                    g.Price,
                    g.SalePrice,
                    g.IsOnSale,
                    g.SaleStartDate,
                    g.SaleEndDate
                })
                .ToListAsync();

            var gamesOnSale = games.Count(g => g.IsOnSale);

            // Chi tiết bán hàng theo từng game trên các đơn Completed trong khoảng thời gian lọc
            var completedItemsQuery =
                from item in _context.OrderItems.AsNoTracking()
                join order in _context.Orders.AsNoTracking() on item.OrderId equals order.Id
                where order.Status == "Completed"
                select new
                {
                    item.GameId,
                    item.OrderId,
                    item.Quantity,
                    item.UnitPrice,
                    order.CreatedAt
                };

            if (startUtc.HasValue)
            {
                completedItemsQuery = completedItemsQuery.Where(x => x.CreatedAt >= startUtc.Value);
            }
            if (endExclusiveUtc.HasValue)
            {
                completedItemsQuery = completedItemsQuery.Where(x => x.CreatedAt < endExclusiveUtc.Value);
            }

            var completedItems = await completedItemsQuery.ToListAsync();
            var totalUnitsSold = completedItems.Sum(x => x.Quantity);

            var salesByGame = completedItems
                .GroupBy(x => x.GameId)
                .ToDictionary(
                    g => g.Key,
                    g => new
                    {
                        OrderCount = g.Select(x => x.OrderId).Distinct().Count(),
                        UnitsSold = g.Sum(x => x.Quantity),
                        Revenue = g.Sum(x => x.Quantity * x.UnitPrice)
                    });

            // Thống kê Key Active / Revoked theo từng game trong khoảng thời gian lọc
            var keysQuery =
                from key in _context.GameKeys.AsNoTracking()
                join order in _context.Orders.AsNoTracking() on key.OrderId equals order.Id
                select new { key.GameId, key.Status, order.CreatedAt };

            if (startUtc.HasValue)
            {
                keysQuery = keysQuery.Where(x => x.CreatedAt >= startUtc.Value);
            }
            if (endExclusiveUtc.HasValue)
            {
                keysQuery = keysQuery.Where(x => x.CreatedAt < endExclusiveUtc.Value);
            }

            var keyStats = (await keysQuery.ToListAsync())
                .GroupBy(k => k.GameId)
                .ToDictionary(
                    g => g.Key,
                    g => new
                    {
                        Active = g.Count(k => string.Equals(k.Status, "Active", StringComparison.OrdinalIgnoreCase)),
                        Revoked = g.Count(k => string.Equals(k.Status, "Revoked", StringComparison.OrdinalIgnoreCase))
                    });

            var wishlistByGame = (await _context.Wishlists
                    .AsNoTracking()
                    .GroupBy(w => w.GameId)
                    .Select(g => new { GameId = g.Key, Count = g.Count() })
                    .ToListAsync())
                .ToDictionary(x => x.GameId, x => x.Count);

            var reviewByGame = (await _context.Reviews
                    .AsNoTracking()
                    .GroupBy(r => r.GameId)
                    .Select(g => new { GameId = g.Key, Count = g.Count(), Avg = g.Average(r => (double)r.Rating) })
                    .ToListAsync())
                .ToDictionary(x => x.GameId, x => new { x.Count, x.Avg });

            var now = DateTime.Now;
            var productSales = games
                .Select(g =>
                {
                    salesByGame.TryGetValue(g.Id, out var sales);
                    keyStats.TryGetValue(g.Id, out var keys);
                    wishlistByGame.TryGetValue(g.Id, out var wishCount);
                    reviewByGame.TryGetValue(g.Id, out var rev);

                    var saleActive = g.IsOnSale
                        && (!g.SaleStartDate.HasValue || now >= g.SaleStartDate.Value)
                        && (!g.SaleEndDate.HasValue || now <= g.SaleEndDate.Value);
                    var currentPrice = saleActive ? (g.SalePrice ?? g.Price) : g.Price;
                    var revenue = sales?.Revenue ?? 0m;
                    var units = sales?.UnitsSold ?? 0;

                    return new ProductSalesRowViewModel
                    {
                        GameId = g.Id,
                        GameTitle = g.Title,
                        ListPrice = g.Price,
                        CurrentPrice = currentPrice,
                        IsOnSale = saleActive,
                        OrderCount = sales?.OrderCount ?? 0,
                        UnitsSold = units,
                        AverageUnitPrice = units > 0 ? Math.Round(revenue / units, 0, MidpointRounding.AwayFromZero) : currentPrice,
                        Revenue = revenue,
                        RevenueSharePercent = totalRevenue > 0
                            ? Math.Round((double)(revenue / totalRevenue * 100m), 1)
                            : 0d,
                        ActiveKeys = keys?.Active ?? 0,
                        RevokedKeys = keys?.Revoked ?? 0,
                        RefundCount = keys?.Revoked ?? 0,
                        WishlistCount = wishCount,
                        ReviewCount = rev?.Count ?? 0,
                        AverageRating = rev is not null ? Math.Round(rev.Avg, 1) : 0d
                    };
                })
                .OrderByDescending(x => x.Revenue)
                .ThenByDescending(x => x.UnitsSold)
                .ThenByDescending(x => x.WishlistCount)
                .ThenBy(x => x.GameTitle)
                .ToList();

            var topGames = productSales
                .Where(x => x.UnitsSold > 0)
                .Take(5)
                .Select(x => new TopGameViewModel
                {
                    GameTitle = x.GameTitle,
                    UnitsSold = x.UnitsSold,
                    Revenue = x.Revenue
                })
                .ToList();

            var chart = await BuildRevenueAsync(groupBy, fromDate, toDate);

            var model = new DashboardViewModel
            {
                FromDate = fromDate,
                ToDate = toDate,
                GroupBy = groupBy,
                TotalRevenue = totalRevenue,
                WalletRevenue = walletRevenue,
                VietQrRevenue = vietQrRevenue,
                CancelledRevenue = cancelledRevenue,
                RefundedRevenue = refundedRevenue,
                AverageOrderValue = averageOrderValue,
                TotalUnitsSold = totalUnitsSold,
                TotalOrders = ordersSnapshot.Count,
                TotalUsers = totalUsers,
                CompletedOrders = completedOrders.Count,
                PendingOrders = pendingOrders.Count,
                CancelledOrders = cancelledOrders.Count,
                RefundedOrders = refundedOrders.Count,
                PendingRefundRequests = pendingRefundRequests,
                PublishedGames = games.Count,
                GamesOnSale = gamesOnSale,
                TopGames = topGames,
                ProductSales = productSales,
                RevenueChartData = JsonSerializer.Serialize(
                    chart,
                    new JsonSerializerOptions(JsonSerializerDefaults.Web))
            };

            return View(model);
        }

        /// <summary>
        /// type = day | month | year; hỗ trợ lọc thêm fromDate / toDate.
        /// </summary>
        [HttpGet]
        public async Task<IActionResult> GetRevenueData(
            string type = "day",
            DateTime? fromDate = null,
            DateTime? toDate = null)
        {
            NormalizeDateRange(ref fromDate, ref toDate, out _, out _);
            var chart = await BuildRevenueAsync(NormalizeGroupBy(type), fromDate, toDate);

            return Json(new { labels = chart.Labels, data = chart.Data, units = chart.Units });
        }

        [HttpGet]
        public async Task<IActionResult> ExportExcel(
            string type = "month",
            DateTime? fromDate = null,
            DateTime? toDate = null)
        {
            NormalizeDateRange(ref fromDate, ref toDate, out var startUtc, out var endExclusiveUtc);
            var (rangeFrom, rangeTo) = GetDateRange(type, out var normalizedType);
            var finalFrom = startUtc ?? rangeFrom;
            var finalTo = endExclusiveUtc ?? rangeTo;

            var bytes = await _excelReportService.ExportRevenueAsync(normalizedType, finalFrom, finalTo);
            var fileName = $"BaoCaoDoanhThu_{DateTime.UtcNow:yyyyMMdd}.xlsx";

            return File(
                bytes,
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                fileName);
        }

        [HttpGet]
        public async Task<IActionResult> ExportPdf(
            string type = "month",
            DateTime? fromDate = null,
            DateTime? toDate = null)
        {
            NormalizeDateRange(ref fromDate, ref toDate, out var startUtc, out var endExclusiveUtc);
            var (rangeFrom, rangeTo) = GetDateRange(type, out var normalizedType);
            var finalFrom = startUtc ?? rangeFrom;
            var finalTo = endExclusiveUtc ?? rangeTo;

            var bytes = await _pdfReportService.ExportRevenueAsync(normalizedType, finalFrom, finalTo);
            var fileName = $"BaoCaoDoanhThu_{DateTime.UtcNow:yyyyMMdd}.pdf";

            return File(bytes, "application/pdf", fileName);
        }

        private static string NormalizeGroupBy(string? type)
        {
            return (type ?? "day").Trim().ToLowerInvariant() switch
            {
                "month" => "month",
                "year" => "year",
                _ => "day"
            };
        }

        private static void NormalizeDateRange(
            ref DateTime? fromDate,
            ref DateTime? toDate,
            out DateTime? startUtc,
            out DateTime? endExclusiveUtc)
        {
            if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
            {
                (fromDate, toDate) = (toDate, fromDate);
            }

            startUtc = fromDate.HasValue
                ? DateTime.SpecifyKind(fromDate.Value.Date, DateTimeKind.Utc)
                : null;
            endExclusiveUtc = toDate.HasValue
                ? DateTime.SpecifyKind(toDate.Value.Date.AddDays(1), DateTimeKind.Utc)
                : null;
        }

        private static (DateTime From, DateTime To) GetDateRange(string? type, out string normalizedType)
        {
            var today = DateTime.UtcNow.Date;
            normalizedType = NormalizeGroupBy(type);

            switch (normalizedType)
            {
                case "day":
                    return (today.AddDays(-6), today.AddDays(1));

                case "year":
                    var yearStart = new DateTime(today.Year - 4, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                    return (yearStart, yearStart.AddYears(5));

                default:
                    normalizedType = "month";
                    var monthStart = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11);
                    return (monthStart, monthStart.AddMonths(12));
            }
        }

        private async Task<RevenueChartData> BuildRevenueAsync(string type, DateTime? fromDate, DateTime? toDate)
        {
            var today = DateTime.UtcNow.Date;
            DateTime start;
            DateTime end;

            if (fromDate.HasValue || toDate.HasValue)
            {
                start = DateTime.SpecifyKind((fromDate ?? toDate!.Value.AddDays(-29)).Date, DateTimeKind.Utc);
                end = DateTime.SpecifyKind((toDate ?? today).Date.AddDays(1), DateTimeKind.Utc);
            }
            else
            {
                switch (type)
                {
                    case "month":
                        start = new DateTime(today.Year, today.Month, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(-11);
                        end = start.AddMonths(12);
                        break;

                    case "year":
                        start = new DateTime(today.Year - 4, 1, 1, 0, 0, 0, DateTimeKind.Utc);
                        end = start.AddYears(5);
                        break;

                    default:
                        start = today.AddDays(-6);
                        end = today.AddDays(1);
                        break;
                }
            }

            var orders = await _context.Orders
                .AsNoTracking()
                .Where(o => o.Status == "Completed"
                            && o.CreatedAt >= start
                            && o.CreatedAt < end)
                .Select(o => new
                {
                    o.CreatedAt,
                    o.TotalAmount,
                    Units = o.OrderItems.Sum(i => i.Quantity)
                })
                .ToListAsync();

            var chart = new RevenueChartData();

            if (type == "month")
            {
                var cursor = new DateTime(start.Year, start.Month, 1, 0, 0, 0, DateTimeKind.Utc);
                var lastMonth = new DateTime(end.AddTicks(-1).Year, end.AddTicks(-1).Month, 1, 0, 0, 0, DateTimeKind.Utc);
                while (cursor <= lastMonth)
                {
                    var bucket = orders.Where(o => o.CreatedAt.Year == cursor.Year && o.CreatedAt.Month == cursor.Month).ToList();
                    chart.Labels.Add(cursor.ToString("MM/yyyy"));
                    chart.Data.Add(bucket.Sum(o => o.TotalAmount));
                    chart.Units.Add(bucket.Sum(o => o.Units));
                    cursor = cursor.AddMonths(1);
                }
            }
            else if (type == "year")
            {
                var startYear = start.Year;
                var endYear = end.AddTicks(-1).Year;
                for (var year = startYear; year <= endYear; year++)
                {
                    var bucket = orders.Where(o => o.CreatedAt.Year == year).ToList();
                    chart.Labels.Add(year.ToString());
                    chart.Data.Add(bucket.Sum(o => o.TotalAmount));
                    chart.Units.Add(bucket.Sum(o => o.Units));
                }
            }
            else
            {
                var totalDays = Math.Max(1, (int)(end - start).TotalDays);
                if (totalDays > 90)
                {
                    start = end.AddDays(-90);
                    totalDays = 90;
                }

                for (var i = 0; i < totalDays; i++)
                {
                    var day = start.AddDays(i);
                    var bucket = orders.Where(o => o.CreatedAt.Date == day.Date).ToList();
                    chart.Labels.Add(day.ToString("dd/MM/yyyy"));
                    chart.Data.Add(bucket.Sum(o => o.TotalAmount));
                    chart.Units.Add(bucket.Sum(o => o.Units));
                }
            }

            return chart;
        }
    }
}
