using FrostyStore.Models;
using Main.Data;
using Main.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Main.Controllers
{
    [Authorize]
    public class WishlistController : Controller
    {
        private readonly ApplicationDbContext _context;

        public WishlistController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userId = GetCurrentUserId();

            if (userId is null)
            {
                return Challenge();
            }

            var items = await _context.Wishlists
                .AsNoTracking()
                .Include(w => w.Game)
                .Where(w => w.UserId == userId.Value)
                .OrderByDescending(w => w.AddedAt)
                .ThenByDescending(w => w.Id)
                .ToListAsync();

            return View(items);
        }

        /// <summary>
        /// User đăng nhập hoặc guest theo cookie `frosty_guest` (tạo user ảo nếu chưa có).
        /// Trả về null nếu chưa có cookie guest và chưa đăng nhập.
        /// </summary>
        private async Task<int?> ResolveOrCreateUserIdAsync()
        {
            var userId = GetCurrentUserId();
            if (userId.HasValue)
            {
                return userId;
            }

            var token = Request.Cookies["frosty_guest"];
            if (string.IsNullOrWhiteSpace(token))
            {
                return null;
            }

            var guest = await _context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.SecurityStamp == token);

            if (guest is not null)
            {
                return guest.Id;
            }

            var playerRole = await _context.Roles
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Name == "Player");

            var suffix = token.Length >= 8 ? token[..8] : token;
            var newGuest = new User
            {
                Username = $"guest_{suffix}",
                Email = $"guest_{suffix}@frosty.local",
                FullName = "Frosty Guest",
                PasswordHash = "N/A",
                IsActive = true,
                JoinedAt = DateTime.UtcNow,
                SecurityStamp = token,
                RoleId = playerRole?.Id ?? 1
            };

            _context.Users.Add(newGuest);
            await _context.SaveChangesAsync();
            return newGuest.Id;
        }

        /// <summary>AJAX từ trang Detail Frosty: thêm vào wishlist (user hoặc guest có cookie token).</summary>
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> AddAjax([FromBody] AjaxGameRequest model)
        {
            int gameId = model?.GameId ?? 0;
            int? userId = await ResolveOrCreateUserIdAsync();

            if (!userId.HasValue)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Vui lòng đăng nhập để dùng Wishlist.",
                    loginUrl = Url.Action("Login", "Auth")
                });
            }

            if (!await _context.Games.AnyAsync(g => g.Id == gameId && !g.IsDeleted))
            {
                return NotFound(new { success = false, message = "Game không tồn tại." });
            }

            var existing = await _context.Wishlists
                .FirstOrDefaultAsync(w => w.UserId == userId.Value && w.GameId == gameId);

            if (existing is null)
            {
                _context.Wishlists.Add(new Wishlist
                {
                    UserId = userId.Value,
                    GameId = gameId,
                    AddedAt = DateTime.UtcNow
                });
                await _context.SaveChangesAsync();
            }

            var count = await _context.Wishlists.CountAsync(w => w.UserId == userId.Value);

            return Ok(new
            {
                success = true,
                added = true,
                count,
                message = existing is null ? "Đã thêm vào danh sách yêu thích." : "Game đã có trong yêu thích."
            });
        }

        /// <summary>Bật/tắt wishlist từ trang Detail (dùng cho cả user và guest).</summary>
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> ToggleAjax([FromBody] AjaxGameRequest model)
        {
            int gameId = model?.GameId ?? 0;
            int? userId = await ResolveOrCreateUserIdAsync();

            if (!userId.HasValue)
            {
                return Unauthorized(new
                {
                    success = false,
                    message = "Vui lòng đăng nhập để dùng Wishlist.",
                    loginUrl = Url.Action("Login", "Auth")
                });
            }

            if (!await _context.Games.AnyAsync(g => g.Id == gameId && !g.IsDeleted))
            {
                return NotFound(new { success = false, message = "Game không tồn tại." });
            }

            var existing = await _context.Wishlists
                .FirstOrDefaultAsync(w => w.UserId == userId.Value && w.GameId == gameId);

            bool added;
            if (existing is null)
            {
                _context.Wishlists.Add(new Wishlist
                {
                    UserId = userId.Value,
                    GameId = gameId,
                    AddedAt = DateTime.UtcNow
                });
                added = true;
            }
            else
            {
                _context.Wishlists.Remove(existing);
                added = false;
            }

            await _context.SaveChangesAsync();
            var count = await _context.Wishlists.CountAsync(w => w.UserId == userId.Value);

            return Ok(new
            {
                success = true,
                added,
                count,
                message = added ? "Đã thêm vào danh sách yêu thích." : "Đã xóa khỏi danh sách yêu thích."
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Remove(int gameId)
        {
            var userId = GetCurrentUserId();

            if (userId is null)
            {
                return Challenge();
            }

            var item = await _context.Wishlists
                .FirstOrDefaultAsync(w => w.UserId == userId.Value && w.GameId == gameId);

            if (item is not null)
            {
                _context.Wishlists.Remove(item);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Đã xóa game khỏi danh sách yêu thích.";
            }

            return RedirectToAction(nameof(Index));
        }

        private int? GetCurrentUserId()
        {
            var value = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return int.TryParse(value, out var id) ? id : null;
        }
    }
}
