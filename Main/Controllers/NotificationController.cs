using Main.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace Main.Controllers
{
    [Authorize]
    public class NotificationController : Controller
    {
        private readonly INotificationService _notificationService;

        public NotificationController(INotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();

            if (userId is null)
            {
                return Challenge();
            }

            var notifications = await _notificationService.GetMyRecentAsync(userId.Value, 50);
            await _notificationService.MarkAllAsReadAsync(userId.Value);

            return View(notifications);
        }

        [HttpGet]
        public async Task<IActionResult> Open(int id)
        {
            var userId = GetCurrentUserId();
            if (userId is null)
            {
                return Challenge();
            }

            var notifications = await _notificationService.GetMyRecentAsync(userId.Value, 50);
            var target = notifications.FirstOrDefault(n => n.Id == id);
            await _notificationService.MarkAsReadAsync(id, userId.Value);

            if (target is not null && !string.IsNullOrWhiteSpace(target.Link) && Url.IsLocalUrl(target.Link))
            {
                return Redirect(target.Link);
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> UnreadCount()
        {
            var userId = GetCurrentUserId();
            if (userId is null)
            {
                return Unauthorized(new { count = 0 });
            }

            var count = await _notificationService.GetUnreadCountAsync(userId.Value);
            return Ok(new { count });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkRead(int id)
        {
            var userId = GetCurrentUserId();

            if (userId is null)
            {
                return Challenge();
            }

            await _notificationService.MarkAsReadAsync(id, userId.Value);

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAllRead()
        {
            var userId = GetCurrentUserId();

            if (userId is null)
            {
                return Challenge();
            }

            await _notificationService.MarkAllAsReadAsync(userId.Value);

            TempData["Success"] = "Đã đánh dấu tất cả thông báo là đã đọc.";

            return RedirectToAction(nameof(Index));
        }

        private int? GetCurrentUserId()
        {
            var value = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return int.TryParse(value, out var id) ? id : null;
        }
    }
}
