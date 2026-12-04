using Main.Data;
using Main.Models.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

namespace Main.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class ItemDashboardController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ItemDashboardController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string groupBy = "day",
            string? itemType = null)
        {
            NormalizeDateRange(ref fromDate, ref toDate, out var startUtc, out var endExclusiveUtc);
            groupBy = NormalizeGroupBy(groupBy);
            itemType = string.IsNullOrWhiteSpace(itemType) ? null : itemType.Trim();

            var items = await _context.InGameItems
                .AsNoTracking()
                .Include(i => i.Game)
                .Where(i => i.IsActive)
                .ToListAsync();

            var salesQuery = _context.InGameItemSales
                .AsNoTracking()
                .Include(s => s.InGameItem)
                .AsQueryable();

            if (startUtc.HasValue)
            {
                salesQuery = salesQuery.Where(s => s.SoldAt >= startUtc.Value);
            }
            if (endExclusiveUtc.HasValue)
            {
                salesQuery = salesQuery.Where(s => s.SoldAt < endExclusiveUtc.Value);
            }
            if (!string.IsNullOrWhiteSpace(itemType))
            {
                salesQuery = salesQuery.Where(s => s.InGameItem.ItemType == itemType);
            }

            var salesList = await salesQuery
                .Select(s => new
                {
                    s.Id,
                    s.InGameItemId,
                    ItemType = s.InGameItem.ItemType,
                    s.Quantity,
                    s.TotalAmount,
                    s.PaymentMethod,
                    s.Status,
                    s.SoldAt
                })
                .ToListAsync();

            var completedSales = salesList
                .Where(s => string.Equals(s.Status, "Completed", StringComparison.OrdinalIgnoreCase))
                .ToList();
            var refundedSales = salesList
                .Where(s => string.Equals(s.Status, "Refunded", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var totalRevenue = completedSales.Sum(s => s.TotalAmount);
            var walletRevenue = completedSales
                .Where(s => string.Equals(s.PaymentMethod, "Wallet", StringComparison.OrdinalIgnoreCase))
                .Sum(s => s.TotalAmount)
                + completedSales
                .Where(s => string.Equals(s.PaymentMethod, "Mixed", StringComparison.OrdinalIgnoreCase))
                .Sum(s => Math.Round(s.TotalAmount * 0.5m, 0));
            var vietQrRevenue = Math.Max(0m, totalRevenue - walletRevenue);

            var totalItemsSold = completedSales.Sum(s => s.Quantity);
            var averageOrderValue = completedSales.Count > 0
                ? Math.Round(totalRevenue / completedSales.Count, 0, MidpointRounding.AwayFromZero)
                : 0m;

            var refundedRevenue = refundedSales.Sum(s => s.TotalAmount);

            // Phân tích theo loại vật phẩm (Skin, DLC, BattlePass, Currency, Cosmetic, Bundle)
            var typeBreakdown = completedSales
                .GroupBy(s => s.ItemType)
                .Select(g =>
                {
                    var rev = g.Sum(x => x.TotalAmount);
                    return new ItemTypeBreakdownDto
                    {
                        ItemType = g.Key,
                        UnitsSold = g.Sum(x => x.Quantity),
                        Revenue = rev,
                        SharePercent = totalRevenue > 0
                            ? Math.Round(rev / totalRevenue * 100m, 1)
                            : 0m
                    };
                })
                .OrderByDescending(x => x.Revenue)
                .ToList();

            // Chi tiết theo từng vật phẩm
            var salesByItem = completedSales
                .GroupBy(s => s.InGameItemId)
                .ToDictionary(
                    g => g.Key,
                    g => new
                    {
                        Units = g.Sum(x => x.Quantity),
                        Orders = g.Count(),
                        Revenue = g.Sum(x => x.TotalAmount)
                    });

            var refundsByItem = refundedSales
                .GroupBy(s => s.InGameItemId)
                .ToDictionary(g => g.Key, g => g.Count());

            var filteredItems = string.IsNullOrWhiteSpace(itemType)
                ? items
                : items.Where(i => string.Equals(i.ItemType, itemType, StringComparison.OrdinalIgnoreCase)).ToList();

            var itemRows = filteredItems
                .Select(i =>
                {
                    salesByItem.TryGetValue(i.Id, out var stat);
                    refundsByItem.TryGetValue(i.Id, out var refundCount);
                    var rev = stat?.Revenue ?? 0m;
                    return new InGameItemSalesRowDto
                    {
                        ItemId = i.Id,
                        ItemName = i.Name,
                        GameTitle = i.Game?.Title ?? "—",
                        ItemType = i.ItemType,
                        Rarity = i.Rarity,
                        UnitPrice = i.Price,
                        UnitsSold = stat?.Units ?? 0,
                        OrderCount = stat?.Orders ?? 0,
                        RefundCount = refundCount,
                        Revenue = rev,
                        RevenueSharePercent = totalRevenue > 0
                            ? Math.Round(rev / totalRevenue * 100m, 1)
                            : 0m
                    };
                })
                .OrderByDescending(r => r.Revenue)
                .ThenByDescending(r => r.UnitsSold)
                .ToList();

            var chart = BuildChartSeries(completedSales.Select(s => (s.SoldAt, s.TotalAmount, s.Quantity)), groupBy, fromDate, toDate);

            var model = new ItemDashboardViewModel
            {
                FromDate = fromDate,
                ToDate = toDate,
                GroupBy = groupBy,
                ItemTypeFilter = itemType,
                TotalRevenue = totalRevenue,
                WalletRevenue = walletRevenue,
                VietQrRevenue = vietQrRevenue,
                TotalItemsSold = totalItemsSold,
                CompletedSalesCount = completedSales.Count,
                AverageOrderValue = averageOrderValue,
                RefundedSalesCount = refundedSales.Count,
                RefundedRevenue = refundedRevenue,
                ActiveCatalogItems = items.Count,
                GamesWithItems = items.Select(i => i.GameId).Distinct().Count(),
                TopItemType = typeBreakdown.FirstOrDefault()?.ItemType ?? "—",
                ChartLabelsJson = JsonSerializer.Serialize(chart.Labels),
                ChartRevenueJson = JsonSerializer.Serialize(chart.Revenues),
                ChartUnitsJson = JsonSerializer.Serialize(chart.Units),
                TypeBreakdown = typeBreakdown,
                ItemSalesBreakdown = itemRows
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> GetChartData(
            string type = "day",
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? itemType = null)
        {
            NormalizeDateRange(ref fromDate, ref toDate, out var startUtc, out var endExclusiveUtc);
            type = NormalizeGroupBy(type);
            itemType = string.IsNullOrWhiteSpace(itemType) ? null : itemType.Trim();

            var query = _context.InGameItemSales
                .AsNoTracking()
                .Where(s => s.Status == "Completed");

            if (startUtc.HasValue)
            {
                query = query.Where(s => s.SoldAt >= startUtc.Value);
            }
            if (endExclusiveUtc.HasValue)
            {
                query = query.Where(s => s.SoldAt < endExclusiveUtc.Value);
            }
            if (!string.IsNullOrWhiteSpace(itemType))
            {
                query = query.Where(s => s.InGameItem.ItemType == itemType);
            }

            var raw = await query
                .Select(s => new { s.SoldAt, s.TotalAmount, s.Quantity })
                .ToListAsync();

            var chart = BuildChartSeries(raw.Select(x => (x.SoldAt, x.TotalAmount, x.Quantity)), type, fromDate, toDate);
            return Json(new
            {
                labels = chart.Labels,
                revenues = chart.Revenues,
                units = chart.Units
            });
        }

        private static (List<string> Labels, List<decimal> Revenues, List<int> Units) BuildChartSeries(
            IEnumerable<(DateTime SoldAt, decimal TotalAmount, int Quantity)> rows,
            string groupBy,
            DateTime? fromDate,
            DateTime? toDate)
        {
            var list = rows.ToList();
            var today = DateTime.UtcNow.Date;
            var labels = new List<string>();
            var revenues = new List<decimal>();
            var units = new List<int>();

            if (groupBy == "year")
            {
                var startYear = fromDate?.Year ?? (list.Count > 0 ? Math.Min(today.Year - 4, list.Min(x => x.SoldAt.Year)) : today.Year - 4);
                var endYear = toDate?.Year ?? today.Year;
                var map = list.GroupBy(x => x.SoldAt.Year)
                    .ToDictionary(g => g.Key, g => (Rev: g.Sum(x => x.TotalAmount), Qty: g.Sum(x => x.Quantity)));

                for (var y = startYear; y <= endYear; y++)
                {
                    labels.Add(y.ToString());
                    revenues.Add(map.TryGetValue(y, out var v) ? v.Rev : 0m);
                    units.Add(map.TryGetValue(y, out var q) ? q.Qty : 0);
                }
            }
            else if (groupBy == "month")
            {
                var startMonth = fromDate.HasValue
                    ? new DateTime(fromDate.Value.Year, fromDate.Value.Month, 1)
                    : new DateTime(today.Year, today.Month, 1).AddMonths(-11);
                var endMonth = toDate.HasValue
                    ? new DateTime(toDate.Value.Year, toDate.Value.Month, 1)
                    : new DateTime(today.Year, today.Month, 1);

                var map = list.GroupBy(x => new { x.SoldAt.Year, x.SoldAt.Month })
                    .ToDictionary(g => (g.Key.Year, g.Key.Month), g => (Rev: g.Sum(x => x.TotalAmount), Qty: g.Sum(x => x.Quantity)));

                for (var m = startMonth; m <= endMonth; m = m.AddMonths(1))
                {
                    labels.Add($"{m:MM/yyyy}");
                    revenues.Add(map.TryGetValue((m.Year, m.Month), out var v) ? v.Rev : 0m);
                    units.Add(map.TryGetValue((m.Year, m.Month), out var q) ? q.Qty : 0);
                }
            }
            else
            {
                var startDay = fromDate?.Date ?? today.AddDays(-6);
                var endDay = toDate?.Date ?? today;
                if ((endDay - startDay).TotalDays > 90)
                {
                    startDay = endDay.AddDays(-89);
                }

                var map = list.GroupBy(x => x.SoldAt.Date)
                    .ToDictionary(g => g.Key, g => (Rev: g.Sum(x => x.TotalAmount), Qty: g.Sum(x => x.Quantity)));

                for (var d = startDay; d <= endDay; d = d.AddDays(1))
                {
                    labels.Add($"{d:dd/MM}");
                    revenues.Add(map.TryGetValue(d, out var v) ? v.Rev : 0m);
                    units.Add(map.TryGetValue(d, out var q) ? q.Qty : 0);
                }
            }

            return (labels, revenues, units);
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

            startUtc = fromDate?.Date;
            endExclusiveUtc = toDate?.Date.AddDays(1);
        }

        private static string NormalizeGroupBy(string? groupBy) =>
            groupBy?.ToLowerInvariant() switch
            {
                "month" => "month",
                "year" => "year",
                _ => "day"
            };
    }
}
