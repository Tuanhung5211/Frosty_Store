using Main.Data;
using Main.Models.Enums;
using Main.Models.ViewModels.Order;
using Main.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Main.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IOrderFulfillmentService _fulfillmentService;

        public OrderController(
            ApplicationDbContext context,
            IOrderFulfillmentService fulfillmentService)
        {
            _context = context;
            _fulfillmentService = fulfillmentService;
        }

        // Legacy checkout đã được thay bằng luồng duy nhất /Home/Cart -> /Home/Checkout.
        // Giữ route để request cũ (GET hoặc POST) được chuyển hướng an toàn.
        [HttpGet]
        [HttpPost]
        public IActionResult Checkout() => RedirectToAction("Cart", "Home");

        [HttpGet]
        public async Task<IActionResult> History()
        {
            var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdValue, out var userId))
            {
                return Challenge();
            }

            var orders = await _context.Orders
                .AsNoTracking()
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Game)
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.CreatedAt)
                .ThenByDescending(o => o.Id)
                .ToListAsync();

            var items = orders
                .Select(o => new OrderHistoryItemViewModel
                {
                    Id = o.Id,
                    OrderCode = o.OrderCode,
                    CreatedAt = o.CreatedAt,
                    TotalAmount = o.TotalAmount,
                    Status = o.Status,
                    ItemCount = o.OrderItems.Sum(oi => oi.Quantity),
                    Items = o.OrderItems
                        .Select(oi => new OrderHistoryItemDetail
                        {
                            GameTitle = oi.Game.Title,
                            Quantity = oi.Quantity,
                            UnitPrice = oi.UnitPrice
                        })
                        .ToList()
                })
                .ToList();

            var model = new OrderHistoryViewModel
            {
                Orders = items,
                TotalOrders = items.Count,
                TotalSpent = items
                    .Where(i => string.Equals(i.Status, OrderStatus.Completed.ToString(), StringComparison.OrdinalIgnoreCase))
                    .Sum(i => i.TotalAmount)
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Receipt(string orderCode)
        {
            var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(userIdValue, out var userId))
            {
                return Challenge();
            }

            if (string.IsNullOrWhiteSpace(orderCode))
            {
                return NotFound();
            }

            var orderQuery = _context.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                .ThenInclude(item => item.Game);

            var order = await orderQuery
                .FirstOrDefaultAsync(o => o.OrderCode == orderCode && o.UserId == userId);

            // Các thông báo được tạo trước đây có thể chứa ID số thay vì mã FS... .
            if (order is null && int.TryParse(orderCode, out var legacyOrderId))
            {
                order = await orderQuery.FirstOrDefaultAsync(o => o.Id == legacyOrderId && o.UserId == userId);
            }

            if (order is null)
            {
                return NotFound();
            }

            var isCompleted = string.Equals(
                order.Status, OrderStatus.Completed.ToString(), StringComparison.OrdinalIgnoreCase);

            // Đơn Completed cũ có thể chưa có key (trước khi nâng cấp) — bổ sung idempotent.
            if (isCompleted)
            {
                await _fulfillmentService.EnsureKeysAsync(order);
                await _context.SaveChangesAsync();
            }

            var keysByGame = (await _context.GameKeys
                    .AsNoTracking()
                    .Where(key => key.OrderId == order.Id)
                    .ToListAsync())
                .GroupBy(key => key.GameId)
                .ToDictionary(group => group.Key, group => group.ToList());

            var paymentMethod = order.PaymentMethod ?? string.Empty;
            var paymentLabel = paymentMethod switch
            {
                "Wallet" => "Ví Frosty",
                "Split" => "Ví Frosty + VietQR",
                "VietQR" => "VietQR",
                _ => "—"
            };

            var points = order.RewardPointsAwarded > 0
                ? order.RewardPointsAwarded
                : isCompleted ? OrderFulfillmentService.PointsFor(order.TotalAmount) : 0;

            var model = new OrderReceiptViewModel
            {
                OrderCode = order.OrderCode,
                Status = order.Status,
                PaymentMethod = paymentMethod,
                PaymentMethodLabel = paymentLabel,
                CustomerName = order.User?.FullName ?? string.Empty,
                CustomerEmail = order.CustomerEmail ?? order.User?.Email ?? string.Empty,
                CreatedAt = order.CreatedAt,
                PaidAt = order.PaidAt,
                RefundedAt = order.RefundedAt,
                TermsAcceptedAt = order.TermsAcceptedAt,
                TotalAmount = order.TotalAmount,
                WalletAmount = order.WalletAmount,
                QrAmount = Math.Max(0, order.TotalAmount - order.WalletAmount),
                RewardPoints = points,
                IsCompleted = isCompleted,
                IsRefunded = string.Equals(order.Status, OrderStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase)
                             || order.RefundedAt.HasValue,
                Items = order.OrderItems
                    .OrderBy(item => item.Id)
                    .Select(item => new OrderReceiptItemViewModel
                    {
                        GameTitle = item.Game?.Title ?? $"Game #{item.GameId}",
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice,
                        Keys = keysByGame.TryGetValue(item.GameId, out var keys)
                            ? keys.Select(key => new OrderReceiptKeyViewModel
                            {
                                Key = key.Key,
                                Status = key.Status
                            }).ToList()
                            : new List<OrderReceiptKeyViewModel>()
                    })
                    .ToList()
            };

            return View(model);
        }

        // Legacy payment confirmation đã bỏ; mọi thanh toán đi qua Home/CheckPayment hoặc webhook.
        [HttpGet]
        [HttpPost]
        public IActionResult SimulatePayment() => RedirectToAction("Cart", "Home");
    }
}
