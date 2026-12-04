using System.Security.Claims;
using FrostyStore.Helpers;
using FrostyStore.Models;
using Main.Data;
using Main.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Main.Controllers
{
    /// <summary>
    /// Giỏ hàng dùng chung cho Store Frosty và phân hệ Bootstrap — lưu trong
    /// bảng CartItems qua EF Core.
    /// </summary>
    public class CartController : Controller
    {
        private const string GuestCookieName = "frosty_guest";

        private readonly ApplicationDbContext _context;

        public CartController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Trang giỏ hàng legacy đã được thay bằng giao diện Frosty (/Home/Cart).
        [HttpGet]
        public IActionResult Index() => RedirectToAction("Cart", "Home");

        // ---------- AJAX cho Store Frosty ----------

        private async Task<List<CartItem>> GetCartItemsAsync(int userId) =>
            await _context.CartItems
                .AsNoTracking()
                .Include(c => c.Game)
                .Where(c => c.UserId == userId)
                .OrderBy(c => c.AddedAt)
                .ToListAsync();

        /// <summary>User đăng nhập hoặc guest theo cookie; guest mới được tạo user ảo.</summary>
        private async Task<int> ResolveCartUserIdAsync(string? guestToken)
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(claim, out var claimedId) && claimedId > 0)
                return claimedId;

            if (string.IsNullOrWhiteSpace(guestToken) || guestToken.Length > 64)
                return 0;

            var guest = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.SecurityStamp == guestToken);

            if (guest is not null)
                return guest.Id;

            var playerRole = await _context.Roles
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Name == "Player");

            guest = new User
            {
                Username = $"guest_{guestToken[..8]}",
                Email = $"guest_{guestToken[..8]}@frosty.local",
                FullName = "Frosty Guest",
                PasswordHash = "N/A",
                IsActive = true,
                Country = "Việt Nam",
                JoinedAt = DateTime.UtcNow,
                SecurityStamp = guestToken,
                RoleId = playerRole?.Id ?? 1
            };

            _context.Users.Add(guest);
            await _context.SaveChangesAsync();
            return guest.Id;
        }

        /// <summary>Chỉ đọc user hiện có — dùng cho xóa, không tạo user mới.</summary>
        private int ResolveExistingUserId(string? guestToken)
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(claim, out var claimedId) && claimedId > 0)
                return claimedId;

            if (string.IsNullOrWhiteSpace(guestToken) || guestToken.Length > 64)
                return 0;

            return _context.Users
                .AsNoTracking()
                .Where(u => u.SecurityStamp == guestToken)
                .Select(u => u.Id)
                .FirstOrDefault();
        }

        private async Task<(int Count, decimal Total)> GetCartStatsAsync(int userId)
        {
            var rows = await GetCartItemsAsync(userId);
            return (
                rows.Sum(c => Math.Max(1, c.Quantity)),
                rows.Where(c => c.Game is not null)
                    .Sum(c => (c.UnitPrice > 0 ? c.UnitPrice : c.Game!.EffectivePrice) * Math.Max(1, c.Quantity))
            );
        }

        private async Task<CartItem?> FindItemAsync(int userId, int cartItemId, int gameId)
        {
            return cartItemId > 0
                ? await _context.CartItems
                    .FirstOrDefaultAsync(c => c.UserId == userId && c.Id == cartItemId)
                : await _context.CartItems
                    .FirstOrDefaultAsync(c => c.UserId == userId && c.GameId == gameId);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddAjax([FromBody] AjaxGameRequest? model)
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = LanguageHelper.T("PurchaseLoginRequired"),
                    loginUrl = Url.Action("Login", "Auth", new { returnUrl = "/Home/Cart" }) ?? "/Auth/Login"
                });
            }

            int gameId = model?.GameId ?? 0;
            var game = await _context.Games
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == gameId && !g.IsDeleted && g.Status == "Approved");

            if (game is null)
                return NotFound(new { success = false, message = LanguageHelper.T("GameUnavailable") });

            var guestToken = Request.Cookies[GuestCookieName];
            int userId = await ResolveCartUserIdAsync(guestToken);
            if (userId == 0)
                return Unauthorized(new
                {
                    success = false,
                    message = LanguageHelper.T("CartGuestRequired")
                });

            if (await _context.LibraryItems.AnyAsync(item => item.UserId == userId && item.GameId == gameId))
            {
                return BadRequest(new
                {
                    success = false,
                    message = string.Format(LanguageHelper.T("AlreadyOwnedGame"), game.Title)
                });
            }

            var existing = await _context.CartItems
                .FirstOrDefaultAsync(c => c.UserId == userId && c.GameId == gameId);

            string message;
            if (existing is null)
            {
                _context.CartItems.Add(new CartItem
                {
                    UserId = userId,
                    GuestToken = null,
                    GameId = gameId,
                    Quantity = 1,
                    // Snapshot giá tại thời điểm thêm giỏ.
                    UnitPrice = game.EffectivePrice,
                    AddedAt = DateTime.UtcNow
                });
                message = LanguageHelper.T("AddedToCartToast");
            }
            else
            {
                // Game số chỉ cần một bản: thêm lại chỉ giữ đúng 1 và cập nhật snapshot giá.
                existing.Quantity = 1;
                existing.UnitPrice = game.EffectivePrice;
                message = LanguageHelper.T("AlreadyInCart");
            }

            await _context.SaveChangesAsync();
            var (count, total) = await GetCartStatsAsync(userId);
            return Ok(new { success = true, count, total, message });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveAjax([FromBody] AjaxCartRequest? model)
        {
            int userId = ResolveExistingUserId(Request.Cookies[GuestCookieName]);
            if (userId == 0)
                return Unauthorized(new { success = false, message = LanguageHelper.T("CartInvalid") });

            var item = await FindItemAsync(userId, model?.CartItemId ?? 0, model?.GameId ?? 0);
            if (item is null)
                return NotFound(new { success = false, message = LanguageHelper.T("CartItemNotFound") });

            _context.CartItems.Remove(item);
            await _context.SaveChangesAsync();

            var (count, total) = await GetCartStatsAsync(userId);
            return Ok(new
            {
                success = true,
                count,
                total,
                cartItemId = item.Id,
                message = LanguageHelper.T("CartRemoved")
            });
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantityAjax([FromBody] AjaxCartRequest? model)
        {
            int userId = ResolveExistingUserId(Request.Cookies[GuestCookieName]);
            if (userId == 0)
                return Unauthorized(new { success = false, message = LanguageHelper.T("CartInvalid") });

            var item = await FindItemAsync(userId, model?.CartItemId ?? 0, model?.GameId ?? 0);
            if (item is null)
                return NotFound(new { success = false, message = LanguageHelper.T("CartItemNotFound") });

            // Mỗi game số chỉ có một bản trong giỏ.
            item.Quantity = 1;
            await _context.SaveChangesAsync();

            var (count, total) = await GetCartStatsAsync(userId);
            return Ok(new
            {
                success = true,
                count,
                total,
                quantity = item.Quantity,
                message = LanguageHelper.T("CartQuantityUpdated")
            });
        }
    }
}
