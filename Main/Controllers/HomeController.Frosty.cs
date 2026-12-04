using FrostyStore.Helpers;
using FrostyStore.Models;
using Main.Data;
using Main.Helpers;
using Main.Models.Entities;
using Main.Models.Enums;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Globalization;
using System.Text.Json;

namespace Main.Controllers;

/// <summary>
/// Landing page Frosty Christmas (Steam-style 940px) — tách riêng để không đụng
/// vào các action EF Core gốc của HomeController.cs.
/// </summary>
public partial class HomeController
{
    private sealed record CategoryDefinition(
        string Name,
        string Subtitle,
        string Color1,
        string Color2,
        string[] Tags);

    private static readonly Dictionary<string, CategoryDefinition> CategoryDefinitions = new(StringComparer.OrdinalIgnoreCase)
    {
        ["action"] = new("ACTION", "BECAUSE YOU PLAY ACTION GAMES", "#b23a2a", "#3a0e0a",
            new[] { "Action", "FPS", "Shooter", "Fighting", "Hack and Slash", "Action Roguelike", "Action-Adventure", "Third-Person Shooter", "Arena Shooter", "Bullet Hell", "Souls-like", "Tactical" }),
        ["adventure"] = new("ADVENTURE", "BECAUSE YOU PLAY ADVENTURE GAMES", "#2e6f9e", "#0d2436",
            new[] { "Adventure", "Open World", "Exploration", "Story Rich", "Action-Adventure", "Metroidvania", "Platformer", "Point & Click", "Visual Novel", "RPG" }),
        ["indie"] = new("INDIE", "BECAUSE YOU PLAY INDIE GAMES", "#7a4a9e", "#21102e",
            new[] { "Indie", "Pixel Graphics", "Roguelike", "Roguelite", "2D", "Atmospheric", "Story Rich", "Platformer", "Metroidvania", "Hand-drawn", "Cute" }),
        ["strategy"] = new("STRATEGY", "BECAUSE YOU PLAY STRATEGY GAMES", "#2f7d6d", "#0d2b24",
            new[] { "Strategy", "Turn-Based", "Turn-Based Combat", "Tactical", "Management", "Simulation", "Base Building", "Building", "Card Game", "Deckbuilding", "Tower Defense", "RTS" }),
        ["horror"] = new("HORROR", "BECAUSE YOU PLAY HORROR GAMES", "#7b1e1e", "#180707",
            new[] { "Horror", "Psychological Horror", "Survival Horror", "Gore", "Dark", "Atmospheric", "Thriller", "Zombies", "Survival", "Violent" }),
        ["family"] = new("FAMILY", "BECAUSE YOU PLAY FAMILY GAMES", "#3f7d3a", "#10260f",
            new[] { "Family Friendly", "Cute", "Casual", "Relaxing", "Colorful", "Funny", "Co-op", "Local Co-Op", "Simulation", "Farming Sim", "Life Sim", "Platformer" }),
    };

    /// <summary>Trang category dùng chung cho 6 mục Action / Adventure / Indie / Strategy / Horror / Family.</summary>
    public async Task<IActionResult> Category(string id)
    {
        if (string.IsNullOrWhiteSpace(id) || !CategoryDefinitions.TryGetValue(id.Trim(), out var definition))
            return NotFound();

        var games = await LoadGamesAsync();

        // Gắn thống kê review để popover hover có đúng số lượng/nhãn đánh giá.
        var gameIds = games.Select(game => game.DbGameId).Distinct().ToList();
        if (gameIds.Count > 0)
        {
            var reviewStats = await _context.Reviews
                .AsNoTracking()
                .Where(r => gameIds.Contains(r.GameId))
                .Select(r => new { r.GameId, Positive = r.IsRecommended ?? r.Rating >= 4 })
                .ToListAsync();

            var statsByGame = reviewStats
                .GroupBy(r => r.GameId)
                .ToDictionary(g => g.Key, g => new { Count = g.Count(), Positive = g.Count(r => r.Positive) });

            foreach (var game in games)
            {
                var steamCount = game.ReviewCount;

                if (!statsByGame.TryGetValue(game.DbGameId, out var stats) || stats.Count == 0)
                {
                    game.ReviewSummaryKey = "NoReviews";
                    continue;
                }

                var ratio = stats.Positive / (double)stats.Count;
                game.ReviewSummaryKey = ratio >= 0.8 ? "VeryPositive"
                    : ratio >= 0.7 ? "MostlyPositive"
                    : ratio >= 0.4 ? "Mixed"
                    : "MostlyNegative";

                // Số hiển thị là số đánh giá thật trên Steam; fallback về số review đã seed.
                if (steamCount <= 0)
                {
                    game.ReviewCount = stats.Count;
                }
            }
        }

        var tagSet = new HashSet<string>(definition.Tags, StringComparer.OrdinalIgnoreCase);
        bool Matches(GameModel game) => game.Tags.Any(tagSet.Contains);

        var primary = games
            .Where(Matches)
            .OrderByDescending(game => game.DiscountPercent)
            .ThenBy(game => game.Title)
            .ToList();
        var fallback = games
            .OrderByDescending(game => game.DiscountPercent)
            .ThenBy(game => game.Title)
            .ToList();
        var ordered = primary.Concat(fallback).DistinctBy(game => game.DbGameId).ToList();

        List<GameModel> Slice(int skip, int take) => ordered.Skip(skip).Take(take).ToList();

        var key = id.Trim().ToLowerInvariant();
        var model = new CategoryPageViewModel
        {
            Key = key,
            Title = definition.Name,
            Subtitle = definition.Subtitle,
            Color1 = definition.Color1,
            Color2 = definition.Color2,
            RecommendedGames = Slice(0, 8),
            PopularGames = Slice(8, 5),
            RowOne = Slice(13, 6),
            RowTwo = Slice(19, 6),
            RowOneTitle = $"BECAUSE YOU PLAY {definition.Name} GAMES",
            RowTwoTitle = $"MORE {definition.Name} GAMES",
        };

        return View("Category", model);
    }

    /// <summary>Nguồn dữ liệu duy nhất: 11 game Frosty đã seed trong Pipe_Web_DB.</summary>
    private async Task<List<GameModel>> LoadGamesAsync()
    {
        var rows = await _context.Games
            .AsNoTracking()
            .Where(g => g.IsFrosty && !g.IsDeleted && g.Status == "Approved")
            .OrderBy(g => g.Id)
            .ToListAsync();

        return rows.Select(ToGameModel).ToList();
    }

    private static GameModel ToGameModel(Game g)
    {
        var tags = JsonSerializer.Deserialize<List<string>>(g.CapsuleTagsJson ?? "[]") ?? new List<string>();
        var shots = JsonSerializer.Deserialize<List<string>>(g.ScreenshotsJson ?? "[]") ?? new List<string>();

        var rawDesc = g.Description ?? "";
        var markerIdx = rawDesc.IndexOf("<!--ABOUT-->", StringComparison.Ordinal);
        var shortDesc = markerIdx >= 0 ? rawDesc[..markerIdx].Trim() : rawDesc;

        return new GameModel
        {
            Id = g.FrostyKey ?? g.Id.ToString(),
            DbGameId = g.Id,
            Title = g.Title,
            BannerUrl = g.CoverImagePath ?? "",
            PortraitUrl = (g.CoverImagePath ?? "").Replace("/cover.jpg", "/portrait.jpg"),
            OriginalPrice = g.Price,
            // Giá/giảm giá hiển thị luôn đi qua lịch hẹn sale.
            SalePrice = g.EffectivePrice,
            DiscountPercent = g.EffectiveDiscountPercent,
            IsSaleActive = g.IsSaleActive,
            SaleEndDate = g.SaleEndDate,
            Tags = tags,
            Category = tags.FirstOrDefault() ?? "Action",
            ReviewCount = g.SteamReviewCount,
            ReviewSummaryKey = "MostlyPositive",
            IsSpotlight = g.IsSpotlight,
            IsSpecialOffer = g.IsSpecialOffer,
            ListGroup = g.ListGroup ?? "",
            Platform = g.Platform ?? "PC",
            ReleaseDate = g.ReleaseDate ?? "25 Nov, 2026",
            Description = shortDesc,
            TrailerUrl = g.TrailerUrl ?? "",
            Thumbnails = shots.Take(4).Select(shot =>
            {
                var name = Path.GetFileName(shot);
                if (string.IsNullOrWhiteSpace(name)
                    || !name.StartsWith("shot", StringComparison.OrdinalIgnoreCase))
                    return shot;
                return shot[..^name.Length] + "thumb" + name[4..];
            }).ToList()
        };
    }

