using FluentValidation;
using Main.Data;
using Main.Helpers;
using Main.Models.Entities;
using Main.Models.Enums;
using Main.Models.ViewModels.Support;
using Main.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Main.Controllers
{
    public class SupportController : Controller
    {
        private const long MaxAttachmentBytes = 5 * 1024 * 1024;
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        private readonly ApplicationDbContext _context;
        private readonly IValidator<SupportTicketViewModel> _validator;
        private readonly IWebHostEnvironment _environment;
        private readonly IImageValidator _imageValidator;
        private readonly INotificationService _notificationService;

        public SupportController(
            ApplicationDbContext context,
            IValidator<SupportTicketViewModel> validator,
            IWebHostEnvironment environment,
            IImageValidator imageValidator,
            INotificationService notificationService)
        {
            _context = context;
            _validator = validator;
            _environment = environment;
            _imageValidator = imageValidator;
            _notificationService = notificationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = new SupportTicketViewModel();
            await PopulateAsync(model, GetCurrentUserId());
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequestSizeLimit(6 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 6 * 1024 * 1024)]
        public async Task<IActionResult> Index(SupportTicketViewModel model)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return RedirectToAction("Login", "Auth", new { returnUrl = "/Support" });
            }

            var validation = await _validator.ValidateAsync(model);
            if (!validation.IsValid)
            {
                foreach (var error in validation.Errors)
                {
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                }
            }

            var orderCode = string.IsNullOrWhiteSpace(model.OrderCode)
                ? null
                : model.OrderCode.Trim().ToUpperInvariant();

            if (orderCode is { Length: > 30 })
            {
                ModelState.AddModelError(nameof(model.OrderCode), "Mã đơn tối đa 30 ký tự.");
            }

            // Nếu mã đơn đã tồn tại nhưng thuộc tài khoản khác thì không cho liên kết.
            if (!string.IsNullOrWhiteSpace(orderCode) && userId.HasValue)
            {
                var ownerId = await _context.Orders
                    .AsNoTracking()
                    .Where(order => order.OrderCode == orderCode)
                    .Select(order => (int?)order.UserId)
                    .FirstOrDefaultAsync();

                if (ownerId.HasValue && ownerId.Value != userId.Value)
                {
                    ModelState.AddModelError(nameof(model.OrderCode), "Mã đơn không thuộc tài khoản của bạn.");
                }
            }

            string? attachmentUrl = null;
            if (model.Attachment is { Length: > 0 })
            {
                var extension = Path.GetExtension(model.Attachment.FileName).ToLowerInvariant();

                if (!AllowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError(nameof(model.Attachment), "Chỉ chấp nhận ảnh JPG, PNG hoặc WebP.");
                }
                else if (model.Attachment.Length > MaxAttachmentBytes)
                {
                    ModelState.AddModelError(nameof(model.Attachment), "Ảnh đính kèm tối đa 5MB.");
                }
                else
                {
                    await using var probe = model.Attachment.OpenReadStream();
                    if (!_imageValidator.IsValidImage(probe, model.Attachment.FileName))
                    {
                        ModelState.AddModelError(nameof(model.Attachment), "File tải lên không phải ảnh hợp lệ.");
                    }
                    else
                    {
                        attachmentUrl = await SaveAttachmentAsync(model.Attachment, extension);
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                await PopulateAsync(model, userId);
                return View(model);
            }

            var ticket = new SupportTicket
            {
                UserId = userId,
                Email = model.Email.Trim(),
                Subject = model.Subject.Trim(),
                Message = model.Message.Trim(),
                Category = SupportTicketDisplay.NormalizeCategory(model.Category),
                Priority = SupportPriority.Medium.ToString(),
                Status = SupportTicketStatus.Open.ToString(),
                OrderCode = orderCode,
                AttachmentUrl = attachmentUrl,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.SupportTickets.Add(ticket);
            await _context.SaveChangesAsync();

            if (ticket.UserId.HasValue)
            {
                await _notificationService.CreateAsync(
                    ticket.UserId.Value,
                    $"Đã gửi yêu cầu hỗ trợ #{ticket.Id}",
                    $"Chúng tôi đã tiếp nhận yêu cầu \"{ticket.Subject}\" và sẽ phản hồi sớm nhất.",
                    "Support",
                    Url.Action(nameof(Details), new { id = ticket.Id }) ?? $"/Support/Details/{ticket.Id}");
            }

            TempData["Success"] = $"Yêu cầu hỗ trợ #{ticket.Id} đã được gửi. Chúng tôi sẽ phản hồi trong 24 giờ.";

            return RedirectToAction(nameof(Details), new { id = ticket.Id });
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Challenge();
            }

            var ticket = await _context.SupportTickets
                .AsNoTracking()
                .Include(item => item.User)
                .Include(item => item.Messages)
                    .ThenInclude(message => message.SenderUser)
                .FirstOrDefaultAsync(item => item.Id == id && item.UserId == userId.Value);

            if (ticket is null)
            {
                return NotFound();
            }

            var model = new SupportTicketDetailsViewModel
            {
                Ticket = ticket,
                Messages = ticket.Messages
                    .OrderBy(message => message.CreatedAt)
                    .ThenBy(message => message.Id)
                    .ToList()
            };

            return View(model);
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reply(int id, string? message)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Challenge();
            }

            var ticket = await _context.SupportTickets
                .Include(item => item.Messages)
                .FirstOrDefaultAsync(item => item.Id == id && item.UserId == userId.Value);

            if (ticket is null)
            {
                return NotFound();
            }

            if (SupportTicketDisplay.IsClosed(ticket.Status))
            {
                TempData["Error"] = "Ticket đã đóng, không thể gửi thêm phản hồi.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var content = (message ?? string.Empty).Trim();
            if (content.Length == 0)
            {
                TempData["Error"] = "Vui lòng nhập nội dung phản hồi.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (content.Length > 2000)
            {
                content = content[..2000];
            }

            _context.SupportTicketMessages.Add(new SupportTicketMessage
            {
                SupportTicketId = ticket.Id,
                SenderUserId = userId.Value,
                IsFromAdmin = false,
                Content = content,
                CreatedAt = DateTime.UtcNow
            });

            // Khách phản hồi lại ticket đã resolved/waiting => mở lại để admin tiếp nhận.
            if (string.Equals(ticket.Status, SupportTicketStatus.WaitingForUser.ToString(), StringComparison.OrdinalIgnoreCase)
                || string.Equals(ticket.Status, SupportTicketStatus.Resolved.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                ticket.Status = SupportTicketStatus.InProgress.ToString();
                ticket.ResolvedAt = null;
            }

            ticket.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã gửi phản hồi cho bộ phận hỗ trợ.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmResolved(int id)
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Challenge();
            }

            var ticket = await _context.SupportTickets
                .FirstOrDefaultAsync(item => item.Id == id && item.UserId == userId.Value);

            if (ticket is null)
            {
                return NotFound();
            }

            if (!SupportTicketDisplay.IsClosed(ticket.Status))
            {
                ticket.Status = SupportTicketStatus.Closed.ToString();
                ticket.ResolvedAt = ticket.ResolvedAt ?? DateTime.UtcNow;
                ticket.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                TempData["Success"] = "Cảm ơn bạn! Ticket đã được đóng.";
            }

            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task PopulateAsync(SupportTicketViewModel model, int? userId)
        {
            if (!userId.HasValue)
            {
                return;
            }

            model.MyTickets = await _context.SupportTickets
                .AsNoTracking()
                .Where(ticket => ticket.UserId == userId.Value)
                .OrderByDescending(ticket => ticket.CreatedAt)
                .ThenByDescending(ticket => ticket.Id)
                .ToListAsync();

            model.MyOrderCodes = await _context.Orders
                .AsNoTracking()
                .Where(order => order.UserId == userId.Value)
                .OrderByDescending(order => order.CreatedAt)
                .Select(order => order.OrderCode)
                .Take(50)
                .ToListAsync();

            if (string.IsNullOrWhiteSpace(model.Email))
            {
                model.Email = await _context.Users
                    .AsNoTracking()
                    .Where(user => user.Id == userId.Value)
                    .Select(user => user.Email)
                    .FirstOrDefaultAsync() ?? string.Empty;
            }
        }

        private async Task<string?> SaveAttachmentAsync(IFormFile file, string extension)
        {
            try
            {
                var folder = Path.Combine(_environment.WebRootPath, "uploads", "support");
                Directory.CreateDirectory(folder);

                var fileName = $"{Guid.NewGuid():N}{extension}";
                var path = Path.Combine(folder, fileName);

                await using var target = new FileStream(path, FileMode.CreateNew);
                await using var source = file.OpenReadStream();
                await source.CopyToAsync(target);

                return $"/uploads/support/{fileName}";
            }
            catch
            {
                ModelState.AddModelError("Attachment", "Không thể lưu ảnh đính kèm. Vui lòng thử lại.");
                return null;
            }
        }

        private int? GetCurrentUserId()
        {
            var value = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(value, out var id) ? id : null;
        }
    }
}
