using Main.Data;
using Main.Models.Entities;
using Main.Models.Enums;
using Main.Models.ViewModels.Admin;
using Main.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Main.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class RefundAdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IOrderFulfillmentService _fulfillmentService;
        private readonly INotificationService _notificationService;
        private readonly ILogger<RefundAdminController> _logger;

        public RefundAdminController(
            ApplicationDbContext context,
            IOrderFulfillmentService fulfillmentService,
            INotificationService notificationService,
            ILogger<RefundAdminController> logger)
        {
            _context = context;
            _fulfillmentService = fulfillmentService;
            _notificationService = notificationService;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Index(string status = "all", DateTime? fromDate = null, DateTime? toDate = null)
        {
            return RedirectToAction("Index", "SupportAdmin", new { area = "Admin", category = "RefundRequest" });
        }

        [HttpGet]
        public IActionResult LegacyIndex() => RedirectToAction("Index", "SupportAdmin", new { area = "Admin", category = "RefundRequest" });

        private async Task<IActionResult> UnusedOldIndex(string status = "all", DateTime? fromDate = null, DateTime? toDate = null)
        {
            if (fromDate.HasValue && toDate.HasValue && fromDate.Value.Date > toDate.Value.Date)
            {
                (fromDate, toDate) = (toDate, fromDate);
            }

            status = (status ?? "all").Trim().ToLowerInvariant();

            var query = _context.SupportTickets
                .AsNoTracking()
                .Include(t => t.User)
                .Where(t => t.Category == SupportTicketCategory.RefundRequest.ToString());

            if (fromDate.HasValue)
            {
                var startUtc = DateTime.SpecifyKind(fromDate.Value.Date, DateTimeKind.Utc);
                query = query.Where(t => t.CreatedAt >= startUtc);
            }

            if (toDate.HasValue)
            {
                var endUtc = DateTime.SpecifyKind(toDate.Value.Date.AddDays(1), DateTimeKind.Utc);
                query = query.Where(t => t.CreatedAt < endUtc);
            }

            var tickets = await query
                .OrderByDescending(t => t.CreatedAt)
                .ToListAsync();

            var orderCodes = tickets
                .Where(t => !string.IsNullOrWhiteSpace(t.OrderCode))
                .Select(t => t.OrderCode!)
                .Distinct()
                .ToList();

            var ordersByCode = (await _context.Orders
                    .AsNoTracking()
                    .Include(o => o.OrderItems)
                    .ThenInclude(oi => oi.Game)
                    .Where(o => orderCodes.Contains(o.OrderCode))
                    .ToListAsync())
                .ToDictionary(o => o.OrderCode, StringComparer.OrdinalIgnoreCase);

            var allRows = tickets.Select(t =>
            {
                ordersByCode.TryGetValue(t.OrderCode ?? string.Empty, out var order);
                var gamesSummary = order is null
                    ? "—"
                    : string.Join(", ", order.OrderItems.Select(oi => oi.Game?.Title ?? $"Game #{oi.GameId}"));

                return new RefundRequestRowViewModel
                {
                    TicketId = t.Id,
                    Subject = t.Subject,
                    Reason = t.Message,
                    TicketStatus = t.Status,
                    CustomerName = t.User?.Username ?? t.Email,
                    CustomerEmail = t.Email,
                    RequestedAt = t.CreatedAt,
                    ResolvedAt = t.ResolvedAt,
                    OrderCode = t.OrderCode ?? "—",
                    OrderStatus = order?.Status ?? "Unknown",
                    PaymentMethod = order?.PaymentMethod ?? "—",
                    OrderAmount = order?.TotalAmount ?? 0m,
                    WalletAmount = order?.WalletAmount ?? 0m,
                    GamesSummary = gamesSummary
                };
            }).ToList();

            bool IsPending(RefundRequestRowViewModel r) =>
                r.TicketStatus is "Open" or "InProgress";
            bool IsApproved(RefundRequestRowViewModel r) =>
                r.TicketStatus == "Resolved";
            bool IsRejected(RefundRequestRowViewModel r) =>
                r.TicketStatus == "Closed";

            var filtered = status switch
            {
                "pending" => allRows.Where(IsPending).ToList(),
                "approved" => allRows.Where(IsApproved).ToList(),
                "rejected" => allRows.Where(IsRejected).ToList(),
                _ => allRows
            };

            var model = new RefundDashboardViewModel
            {
                StatusFilter = status,
                FromDate = fromDate,
                ToDate = toDate,
                TotalRequests = allRows.Count,
                PendingCount = allRows.Count(IsPending),
                ApprovedCount = allRows.Count(IsApproved),
                RejectedCount = allRows.Count(IsRejected),
                TotalRefundedAmount = allRows.Where(IsApproved).Sum(r => r.OrderAmount),
                PendingRefundAmount = allRows.Where(IsPending).Sum(r => r.OrderAmount),
                Items = filtered
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id, string? adminNote)
        {
            var ticket = await _context.SupportTickets.FirstOrDefaultAsync(t => t.Id == id);
            if (ticket is null)
            {
                return NotFound();
            }

            if (string.IsNullOrWhiteSpace(ticket.OrderCode))
            {
                TempData["Error"] = $"Ticket #{id} không có mã đơn hàng để hoàn tiền.";
                return RedirectToAction(nameof(Index));
            }

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.OrderCode == ticket.OrderCode);

            if (order is null)
            {
                TempData["Error"] = $"Không tìm thấy đơn {ticket.OrderCode}.";
                return RedirectToAction(nameof(Index));
            }

            if (ticket.UserId.HasValue && order.UserId != ticket.UserId.Value)
            {
                TempData["Error"] = "Đơn hàng không thuộc tài khoản gửi yêu cầu.";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                if (string.Equals(order.Status, OrderStatus.Completed.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    await _fulfillmentService.RefundAsync(order);
                }
                else if (string.Equals(order.Status, OrderStatus.PendingPayment.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    await _fulfillmentService.CancelPendingAsync(order);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Duyệt hoàn tiền ticket #{TicketId} thất bại.", id);
                TempData["Error"] = "Không thể hoàn tiền. Vui lòng kiểm tra log.";
                return RedirectToAction(nameof(Index));
            }

            var note = string.IsNullOrWhiteSpace(adminNote)
                ? $"Admin đã duyệt hoàn tiền {order.TotalAmount:N0} ₫ cho đơn {order.OrderCode}. Tiền đã được cộng vào Ví Frosty của bạn."
                : adminNote.Trim();

            ticket.Status = SupportTicketStatus.Resolved.ToString();
            ticket.ResolvedAt = DateTime.UtcNow;
            ticket.AdminNote = note;
            ticket.UpdatedAt = DateTime.UtcNow;

            _context.SupportTicketMessages.Add(new SupportTicketMessage
            {
                SupportTicketId = ticket.Id,
                SenderUserId = GetCurrentUserId(),
                IsFromAdmin = true,
                Content = note,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            if (ticket.UserId.HasValue)
            {
                await _notificationService.CreateAsync(
                    ticket.UserId.Value,
                    $"Hoàn tiền đơn {order.OrderCode} đã được duyệt",
                    note,
                    "Support",
                    $"/Support/Details/{ticket.Id}");
            }

            TempData["Success"] = $"Đã duyệt hoàn tiền đơn {order.OrderCode} ({order.TotalAmount:N0} ₫).";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string? adminNote)
        {
            var ticket = await _context.SupportTickets.FirstOrDefaultAsync(t => t.Id == id);
            if (ticket is null)
            {
                return NotFound();
            }

            var note = string.IsNullOrWhiteSpace(adminNote)
                ? $"Yêu cầu hoàn tiền cho đơn {ticket.OrderCode} đã bị từ chối theo chính sách cửa hàng."
                : adminNote.Trim();

            ticket.Status = SupportTicketStatus.Closed.ToString();
            ticket.ResolvedAt = DateTime.UtcNow;
            ticket.AdminNote = note;
            ticket.UpdatedAt = DateTime.UtcNow;

            _context.SupportTicketMessages.Add(new SupportTicketMessage
            {
                SupportTicketId = ticket.Id,
                SenderUserId = GetCurrentUserId(),
                IsFromAdmin = true,
                Content = note,
                CreatedAt = DateTime.UtcNow
            });

            await _context.SaveChangesAsync();

            if (ticket.UserId.HasValue)
            {
                await _notificationService.CreateAsync(
                    ticket.UserId.Value,
                    $"Yêu cầu hoàn tiền #{ticket.Id} bị từ chối",
                    note,
                    "Support",
                    $"/Support/Details/{ticket.Id}");
            }

            TempData["Success"] = $"Đã từ chối yêu cầu hoàn tiền #{ticket.Id} (không hoàn tiền).";
            return RedirectToAction(nameof(Index));
        }

        private int? GetCurrentUserId()
        {
            var val = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(val, out var id) ? id : null;
        }
    }
}
