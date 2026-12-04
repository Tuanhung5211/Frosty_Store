using Main.Data;
using Main.Helpers;
using Main.Models.Entities;
using Main.Models.Enums;
using Main.Models.ViewModels.Support;
using Main.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Main.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class SupportAdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IOrderFulfillmentService _fulfillmentService;
        private readonly INotificationService _notificationService;
        private readonly ILogger<SupportAdminController> _logger;

        public SupportAdminController(
            ApplicationDbContext context,
            IOrderFulfillmentService fulfillmentService,
            INotificationService notificationService,
            ILogger<SupportAdminController> logger)
        {
            _context = context;
            _fulfillmentService = fulfillmentService;
            _notificationService = notificationService;
            _logger = logger;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? status, string? category, string? priority)
        {
            var query = _context.SupportTickets
                .AsNoTracking()
                .Include(ticket => ticket.User)
                .AsQueryable();

            var selectedStatus = SupportTicketStatus.Open.ToString();
            if (!string.IsNullOrWhiteSpace(status)
                && Enum.TryParse<SupportTicketStatus>(status, true, out var parsedStatus))
            {
                selectedStatus = parsedStatus.ToString();
                query = query.Where(ticket => ticket.Status == selectedStatus);
            }
            else
            {
                selectedStatus = string.Empty;
            }

            var selectedCategory = string.Empty;
            if (!string.IsNullOrWhiteSpace(category))
            {
                selectedCategory = SupportTicketDisplay.NormalizeCategory(category);
                query = query.Where(ticket => ticket.Category == selectedCategory);
            }

            var selectedPriority = string.Empty;
            if (!string.IsNullOrWhiteSpace(priority))
            {
                selectedPriority = SupportTicketDisplay.NormalizePriority(priority);
                query = query.Where(ticket => ticket.Priority == selectedPriority);
            }

            ViewBag.Status = selectedStatus;
            ViewBag.Category = selectedCategory;
            ViewBag.Priority = selectedPriority;

            var tickets = await query
                .OrderByDescending(ticket => ticket.CreatedAt)
                .ThenByDescending(ticket => ticket.Id)
                .ToListAsync();

            // Thống kê tổng hợp Yêu cầu Hoàn tiền (Refund) để hiển thị ngay trên trang Hỗ trợ & Hoàn tiền
            var refundTickets = await _context.SupportTickets
                .AsNoTracking()
                .Where(t => t.Category == SupportTicketCategory.RefundRequest.ToString())
                .Select(t => new { t.Status, t.OrderCode })
                .ToListAsync();

            var allOrderCodes = tickets
                .Select(t => t.OrderCode)
                .Concat(refundTickets.Select(r => r.OrderCode))
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Select(c => c!)
                .Distinct()
                .ToList();

            var ordersByCode = (await _context.Orders
                    .AsNoTracking()
                    .Where(o => allOrderCodes.Contains(o.OrderCode))
                    .Select(o => new { o.OrderCode, o.TotalAmount, o.Status, o.RefundedAt })
                    .ToListAsync())
                .ToDictionary(o => o.OrderCode, StringComparer.OrdinalIgnoreCase);

            var refundTotalAmount = await _context.Orders
                .AsNoTracking()
                .Where(o => o.Status == OrderStatus.Cancelled.ToString() && o.RefundedAt != null)
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0m;

            ViewBag.RefundTotalCount = refundTickets.Count;
            ViewBag.RefundPendingCount = refundTickets.Count(r =>
                r.Status == SupportTicketStatus.Open.ToString() || r.Status == SupportTicketStatus.InProgress.ToString());
            ViewBag.RefundApprovedCount = refundTickets.Count(r => r.Status == SupportTicketStatus.Resolved.ToString());
            ViewBag.RefundRejectedCount = refundTickets.Count(r => r.Status == SupportTicketStatus.Closed.ToString());
            ViewBag.RefundTotalAmount = refundTotalAmount;
            ViewBag.OrderAmountsByCode = ordersByCode.ToDictionary(kv => kv.Key, kv => kv.Value.TotalAmount, StringComparer.OrdinalIgnoreCase);

            return View(tickets);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var ticket = await _context.SupportTickets
                .AsNoTracking()
                .Include(item => item.User)
                .Include(item => item.Messages)
                    .ThenInclude(message => message.SenderUser)
                .FirstOrDefaultAsync(item => item.Id == id);

            if (ticket is null)
            {
                return NotFound();
            }

            Order? relatedOrder = null;
            if (!string.IsNullOrWhiteSpace(ticket.OrderCode))
            {
                relatedOrder = await _context.Orders
                    .AsNoTracking()
                    .Include(order => order.OrderItems)
                    .FirstOrDefaultAsync(order => order.OrderCode == ticket.OrderCode);
            }

            var model = new SupportTicketAdminDetailViewModel
            {
                Ticket = ticket,
                RelatedOrder = relatedOrder,
                Messages = ticket.Messages
                    .OrderBy(message => message.CreatedAt)
                    .ThenBy(message => message.Id)
                    .ToList()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reply(
            int id,
            string? message,
            string status,
            string priority,
            string? adminNote)
        {
            var ticket = await _context.SupportTickets
                .Include(item => item.Messages)
                .Include(item => item.User)
                .FirstOrDefaultAsync(item => item.Id == id);

            if (ticket is null)
            {
                return NotFound();
            }

            var adminId = GetCurrentUserId();
            var oldStatus = ticket.Status;
            var content = (message ?? string.Empty).Trim();
            if (content.Length > 2000)
            {
                content = content[..2000];
            }

            if (content.Length > 0)
            {
                _context.SupportTicketMessages.Add(new SupportTicketMessage
                {
                    SupportTicketId = ticket.Id,
                    SenderUserId = adminId,
                    IsFromAdmin = true,
                    Content = content,
                    CreatedAt = DateTime.UtcNow
                });
            }

            ticket.Status = Enum.TryParse<SupportTicketStatus>(status, true, out var parsedStatus)
                ? parsedStatus.ToString()
                : SupportTicketStatus.InProgress.ToString();

            ticket.Priority = SupportTicketDisplay.NormalizePriority(priority);
            ticket.AdminNote = string.IsNullOrWhiteSpace(adminNote) ? null : adminNote.Trim();
            ticket.UpdatedAt = DateTime.UtcNow;

            if (string.Equals(ticket.Status, SupportTicketStatus.Resolved.ToString(), StringComparison.OrdinalIgnoreCase)
                || string.Equals(ticket.Status, SupportTicketStatus.Closed.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                ticket.ResolvedAt ??= DateTime.UtcNow;
            }
            else
            {
                ticket.ResolvedAt = null;
            }

            await _context.SaveChangesAsync();

            var statusChanged = !string.Equals(oldStatus, ticket.Status, StringComparison.OrdinalIgnoreCase);
            if (ticket.UserId.HasValue && (content.Length > 0 || statusChanged))
            {
                await NotifyUserAsync(
                    ticket,
                    content.Length > 0 ? content : $"Trạng thái yêu cầu đã cập nhật: {SupportTicketDisplay.StatusLabel(ticket.Status)}.");
            }

            TempData["Success"] = $"Đã phản hồi và cập nhật ticket #{ticket.Id}.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RefundRelatedOrder(int id, string? returnUrl = null)
        {
            var ticket = await _context.SupportTickets
                .Include(item => item.User)
                .FirstOrDefaultAsync(item => item.Id == id);

            if (ticket is null)
            {
                return NotFound();
            }

            if (!string.Equals(ticket.Category, SupportTicketCategory.RefundRequest.ToString(), StringComparison.OrdinalIgnoreCase)
                || string.IsNullOrWhiteSpace(ticket.OrderCode))
            {
                TempData["Error"] = "Ticket này không phải yêu cầu hoàn tiền có mã đơn hợp lệ.";
                return RedirectBackOrDetails(id, returnUrl);
            }

            var order = await _context.Orders
                .Include(item => item.OrderItems)
                .FirstOrDefaultAsync(item => item.OrderCode == ticket.OrderCode);

            if (order is null)
            {
                TempData["Error"] = $"Không tìm thấy đơn {ticket.OrderCode}.";
                return RedirectBackOrDetails(id, returnUrl);
            }

            if (ticket.UserId.HasValue && order.UserId != ticket.UserId.Value)
            {
                TempData["Error"] = "Đơn hàng không thuộc người gửi ticket.";
                return RedirectBackOrDetails(id, returnUrl);
            }

            string result;
            try
            {
                if (string.Equals(order.Status, OrderStatus.Completed.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    await _fulfillmentService.RefundAsync(order);
                    result = $"Đã duyệt hoàn tiền {order.TotalAmount:N0} ₫ về Ví Frosty, thu hồi key/thư viện và trừ điểm cho đơn {order.OrderCode}.";
                }
                else if (string.Equals(order.Status, OrderStatus.PendingPayment.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    await _fulfillmentService.CancelPendingAsync(order);
                    result = $"Đã hủy đơn {order.OrderCode} và hoàn phần ví đang giữ.";
                }
                else if (string.Equals(order.Status, OrderStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    result = $"Đơn {order.OrderCode} trước đó đã được hủy/hoàn tiền.";
                }
                else
                {
                    TempData["Error"] = $"Đơn {order.OrderCode} đang ở trạng thái {order.Status}, chưa thể hoàn tiền.";
                    return RedirectBackOrDetails(id, returnUrl);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Hoàn tiền theo ticket {TicketId} cho đơn {OrderCode} thất bại.", ticket.Id, order.OrderCode);
                TempData["Error"] = "Hoàn tiền thất bại. Vui lòng kiểm tra log.";
                return RedirectBackOrDetails(id, returnUrl);
            }

            _context.SupportTicketMessages.Add(new SupportTicketMessage
            {
                SupportTicketId = ticket.Id,
                SenderUserId = GetCurrentUserId(),
                IsFromAdmin = true,
                Content = result,
                CreatedAt = DateTime.UtcNow
            });

            ticket.Status = SupportTicketStatus.Resolved.ToString();
            ticket.ResolvedAt ??= DateTime.UtcNow;
            ticket.UpdatedAt = DateTime.UtcNow;
            ticket.AdminNote = result;
            await _context.SaveChangesAsync();

            if (ticket.UserId.HasValue)
            {
                await NotifyUserAsync(ticket, result);
            }

            TempData["Success"] = result;
            return RedirectBackOrDetails(id, returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectRefund(int id, string? returnUrl = null)
        {
            var ticket = await _context.SupportTickets.FirstOrDefaultAsync(item => item.Id == id);
            if (ticket is null)
            {
                return NotFound();
            }

            const string note = "Yêu cầu hoàn tiền đã bị từ chối sau khi kiểm tra điều kiện đơn hàng.";
            _context.SupportTicketMessages.Add(new SupportTicketMessage
            {
                SupportTicketId = ticket.Id,
                SenderUserId = GetCurrentUserId(),
                IsFromAdmin = true,
                Content = note,
                CreatedAt = DateTime.UtcNow
            });

            ticket.Status = SupportTicketStatus.Closed.ToString();
            ticket.UpdatedAt = DateTime.UtcNow;
            ticket.AdminNote = note;
            await _context.SaveChangesAsync();

            if (ticket.UserId.HasValue)
            {
                await NotifyUserAsync(ticket, note);
            }

            TempData["Success"] = $"Đã từ chối yêu cầu hoàn tiền #{ticket.Id}.";
            return RedirectBackOrDetails(id, returnUrl);
        }

        private IActionResult RedirectBackOrDetails(int id, string? returnUrl)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task NotifyUserAsync(SupportTicket ticket, string content)
        {
            if (!ticket.UserId.HasValue)
            {
                return;
            }

            var notifyContent = content.Length > 450 ? content[..450] + "..." : content;
            var link = Url.Action("Details", "Support", new { area = "", id = ticket.Id })
                       ?? $"/Support/Details/{ticket.Id}";

            await _notificationService.CreateAsync(
                ticket.UserId.Value,
                $"Phản hồi yêu cầu hỗ trợ #{ticket.Id}",
                notifyContent,
                "Support",
                link);
        }

        private int? GetCurrentUserId()
        {
            var value = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(value, out var id) ? id : null;
        }
    }
}