    /// <summary>
    /// Gợi ý cá nhân hóa theo tag: game đã mua (Completed) / đã lưu Wishlist → tần suất tag
    /// → chấm điểm các game Frosty chưa tương tác. Không có dữ liệu → fallback top ưu đãi/bán chạy.
    /// </summary>
    private async Task<List<Game>> GetRecommendedGamesAsync(string? userId, string? guestToken, int takeCount = 6)
    {
        if (takeCount <= 0) takeCount = 6;

        int? resolvedUserId = int.TryParse(userId, out var parsedId) && parsedId > 0 ? parsedId : null;

        if (resolvedUserId is null && !string.IsNullOrWhiteSpace(guestToken))
        {
            resolvedUserId = await _context.Users
                .AsNoTracking()
                .Where(u => u.SecurityStamp == guestToken)
                .Select(u => (int?)u.Id)
                .FirstOrDefaultAsync();
        }

        // Bước 1: tập game đã tương tác (đặt hàng thành công hoặc wishlist).
        var interactedIds = new HashSet<int>();

        if (resolvedUserId.HasValue)
        {
            var purchasedIds = await _context.OrderItems
                .AsNoTracking()
                .Where(i => i.Order.Status == "Completed" && i.Order.UserId == resolvedUserId.Value)
                .Select(i => i.GameId)
                .ToListAsync();

            var wishlistIds = await _context.Wishlists
                .AsNoTracking()
                .Where(w => w.UserId == resolvedUserId.Value)
                .Select(w => w.GameId)
                .ToListAsync();

            interactedIds.UnionWith(purchasedIds);
            interactedIds.UnionWith(wishlistIds);
        }

        if (!string.IsNullOrWhiteSpace(guestToken))
        {
            var guestPurchaseIds = await _context.OrderItems
                .AsNoTracking()
                .Where(i => i.Order.GuestToken == guestToken && i.Order.Status == "Completed")
                .Select(i => i.GameId)
                .ToListAsync();

            interactedIds.UnionWith(guestPurchaseIds);
        }

        // Bước 2: thống kê tần suất tag (CapsuleTagsJson + Genres) → Tag Preference Dictionary.
        var interactedGames = interactedIds.Count == 0
            ? new List<Game>()
            : await _context.Games
                .AsNoTracking()
                .Include(g => g.Genres)
                .Where(g => interactedIds.Contains(g.Id))
                .ToListAsync();

        static List<string> TagsOf(Game game)
        {
            var tags = JsonSerializer.Deserialize<List<string>>(game.CapsuleTagsJson ?? "[]")
                       ?? new List<string>();
            tags.AddRange(game.Genres.Select(genre => genre.Name));
            return tags
                .Where(tag => !string.IsNullOrWhiteSpace(tag))
                .Select(tag => tag.Trim())
                .ToList();
        }

        var preference = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var game in interactedGames)
        {
            foreach (var tag in TagsOf(game).Distinct(StringComparer.OrdinalIgnoreCase))
            {
                preference.TryGetValue(tag, out var count);
                preference[tag] = count + 1;
            }
        }

        // Bước 3 + 4: chấm điểm game chưa tương tác; nếu không có preference thì
        // mọi điểm bằng 0 và thứ tự fallback theo ưu đãi / spotlight / % giảm.
        var candidates = await _context.Games
            .AsNoTracking()
            .Include(g => g.Genres)
            .Where(g => g.IsFrosty && !g.IsDeleted && g.Status == "Approved"
                        && !interactedIds.Contains(g.Id))
            .ToListAsync();

