using Main.Data;
using Main.Models.Enums;
using Main.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Main.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class OrderAdminController : Controller
    {
        private static readonly string[] AllowedStatuses = Enum.GetNames<OrderStatus>();

        private readonly ApplicationDbContext _context;
        private readonly IOrderFulfillmentService _fulfillmentService;

        public OrderAdminController(
            ApplicationDbContext context,
            IOrderFulfillmentService fulfillmentService)
        {
            _context = context;
            _fulfillmentService = fulfillmentService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var orders = await _context.Orders
                .AsNoTracking()
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                .OrderByDescending(o => o.CreatedAt)
                .ThenByDescending(o => o.Id)
                .ToListAsync();

            return View(orders);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(int id, string status)
        {
            if (!AllowedStatuses.Contains(status))
            {
                TempData["Error"] = "Trạng thái không hợp lệ.";
                return RedirectToAction(nameof(Index));
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order is null)
            {
                return NotFound();
            }

            var current = order.Status;
            var isCompleted = string.Equals(current, OrderStatus.Completed.ToString(), StringComparison.OrdinalIgnoreCase);
            var isCancelled = string.Equals(current, OrderStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase);
            var targetCancelled = string.Equals(status, OrderStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase);

            if (string.Equals(current, status, StringComparison.OrdinalIgnoreCase))
            {
                TempData["Success"] = $"Đơn {order.OrderCode} đã ở trạng thái {status}.";
                await transaction.CommitAsync();
                return RedirectToAction(nameof(Index));
            }

            if (isCancelled)
            {
                TempData["Error"] = "Đơn đã hủy không thể đổi trạng thái.";
                await transaction.RollbackAsync();
                return RedirectToAction(nameof(Index));
            }

            if (isCompleted)
            {
                // Completed -> Cancelled = hoàn tiền + thu hồi key/library + trừ điểm.
                if (!targetCancelled)
                {
                    TempData["Error"] = "Đơn đã hoàn tất chỉ có thể chuyển sang Hủy/Hoàn tiền.";
                    await transaction.RollbackAsync();
                    return RedirectToAction(nameof(Index));
                }

                await _fulfillmentService.RefundAsync(order);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                TempData["Success"] = $"Đã hoàn tiền đơn {order.OrderCode}, thu hồi key/library và trừ lại điểm thưởng.";
                return RedirectToAction(nameof(Index));
            }

            // Đơn đang chờ thanh toán (PendingPayment hoặc dữ liệu cũ "Pending").
            if (targetCancelled)
            {
                await _fulfillmentService.CancelPendingAsync(order);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                TempData["Success"] = order.WalletAmount > 0
                    ? $"Đã hủy đơn {order.OrderCode} và hoàn {order.WalletAmount:N0}đ về ví."
                    : $"Đã hủy đơn {order.OrderCode}.";
                return RedirectToAction(nameof(Index));
            }

            if (string.Equals(status, OrderStatus.Completed.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                await _fulfillmentService.CompleteAsync(order);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
                TempData["Success"] = $"Đã xác nhận thanh toán đơn {order.OrderCode}, cấp game vào thư viện.";
                return RedirectToAction(nameof(Index));
            }

            order.Status = status;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["Success"] = $"Đã cập nhật đơn {order.OrderCode} sang {status}.";
            return RedirectToAction(nameof(Index));
        }
    }
}
