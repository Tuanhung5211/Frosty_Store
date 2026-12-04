using System.Globalization;
using Main.Data;
using Main.Models.Entities;
using Main.Models.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Main.Services;
using FrostyStore.Helpers;

namespace Main.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class GameController : Controller
    {
        private static readonly string[] AllowedStatuses = { "Approved", "Draft" };
        private const long MaxImageBytes = 5 * 1024 * 1024;

        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly IImageValidator _imageValidator;

        public GameController(ApplicationDbContext context, IWebHostEnvironment env, IImageValidator imageValidator)
        {
            _context = context;
            _env = env;
            _imageValidator = imageValidator;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var games = await _context.Games
                .AsNoTracking()
                .Include(g => g.Genres)
                .OrderBy(g => g.Id)
                .ToListAsync();

            return View(games);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new GameCreateViewModel
            {
                AllGenres = await _context.Genres
                    .AsNoTracking()
                    .OrderBy(g => g.Name)
                    .ToListAsync()
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadMedia(IFormFile? file)
        {
            if (file is null || file.Length == 0)
            {
                return BadRequest(new { error = "Vui lòng chọn tệp ảnh." });
            }

            if (file.Length > MaxImageBytes)
            {
                return BadRequest(new { error = "Ảnh tối đa 5MB." });
            }

            using var uploadStream = new MemoryStream();
            await file.CopyToAsync(uploadStream);
            uploadStream.Position = 0;

            if (!_imageValidator.IsValidImage(uploadStream, file.FileName))
            {
                return BadRequest(new { error = "Ảnh không hợp lệ (chỉ chấp nhận JPG, PNG, WebP)." });
            }

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var fileName = $"{Guid.NewGuid():N}{extension}";
            var uploadFolder = Path.Combine(ResolveWebRootPath(), "images", "games");
            Directory.CreateDirectory(uploadFolder);

            var filePath = Path.Combine(uploadFolder, fileName);
            uploadStream.Position = 0;
            await using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await uploadStream.CopyToAsync(stream);
            }

            return Json(new { url = $"/images/games/{fileName}" });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(GameCreateViewModel model)
        {
            if (!AllowedStatuses.Contains(model.Status))
            {
                ModelState.AddModelError(nameof(model.Status), "Trạng thái không hợp lệ.");
            }

            string? coverImagePath = "/images/games/placeholder.jpg";

            if (!string.IsNullOrWhiteSpace(model.CoverImageUrl)
                && model.CoverImageUrl.StartsWith("/images/games/", StringComparison.OrdinalIgnoreCase))
            {
                coverImagePath = model.CoverImageUrl.Trim();
            }
            else if (model.CoverImage is not null && model.CoverImage.Length > 0)
            {
                if (model.CoverImage.Length > MaxImageBytes)
                {
                    ModelState.AddModelError(nameof(model.CoverImage), "Ảnh bìa tối đa 5MB.");
                }
                else
                {
                    using var uploadStream = new MemoryStream();

                    await model.CoverImage.CopyToAsync(uploadStream);
                    uploadStream.Position = 0;

                    if (!_imageValidator.IsValidImage(uploadStream, model.CoverImage.FileName))
                    {
                        ModelState.AddModelError(
                            nameof(model.CoverImage),
                            "Ảnh bìa không hợp lệ: chỉ chấp nhận JPG/PNG/WebP với nội dung đúng định dạng.");
                    }
                    else
                    {
                        var extension = Path.GetExtension(model.CoverImage.FileName).ToLowerInvariant();
                        var fileName = $"{Guid.NewGuid():N}{extension}";
                        var uploadFolder = Path.Combine(ResolveWebRootPath(), "images", "games");

                        Directory.CreateDirectory(uploadFolder);

                        var filePath = Path.Combine(uploadFolder, fileName);
                        uploadStream.Position = 0;

                        await using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await uploadStream.CopyToAsync(stream);
                        }

                        coverImagePath = $"/images/games/{fileName}";
                    }
                }
            }

            if (!ModelState.IsValid)
            {
                model.AllGenres = await _context.Genres
                    .AsNoTracking()
                    .OrderBy(g => g.Name)
                    .ToListAsync();

                return View(model);
            }

            var publisherId = await _context.Users
                .Where(u => u.Username == "admin")
                .Select(u => u.Id)
                .FirstOrDefaultAsync();

            if (publisherId == 0)
            {
                publisherId = 1;
            }

            var shortDesc = model.Description?.Trim() ?? string.Empty;
            var aboutHtml = model.AboutThisGameHtml?.Trim() ?? string.Empty;
            var fullDescription = string.IsNullOrWhiteSpace(aboutHtml)
                ? shortDesc
                : $"{shortDesc}\n<!--ABOUT-->\n{aboutHtml}";

            var isOnSale = model.SalePrice.HasValue && model.Price > 0 && model.SalePrice.Value < model.Price;
            var discountPercent = isOnSale
                ? (int)Math.Round((1m - (model.SalePrice!.Value / model.Price)) * 100m, MidpointRounding.AwayFromZero)
                : 0;

            var slugBase = new string(model.Title.Trim().ToLowerInvariant()
                .Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');
            if (string.IsNullOrWhiteSpace(slugBase)) slugBase = "game";
            var frostyKey = $"{slugBase}-{Guid.NewGuid().ToString("N")[..6]}";

            var game = new Game
            {
                Title = model.Title.Trim(),
                Price = model.Price,
                SalePrice = model.SalePrice,
                IsOnSale = isOnSale,
                DiscountPercent = discountPercent,
                Description = fullDescription,
                Status = model.Status,
                CoverImagePath = coverImagePath,
                IsDeleted = false,
                PublisherId = publisherId,
                IsFrosty = true,
                FrostyKey = frostyKey,
                ListGroup = "new",
                Platform = "PC",
                Developer = string.IsNullOrWhiteSpace(model.Developer) ? "Frosty Studio" : model.Developer.Trim(),
                PublisherName = string.IsNullOrWhiteSpace(model.PublisherName) ? "Frosty Publishing" : model.PublisherName.Trim(),
                ReleaseDate = string.IsNullOrWhiteSpace(model.ReleaseDate) ? DateTime.Now.ToString("dd MMM, yyyy", CultureInfo.InvariantCulture) : model.ReleaseDate.Trim(),
                TrailerUrl = string.IsNullOrWhiteSpace(model.TrailerUrl) ? null : model.TrailerUrl.Trim(),
                ScreenshotsJson = string.IsNullOrWhiteSpace(model.ScreenshotsJson) ? "[]" : model.ScreenshotsJson,
                CapsuleTagsJson = string.IsNullOrWhiteSpace(model.CapsuleTagsJson) ? "[]" : model.CapsuleTagsJson,
                SystemRequirementsJson = string.IsNullOrWhiteSpace(model.SystemRequirementsJson) ? "{}" : model.SystemRequirementsJson
            };

            if (model.SelectedGenreIds is { Count: > 0 })
            {
                var genres = await _context.Genres
                    .Where(g => model.SelectedGenreIds.Contains(g.Id))
                    .ToListAsync();

                foreach (var genre in genres)
                {
                    game.Genres.Add(genre);
                }
            }

            _context.Games.Add(game);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã thêm game mới thành công";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleDelete(int id)
        {
            var game = await _context.Games.FirstOrDefaultAsync(g => g.Id == id);

            if (game is null)
            {
                return NotFound();
            }

            game.IsDeleted = !game.IsDeleted;
            await _context.SaveChangesAsync();

            TempData["Success"] = game.IsDeleted
                ? $"Đã ẩn \"{game.Title}\" khỏi cửa hàng."
                : $"Đã hiện lại \"{game.Title}\" trên cửa hàng.";

            return RedirectToAction(nameof(Index));
        }

        private string ResolveWebRootPath()
        {
            if (!string.IsNullOrWhiteSpace(_env.WebRootPath) && Directory.Exists(_env.WebRootPath))
            {
                return _env.WebRootPath;
            }

            var candidate = Path.Combine(_env.ContentRootPath, "wwwroot");

            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            for (var i = 0; i < 5 && directory is not null; i++, directory = directory.Parent)
            {
                candidate = Path.Combine(directory.FullName, "wwwroot");

                if (Directory.Exists(candidate))
                {
                    return candidate;
                }
            }

            return _env.WebRootPath ?? Path.Combine(_env.ContentRootPath, "wwwroot");
        }

        [HttpGet]
        public async Task<IActionResult> EditGameDiscount(int id)
        {
            var game = await _context.Games
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == id);

            if (game is null)
                return NotFound();

            var model = new GameDiscountViewModel
            {
                Id = game.Id,
                Title = game.Title,
                Price = game.Price,
                IsOnSale = game.IsOnSale,
                Percent = game.DiscountPercent,
                SaleStartDate = game.SaleStartDate,
                SaleEndDate = game.SaleEndDate,
                PreviewSalePrice = FormatMoney(game.SalePrice ?? game.Price)
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditGameDiscount(GameDiscountViewModel model)
        {
            var game = await _context.Games.FirstOrDefaultAsync(g => g.Id == model.Id);
            if (game is null)
                return NotFound();

            if (model.SaleStartDate.HasValue && model.SaleEndDate.HasValue
                && model.SaleEndDate.Value <= model.SaleStartDate.Value)
            {
                ModelState.AddModelError(nameof(model.SaleEndDate), "Thời gian kết thúc phải sau thời gian bắt đầu.");
            }

            if (!ModelState.IsValid)
            {
                model.Title = game.Title;
                model.Price = game.Price;
                model.PreviewSalePrice = FormatMoney(CalculateSalePrice(game.Price, model.Percent));
                return View(model);
            }

            var salePrice = CalculateSalePrice(game.Price, model.Percent);

            var wasOnSale = game.IsOnSale;
            var previousSalePrice = game.SalePrice;
            var previousDiscount = game.DiscountPercent;

            game.IsOnSale = model.IsOnSale;
            game.SaleStartDate = model.IsOnSale ? model.SaleStartDate : null;
            game.SaleEndDate = model.IsOnSale ? model.SaleEndDate : null;
            game.DiscountPercent = model.IsOnSale ? model.Percent : 0;
            game.SalePrice = model.IsOnSale && model.Percent > 0 ? salePrice : null;

            var hasRealDiscount = game.IsOnSale
                                  && game.SalePrice.HasValue
                                  && game.SalePrice.Value < game.Price;
            var discountChanged = !wasOnSale
                                  || previousSalePrice != game.SalePrice
                                  || previousDiscount != game.DiscountPercent;

            if (hasRealDiscount && discountChanged)
            {
                var wishlistUserIds = await _context.Wishlists
                    .AsNoTracking()
                    .Where(w => w.GameId == game.Id)
                    .Select(w => w.UserId)
                    .Distinct()
                    .ToListAsync();

                if (wishlistUserIds.Count > 0)
                {
                    var content = string.Format(
                        LanguageHelper.T("WishlistPriceDropMessage"),
                        game.Title,
                        game.DiscountPercent,
                        FormatMoney(game.SalePrice!.Value));

                    foreach (var wishlistUserId in wishlistUserIds)
                    {
                        _context.Notifications.Add(new Notification
                        {
                            UserId = wishlistUserId,
                            Title = LanguageHelper.T("NotifWishlistTitle"),
                            Content = content,
                            Type = "Wishlist",
                            Link = $"/Home/Detail/{game.FrostyKey ?? game.Id.ToString()}",
                            IsRead = false,
                            CreatedAt = DateTime.UtcNow
                        });
                    }
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã cấu hình giảm giá cho \"{game.Title}\".";
            return RedirectToAction(nameof(Index));
        }

        private static decimal CalculateSalePrice(decimal price, int percent)
        {
            var factor = 1m - (Math.Clamp(percent, 0, 100) / 100m);
            return Math.Round(price * factor, 0, MidpointRounding.AwayFromZero);
        }

        private static string FormatMoney(decimal value)
            => value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + " ₫";

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var game = await _context.Games
                .AsNoTracking()
                .FirstOrDefaultAsync(g => g.Id == id);

            if (game is null)
            {
                return NotFound();
            }

            var model = new GameEditViewModel
            {
                Id = game.Id,
                Title = game.Title,
                Price = game.Price,
                SalePrice = game.SalePrice,
                Description = game.Description,
                Status = game.Status,
                CoverImagePath = game.CoverImagePath
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(GameEditViewModel model)
        {
            if (!AllowedStatuses.Contains(model.Status))
            {
                ModelState.AddModelError(nameof(model.Status), "Trạng thái không hợp lệ.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var game = await _context.Games.FirstOrDefaultAsync(g => g.Id == model.Id);

            if (game is null)
            {
                return NotFound();
            }

            game.Title = model.Title.Trim();
            game.Price = model.Price;
            game.SalePrice = model.SalePrice;
            game.Description = model.Description;
            game.Status = model.Status;

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã cập nhật \"{game.Title}\".";

            return RedirectToAction(nameof(Index));
        }
    }
}