        // Bước 5: top theo điểm, ưu đãi và độ hot.
        return candidates
            .Select(game => new
            {
                Game = game,
                Score = TagsOf(game).Distinct(StringComparer.OrdinalIgnoreCase)
                    .Count(preference.ContainsKey),
                Weight = TagsOf(game).Distinct(StringComparer.OrdinalIgnoreCase)
                    .Where(preference.ContainsKey)
                    .Sum(tag => preference[tag])
            })
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Weight)
            .ThenByDescending(x => x.Game.IsSpecialOffer)
            .ThenByDescending(x => x.Game.IsSpotlight)
            .ThenByDescending(x => x.Game.DiscountPercent)
            .Take(takeCount)
            .Select(x => x.Game)
            .ToList();
    }

    [HttpGet]
    public async Task<IActionResult> SearchSuggest(string? q)
    {
        var keyword = q?.Trim();
        if (string.IsNullOrWhiteSpace(keyword))
            return Json(Array.Empty<object>());

        var games = await _context.Games
            .AsNoTracking()
            .Where(g => !g.IsDeleted && g.Status == "Approved")
            .ToListAsync();

        var matches = games
            .Where(g => g.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase)
                        || (g.Developer ?? string.Empty).Contains(keyword, StringComparison.OrdinalIgnoreCase)
                        || (g.PublisherName ?? string.Empty).Contains(keyword, StringComparison.OrdinalIgnoreCase)
                        || (g.CapsuleTagsJson ?? string.Empty).Contains(keyword, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(g => g.Title.StartsWith(keyword, StringComparison.OrdinalIgnoreCase))
            .ThenBy(g => g.Title)
            .Take(6)
            .Select(g => new
            {
                id = string.IsNullOrWhiteSpace(g.FrostyKey) ? g.Id.ToString() : g.FrostyKey,
                title = g.Title,
                bannerUrl = string.IsNullOrWhiteSpace(g.CoverImagePath) ? "/images/games/placeholder.jpg" : g.CoverImagePath,
                originalPrice = g.Price,
                salePrice = g.EffectivePrice,
                discountPercent = g.EffectiveDiscountPercent
            });

        return Json(matches);
    }

    public async Task<IActionResult> Index(string? search)
    {
        var games = await LoadGamesAsync();
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var guestToken = User.Identity?.IsAuthenticated == true
            ? null
            : Request.Cookies[GuestCookieName];
        var recommended = await GetRecommendedGamesAsync(userId, guestToken);
        var recommendedGames = recommended.Select(ToGameModel).ToList();

        // "The Community Recommends": lấy các đánh giá hữu ích nhất cho game Frosty.
        var reviewRows = await _context.Reviews
            .AsNoTracking()
            .Include(r => r.Game)
            .Where(r => r.IsRecommended == true
                        && r.Game.IsFrosty
                        && !r.Game.IsDeleted
                        && r.Game.Status == "Approved"
                        && r.Game.Title.Trim().ToLower() != "test")
            .OrderByDescending(r => r.HelpfulCount)
            .ThenByDescending(r => r.CreatedAt)
            .ToListAsync();

        // Mỗi game có nhiều đánh giá; luân phiên chọn review để nội dung slide đa dạng.
        var communityRecommends = reviewRows
            .Where(r => r.Game is not null)
            .GroupBy(r => r.GameId)
            .Take(8)
            .Select((group, i) => group.ElementAt(i % group.Count()))
            .Select(r => new CommunityRecommendation
            {
                Game = ToGameModel(r.Game),
                Quote = r.Content ?? string.Empty,
                ReviewerName = r.Username ?? "Người chơi",
                ReviewerAvatar = r.Avatar ?? string.Empty,
                Hours = r.HoursOnRecord ?? string.Empty,
                HelpfulCount = r.HelpfulCount
            })
            .ToList();

        var keyword = search?.Trim();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            // Lọc theo tiêu đề, không phân biệt hoa/thường. Toàn bộ các khu vực trên
            // trang chủ đều dùng chung danh sách đã lọc để kết quả nhất quán.
            bool Matches(GameModel g) => g.Title.Contains(keyword, StringComparison.OrdinalIgnoreCase);
            games = games.Where(Matches).ToList();
            recommendedGames = recommendedGames.Where(Matches).ToList();
            communityRecommends = communityRecommends.Where(c => Matches(c.Game)).ToList();
        }

        // Game mẫu lấy từ Steam được ưu tiên lên đầu tab để dễ thấy khi demo.
        static bool IsSteamSample(GameModel g) =>
            g.Id.StartsWith("steam-", StringComparison.OrdinalIgnoreCase);

        var gameIds = games.Select(g => g.DbGameId).Distinct().ToList();
        if (gameIds.Count > 0)
        {
            var reviewStats = await _context.Reviews
                .AsNoTracking()
                .Where(r => gameIds.Contains(r.GameId))
                .Select(r => new
                {
                    r.GameId,
                    Positive = r.IsRecommended ?? r.Rating >= 4
                })
                .ToListAsync();

            var reviewStatsByGame = reviewStats
                .GroupBy(r => r.GameId)
                .ToDictionary(
                    group => group.Key,
                    group => new { Count = group.Count(), Positive = group.Count(r => r.Positive) });

            void ApplyReviewStats(GameModel game)
            {
                var steamCount = game.ReviewCount;

                if (!reviewStatsByGame.TryGetValue(game.DbGameId, out var stats) || stats.Count == 0)
                {
                    game.ReviewSummaryKey = "NoReviews";
                    return;
                }

                var ratio = stats.Positive / (double)stats.Count;
                game.ReviewSummaryKey = ratio >= 0.8 ? "VeryPositive"
                    : ratio >= 0.7 ? "MostlyPositive"
                    : ratio >= 0.4 ? "Mixed"
                    : "MostlyNegative";

                // Số hiển thị là số đánh giá thật trên Steam; chỉ fallback về số review đã seed.
                if (steamCount <= 0)
                {
                    game.ReviewCount = stats.Count;
                }
            }

            foreach (var game in games)
                ApplyReviewStats(game);

            foreach (var game in recommendedGames)
                ApplyReviewStats(game);
        }

        // Hero "Nổi bật & Đề xuất": tối đa 10 slide. Ưu tiên game spotlight,
        // sau đó lấp đầy bằng game đang ưu đãi để rail có đủ 10 tựa.
        var spotlightGames = games
            .Where(g => !string.Equals(g.Title?.Trim(), "test", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(g => g.IsSpotlight)
            .ThenByDescending(g => g.IsSpecialOffer)
            .ThenByDescending(g => g.DiscountPercent)
            .ThenBy(g => g.Title)
            .Take(10)
            .ToList();

        var model = new HomeViewModel
        {
            SearchTerm = keyword,
            SearchResults = games.ToList(),
            RecommendedGames = recommendedGames,
            CommunityRecommends = communityRecommends,
            SpotlightGames = spotlightGames,
            // Đúng 8 card cho 2 hàng x 4 cột
            SpecialOffers = games.Where(g => g.IsSpecialOffer).Take(8).ToList(),
            // Mỗi tab đúng tối đa 10 game, ưu tiên game mẫu Steam.
            TopSellingGames = games.Where(g => g.ListGroup == "hot")
                .OrderByDescending(IsSteamSample).ThenBy(g => g.Id).Take(10).ToList(),
            NewReleaseGames = games.Where(g => g.ListGroup == "new")
                .OrderByDescending(IsSteamSample).ThenBy(g => g.Id).Take(10).ToList(),
            ChristmasSpecialGames = games.Where(g => g.ListGroup == "sale").Take(10).ToList()
        };

        return View(model);
    }

    public async Task<IActionResult> Detail(string id)
    {
        if (User.Identity?.IsAuthenticated != true)
            GetOrCreateGuestToken();

        var games = await LoadGamesAsync();
        var game = games.FirstOrDefault(g =>
            string.Equals(g.Id, id, StringComparison.OrdinalIgnoreCase))
            ?? games.FirstOrDefault(g => g.Id == "frostbound")
            ?? games.First();

        var row = await _context.Games
            .AsNoTracking()
            .Include(g => g.Genres)
            .FirstOrDefaultAsync(g => g.IsFrosty && g.FrostyKey == game.Id);

        var tags = JsonSerializer.Deserialize<List<string>>(row?.CapsuleTagsJson ?? "[]") ?? game.Tags;
        var shots = JsonSerializer.Deserialize<List<string>>(row?.ScreenshotsJson ?? "[]") ?? game.Thumbnails;
        var reqs = JsonSerializer.Deserialize<Dictionary<string, SystemRequirements>>(
            row?.SystemRequirementsJson ?? "{}") ?? new Dictionary<string, SystemRequirements>();

        int dbGameId = row?.Id ?? 0;

        var currentUserId = int.TryParse(
            User.FindFirst(ClaimTypes.NameIdentifier)?.Value,
            out var parsedUserId) ? parsedUserId : 0;

        var isOwned = currentUserId > 0 && dbGameId > 0
            && await _context.LibraryItems.AsNoTracking()
                .AnyAsync(item => item.UserId == currentUserId && item.GameId == dbGameId);

        int? wishlistUserId = currentUserId > 0 ? currentUserId : null;
        if (!wishlistUserId.HasValue)
        {
            var guestToken = Request.Cookies[GuestCookieName];
            if (!string.IsNullOrWhiteSpace(guestToken))
            {
                wishlistUserId = await _context.Users
                    .AsNoTracking()
                    .Where(u => u.SecurityStamp == guestToken)
                    .Select(u => (int?)u.Id)
                    .FirstOrDefaultAsync();
            }
        }

        var isWishlisted = wishlistUserId.HasValue && dbGameId > 0
            && await _context.Wishlists
                .AsNoTracking()
                .AnyAsync(w => w.UserId == wishlistUserId.Value && w.GameId == dbGameId);

        var reviewRows = await _context.Reviews
            .AsNoTracking()
            .Where(r => r.GameId == dbGameId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var myReview = currentUserId > 0
            ? reviewRows.FirstOrDefault(r => r.UserId == currentUserId)
            : null;

        // Vote hiện tại của người xem (user hoặc guest theo cookie) cho từng review.
        var currentVotes = new Dictionary<int, string?>();
        if (reviewRows.Count > 0)
        {
            var reviewIds = reviewRows.Select(r => r.Id).ToList();
            List<Main.Models.Entities.ReviewVote> voteRows;

            if (currentUserId > 0)
            {
                voteRows = await _context.ReviewVotes
                    .AsNoTracking()
                    .Where(v => reviewIds.Contains(v.ReviewId) && v.UserId == currentUserId)
                    .ToListAsync();
            }
            else
            {
                var guestVoteToken = Request.Cookies[GuestCookieName];
                voteRows = string.IsNullOrWhiteSpace(guestVoteToken)
                    ? new List<Main.Models.Entities.ReviewVote>()
                    : await _context.ReviewVotes
                        .AsNoTracking()
                        .Where(v => reviewIds.Contains(v.ReviewId) && v.GuestToken == guestVoteToken)
                        .ToListAsync();
            }

            currentVotes = voteRows.ToDictionary(
                v => v.ReviewId,
                v => v.IsHelpful == true ? "helpful" : v.IsFunny ? "funny" : null);
        }

        var eventRows = await _context.EventItems
            .AsNoTracking()
            .Where(e => e.GameId == dbGameId)
            .OrderByDescending(e => e.CreatedAt)
            .ToListAsync();

        // Review filters: người đã sở hữu game trong thư viện vs người khác.
        var purchasedUserIds = await _context.LibraryItems
            .AsNoTracking()
            .Where(item => item.GameId == dbGameId)
            .Select(item => item.UserId)
            .Distinct()
            .ToListAsync();

        var minReq = reqs.TryGetValue("Minimum", out var minData) ? minData : new SystemRequirements();
        var reviewerSpecs = $"{minReq.OS} · {minReq.Processor} · {minReq.Memory} · {minReq.Graphics}";

        static bool IsVietnamese(string text) => text.Any(ch =>
            (ch >= 'à' && ch <= 'ỹ') || (ch >= 'À' && ch <= 'Ỹ'));

        static double ParseHours(string raw)
        {
            var number = new string(raw.Where(ch => char.IsDigit(ch) || ch == '.').ToArray());
            return double.TryParse(number, NumberStyles.Any, CultureInfo.InvariantCulture, out var hours)
                ? hours
                : 0;
        }

        static string ScoreLabel(int total, int positive)
        {
            if (total == 0) return "No reviews";
            var ratio = (double)positive / total;
            return ratio >= 0.8 ? "Very Positive"
                : ratio >= 0.7 ? "Mostly Positive"
                : ratio >= 0.4 ? "Mixed"
                : "Mostly Negative";
        }

        var recentRows = reviewRows.Where(r => r.CreatedAt >= DateTime.UtcNow.AddDays(-30)).ToList();
        int IsPositive(Main.Models.Entities.Review r) => (r.IsRecommended ?? r.Rating >= 4) ? 1 : 0;

        var rawDesc = row?.Description ?? game.Description ?? "";
        var aboutMarker = "<!--ABOUT-->";
        var markerIdx = rawDesc.IndexOf(aboutMarker, StringComparison.Ordinal);
        var shortDesc = markerIdx >= 0 ? rawDesc[..markerIdx].Trim() : rawDesc;
        var aboutHtml = markerIdx >= 0
            ? rawDesc[(markerIdx + aboutMarker.Length)..].Trim()
            : "<p><strong>" + game.Title + "</strong> là tựa game phiêu lưu hành động lấy bối cảnh mùa đông băng giá. " +
              "Bạn sẽ khám phá những vùng đất đóng băng, học các chiêu võ và đối mặt với những thử thách khắc nghiệt nhất.</p>" +
              "<p>Tính năng nổi bật: thế giới mở, chiến đấu mượt mà, tùy biến nhân vật và chơi cùng bạn bè.</p>";

        static List<string> TagsOf(Main.Models.Entities.Game candidate)
        {
            var candidateTags = JsonSerializer.Deserialize<List<string>>(candidate.CapsuleTagsJson ?? "[]")
                                ?? new List<string>();
            candidateTags.AddRange(candidate.Genres.Select(genre => genre.Name));
            return candidateTags
                .Where(tag => !string.IsNullOrWhiteSpace(tag))
                .Select(tag => tag.Trim())
                .ToList();
        }

        var currentTagSet = tags
            .Concat(row?.Genres.Select(genre => genre.Name) ?? Enumerable.Empty<string>())
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Select(tag => tag.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var currentGenreIds = row?.Genres.Select(genre => genre.Id).ToHashSet() ?? new HashSet<int>();
        var similarCandidates = await _context.Games
            .AsNoTracking()
            .Include(candidate => candidate.Genres)
            .Where(candidate => candidate.Id != dbGameId
                                && candidate.IsFrosty
                                && !candidate.IsDeleted
                                && candidate.Status == "Approved")
            .ToListAsync();

        var similarGames = similarCandidates
            .Select(candidate =>
            {
                var candidateTags = TagsOf(candidate);
                var tagOverlap = candidateTags.Count(currentTagSet.Contains);
                var genreOverlap = candidate.Genres.Count(genre => currentGenreIds.Contains(genre.Id));
                return new
                {
                    Game = candidate,
                    Score = tagOverlap * 2 + genreOverlap * 3
                };
            })
            .OrderByDescending(item => item.Score)
            .ThenByDescending(item => item.Game.IsSpecialOffer)
            .ThenByDescending(item => item.Game.EffectiveDiscountPercent)
            .ThenByDescending(item => item.Game.IsSpotlight)
            .Take(8)
            .Select(item => ToGameModel(item.Game))
            .ToList();

        // Gắn review stats cho các game tương tự để popover hover có nhãn/số lượng đánh giá.
        var similarIds = similarGames.Select(game => game.DbGameId).Distinct().ToList();
        if (similarIds.Count > 0)
        {
            var similarReviewStats = await _context.Reviews
                .AsNoTracking()
                .Where(review => similarIds.Contains(review.GameId))
                .Select(review => new
                {
                    review.GameId,
                    Positive = review.IsRecommended ?? review.Rating >= 4
                })
                .ToListAsync();

            var statsByGame = similarReviewStats
                .GroupBy(review => review.GameId)
                .ToDictionary(
                    group => group.Key,
                    group => new { Count = group.Count(), Positive = group.Count(review => review.Positive) });

            foreach (var similar in similarGames)
            {
                var steamCount = similar.ReviewCount;

                if (!statsByGame.TryGetValue(similar.DbGameId, out var stats) || stats.Count == 0)
                {
                    similar.ReviewSummaryKey = "NoReviews";
                    continue;
                }

                var ratio = stats.Positive / (double)stats.Count;
                similar.ReviewSummaryKey = ratio >= 0.8 ? "VeryPositive"
                    : ratio >= 0.7 ? "MostlyPositive"
                    : ratio >= 0.4 ? "Mixed"
                    : "MostlyNegative";

                if (steamCount <= 0)
                {
                    similar.ReviewCount = stats.Count;
                }
            }
        }

        var displayedReviewCount = (row?.SteamReviewCount ?? 0) > 0
            ? row!.SteamReviewCount
            : reviewRows.Count;

        var model = new DetailGameViewModel
        {
            Id = game.Id,
            DbGameId = row?.Id ?? 0,
            Title = game.Title,
            Category = game.Category,
            HeaderImage = game.BannerUrl,
            ShortDescription = shortDesc,
            AboutThisGameHtml = aboutHtml,
            Developer = row?.Developer ?? "Everstone Studio",
            Publisher = row?.PublisherName ?? "Northwind Interactive",
            ReleaseDate = row?.ReleaseDate ?? "15 Nov, 2026",
            OverallReviews = ScoreLabel(reviewRows.Count, reviewRows.Sum(IsPositive)),
            RecentReviews = ScoreLabel(recentRows.Count, recentRows.Sum(IsPositive)),
            OverallReviewCount = displayedReviewCount.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")),
            RecentReviewCount = recentRows.Count.ToString("N0", CultureInfo.InvariantCulture),
            OriginalPrice = game.OriginalPrice,
            SalePrice = game.SalePrice,
            DiscountPercent = game.DiscountPercent,
            IsSaleActive = game.IsSaleActive,
            SaleEndDate = game.SaleEndDate,
            IsOwned = isOwned,
            CanReview = isOwned,
            // Form chỉ có 2 lựa chọn nên chuẩn hóa về 5 (tích cực) / 1 (không tích cực).
            MyReviewRating = myReview is null ? 0 : ((myReview.IsRecommended ?? myReview.Rating >= 4) ? 5 : 1),
            MyReviewContent = myReview?.Content ?? string.Empty,
            IsWishlisted = isWishlisted,
            CapsuleTags = tags,
            Screenshots = shots.Count > 0 ? shots : game.Thumbnails,
            TrailerVideoUrl = row?.TrailerUrl ?? "https://www.youtube.com/embed/ScMzIvxBSi4",
            Minimum = reqs.TryGetValue("Minimum", out var min) ? min : new SystemRequirements(),
            Recommended = reqs.TryGetValue("Recommended", out var rec) ? rec : new SystemRequirements(),
            SupportedLanguages = new List<SupportedLanguage>
            {
                new() { Name = "English", Interface = true, FullAudio = true, Subtitles = true },
                new() { Name = "Japanese", Interface = true, FullAudio = true, Subtitles = true },
                new() { Name = "Simplified Chinese", Interface = true, FullAudio = true, Subtitles = true },
                new() { Name = "Traditional Chinese", Interface = true, FullAudio = false, Subtitles = true },
                new() { Name = "Tiếng Việt", Interface = true, FullAudio = false, Subtitles = true }
            },
            Features = new List<string>
            {
                "Single-player", "Online PvP", "Online Co-op", "Cross-Platform Multiplayer",
                "Steam Achievements", "Full Controller Support"
            },
            CustomerReviews = reviewRows.Select(r => new CustomerReview
            {
                Id = r.Id,
                Avatar = r.Avatar ?? "",
                Username = r.Username ?? "Player",
                ReviewCount = r.ReviewCount ?? "1 review",
                HoursOnRecord = r.HoursOnRecord ?? "",
                IsRecommended = r.IsRecommended ?? r.Rating >= 4,
                PostDate = r.PostDate ?? r.CreatedAt.ToString("dd MMMM"),
                HelpfulCount = r.HelpfulCount,
                FunnyCount = r.FunnyCount,
                ReviewText = r.Content ?? "",
                Rating = r.Rating,
                PurchaseType = purchasedUserIds.Contains(r.UserId) ? "frosty" : "other",
                Language = IsVietnamese((r.Content ?? string.Empty) + (r.Username ?? string.Empty)) ? "vi" : "en",
                DaysAgo = (int)Math.Max(0, (DateTime.UtcNow - r.CreatedAt).TotalDays),
                PlaytimeHours = ParseHours(r.HoursOnRecord ?? string.Empty),
                ReviewerSpecs = reviewerSpecs,
                CurrentUserVote = currentVotes.TryGetValue(r.Id, out var currentVote) ? currentVote : null
            }).ToList(),
            SimilarGames = similarGames,
            RecentEvents = eventRows.Select(e => new NewsItem
            {
                Image = e.Image,
                Title = e.Title,
                Date = e.Date
            }).ToList(),
            SocialLinks = new SocialLinks { Website = "#", Discord = "#", Youtube = "#", X = "#", Community = "#" }
        };

        return View("Detail", model);
    }

    /// <summary>Đổi ngôn ngữ, lưu lựa chọn vào cookie .AspNetCore.Culture trong 1 năm.</summary>
    [HttpPost]
    [Route("Home/SetLanguage")]
    public IActionResult SetLanguage(string culture, string? returnUrl = null)
    {
        var allowed = new[] { "vi-VN", "en-US" };
        if (!allowed.Contains(culture, StringComparer.OrdinalIgnoreCase))
            culture = "vi-VN";

        Response.Cookies.Append(
            CookieRequestCultureProvider.DefaultCookieName,
            CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
            new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddYears(1),
                HttpOnly = true,
                SameSite = SameSiteMode.Lax
            });

        return LocalRedirect(string.IsNullOrEmpty(returnUrl) ? "/" : returnUrl);
    }

    // ---------- Tra cứu đơn hàng cho khách lẻ ----------

    [HttpGet]
    public IActionResult TrackOrder() => View(new TrackOrderViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> TrackOrder(TrackOrderViewModel model)
    {
        var code = (model.OrderCode ?? string.Empty).Trim();
        var email = (model.CustomerEmail ?? string.Empty).Trim();

        model.OrderCode = code;
        model.CustomerEmail = email;
        model.Searched = true;

        if (code.Length == 0 || email.Length == 0)
        {
            model.Error = LanguageHelper.T("TrackRequired");
            return View(model);
        }

        // Mã đơn và email đều so sánh không phân biệt hoa/thường để khách dễ nhập.
        // Với user đã đăng nhập: đơn legacy có thể chưa có CustomerEmail, nên đối chiếu
        // thêm với email tài khoản của chính user đó (theo UserId trên đơn).
        var idClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        int? currentUserId = int.TryParse(idClaim, out var parsedUserId) ? parsedUserId : null;
        string? accountEmail = null;
        if (currentUserId.HasValue)
        {
            accountEmail = await _context.Users.AsNoTracking()
                .Where(u => u.Id == currentUserId.Value)
                .Select(u => u.Email)
                .FirstOrDefaultAsync();
        }

        var normalizedEmail = email.ToLower();
        var order = await _context.Orders
            .AsNoTracking()
            .Include(o => o.OrderItems)
                .ThenInclude(i => i.Game)
            .FirstOrDefaultAsync(o =>
                o.OrderCode.ToUpper() == code.ToUpper()
                && (
                    (o.CustomerEmail != null && o.CustomerEmail.ToLower() == normalizedEmail)
                    || (currentUserId.HasValue && o.UserId == currentUserId.Value
                        && accountEmail != null && accountEmail.ToLower() == normalizedEmail)
                ));

        if (order is null)
        {
            model.Error = LanguageHelper.T("TrackNotFound");
            return View(model);
        }

        model.Found = true;
        model.Status = order.Status;
        model.TotalAmount = order.TotalAmount;
        model.CreatedAt = order.CreatedAt.ToLocalTime();
        model.PaidAt = order.PaidAt?.ToLocalTime();

        // Chỉ xác nhận "đã vào thư viện" khi đơn đã thanh toán xong.
        model.ShowLibrary = string.Equals(
            order.Status,
            OrderStatus.Completed.ToString(),
            StringComparison.OrdinalIgnoreCase);

        var orderGameIds = order.OrderItems
            .Select(item => item.GameId)
            .Distinct()
            .ToList();

        var ownedIds = model.ShowLibrary
            ? await _context.LibraryItems
                .AsNoTracking()
                .Where(item => item.UserId == order.UserId && orderGameIds.Contains(item.GameId))
                .Select(item => item.GameId)
                .ToListAsync()
            : new List<int>();

        model.Items = order.OrderItems
            .Select(item => new TrackedOrderItem
            {
                GameTitle = item.Game?.Title ?? $"Game #{item.GameId}",
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                InLibrary = ownedIds.Contains(item.GameId)
            })
            .ToList();

        return View(model);
    }

    /// <summary>Route cũ /Home/Wishlist → trang Wishlist riêng.</summary>
    public IActionResult Wishlist() => RedirectToAction("Index", "Wishlist");

    /// <summary>Trang giỏ hàng Frosty: đọc CartItems từ Pipe_Web_DB theo user hoặc guest.</summary>
    public async Task<IActionResult> Cart()
    {
        int userId = 0;
        var claimValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (int.TryParse(claimValue, out var claimedId) && claimedId > 0)
        {
            userId = claimedId;
        }
        else
        {
            var token = Request.Cookies[GuestCookieName];
            if (!string.IsNullOrWhiteSpace(token))
            {
                userId = await _context.Users
                    .AsNoTracking()
                    .Where(u => u.SecurityStamp == token)
                    .Select(u => u.Id)
                    .FirstOrDefaultAsync();
            }
        }

        var items = new List<CartItemViewModel>();

        if (userId > 0)
        {
            var rows = await _context.CartItems
                .AsNoTracking()
                .Include(c => c.Game)
                .Where(c => c.UserId == userId)
                .OrderBy(c => c.AddedAt)
                .ToListAsync();

            var catalog = await LoadGamesAsync();

            foreach (var row in rows)
            {
                if (row.Game is null || row.Game.IsDeleted || row.Game.Status != "Approved")
                    continue;

                var key = row.Game.FrostyKey ?? row.Game.Id.ToString();
                var game = catalog.FirstOrDefault(g =>
                    string.Equals(g.Id, key, StringComparison.OrdinalIgnoreCase));
                if (game is null) continue;

                items.Add(new CartItemViewModel
                {
                    CartItemId = row.Id,
                    DbGameId = row.GameId,
                    Id = game.Id,
                    Title = game.Title,
                    BannerUrl = game.BannerUrl,
                    AddedAt = row.AddedAt.ToLocalTime(),
                    DiscountPercent = game.DiscountPercent,
                    OriginalPrice = game.OriginalPrice,
                    // Giá hiển thị luôn đi qua lịch hẹn sale (EffectivePrice).
                    SalePrice = row.UnitPrice > 0 ? row.UnitPrice : game.SalePrice,
                    Quantity = Math.Max(1, row.Quantity)
                });
            }
        }

        return View(new CartViewModel { Items = items });
    }

    /// <summary>Trang Review + Purchase (bước cuối, tách khỏi giỏ hàng).</summary>
    [HttpGet]
    public async Task<IActionResult> Checkout()
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return RedirectToAction("Login", "Auth", new { returnUrl = "/Home/Checkout" });
        }

        var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdValue, out var userId) || userId <= 0)
        {
            return RedirectToAction("Login", "Auth", new { returnUrl = "/Home/Checkout" });
        }

        var rows = await _context.CartItems
            .AsNoTracking()
            .Include(c => c.Game)
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.AddedAt)
            .ToListAsync();

        if (rows.Count == 0)
        {
            return RedirectToAction(nameof(Cart));
        }

        var catalog = await LoadGamesAsync();
        var items = new List<CartItemViewModel>();

        foreach (var row in rows)
        {
            if (row.Game is null || row.Game.IsDeleted || row.Game.Status != "Approved")
                continue;

            var key = row.Game.FrostyKey ?? row.Game.Id.ToString();
            var game = catalog.FirstOrDefault(g =>
                string.Equals(g.Id, key, StringComparison.OrdinalIgnoreCase));
            if (game is null) continue;

            items.Add(new CartItemViewModel
            {
                CartItemId = row.Id,
                DbGameId = row.GameId,
                Id = game.Id,
                Title = game.Title,
                BannerUrl = game.BannerUrl,
                AddedAt = row.AddedAt.ToLocalTime(),
                DiscountPercent = game.DiscountPercent,
                OriginalPrice = game.OriginalPrice,
                SalePrice = row.UnitPrice > 0 ? row.UnitPrice : game.SalePrice,
                Quantity = 1
            });
        }

        if (items.Count == 0)
        {
            return RedirectToAction(nameof(Cart));
        }

        // Đọc cả 2 nguồn số dư để không mất nút thanh toán bằng ví khi 1 trong 2 bị lệch.
        var userWalletBalance = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.WalletBalance)
            .FirstOrDefaultAsync();
        var walletRowBalance = await _context.Wallets
            .AsNoTracking()
            .Where(w => w.UserId == userId)
            .Select(w => w.Balance)
            .FirstOrDefaultAsync();
        var walletBalance = Math.Max(userWalletBalance, walletRowBalance);

        return View(new CartViewModel { Items = items, WalletBalance = walletBalance });
    }

    /// <summary>Dữ liệu giỏ hàng cho bảng thanh toán kiểu Steam (không cần form địa chỉ).</summary>
    [HttpGet]
    public async Task<IActionResult> CartInfo()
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

        var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdValue, out var userId) || userId <= 0)
        {
            return Unauthorized(new { success = false, message = LanguageHelper.T("PurchaseLoginRequired") });
        }

        var rows = await _context.CartItems
            .AsNoTracking()
            .Include(c => c.Game)
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.AddedAt)
            .ToListAsync();

        var items = rows
            .Where(c => c.Game is not null && !c.Game.IsDeleted && c.Game.Status == "Approved")
            .Select(c => new
            {
                id = c.Game.FrostyKey ?? c.Game.Id.ToString(),
                dbGameId = c.GameId,
                title = c.Game.Title,
                image = c.Game.CoverImagePath ?? "/images/games/placeholder.jpg",
                price = c.Game.EffectivePrice,
                originalPrice = c.Game.Price,
                discountPercent = c.Game.EffectiveDiscountPercent
            })
            .ToList();

        return Ok(new
        {
            success = true,
            items,
            count = items.Count,
            total = items.Sum(item => item.price)
        });
    }

    private const string GuestCookieName = "frosty_guest";

    /// <summary>Lấy (hoặc tạo) GuestToken riêng cho từng trình duyệt, lưu cookie 30 ngày.</summary>
    private string GetOrCreateGuestToken()
    {
        var token = Request.Cookies[GuestCookieName];
        if (!string.IsNullOrWhiteSpace(token) && token.Length <= 64)
            return token;

        token = Guid.NewGuid().ToString("N");
        Response.Cookies.Append(GuestCookieName, token, new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddDays(30),
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps
        });
        return token;
    }

    /// <summary>User đang đăng nhập, hoặc một user ảo riêng theo GuestToken.</summary>
    private async Task<int> ResolveUserIdAsync(string? guestToken = null)
    {
        var claimValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (int.TryParse(claimValue, out var claimedId) && claimedId > 0)
            return claimedId;

        guestToken ??= GetOrCreateGuestToken();

        var guest = await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.SecurityStamp == guestToken);

        if (guest is null)
        {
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
        }

        return guest.Id;
    }

    public async Task<IActionResult> Profile(string? email = null)
    {
        bool authenticated = User.Identity?.IsAuthenticated == true;
        string? guestToken = authenticated ? null : Request.Cookies[GuestCookieName];
        if (!authenticated && string.IsNullOrWhiteSpace(guestToken))
            guestToken = GetOrCreateGuestToken();

        int userId = await ResolveUserIdAsync(guestToken);

        var user = await _context.Users
            .AsNoTracking()
            .Include(u => u.Wallet)
            .FirstOrDefaultAsync(u => u.Id == userId);

        var ordersQuery = _context.Orders
            .AsNoTracking()
            .Include(o => o.OrderItems)
                .ThenInclude(i => i.Game)
            .AsQueryable();

        if (authenticated)
        {
            ordersQuery = ordersQuery.Where(o => o.UserId == userId);
        }
        else if (!string.IsNullOrWhiteSpace(guestToken))
        {
            ordersQuery = ordersQuery.Where(o => o.GuestToken == guestToken);
        }
        else if (!string.IsNullOrWhiteSpace(email))
        {
            ordersQuery = ordersQuery.Where(o => o.CustomerEmail == email);
        }
        else
        {
            ordersQuery = ordersQuery.Where(o => false);
        }

        var orders = await ordersQuery
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync();

        var model = new FrostyProfileViewModel
        {
            Username = user?.Username ?? "frosty_guest",
            FullName = user?.FullName ?? "Frosty Guest",
            Email = user?.Email ?? "guest@frosty.local",
            JoinedAt = user?.JoinedAt ?? DateTime.UtcNow,
            WalletBalance = Math.Max(user?.WalletBalance ?? 0m, user?.Wallet?.Balance ?? 0m),
            IsGuest = User.Identity?.IsAuthenticated != true,
            Orders = orders.Select(o => new FrostyOrderSummary
            {
                OrderCode = o.OrderCode,
                CreatedAt = o.CreatedAt,
                TotalAmount = o.TotalAmount,
                Status = o.Status,
                GameTitles = o.OrderItems
                    .Where(i => i.Game != null)
                    .Select(i => i.Game!.Title)
                    .ToList()
            }).ToList()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> PointsShop()
    {
        var points = 0;
        var claimValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (int.TryParse(claimValue, out var userId) && userId > 0)
        {
            points = await _context.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => u.RewardPoints)
                .FirstOrDefaultAsync();
        }

        return View(new PointsShopViewModel
        {
            Points = points,
            Items = new List<PointsShopItem>
            {
                new()
                {
                    Id = "avatar-frame",
                    Name = "Khung avatar Noel",
                    Description = "Viền tuyết rơi quanh avatar trên trang cá nhân.",
                    Icon = "award",
                    Cost = 300
                },
                new()
                {
                    Id = "animated-avatar",
                    Name = "Avatar tuyết rơi",
                    Description = "Hiệu ứng tuyết rơi nhẹ cho avatar.",
                    Icon = "sparkle",
                    Cost = 500
                },
                new()
                {
                    Id = "profile-bg",
                    Name = "Hình nền Băng Giá",
                    Description = "Nền Frosty Store cho trang hồ sơ.",
                    Icon = "gift",
                    Cost = 800
                }
            }
        });
    }

    public async Task<IActionResult> Support()
    {
        int userId = await ResolveUserIdAsync();
        var email = await _context.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.Email)
            .FirstOrDefaultAsync();

        ViewData["SupportEmail"] = email ?? "guest@frosty.local";
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("Home/SendSupportTicket")]
    public async Task<IActionResult> SendSupportTicket([FromBody] SupportTicketRequest model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new SupportTicketResponse
            {
                Success = false,
                Message = LanguageHelper.T("SupportTicketInvalid")
            });
        }

        try
        {
            int userId = await ResolveUserIdAsync();
            var ticket = new SupportTicket
            {
                UserId = userId,
                Email = model.Email.Trim(),
                Subject = model.Subject.Trim(),
                Message = model.Message.Trim(),
                Category = SupportTicketDisplay.NormalizeCategory(model.Category),
                Priority = SupportPriority.Medium.ToString(),
                Status = SupportTicketStatus.Open.ToString(),
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _context.SupportTickets.Add(ticket);
            await _context.SaveChangesAsync();

            return Ok(new SupportTicketResponse
            {
                Success = true,
                Message = LanguageHelper.T("SupportTicketCreated"),
                TicketId = ticket.Id
            });
        }
        catch (DbUpdateException ex)
        {
            return StatusCode(500, new SupportTicketResponse
            {
                Success = false,
                Message = string.Format(LanguageHelper.T("SupportTicketSaveFailed"),
                    ex.InnerException?.Message ?? ex.Message)
            });
        }
    }

    /// <summary>100 điểm cho mỗi 10.000đ thanh toán Completed.</summary>
    private static int PointsFor(decimal total) => (int)(total / 10000m) * 100;

        [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("Home/DatHang")]
    public async Task<IActionResult> DatHang([FromBody] DatHangRequest model)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(new DonHangResponse
            {
                Success = false,
                Message = LanguageHelper.T("OrderInvalid")
            });
        }

        // Giống Steam: game mua xong phải nằm trong thư viện tài khoản,
        // nên bắt buộc đăng nhập trước khi tạo đơn.
        if (User.Identity?.IsAuthenticated != true)
        {
            return Unauthorized(new DonHangResponse
            {
                Success = false,
                Message = LanguageHelper.T("PurchaseLoginRequired"),
                LoginUrl = Url.Action("Login", "Auth", new { returnUrl = "/Home/Cart" }) ?? "/Auth/Login"
            });
        }

        if (!model.AcceptTerms)
        {
            return BadRequest(new DonHangResponse
            {
                Success = false,
                Message = "Vui lòng đồng ý với Điều khoản dịch vụ và Chính sách hoàn tiền."
            });
        }

        var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdValue, out var userId) || userId <= 0)
        {
            return Unauthorized(new DonHangResponse
            {
                Success = false,
                Message = LanguageHelper.T("PurchaseLoginRequired"),
                LoginUrl = Url.Action("Login", "Auth", new { returnUrl = "/Home/Cart" }) ?? "/Auth/Login"
            });
        }

        // Giỏ hàng phía server là nguồn dữ liệu duy nhất — không tin GameIds/giá từ client.
        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {

        var cartRows = await _context.CartItems
            .Include(c => c.Game)
            .Where(c => c.UserId == userId)
            .OrderBy(c => c.AddedAt)
            .ToListAsync();

        var validRows = cartRows
            .Where(c => c.Game is not null && !c.Game.IsDeleted && c.Game.Status == "Approved")
            .ToList();

        if (validRows.Count == 0)
        {
            return BadRequest(new DonHangResponse
            {
                Success = false,
                Message = LanguageHelper.T("CartEmptyLegacy")
            });
        }

        var dbGameIds = validRows.Select(c => c.GameId).Distinct().ToList();
        var ownedGameIds = await _libraryService.GetOwnedGameIdsAsync(userId, dbGameIds);
        if (ownedGameIds.Count > 0)
        {
            var ownedTitles = validRows
                .Where(c => ownedGameIds.Contains(c.GameId))
                .Select(c => c.Game!.Title)
                .Distinct();

            return BadRequest(new DonHangResponse
            {
                Success = false,
                Message = string.Format(LanguageHelper.T("AlreadyOwnedGame"), string.Join(", ", ownedTitles))
            });
        }

        // Giá snapshot lúc thêm giỏ; dòng cũ chưa có snapshot thì dùng giá hiện tại.
        decimal UnitPriceOf(CartItem row) =>
            row.UnitPrice > 0 ? row.UnitPrice : row.Game!.EffectivePrice;

        var lines = validRows
            .GroupBy(row => row.GameId)
            .Select(group => group.First())
            .Select(row => new { Row = row, UnitPrice = UnitPriceOf(row) })
            .ToList();

        decimal total = lines.Sum(line => line.UnitPrice);
        string orderCode = FrostyVietQRHelper.GenerateOrderCode();

        var idempotencyKey = string.IsNullOrWhiteSpace(model.IdempotencyKey)
            ? null
            : model.IdempotencyKey.Trim();
        if (idempotencyKey is { Length: > 64 })
        {
            idempotencyKey = idempotencyKey[..64];
        }

        var accountEmail = await _context.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => u.Email)
            .FirstOrDefaultAsync();

            // Idempotency: cùng khoá từ một phiên checkout chỉ tạo/trả về đúng một đơn.
            if (!string.IsNullOrWhiteSpace(idempotencyKey))
            {
                var existing = await _context.Orders
                    .Include(o => o.OrderItems)
                    .FirstOrDefaultAsync(o => o.UserId == userId && o.IdempotencyKey == idempotencyKey);

                if (existing is not null
                    && !string.Equals(existing.Status, OrderStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    string? existingTitle = null;
                    if (existing.OrderItems.Count == 1)
                    {
                        var gameId = existing.OrderItems.First().GameId;
                        existingTitle = await _context.Games
                            .Where(g => g.Id == gameId)
                            .Select(g => g.Title)
                            .FirstOrDefaultAsync();
                    }

                    await transaction.CommitAsync();
                    return Ok(BuildOrderResponse(existing, gameTitle: existingTitle));
                }

                if (existing is not null)
                {
                    // Đơn cũ đã huỷ: nhả khoá để lần mua lại tạo đơn mới.
                    existing.IdempotencyKey = null;
                    await _context.SaveChangesAsync();
                }
            }

            var payByWallet = string.Equals(model.PaymentMethod, "wallet", StringComparison.OrdinalIgnoreCase);
            var useWallet = payByWallet || model.UseWallet;
            decimal walletApplied = 0;

            if (useWallet)
            {
                var walletUser = await _context.Users.FirstOrDefaultAsync(u => u.Id == userId);
                if (walletUser is null)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new DonHangResponse
                    {
                        Success = false,
                        Message = LanguageHelper.T("WalletLoginRequired")
                    });
                }

                walletApplied = Math.Min(walletUser.WalletBalance, total);
                if (payByWallet && walletApplied < total)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new DonHangResponse
                    {
                        Success = false,
                        Message = LanguageHelper.T("WalletInsufficient")
                    });
                }

                if (walletApplied > 0)
                {
                    walletUser.WalletBalance -= walletApplied;

                    // Giữ bảng Wallets (dùng ở /Wallet) khớp với số dư trên User.
                    var walletRow = await _context.Wallets.FirstOrDefaultAsync(w => w.UserId == userId);
                    if (walletRow is not null)
                    {
                        walletRow.Balance = walletUser.WalletBalance;
                    }
                }
            }

            var fullyPaid = total > 0 && walletApplied >= total;
            var paymentMethod = fullyPaid
                ? "Wallet"
                : walletApplied > 0 ? "Split" : "VietQR";

            var order = new Order
            {
                OrderCode = orderCode,
                UserId = userId,
                TotalAmount = total,
                WalletAmount = walletApplied,
                PaymentMethod = paymentMethod,
                IdempotencyKey = idempotencyKey,
                Status = OrderStatus.PendingPayment.ToString(),
                Note = model.Note,
                CustomerEmail = accountEmail ?? model.Email,
                GuestToken = null,
                CreatedAt = DateTime.UtcNow,
                // Lưu UTC để đồng bộ với CreatedAt/PaidAt khi hiển thị hóa đơn.
                TermsAcceptedAt = model.AcceptTerms ? DateTime.UtcNow : null
            };

            foreach (var line in lines)
            {
                order.OrderItems.Add(new OrderItem
                {
                    GameId = line.Row.GameId,
                    Quantity = 1,
                    UnitPrice = line.UnitPrice
                });
            }

            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            // Ví đủ tiền => hoàn tất ngay trong cùng transaction.
            if (fullyPaid)
            {
                await _fulfillmentService.CompleteAsync(order, "Wallet");
            }

            await transaction.CommitAsync();

            return Ok(BuildOrderResponse(
                order,
                total,
                lines.Count == 1
                    ? lines[0].Row.Game!.Title
                    : string.Format(LanguageHelper.T("CartCheckoutTitle"), lines.Count)));
        }
        catch (DbUpdateException ex)
        {
            try { await transaction.RollbackAsync(); } catch { /* transaction đã đóng */ }
            return StatusCode(500, new DonHangResponse
            {
                Success = false,
                Message = string.Format(LanguageHelper.T("DbSaveFailed"),
                    ex.InnerException?.Message ?? ex.Message)
            });
        }
        catch (Exception ex)
        {
            try { await transaction.RollbackAsync(); } catch { /* transaction đã đóng */ }
            _logger.LogError(ex, "Tạo đơn hàng thất bại cho user {UserId}.", userId);
            return StatusCode(500, new DonHangResponse
            {
                Success = false,
                Message = "Không thể tạo đơn hàng. Vui lòng thử lại."
            });
        }
    }

    /// <summary>Chuẩn hoá phản hồi DatHang cho cả đơn mới và đơn trả về do idempotency.</summary>
    private DonHangResponse BuildOrderResponse(Order order, decimal? total = null, string? gameTitle = null)
    {
        var isCompleted = string.Equals(
            order.Status, OrderStatus.Completed.ToString(), StringComparison.OrdinalIgnoreCase);
        var orderTotal = total ?? order.TotalAmount;
        var walletUsed = order.WalletAmount;
        var remaining = Math.Max(0, orderTotal - walletUsed);
        var receiptUrl = Url.Action("Receipt", "Order", new { orderCode = order.OrderCode })
                         ?? $"/Order/Receipt?orderCode={Uri.EscapeDataString(order.OrderCode)}";

        return new DonHangResponse
        {
            Success = true,
            Message = isCompleted
                ? LanguageHelper.T("WalletPaidSuccess")
                : LanguageHelper.T("OrderCreatedVietQR"),
            OrderCode = order.OrderCode,
            Amount = isCompleted ? orderTotal : remaining,
            TotalAmount = orderTotal,
            WalletApplied = walletUsed,
            WalletPaid = isCompleted,
            QrUrl = isCompleted ? string.Empty : FrostyVietQRHelper.BuildQrUrl(remaining, order.OrderCode),
            ReceiptUrl = isCompleted ? receiptUrl : string.Empty,
            GameTitle = gameTitle
                ?? (order.OrderItems.Count == 1
                    ? "1 game"
                    : string.Format(LanguageHelper.T("CartCheckoutTitle"), order.OrderItems.Count))
        };
    }
