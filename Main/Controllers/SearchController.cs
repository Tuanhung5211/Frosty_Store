using System.Globalization;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using FrostyStore.Models;
using Main.Data;
using Main.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Main.Controllers
{
    /// <summary>Trang tìm kiếm game kiểu Steam: kết quả dạng danh sách + bộ lọc bên phải.</summary>
    public class SearchController : Controller
    {
        private readonly ApplicationDbContext _context;

        public SearchController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? term,
            string? q,
            decimal? maxPrice,
            bool discounts = false,
            bool hideFree = false,
            bool hideOwned = false,
            bool hideWishlist = false,
            string? tag = null,
            string sort = "relevance")
        {
            var keyword = (term ?? q ?? string.Empty).Trim();
            var normalizedKeyword = Normalize(keyword);

            var games = await _context.Games
                .AsNoTracking()
                .Include(g => g.Genres)
                .Where(g => !g.IsDeleted && g.Status == "Approved")
                .ToListAsync();

            const decimal priceCap = 1_000_000m;
            var termMatched = string.IsNullOrWhiteSpace(normalizedKeyword)
                ? games
                : games.Where(g => Matches(g, normalizedKeyword)).ToList();

            // Thống kê tag dựa trên kết quả khớp từ khóa (trước khi lọc cột phải).
            var tags = termMatched
                .SelectMany(GetTags)
                .GroupBy(t => t, StringComparer.OrdinalIgnoreCase)
                .Select(group => new SearchTagOption
                {
                    Name = group.Key,
                    Count = group.Count(),
                    Selected = !string.IsNullOrWhiteSpace(tag)
                               && string.Equals(group.Key, tag.Trim(), StringComparison.OrdinalIgnoreCase)
                })
                .OrderByDescending(item => item.Count)
                .ThenBy(item => item.Name)
                .Take(12)
                .ToList();

            IEnumerable<Game> filtered = termMatched;

            if (!string.IsNullOrWhiteSpace(tag))
            {
                filtered = filtered.Where(g =>
                    GetTags(g).Any(t => string.Equals(t, tag.Trim(), StringComparison.OrdinalIgnoreCase)));
            }

            if (discounts)
            {
                filtered = filtered.Where(g => g.EffectiveDiscountPercent > 0);
            }

            if (hideFree)
            {
                filtered = filtered.Where(g => g.EffectivePrice > 0);
            }

            var appliedMaxPrice = maxPrice.HasValue
                ? Math.Clamp(maxPrice.Value, 0m, priceCap)
                : priceCap;

            if (appliedMaxPrice < priceCap)
            {
                filtered = filtered.Where(g => g.EffectivePrice <= appliedMaxPrice);
            }

            var userId = int.TryParse(
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
                out var parsedUserId) ? parsedUserId : 0;

            if (userId > 0 && hideOwned)
            {
                var ownedIds = await _context.LibraryItems
                    .AsNoTracking()
                    .Where(item => item.UserId == userId)
                    .Select(item => item.GameId)
                    .ToListAsync();
                filtered = filtered.Where(g => !ownedIds.Contains(g.Id));
            }

            if (userId > 0 && hideWishlist)
            {
                var wishlistIds = await _context.Wishlists
                    .AsNoTracking()
                    .Where(item => item.UserId == userId)
                    .Select(item => item.GameId)
                    .ToListAsync();
                filtered = filtered.Where(g => !wishlistIds.Contains(g.Id));
            }

            var list = filtered.ToList();
            var sortKey = string.IsNullOrWhiteSpace(sort) ? "relevance" : sort.ToLowerInvariant();
            if (sortKey is not ("relevance" or "price_asc" or "price_desc" or "discount"))
            {
                sortKey = "relevance";
            }

            list = sortKey switch
            {
                "price_asc" => list.OrderBy(g => g.EffectivePrice).ThenBy(g => g.Title).ToList(),
                "price_desc" => list.OrderByDescending(g => g.EffectivePrice).ThenBy(g => g.Title).ToList(),
                "discount" => list.OrderByDescending(g => g.EffectiveDiscountPercent).ThenBy(g => g.Title).ToList(),
                _ => list
                    .OrderByDescending(g => normalizedKeyword.Length > 0
                                            && Normalize(g.Title).StartsWith(normalizedKeyword, StringComparison.Ordinal))
                    .ThenByDescending(g => g.EffectiveDiscountPercent)
                    .ThenBy(g => g.Title)
                    .ToList()
            };

            var model = new SearchViewModel
            {
                Term = keyword,
                Sort = sortKey,
                PriceCap = priceCap,
                MaxPrice = appliedMaxPrice,
                DiscountsOnly = discounts,
                HideFree = hideFree,
                HideOwned = hideOwned,
                HideWishlist = hideWishlist,
                SelectedTag = string.IsNullOrWhiteSpace(tag) ? null : tag.Trim(),
                TotalCount = list.Count,
                TermMatchCount = termMatched.Count,
                Results = list.Select(MapGame).ToList(),
                Tags = tags
            };

            return View(model);
        }

        private static SearchGameItem MapGame(Game game)
        {
            return new SearchGameItem
            {
                Id = string.IsNullOrWhiteSpace(game.FrostyKey) ? game.Id.ToString() : game.FrostyKey!,
                DbGameId = game.Id,
                Title = game.Title,
                CoverUrl = string.IsNullOrWhiteSpace(game.CoverImagePath)
                    ? "/images/games/placeholder.jpg"
                    : game.CoverImagePath!,
                OriginalPrice = game.Price,
                SalePrice = game.EffectivePrice,
                DiscountPercent = game.EffectiveDiscountPercent,
                ReleaseDate = string.IsNullOrWhiteSpace(game.ReleaseDate) ? "Đang cập nhật" : game.ReleaseDate!,
                Platform = string.IsNullOrWhiteSpace(game.Platform) ? "PC" : game.Platform!,
                Tags = GetTags(game).Take(4).ToList()
            };
        }

        private static bool Matches(Game game, string normalizedKeyword)
        {
            var tokens = normalizedKeyword
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (tokens.Length == 0)
                return true;

            var haystack = Normalize(string.Join(' ', new[]
            {
                game.Title,
                game.Developer ?? string.Empty,
                game.PublisherName ?? string.Empty,
                string.Join(' ', GetTags(game))
            }));

            return tokens.All(token => haystack.Contains(token, StringComparison.Ordinal));
        }

        private static List<string> GetTags(Game game)
        {
            var tags = new List<string>();

            try
            {
                var parsed = JsonSerializer.Deserialize<List<string>>(game.CapsuleTagsJson ?? "[]");
                if (parsed is not null)
                {
                    tags.AddRange(parsed.Where(tag => !string.IsNullOrWhiteSpace(tag)));
                }
            }
            catch
            {
                // Bỏ qua JSON lỗi và dùng genre làm fallback.
            }

            if (tags.Count == 0 && game.Genres.Count > 0)
            {
                tags.AddRange(game.Genres.Select(genre => genre.Name));
            }

            return tags
                .Select(tag => tag.Trim())
                .Where(tag => tag.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static string Normalize(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return string.Empty;

            var normalized = value.Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(normalized.Length);

            foreach (var ch in normalized)
            {
                var category = CharUnicodeInfo.GetUnicodeCategory(ch);
                if (category == UnicodeCategory.NonSpacingMark)
                    continue;

                builder.Append(char.ToLowerInvariant(ch));
            }

            return Regex.Replace(builder.ToString(), @"\s+", " ").Trim();
        }
    }
}
