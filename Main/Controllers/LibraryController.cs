using Main.Data;
using Main.Models.ViewModels.Library;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Main.Controllers
{
    [Authorize]
    public class LibraryController : Controller
    {
        private readonly ApplicationDbContext _context;

        public LibraryController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!int.TryParse(userIdValue, out var userId))
            {
                return Challenge();
            }

            // Thư viện đọc trực tiếp từ quyền sở hữu (LibraryItems), không còn qua GameKey.
            var owned = await _context.LibraryItems
                .AsNoTracking()
                .Include(item => item.Game)
                    .ThenInclude(game => game.Genres)
                .Where(item => item.UserId == userId)
                .OrderByDescending(item => item.AcquiredAt)
                .ThenBy(item => item.Game.Title)
                .ToListAsync();

            var items = owned
                .Where(item => item.Game is not null)
                .Select(item => new LibraryItemViewModel
                {
                    GameId = item.GameId,
                    GameKey = item.Game.FrostyKey ?? item.Game.Id.ToString(),
                    Title = item.Game.Title,
                    CoverImagePath = item.Game.CoverImagePath,
                    GenresText = item.Game.Genres.Count == 0
                        ? "Chưa phân loại"
                        : string.Join(", ", item.Game.Genres.Select(genre => genre.Name)),
                    PurchasedAt = item.AcquiredAt,
                    PurchasePrice = item.PurchasePrice
                })
                .ToList();

            var model = new LibraryViewModel
            {
                Items = items,
                TotalGames = items.Count
            };

            return View(model);
        }
    }
}
