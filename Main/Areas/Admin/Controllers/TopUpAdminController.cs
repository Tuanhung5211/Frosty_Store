using Main.Data;
using Main.Models.Entities;
using Main.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Main.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class TopUpAdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly INotificationService _notificationService;

        public TopUpAdminController(ApplicationDbContext context, INotificationService notificationService)
        {
            _context = context;
            _notificationService = notificationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? status)
        {
            var query = _context.TopUpRequests
                .AsNoTracking()
                .Include(t => t.User)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
            {
                query = query.Where(t => t.Status == status);
            }

            var requests = await query
                .OrderByDescending(t => t.CreatedAt)
                .ThenByDescending(t => t.Id)
                .ToListAsync();

            ViewBag.CurrentStatus = status;

            return View(requests);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Approve(int id)
        {
            var topUp = await _context.TopUpRequests
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == id && t.Status == "Pending");

            if (topUp is null)
            {
                TempData["Error"] = "Không tìm thấy yêu cầu nạp tiền đang chờ duyệt.";
                return RedirectToAction(nameof(Index));
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Chỉ một Admin duyệt thành công; request còn lại nhận rowsAffected = 0.
                var rowsAffected = await _context.TopUpRequests
                    .Where(t => t.Id == id && t.Status == "Pending")
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(t => t.Status, "Completed")
                        .SetProperty(t => t.CompletedAt, DateTime.UtcNow));

                if (rowsAffected == 0)
                {
                    await transaction.RollbackAsync();
                    TempData["Error"] = "Yêu cầu đã được xử lý bởi quản trị viên khác.";
                    return RedirectToAction(nameof(Index));
                }

                var wallet = await _context.Wallets.FirstOrDefaultAsync(w => w.UserId == topUp.UserId);

                if (wallet is null)
                {
                    wallet = new Wallet { UserId = topUp.UserId, Balance = 0m };
                    _context.Wallets.Add(wallet);
                }

                wallet.Balance += topUp.Amount;

                // Giữ User.WalletBalance khớp với Wallet.Balance để hiển thị header/modal.
                var toppingUser = await _context.Users.FirstOrDefaultAsync(u => u.Id == topUp.UserId);
                if (toppingUser is not null)
                    toppingUser.WalletBalance = wallet.Balance;

                await _context.SaveChangesAsync();

                await _notificationService.CreateAsync(
                    topUp.UserId,
                    "Nạp tiền được duyệt",
                    $"Yêu cầu nạp {topUp.Amount:N0} ₫ đã được duyệt.",
                    "TopUp",
                    "/Wallet");

                await transaction.CommitAsync();

                TempData["Success"] = $"Đã duyệt yêu cầu TOPUP-{topUp.Id}.";
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                TempData["Error"] = "Duyệt yêu cầu thất bại, vui lòng thử lại.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reject(int id, string reason)
        {
            var topUp = await _context.TopUpRequests
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == id && t.Status == "Pending");

            if (topUp is null)
            {
                TempData["Error"] = "Không tìm thấy yêu cầu nạp tiền đang chờ duyệt.";
                return RedirectToAction(nameof(Index));
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var rejectReason = string.IsNullOrWhiteSpace(reason) ? "Bị từ chối" : reason.Trim();

                var rowsAffected = await _context.TopUpRequests
                    .Where(t => t.Id == id && t.Status == "Pending")
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(t => t.Status, "Rejected")
                        .SetProperty(t => t.Description, rejectReason)
                        .SetProperty(t => t.CompletedAt, DateTime.UtcNow));

                if (rowsAffected == 0)
                {
                    await transaction.RollbackAsync();
                    TempData["Error"] = "Yêu cầu đã được xử lý bởi quản trị viên khác.";
                    return RedirectToAction(nameof(Index));
                }

                await _notificationService.CreateAsync(
                    topUp.UserId,
                    "Yêu cầu nạp tiền bị từ chối",
                    $"Yêu cầu nạp {topUp.Amount:N0} ₫ bị từ chối. Lý do: {rejectReason}",
                    "TopUp",
                    "/Wallet");

                await transaction.CommitAsync();

                TempData["Success"] = $"Đã từ chối yêu cầu TOPUP-{topUp.Id}.";
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                TempData["Error"] = "Từ chối yêu cầu thất bại, vui lòng thử lại.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
