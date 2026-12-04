using Main.Data;
using Main.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Main.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class GenreAdminController : Controller
    {
        private readonly ApplicationDbContext _context;

        public GenreAdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var genres = await _context.Genres
                .AsNoTracking()
                .Include(g => g.Games)
                .OrderBy(g => g.Name)
                .ToListAsync();

            return View(genres);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new Genre());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(string name, string? description)
        {
            name = name?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Tên thể loại không được để trống.";
                return View(new Genre { Name = name, Description = description });
            }

            if (await _context.Genres.AnyAsync(g => g.Name == name))
            {
                TempData["Error"] = "Tên thể loại đã tồn tại.";
                return View(new Genre { Name = name, Description = description });
            }

            _context.Genres.Add(new Genre
            {
                Name = name,
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim()
            });

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã thêm thể loại \"{name}\".";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var genre = await _context.Genres
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == id);

            if (genre is null)
            {
                return NotFound();
            }

            return View(genre);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string name, string? description)
        {
            name = name?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(name))
            {
                TempData["Error"] = "Tên thể loại không được để trống.";
                return View(new Genre { Id = id, Name = name, Description = description });
            }

            if (await _context.Genres.AnyAsync(g => g.Name == name && g.Id != id))
            {
                TempData["Error"] = "Tên thể loại đã tồn tại.";
                return View(new Genre { Id = id, Name = name, Description = description });
            }

            var genre = await _context.Genres.FirstOrDefaultAsync(g => g.Id == id);

            if (genre is null)
            {
                return NotFound();
            }

            genre.Name = name;
            genre.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã cập nhật thể loại \"{name}\".";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var genre = await _context.Genres
                .Include(g => g.Games)
                .FirstOrDefaultAsync(g => g.Id == id);

            if (genre is null)
            {
                return NotFound();
            }

            if (genre.Games.Count > 0)
            {
                TempData["Error"] = "Không thể xóa thể loại đang có game.";
                return RedirectToAction(nameof(Index));
            }

            _context.Genres.Remove(genre);
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã xóa thể loại \"{genre.Name}\".";

            return RedirectToAction(nameof(Index));
        }
    }
}