/// <summary>
    /// Xác nhận đã chuyển khoản: PendingPayment -> Completed và cấp quyền sở hữu
    /// trực tiếp vào thư viện của người mua.
    /// </summary>
        [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("Home/CheckPayment")]
    public async Task<IActionResult> CheckPayment([FromQuery] string orderCode)
    {
        if (string.IsNullOrWhiteSpace(orderCode))
        {
            return BadRequest(new { success = false, message = LanguageHelper.T("MissingOrderCode") });
        }

        if (User.Identity?.IsAuthenticated != true)
        {
            return Unauthorized(new { success = false, message = LanguageHelper.T("PurchaseLoginRequired") });
        }

        var userIdValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!int.TryParse(userIdValue, out var userId) || userId <= 0)
        {
            return Unauthorized(new { success = false, message = LanguageHelper.T("PurchaseLoginRequired") });
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.OrderCode == orderCode);

            if (order is null)
            {
                await transaction.RollbackAsync();
                return NotFound(new { success = false, message = LanguageHelper.T("OrderNotFound") });
            }

            // Chỉ chủ đơn mới được xác nhận (tránh đoán OrderCode của người khác).
            if (order.UserId != userId)
            {
                await transaction.RollbackAsync();
                return Forbid();
            }

            if (string.Equals(order.Status, OrderStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                await transaction.RollbackAsync();
                return BadRequest(new { success = false, message = LanguageHelper.T("OrderCancelled") });
            }

            var alreadyCompleted = string.Equals(
                order.Status, OrderStatus.Completed.ToString(), StringComparison.OrdinalIgnoreCase);

            if (!alreadyCompleted
                && !string.Equals(order.Status, OrderStatus.PendingPayment.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                await transaction.RollbackAsync();
                return BadRequest(new { success = false, message = LanguageHelper.T("OrderStatusInvalid") });
            }

            // Đơn tạo trước nâng cấp có thể chưa lưu vết điều khoản; chốt tại thời điểm xác nhận.
            order.TermsAcceptedAt ??= DateTime.UtcNow;

            await _fulfillmentService.CompleteAsync(order);
            await transaction.CommitAsync();

            var receiptUrl = Url.Action("Receipt", "Order", new { orderCode })
                             ?? $"/Order/Receipt?orderCode={Uri.EscapeDataString(orderCode)}";

            return Ok(new
            {
                success = true,
                message = alreadyCompleted
                    ? LanguageHelper.T("OrderAlreadyConfirmed")
                    : LanguageHelper.T("PaymentSuccessToast"),
                orderCode,
                alreadyCompleted,
                receiptUrl
            });
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync();
            return StatusCode(500, new
            {
                success = false,
                message = string.Format(LanguageHelper.T("PaymentConfirmFailed"),
                    ex.InnerException?.Message ?? ex.Message)
            });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Xác nhận thanh toán đơn {OrderCode} thất bại.", orderCode);
            return StatusCode(500, new { success = false, message = "Xác nhận thanh toán thất bại." });
        }
    }
}
