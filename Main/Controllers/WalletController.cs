using Main.Data;
using Main.Helpers;
using Main.Models.Entities;
using Main.Models.ViewModels.Wallet;
using Main.Services;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Security.Claims;

namespace Main.Controllers
{
    [Authorize]
    public class WalletController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<WalletController> _logger;
        private readonly IValidator<decimal> _topUpValidator;
        private readonly INotificationService _notificationService;

        public WalletController(
            ApplicationDbContext context,
            IConfiguration configuration,
            ILogger<WalletController> logger,
            IValidator<decimal> topUpValidator,
            INotificationService notificationService)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;
            _topUpValidator = topUpValidator;
            _notificationService = notificationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            if (!TryGetUserId(out var userId))
            {
                return Challenge();
            }

            var wallet = await _context.Wallets
                .AsNoTracking()
                .FirstOrDefaultAsync(w => w.UserId == userId);

            var history = await _context.TopUpRequests
                .AsNoTracking()
                .Where(t => t.UserId == userId)
                .OrderByDescending(t => t.CreatedAt)
                .ThenByDescending(t => t.Id)
                .Take(20)
                .ToListAsync();

            var model = new WalletViewModel
            {
                Balance = wallet?.Balance ?? 0m,
                History = history
            };

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> TopUp()
        {
            if (!TryGetUserId(out var userId))
            {
                return Challenge();
            }

            var wallet = await _context.Wallets
                .AsNoTracking()
                .FirstOrDefaultAsync(w => w.UserId == userId);

            return View(new WalletViewModel { Balance = wallet?.Balance ?? 0m });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateTopUp(decimal amount)
        {
            if (!TryGetUserId(out var userId))
            {
                return Challenge();
            }

            // FluentValidation: giới hạn số tiền nạp 10.000 - 50.000.000.
            var validation = await _topUpValidator.ValidateAsync(amount);

            if (!validation.IsValid)
            {
                TempData["Error"] = validation.Errors.First().ErrorMessage;
                return RedirectToAction(nameof(Index));
            }

            var topUp = new TopUpRequest
            {
                UserId = userId,
                Amount = amount,
                Status = "Pending",
                Description = "Nạp tiền vào ví",
                CreatedAt = DateTime.UtcNow
            };

            _context.TopUpRequests.Add(topUp);
            await _context.SaveChangesAsync();

            return View("TopUpQr", BuildQrModel(topUp));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SimulateTopUp(int topUpId)
        {
            if (!TryGetUserId(out var userId))
            {
                return Challenge();
            }

            var topUp = await _context.TopUpRequests
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == topUpId
                                          && t.UserId == userId
                                          && t.Status == "Pending");

            if (topUp is null)
            {
                TempData["Error"] = "Không tìm thấy giao dịch nạp tiền đang chờ xử lý.";
                return RedirectToAction(nameof(Index));
            }

            await using (var transaction = await _context.Database.BeginTransactionAsync())
            {
                try
                {
                    // Update có điều kiện: chỉ một request đầu tiên được phép Completed.
                    var rowsAffected = await _context.TopUpRequests
                        .Where(t => t.Id == topUpId && t.UserId == userId && t.Status == "Pending")
                        .ExecuteUpdateAsync(setters => setters
                            .SetProperty(t => t.Status, "Completed")
                            .SetProperty(t => t.CompletedAt, DateTime.UtcNow));

                    if (rowsAffected == 0)
                    {
                        await transaction.RollbackAsync();
                        TempData["Error"] = "Giao dịch đã được xử lý.";
                        return RedirectToAction(nameof(Index));
                    }

                    var wallet = await _context.Wallets.FirstOrDefaultAsync(w => w.UserId == userId);

                    if (wallet is null)
                    {
                        wallet = new Wallet { UserId = userId, Balance = 0m };
                        _context.Wallets.Add(wallet);
                    }

                    wallet.Balance += topUp.Amount;

                    // Đồng bộ số dư sang User.WalletBalance để header/modal dùng chung.
                    var toppingUser = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
                    if (toppingUser is not null)
                        toppingUser.WalletBalance = wallet.Balance;

                    await _context.SaveChangesAsync();
                    await transaction.CommitAsync();
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();
                    _logger.LogError(ex, "Nạp tiền cho TopUp {TopUpId} thất bại.", topUpId);
                    TempData["Error"] = "Nạp tiền thất bại, vui lòng thử lại.";
                    return RedirectToAction(nameof(Index));
                }
            }

            var viAmount = topUp.Amount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"));

            try
            {
                await _notificationService.CreateAsync(
                    userId,
                    "Nạp tiền thành công",
                    $"Bạn đã nạp {viAmount} ₫ vào ví.",
                    "TopUp",
                    "/Wallet");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Tạo thông báo cho TopUp {TopUpId} thất bại.", topUpId);
            }

            var vi = CultureInfo.GetCultureInfo("vi-VN");
            TempData["Success"] = $"Đã nạp {topUp.Amount.ToString("N0", vi)} ₫ vào ví.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Payment(int id)
        {
            if (!TryGetUserId(out var userId))
            {
                return Challenge();
            }

            var topUp = await _context.TopUpRequests
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == id
                                          && t.UserId == userId
                                          && t.Status == "Pending");

            if (topUp is null)
            {
                return NotFound();
            }

            return View("TopUpQr", BuildQrModel(topUp));
        }

        private TopUpQrViewModel BuildQrModel(TopUpRequest topUp)
        {
            var bankId = _configuration["Payment:BankId"] ?? "970436";
            var accountNo = _configuration["Payment:AccountNo"] ?? "0000000000";
            var accountName = _configuration["Payment:AccountName"] ?? "FROSTY STORE";
            var description = $"TOPUP-{topUp.Id}";

            var qrBytes = VietQrHelper.GenerateQrCode(
                bankId,
                accountNo,
                accountName,
                topUp.Amount,
                description);

            return new TopUpQrViewModel
            {
                TopUpId = topUp.Id,
                Amount = topUp.Amount,
                QrCodeBase64 = Convert.ToBase64String(qrBytes),
                Description = description
            };
        }

        private bool TryGetUserId(out int userId)
        {
            var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(userIdValue, out userId);
        }
    }
}
