using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using FrostyStore.Models;
using Main.Data;
using Main.Models.DTOs;
using Main.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Main.Services
{
    /// <summary>
    /// Hybrid AI engine cho Frosty Store:
    /// - Ưu tiên gọi Gemini API với ngữ cảnh dữ liệu thật lấy từ SQL Server.
    /// - Tự động fallback sang LocalRuleEngine (regex + EF Core/SQL Server) khi
    ///   thiếu API key, mất mạng, timeout hoặc hết quota.
    /// </summary>
    public class AiService : IAiService
    {
        private const string PlaceholderKey = "YOUR_GEMINI_API_KEY_HERE";
        private const int MaxChatGames = 4;
        private const int MaxReviews = 10;

        private static string AiLanguageRules => """
QUY TẮC BẮT BUỘC:
1. Luôn trả lời bằng 100% tiếng Việt tự nhiên. Tuyệt đối không để lọt câu tiếng Anh thô vào câu trả lời.
2. Mọi dữ liệu đầu vào, kể cả review tiếng Anh trong CSDL, BẮT BUỘC phải được dịch và tóm tắt lại bằng tiếng Việt; không trích nguyên văn tiếng Anh.
3. Xưng "mình", gọi người dùng là "bạn" hoặc "game thủ". Giọng thân thiện, mượt mà, am hiểu game, không trả lời máy móc kiểu copy-paste.
4. Không dùng markdown, không bịa thông tin ngoài dữ liệu được cung cấp.
""";

        private static readonly Dictionary<string, string[]> GenreKeywords = new(StringComparer.OrdinalIgnoreCase)
        {
            ["indie"] = new[] { "Indie" },
            ["độc lập"] = new[] { "Indie" },
            ["nhập vai"] = new[] { "RPG", "Nhập vai" },
            ["rpg"] = new[] { "RPG" },
            ["soulslike"] = new[] { "Souls-like", "Soulslike" },
            ["hành động"] = new[] { "Action", "Hành động" },
            ["action"] = new[] { "Action", "Hành động" },
            ["kinh dị"] = new[] { "Horror" },
            ["horror"] = new[] { "Horror" },
            ["sinh tồn"] = new[] { "Survival" },
            ["chiến thuật"] = new[] { "Strategy" },
            ["strategy"] = new[] { "Strategy" },
            ["xây thành phố"] = new[] { "City Builder", "Building" },
            ["quản lý"] = new[] { "Management", "Simulation" },
            ["phiêu lưu"] = new[] { "Adventure" },
            ["adventure"] = new[] { "Adventure" },
            ["mô phỏng"] = new[] { "Simulation" },
            ["simulation"] = new[] { "Simulation" },
            ["giải đố"] = new[] { "Puzzle" },
            ["puzzle"] = new[] { "Puzzle" },
            ["bắn súng"] = new[] { "FPS", "Shooter" },
            ["fps"] = new[] { "FPS", "Shooter" },
            ["thể thao"] = new[] { "Sports" },
            ["đua xe"] = new[] { "Racing" },
            ["đối kháng"] = new[] { "Fighting" },
            ["co-op"] = new[] { "Co-op" },
            ["chơi cùng bạn"] = new[] { "Co-op", "Multiplayer" },
            ["nhiều người"] = new[] { "Multiplayer" },
            ["multiplayer"] = new[] { "Multiplayer" },
            ["miễn phí"] = new[] { "Free to Play" },
            ["free"] = new[] { "Free to Play" },
            ["kể chuyện"] = new[] { "Story Rich" },
            ["cốt truyện"] = new[] { "Story Rich" },
            ["thư giãn"] = new[] { "Casual", "Relaxing" },
            ["ấm cúng"] = new[] { "Cozy", "Relaxing" },
            ["nông trại"] = new[] { "Farming Sim", "Farming" },
            ["khó"] = new[] { "Difficult" },
            ["thế giới mở"] = new[] { "Open World" },
            ["roguelike"] = new[] { "Roguelike" },
            ["platformer"] = new[] { "Platformer" },
            ["turn-based"] = new[] { "Turn-Based" }
        };

        private static readonly (string Pattern, string[] Tags)[] ExcludedTagRules =
        {
            ( @"(?:không quá|không|đừng|tránh|né|ít|bớt)\s+(?:chơi\s+)?(?:game\s+)?(?:kinh dị|horror)", new[] { "Horror" } ),
            ( @"(?:không quá|không|đừng|tránh|né|ít|bớt)\s+(?:chơi\s+)?(?:game\s+)?(?:bắn súng|fps|shooter)", new[] { "FPS", "Shooter" } ),
            ( @"(?:không quá|không|đừng|tránh|né|ít|bớt)\s+(?:chơi\s+)?(?:game\s+)?(?:nhiều người|multiplayer|online)", new[] { "Multiplayer", "Online Co-Op" } ),
            ( @"(?:không quá|không|đừng|tránh|né|ít|bớt)\s+(?:chơi\s+)?(?:game\s+)?(?:co-op|coop|hợp tác)", new[] { "Co-op", "Online Co-Op", "Local Co-Op" } )
        };

        private readonly ApplicationDbContext _context;
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;
        private readonly ILogger<AiService> _logger;

        public AiService(
            ApplicationDbContext context,
            HttpClient httpClient,
            IConfiguration configuration,
            ILogger<AiService> logger)
        {
            _context = context;
            _httpClient = httpClient;
            _configuration = configuration;
            _logger = logger;
        }

        public async Task<AiResponse> ProcessQueryAsync(AiRequest request, CancellationToken cancellationToken = default)
        {
            request ??= new AiRequest();
            request.Prompt = (request.Prompt ?? string.Empty).Trim();

            var intent = DetectIntent(request);
            if (intent == AiIntent.General
                && LooksLikeBareGameTitleCandidate(request.Prompt)
                && await IsBareGameTitleQueryAsync(request.Prompt, cancellationToken))
            {
                intent = AiIntent.GameSearch;
            }
            return intent switch
            {
                AiIntent.GameSearch => await HandleGameSearchAsync(request, cancellationToken),
                AiIntent.Recommendation => await HandleRecommendationAsync(request, cancellationToken),
                AiIntent.ReviewSummary => await HandleReviewSummaryAsync(request, cancellationToken),
                AiIntent.SpecsCheck => await CheckSpecsAsync(request, cancellationToken),
                _ => await HandleGeneralAsync(request, cancellationToken)
            };
        }

        public async Task<AiReviewSummaryDto> SummarizeReviewsAsync(int gameId, CancellationToken cancellationToken = default)
        {
            var context = await LoadGameContextAsync(gameId, cancellationToken);

            var result = new AiReviewSummaryDto
            {
                GameId = gameId,
                GameTitle = context?.Title ?? "tựa game này"
            };

            var reviews = context?.Reviews ?? new List<Review>();
            result.ReviewCount = context is not null && context.SteamReviewCount > 0
                ? context.SteamReviewCount
                : reviews.Count;

            if (reviews.Count == 0)
            {
                result.Success = true;
                result.Pros = "Chưa có đánh giá nào cho tựa game này.";
                result.Cons = "Chưa đủ dữ liệu để đánh giá nhược điểm.";
                result.Conclusion = "Hãy là người đầu tiên chia sẻ cảm nhận của bạn.";
                result.Source = "Local";
                return result;
            }

            var local = BuildLocalReviewSummary(reviews);

            if (IsGeminiConfigured() && context is not null)
            {
                var prompt = BuildReviewPrompt(context);
                var raw = await CallGeminiAsync(prompt, cancellationToken);

                if (TryParseJsonObject(raw, out var root))
                {
                    var pros = ReadString(root, "pros");
                    var cons = ReadString(root, "cons");
                    var conclusion = ReadString(root, "conclusion");

                    if (!string.IsNullOrWhiteSpace(pros)
                        && !string.IsNullOrWhiteSpace(cons)
                        && !string.IsNullOrWhiteSpace(conclusion))
                    {
                        result.Success = true;
                        result.Pros = ClipVietnamese(EnsureVietnamese(pros, local.Pros), 320);
                        result.Cons = ClipVietnamese(EnsureVietnamese(cons, local.Cons), 320);
                        result.Conclusion = ClipVietnamese(EnsureVietnamese(conclusion, local.Conclusion), 320);
                        result.Source = "Gemini";
                        return result;
                    }
                }

                _logger.LogWarning("Gemini không trả về tóm tắt review hợp lệ cho game {GameId}. Dùng Local fallback.", gameId);
            }

            result.Success = true;
            result.Pros = local.Pros;
            result.Cons = local.Cons;
            result.Conclusion = local.Conclusion;
            result.Source = "Local";
            return result;
        }

        public async Task<AiResponse> CheckSpecsAsync(AiRequest request, CancellationToken cancellationToken = default)
        {
            request ??= new AiRequest();
            var gameId = ResolveGameId(request);

            if (!gameId.HasValue)
            {
                return new AiResponse
                {
                    Intent = AiIntent.SpecsCheck,
                    TextResponse = "Bạn hãy mở trang chi tiết một tựa game rồi bấm \"AI Check Cấu hình PC\" để mình đối chiếu cấu hình nhé.",
                    SpecsResult = new AiSpecsResultDto { Status = "Yellow", AnalysisText = "Chưa có game để đối chiếu cấu hình." },
                    Source = "Local"
                };
            }

            var context = await LoadGameContextAsync(gameId.Value, cancellationToken);
            if (context is null)
            {
                return new AiResponse
                {
                    Intent = AiIntent.SpecsCheck,
                    TextResponse = "Mình không tìm thấy game này trong hệ thống. Bạn thử mở lại trang chi tiết game nhé.",
                    SpecsResult = new AiSpecsResultDto { Status = "Yellow", AnalysisText = "Không tìm thấy dữ liệu game." },
                    Source = "Local"
                };
            }

            var hasSpecInput = !string.IsNullOrWhiteSpace(request.Cpu)
                               || !string.IsNullOrWhiteSpace(request.Gpu)
                               || request.RamGb.HasValue;

            if (!hasSpecInput)
            {
                var minText = $"{Safe(context.Minimum.Processor)} · {Safe(context.Minimum.Graphics)} · {Safe(context.Minimum.Memory)}";
                var recText = $"{Safe(context.Recommended.Processor)} · {Safe(context.Recommended.Graphics)} · {Safe(context.Recommended.Memory)}";

                return new AiResponse
                {
                    Intent = AiIntent.SpecsCheck,
                    TextResponse = $"Bạn đang xem {context.Title}. Yêu cầu tối thiểu: {minText}. Khuyến nghị: {recText}. " +
                                   "Hãy bấm \"⚡ Tự động quét máy tôi\" trong modal AI Check Cấu hình để mình đối chiếu ngay nhé!",
                    SpecsResult = new AiSpecsResultDto
                    {
                        Status = "Yellow",
                        AnalysisText = $"Chưa có thông số máy của bạn.\nTối thiểu: {minText}\nKhuyến nghị: {recText}\nDùng nút \"⚡ Tự động quét máy tôi\" để điền nhanh CPU/GPU/RAM."
                    },
                    Source = "Local"
                };
            }

            var localResult = EvaluateSpecsLocal(request, context.Title, context.Minimum, context.Recommended);

            if (IsGeminiConfigured())
            {
                var prompt = BuildSpecsPrompt(context, request);
                var raw = await CallGeminiAsync(prompt, cancellationToken);

                if (TryParseJsonObject(raw, out var root))
                {
                    var text = ReadString(root, "text");
                    var status = NormalizeSpecsStatus(ReadString(root, "specsStatus"), localResult.Status);

                    if (LooksLikeVietnamese(text))
                    {
                        return new AiResponse
                        {
                            Intent = AiIntent.SpecsCheck,
                            TextResponse = text.Trim(),
                            SpecsResult = new AiSpecsResultDto { Status = status, AnalysisText = text.Trim() },
                            Source = "Gemini"
                        };
                    }
                }

                _logger.LogWarning("Gemini không trả về kết quả cấu hình hợp lệ cho game {GameId}. Dùng Local fallback.", gameId);
            }

            return new AiResponse
            {
                Intent = AiIntent.SpecsCheck,
                TextResponse = localResult.AnalysisText,
                SpecsResult = localResult,
                Source = "Local"
            };
        }

        private async Task<AiResponse> HandleRecommendationAsync(AiRequest request, CancellationToken cancellationToken)
        {
            var contextualPrompt = GetContextualPrompt(request);
            var games = await LoadCatalogAsync(cancellationToken);
            var currentGame = await LoadGameContextFromRequestAsync(request, cancellationToken);
            var localGames = SelectRecommendedGames(contextualPrompt, games, currentGame);

            if (localGames.Count == 0)
            {
                return new AiResponse
                {
                    Intent = AiIntent.Recommendation,
                    TextResponse = BuildNoRecommendationText(contextualPrompt),
                    Source = "Local"
                };
            }

            if (IsGeminiConfigured())
            {
                // Gemini chỉ được xếp hạng/giải thích các game đã qua bộ lọc cứng bên dưới.
                var prompt = BuildRecommendationPrompt(contextualPrompt, localGames, currentGame);
                var raw = await CallGeminiAsync(prompt, cancellationToken);

                if (TryParseJsonObject(raw, out var root))
                {
                    var text = ReadString(root, "text");
                    var ids = ReadIntArray(root, "gameIds");

                    var byId = localGames
                        .Where(g => ids.Contains(g.Id) && g.Id != currentGame?.Id)
                        .Take(MaxChatGames)
                        .ToList();
                    if (byId.Count == 0)
                    {
                        byId = localGames;
                    }

                    if (LooksLikeVietnamese(text))
                    {
                        return new AiResponse
                        {
                            Intent = AiIntent.Recommendation,
                            TextResponse = text.Trim(),
                            SuggestedGames = BuildCards(byId),
                            Source = "Gemini"
                        };
                    }
                }

                _logger.LogWarning("Gemini không trả về gợi ý game hợp lệ. Dùng Local fallback.");
            }

            var cards = BuildCards(localGames);
            var fallbackText = cards.Count > 0
                ? $"Mình đã lọc {cards.Count} tựa game theo yêu cầu “{CleanLine(contextualPrompt, 180)}”. Bạn xem giá và tag trên từng thẻ để chọn tựa hợp nhất nhé!"
                : "Mình chưa tìm thấy tựa game nào thật sự khớp yêu cầu. Bạn thử nới ngân sách hoặc đổi thể loại (indie, nhập vai, hành động, kinh dị...) xem sao nhé!";

            return new AiResponse
            {
                Intent = AiIntent.Recommendation,
                TextResponse = fallbackText,
                SuggestedGames = cards,
                Source = "Local"
            };
        }

        private async Task<AiResponse> HandleReviewSummaryAsync(AiRequest request, CancellationToken cancellationToken)
        {
            var gameId = ResolveGameId(request);
            if (!gameId.HasValue)
            {
                return new AiResponse
                {
                    Intent = AiIntent.ReviewSummary,
                    TextResponse = "Bạn hãy mở trang chi tiết game rồi bấm \"AI Tóm tắt Đánh giá\" để mình tổng hợp 10 review gần nhất nhé!",
                    Source = "Local"
                };
            }

            var summary = await SummarizeReviewsAsync(gameId.Value, cancellationToken);
            var text = $"🟢 Ưu điểm: {summary.Pros}\n🔴 Nhược điểm: {summary.Cons}\n💡 Đánh giá chung: {summary.Conclusion}";

            return new AiResponse
            {
                Intent = AiIntent.ReviewSummary,
                TextResponse = text,
                Source = summary.Source
            };
        }

        private async Task<AiResponse> HandleGeneralAsync(AiRequest request, CancellationToken cancellationToken)
        {
            var context = await LoadGameContextFromRequestAsync(request, cancellationToken);

            if (IsGeminiConfigured())
            {
                var prompt = BuildGeneralPrompt(request.Prompt, context);
                var raw = await CallGeminiAsync(prompt, cancellationToken);

                if (TryParseJsonObject(raw, out var root))
                {
                    var text = ReadString(root, "text");
                    if (LooksLikeVietnamese(text))
                    {
                        return new AiResponse
                        {
                            Intent = AiIntent.General,
                            TextResponse = text.Trim(),
                            Source = "Gemini"
                        };
                    }
                }

                _logger.LogWarning("Gemini không trả về câu trả lời hợp lệ. Dùng Local fallback.");
            }

            return new AiResponse
            {
                Intent = AiIntent.General,
                TextResponse = BuildGeneralAnswer(request.Prompt, context),
                Source = "Local"
            };
        }

        private static AiIntent DetectIntent(AiRequest request)
        {
            var prompt = (request.Prompt ?? string.Empty).Trim();
            var lower = prompt.ToLowerInvariant();
            var contextualLower = GetContextualPrompt(request).ToLowerInvariant();
            var gameId = ResolveGameId(request);

            var hasSpecInput = !string.IsNullOrWhiteSpace(request.Cpu)
                               || !string.IsNullOrWhiteSpace(request.Gpu)
                               || request.RamGb.HasValue;

            if (hasSpecInput)
                return AiIntent.SpecsCheck;

            if (LooksLikeGameSearch(prompt))
                return AiIntent.GameSearch;

            if (gameId.HasValue
                && Regex.IsMatch(lower, @"cấu hình|spec|chạy được|chạy nổi|chơi nổi|mượt|fps|cpu|gpu|ram|vga|card đồ họa|máy mình|máy tôi|đủ chạy|chiến được"))
            {
                return AiIntent.SpecsCheck;
            }

            if (gameId.HasValue
                && Regex.IsMatch(lower, @"tóm tắt|review|đánh giá|cảm nhận|nhận xét|ưu điểm|nhược điểm|đáng mua|đáng chơi|hay không|hay ko|có hay|có đáng|chơi được không"))
            {
                return AiIntent.ReviewSummary;
            }

            // Câu hỏi thông tin về đúng game đang mở (giá, thể loại, mô tả...) → trả lời ngữ cảnh trang.
            if (gameId.HasValue
                && Regex.IsMatch(lower, @"giá|bao nhiêu|thể loại|tag|thông tin|mô tả|giới thiệu|như thế nào")
                && !Regex.IsMatch(lower, @"gợi ý|tương tự|giống|game khác|đề xuất|tư vấn"))
            {
                return AiIntent.General;
            }

            var explicitRecommend = Regex.IsMatch(
                contextualLower,
                @"gợi ý|tư vấn|đề xuất|recommend|tìm game|game hay|game nào|nên mua|nên chơi|dưới\s*\d|rẻ|sale|khuyến mãi|giới thiệu");

            var guide = Regex.IsMatch(
                lower,
                @"hướng dẫn|làm sao|thế nào|cách\s|mua hàng|thanh toán|vietqr|chuyển khoản|nạp|hoàn tiền|game key|\bkey\b|đơn hàng|hỗ trợ|liên hệ|mật khẩu|ví");

            if (guide && !explicitRecommend)
                return AiIntent.General;

            var mentionsGenre = GenreKeywords.Keys.Any(keyword =>
                contextualLower.Contains(keyword, StringComparison.OrdinalIgnoreCase));

            if (explicitRecommend || mentionsGenre || Regex.IsMatch(contextualLower, @"\bgame\b"))
            {
                return AiIntent.Recommendation;
            }

            return AiIntent.General;
        }

        private static bool LooksLikeGameSearch(string prompt)
        {
            return Regex.IsMatch(prompt,
                @"(?:\b(?:tìm(?:\s+kiếm)?|search|tra\s+cứu)\b.*\b(?:game|trò\s+chơi)\b|\b(?:tìm|search|tra\s+cứu)\s+(?:game\s+|trò\s+chơi\s+)?\S+|\b(?:game|trò\s+chơi)\b.*\b(?:tên|name)\b|\b(?:tên|name)\s+game\b|\bcó\s+(?:game|trò\s+chơi)(?:\s+nào)?\s+\S+.*\b(?:không|ko|k)\b|\bcó\s+(?:game|trò\s+chơi)\s+nào\b|\b(?:shop|store|cửa\s+hàng|frosty(?:\s+store)?)\b.*\b(?:có|bán)\b.*\b(?:không|ko|k)\b|\b(?:game|trò\s+chơi)\s+\S+.*\b(?:trên|trong|shop|store|cửa\s+hàng)\b.*\b(?:không|ko|k)\b|^\S.+\s+(?:có\s+)?(?:trên|trong|ở)\s+(?:shop|store|cửa\s+hàng)\s+(?:không|ko|k)[?.!]*$|^(?:tìm|tìm\s+kiếm|search|tra\s+cứu)\s+(?:game|trò\s+chơi)?\s*[?.!]*$)",
                RegexOptions.IgnoreCase);
        }

        private static bool LooksLikeBareGameTitleCandidate(string? prompt)
        {
            var value = CleanSearchQuery(prompt ?? string.Empty);
            if (value.Length < 2 || value.Length > 80 || value.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length > 8)
                return false;

            return !Regex.IsMatch(value,
                @"\b(?:tôi|mình|bạn|xin|chào|giúp|có|là|gì|nào|như|sao|tại\s+sao|bao\s+nhiêu|cách|làm|mua|thanh\s+toán|được|không|ko)\b",
                RegexOptions.IgnoreCase);
        }

        private async Task<bool> IsBareGameTitleQueryAsync(string? prompt, CancellationToken cancellationToken)
        {
            var query = CleanSearchQuery(prompt ?? string.Empty);
            if (query.Length < 2 || query.Length > 80 || query.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length > 8)
                return false;

            var normalizedQuery = NormalizeSearchText(query);
            var titles = await _context.Games
                .AsNoTracking()
                .Where(game => !game.IsDeleted && game.Status == "Approved")
                .Select(game => game.Title)
                .ToListAsync(cancellationToken);

            return titles.Any(title => NormalizeSearchText(title) == normalizedQuery);
        }

        private async Task<AiResponse> HandleGameSearchAsync(AiRequest request, CancellationToken cancellationToken)
        {
            var prompt = GetContextualPrompt(request);
            var query = ExtractGameSearchQuery(prompt);
            if (string.IsNullOrWhiteSpace(query))
            {
                return new AiResponse
                {
                    Intent = AiIntent.GameSearch,
                    TextResponse = "Bạn muốn tìm game tên gì? Hãy nhập tên game để mình tra trong cửa hàng nhé.",
                    Source = "Local"
                };
            }

            var normalizedQuery = NormalizeSearchText(query);
            var queryTokens = normalizedQuery.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var games = await LoadCatalogAsync(cancellationToken);
            var matches = games
                .Select(game => new { Game = game, Title = NormalizeSearchText(game.Title) })
                .Select(item => new
                {
                    item.Game,
                    Score = item.Title == normalizedQuery ? 1000
                        : item.Title.Contains(normalizedQuery, StringComparison.Ordinal) ? 800
                        : queryTokens.Length > 0 && queryTokens.All(token => item.Title.Contains(token, StringComparison.Ordinal))
                            ? 500 + queryTokens.Count(token => item.Title.StartsWith(token, StringComparison.Ordinal))
                            : 0
                })
                .Where(item => item.Score > 0)
                .OrderByDescending(item => item.Score)
                .ThenBy(item => item.Game.Title)
                .Take(MaxChatGames)
                .Select(item => item.Game)
                .ToList();

            var responseText = matches.Count == 0
                ? $"Mình chưa tìm thấy game có tên gần với \"{query}\" trong danh mục hiện tại. Bạn kiểm tra lại chính tả hoặc thử từ khóa khác nhé."
                : matches.Count == 1
                    ? $"Mình tìm thấy game \"{matches[0].Title}\" trong cửa hàng. Bạn có thể mở trang chi tiết để xem giá, tag, cấu hình và đánh giá."
                    : $"Mình tìm thấy {matches.Count} game có tên phù hợp với \"{query}\". Bạn chọn đúng tựa game trong danh sách nhé.";

            return new AiResponse
            {
                Intent = AiIntent.GameSearch,
                TextResponse = responseText,
                SuggestedGames = BuildCards(matches),
                Source = "Local"
            };
        }

        private static string ExtractGameSearchQuery(string prompt)
        {
            var value = (prompt ?? string.Empty).Trim();
            if (Regex.IsMatch(value,
                    @"^(?:tìm|tìm\s+kiếm|search|tra\s+cứu)\s+(?:game|trò\s+chơi)?\s*[?.!]*$",
                    RegexOptions.IgnoreCase))
            {
                return string.Empty;
            }

            var titleMatch = Regex.Match(value,
                @"\b(?:tên|name)\s+(?:game\s+)?(?:là\s+)?(.+?)\s*(?:không|ko|k|ạ|nhỉ)?[?.!]*$",
                RegexOptions.IgnoreCase);
            if (titleMatch.Success)
                return CleanSearchQuery(titleMatch.Groups[1].Value);

            var findMatch = Regex.Match(value,
                @"\b(?:tìm(?:\s+kiếm)?|search)\s+(?:giúp\s+mình\s+)?(?:game\s+|trò\s+chơi\s+)?(.+?)[?.!]*$",
                RegexOptions.IgnoreCase);
            if (findMatch.Success)
                return CleanSearchQuery(findMatch.Groups[1].Value);

            var gameMatch = Regex.Match(value,
                @"\b(?:game|trò\s+chơi)\s+(?:nào\s+)?(.+?)\s+(?:có\s+)?(?:không|ko|k)[?.!]*$",
                RegexOptions.IgnoreCase);
            if (gameMatch.Success)
                return CleanSearchQuery(gameMatch.Groups[1].Value);

            var availabilityMatch = Regex.Match(value,
                @"^(?:(?:shop|store|cửa\s+hàng|frosty(?:\s+store)?)\s+)?(?:(?:có|đang)\s+)?(?:bán\s+)?(?:game\s+|trò\s+chơi\s+)?(.+?)\s+(?:(?:có\s+)?(?:trên|trong|ở)\s+(?:shop|store|cửa\s+hàng|frosty(?:\s+store)?)\s+)?(?:có\s+)?(?:không|ko|k|ạ|nhỉ)[?.!]*$",
                RegexOptions.IgnoreCase);
            if (availabilityMatch.Success)
                return CleanSearchQuery(availabilityMatch.Groups[1].Value);

            return CleanSearchQuery(value);
        }

        private static string CleanSearchQuery(string value)
        {
            return Regex.Replace(value, @"\s+", " ").Trim(' ', '"', '\'', '?', '.', '!', ',');
        }

        private static string NormalizeSearchText(string value)
        {
            var decomposed = (value ?? string.Empty).ToLowerInvariant().Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(decomposed.Length);
            foreach (var character in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
                    continue;

                builder.Append(char.IsLetterOrDigit(character) ? character : ' ');
            }

            return Regex.Replace(builder.ToString().Replace('đ', 'd'), @"\s+", " ").Trim();
        }

        private static int? ResolveGameId(AiRequest request)
        {
            if (request.GameId is > 0)
                return request.GameId;

            if (request.PageContext?.GameId is > 0)
                return request.PageContext.GameId;

            return null;
        }

        private async Task<GameAiContext?> LoadGameContextFromRequestAsync(AiRequest request, CancellationToken cancellationToken)
        {
            var gameId = ResolveGameId(request);
            return gameId.HasValue
                ? await LoadGameContextAsync(gameId.Value, cancellationToken)
                : null;
        }

        private async Task<GameAiContext?> LoadGameContextAsync(int gameId, CancellationToken cancellationToken)
        {
            var game = await _context.Games
                .AsNoTracking()
                .Include(g => g.Genres)
                .FirstOrDefaultAsync(g => g.Id == gameId && !g.IsDeleted, cancellationToken);

            if (game is null)
                return null;

            var (minimum, recommended) = ReadRequirements(game.SystemRequirementsJson);
            var tags = ParseTags(game);
            if (tags.Count == 0 && game.Genres.Count > 0)
            {
                tags = game.Genres.Select(genre => genre.Name).ToList();
            }

            var reviews = await _context.Reviews
                .AsNoTracking()
                .Where(r => r.GameId == gameId)
                .OrderByDescending(r => r.CreatedAt)
                .Take(MaxReviews)
                .ToListAsync(cancellationToken);

            return new GameAiContext(
                game.Id,
                game.Title,
                game.Price,
                game.EffectivePrice,
                game.EffectiveDiscountPercent,
                game.SteamReviewCount,
                tags,
                minimum,
                recommended,
                reviews);
        }

        private sealed record GameAiContext(
            int Id,
            string Title,
            decimal OriginalPrice,
            decimal Price,
            int DiscountPercent,
            int SteamReviewCount,
            List<string> Tags,
            SystemRequirements Minimum,
            SystemRequirements Recommended,
            List<Review> Reviews)
        {
            public string TagText => Tags.Count > 0 ? string.Join(", ", Tags.Take(8)) : "đang cập nhật";

            public string PriceText => Price <= 0
                ? "Miễn phí"
                : Price.ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + "đ";
        }

        private async Task<List<Game>> LoadCatalogAsync(CancellationToken cancellationToken)
        {
            return await _context.Games
                .AsNoTracking()
                .Include(g => g.Genres)
                .Where(g => !g.IsDeleted && g.Status == "Approved")
                .OrderBy(g => g.Id)
                .ToListAsync(cancellationToken);
        }

        private static List<Game> SelectRecommendedGames(string prompt, List<Game> games, GameAiContext? currentGame)
        {
            var lower = (prompt ?? string.Empty).ToLowerInvariant();
            var budget = ExtractBudget(lower);

            var exclusions = ExcludedTagRules
                .Where(rule => Regex.IsMatch(lower, rule.Pattern, RegexOptions.IgnoreCase))
                .SelectMany(rule => rule.Tags)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var positivePrompt = ExcludedTagRules.Aggregate(lower, (text, rule) =>
                Regex.Replace(text, rule.Pattern, " ", RegexOptions.IgnoreCase));
            var requiredTagGroups = GenreKeywords
                .Where(pair => positivePrompt.Contains(pair.Key, StringComparison.OrdinalIgnoreCase))
                .Select(pair => pair.Value)
                .GroupBy(group => string.Join("|", group.OrderBy(tag => tag, StringComparer.OrdinalIgnoreCase)), StringComparer.OrdinalIgnoreCase)
                .Select(group => group.First())
                .ToList();

            var asksSimilar = currentGame is not null
                              && Regex.IsMatch(lower, @"tương tự|giống|như game này|same|tựa này|tựa này");
            if (asksSimilar)
            {
                var similarTags = currentGame!.Tags
                    .Where(tag => !exclusions.Contains(tag, StringComparer.OrdinalIgnoreCase))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToArray();
                if (similarTags.Length > 0)
                    requiredTagGroups.Add(similarTags);
            }

            var freeOnly = Regex.IsMatch(positivePrompt, @"(?:miễn phí|free(?:\s+to\s+play)?)", RegexOptions.IgnoreCase);
            var saleOnly = Regex.IsMatch(positivePrompt, @"(?:đang sale|sale|giảm giá|khuyến mãi|đang giảm)", RegexOptions.IgnoreCase);
            var preferLowPrice = Regex.IsMatch(positivePrompt, @"(?:rẻ|giá mềm|tiết kiệm|ít tiền)", RegexOptions.IgnoreCase);

            return games
                .Where(g => g.Id != currentGame?.Id)
                .Where(g => !budget.HasValue || g.EffectivePrice <= budget.Value)
                .Where(g => !freeOnly || g.EffectivePrice <= 0)
                .Where(g => !saleOnly || g.EffectiveDiscountPercent > 0)
                .Select(g => new { Game = g, Tags = GetSearchableTags(g) })
                .Where(x => !x.Tags.Any(tag => exclusions.Any(excluded =>
                    tag.Contains(excluded, StringComparison.OrdinalIgnoreCase))))
                .Where(x => requiredTagGroups.All(group => x.Tags.Any(tag => group.Any(filter =>
                    tag.Contains(filter, StringComparison.OrdinalIgnoreCase)))))
                .OrderByDescending(x => requiredTagGroups.Count(group => x.Tags.Any(tag => group.Any(filter =>
                    tag.Equals(filter, StringComparison.OrdinalIgnoreCase)))))
                .ThenByDescending(x => saleOnly ? x.Game.EffectiveDiscountPercent : x.Game.SteamReviewCount)
                .ThenBy(x => preferLowPrice ? x.Game.EffectivePrice : decimal.MaxValue)
                .ThenByDescending(x => x.Game.EffectiveDiscountPercent)
                .ThenBy(x => x.Game.EffectivePrice)
                .Take(MaxChatGames)
                .Select(x => x.Game)
                .ToList();
        }

        private static List<string> GetSearchableTags(Game game)
        {
            var tags = ParseTags(game);
            tags.AddRange(game.Genres.Select(genre => genre.Name));
            return tags.Where(tag => !string.IsNullOrWhiteSpace(tag))
                .Select(tag => tag.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static string GetContextualPrompt(AiRequest request)
        {
            var currentPrompt = (request.Prompt ?? string.Empty).Trim();
            if (currentPrompt.Length > 1000)
                currentPrompt = currentPrompt[..1000];

            var isFollowUp = currentPrompt.Length <= 180 && Regex.IsMatch(currentPrompt,
                @"(?:còn|thêm|nữa|như vậy|loại đó|kiểu đó|tương tự|ít hơn|rẻ hơn|khác|đừng|không có|bớt|same|more|less|another|instead|without)",
                RegexOptions.IgnoreCase);
            if (!isFollowUp || request.ConversationHistory is null)
                return currentPrompt;

            var previousUserPrompts = request.ConversationHistory
                .Where(turn => string.Equals(turn.Role, "user", StringComparison.OrdinalIgnoreCase))
                .Select(turn => (turn.Content ?? string.Empty).Trim())
                .Where(text => !string.IsNullOrWhiteSpace(text))
                .Select(text => text.Length > 260 ? text[..260] : text)
                .TakeLast(3)
                .ToList();

            if (previousUserPrompts.Count == 0)
                return currentPrompt;

            var previousContext = string.Join("; ", previousUserPrompts);
            foreach (var rule in ExcludedTagRules.Where(rule => Regex.IsMatch(currentPrompt, rule.Pattern, RegexOptions.IgnoreCase)))
            {
                foreach (var keyword in GenreKeywords.Where(pair => pair.Value.Any(tag =>
                             rule.Tags.Contains(tag, StringComparer.OrdinalIgnoreCase))))
                {
                    previousContext = Regex.Replace(previousContext, Regex.Escape(keyword.Key), " ", RegexOptions.IgnoreCase);
                }
            }

            return string.Join("; ", previousContext, currentPrompt);
        }

        private static string BuildNoRecommendationText(string prompt)
        {
            var budget = ExtractBudget(prompt);
            var budgetText = budget.HasValue
                ? $" trong mức {budget.Value.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"))}đ"
                : string.Empty;
            return $"Hiện mình chưa tìm thấy game nào trong kho khớp đủ các điều kiện bạn vừa nêu{budgetText}. Bạn muốn nới ngân sách, bỏ bớt một thể loại, hay cho phép xem thêm game gần phù hợp?";
        }

        private static List<string> ParseTags(Game game)
        {
            try
            {
                return JsonSerializer.Deserialize<List<string>>(game.CapsuleTagsJson ?? "[]") ?? new List<string>();
            }
            catch
            {
                return new List<string>();
            }
        }

        private static List<AiGameCardDto> BuildCards(IEnumerable<Game> games)
        {
            return games.Select(g => new AiGameCardDto
            {
                GameId = g.Id,
                Title = g.Title,
                CoverUrl = string.IsNullOrWhiteSpace(g.CoverImagePath)
                    ? "/images/games/placeholder.jpg"
                    : g.CoverImagePath!,
                Price = g.EffectivePrice,
                OriginalPrice = g.Price,
                DiscountPercent = g.EffectiveDiscountPercent,
                IsOnSale = g.EffectiveDiscountPercent > 0,
                Url = "/Home/Detail/" + (string.IsNullOrWhiteSpace(g.FrostyKey) ? g.Id.ToString() : g.FrostyKey!)
            }).ToList();
        }

        private static decimal? ExtractBudget(string prompt)
        {
            var lower = (prompt ?? string.Empty).ToLowerInvariant();

            var match = Regex.Match(lower, @"(\d+(?:[.,]\d+)?)\s*(k|nghìn|ngàn)\b");
            if (match.Success && TryParseDecimal(match.Groups[1].Value, out var thousands))
            {
                return thousands * 1000m;
            }

            match = Regex.Match(lower, @"(\d+(?:[.,]\d+)?)\s*(tr|triệu)\b");
            if (match.Success && TryParseDecimal(match.Groups[1].Value, out var millions))
            {
                return millions * 1_000_000m;
            }

            match = Regex.Match(lower, @"(?:dưới|toi da|tối đa|budget|khoảng|khoang|<=?|không quá)\s*(\d{1,3}(?:[.,]\d{3})+|\d{4,9})");
            if (!match.Success)
            {
                match = Regex.Match(lower, @"\b(\d{1,3}(?:[.,]\d{3})+|\d{5,9})\b");
            }

            if (match.Success)
            {
                var digits = match.Groups[1].Value.Replace(".", string.Empty).Replace(",", string.Empty);
                if (decimal.TryParse(digits, NumberStyles.Any, CultureInfo.InvariantCulture, out var value))
                {
                    return value;
                }
            }

            return null;
        }

        private static bool TryParseDecimal(string value, out decimal result)
        {
            value = value.Replace(',', '.');
            return decimal.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out result);
        }

        private static (SystemRequirements Minimum, SystemRequirements Recommended) ReadRequirements(string? json)
        {
            var empty = ((SystemRequirements)new(), (SystemRequirements)new());
            if (string.IsNullOrWhiteSpace(json))
                return empty;

            try
            {
                var dict = JsonSerializer.Deserialize<Dictionary<string, SystemRequirements>>(
                    json,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (dict is null || dict.Count == 0)
                    return empty;

                var min = dict.FirstOrDefault(kv => kv.Key.Equals("Minimum", StringComparison.OrdinalIgnoreCase)).Value ?? new();
                var rec = dict.FirstOrDefault(kv => kv.Key.Equals("Recommended", StringComparison.OrdinalIgnoreCase)).Value ?? new();
                return (min, rec);
            }
            catch
            {
                return empty;
            }
        }

        private static AiSpecsResultDto EvaluateSpecsLocal(
            AiRequest request,
            string gameTitle,
            SystemRequirements minimum,
            SystemRequirements recommended)
        {
            var hasRecommended = !string.IsNullOrWhiteSpace(recommended.Processor)
                                 || !string.IsNullOrWhiteSpace(recommended.Graphics)
                                 || ExtractRamGb(recommended.Memory) > 0;

            var target = hasRecommended ? recommended : minimum;

            var userCpu = CpuTier(request.Cpu);
            var userGpu = GpuTier(request.Gpu);
            var userRam = request.RamGb ?? 0;

            var targetCpu = CpuTier(target.Processor);
            var targetGpu = GpuTier(target.Graphics);
            var targetRam = ExtractRamGb(target.Memory);

            var minCpu = CpuTier(minimum.Processor);
            var minGpu = GpuTier(minimum.Graphics);
            var minRam = ExtractRamGb(minimum.Memory);

            if (string.IsNullOrWhiteSpace(minimum.Processor)
                && string.IsNullOrWhiteSpace(minimum.Graphics)
                && targetRam == 0)
            {
                return new AiSpecsResultDto
                {
                    Status = "Yellow",
                    AnalysisText = $"Game {gameTitle} chưa có dữ liệu cấu hình chi tiết trong hệ thống. Bạn có thể thử chạy game và giảm đồ họa nếu máy yếu."
                };
            }

            var meetsRecommended = userCpu >= targetCpu && userGpu >= targetGpu && userRam >= targetRam;
            var meetsMinimum = userCpu >= minCpu && userGpu >= minGpu && userRam >= minRam;

            var status = meetsRecommended ? "Green" : meetsMinimum ? "Yellow" : "Red";

            var cpuNote = CompareText("CPU", userCpu, targetCpu, minCpu);
            var gpuNote = CompareText("GPU", userGpu, targetGpu, minGpu);
            var ramNote = CompareRam(userRam, targetRam, minRam);

            var summary = status switch
            {
                "Green" => $"Cấu hình của bạn đạt mức khuyến nghị để chạy {gameTitle} mượt 60+ FPS ở thiết lập cao.",
                "Yellow" => $"Cấu hình của bạn đạt mức tối thiểu để chạy {gameTitle}; nên để đồ họa trung bình để giữ 30–60 FPS.",
                _ => $"Cấu hình của bạn thấp hơn mức tối thiểu của {gameTitle}; game có thể giật hoặc không chạy ổn định."
            };

            var detail = new StringBuilder();
            detail.AppendLine(summary);
            detail.AppendLine(cpuNote);
            detail.AppendLine(gpuNote);
            detail.Append(ramNote);

            var recText = string.IsNullOrWhiteSpace(target.Processor) && string.IsNullOrWhiteSpace(target.Graphics)
                ? "Khuyến nghị: chưa cập nhật"
                : $"Khuyến nghị: {Safe(target.Processor)} · {Safe(target.Graphics)} · {Safe(target.Memory)}";

            detail.AppendLine();
            detail.Append($"Tối thiểu: {Safe(minimum.Processor)} · {Safe(minimum.Graphics)} · {Safe(minimum.Memory)}");
            detail.AppendLine();
            detail.Append(recText);

            return new AiSpecsResultDto { Status = status, AnalysisText = detail.ToString() };
        }

        private static string CompareText(string label, int userTier, int targetTier, int minTier)
        {
            if (userTier >= targetTier)
                return $"{label}: đạt mức khuyến nghị.";
            if (userTier >= minTier)
                return $"{label}: đạt mức tối thiểu, nên giảm thiết lập đồ họa.";
            return $"{label}: thấp hơn mức tối thiểu.";
        }

        private static string CompareRam(int userRam, int targetRam, int minRam)
        {
            if (targetRam <= 0)
                return $"RAM: {userRam} GB — không có yêu cầu cụ thể.";
            if (userRam >= targetRam)
                return $"RAM: {userRam} GB — đạt mức khuyến nghị ({targetRam} GB).";
            if (userRam >= minRam)
                return $"RAM: {userRam} GB — đạt mức tối thiểu ({minRam} GB).";
            return $"RAM: {userRam} GB — thấp hơn mức tối thiểu ({minRam} GB).";
        }

        private static int ExtractRamGb(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return 0;

            var matches = Regex.Matches(value, @"(\d+)\s*GB", RegexOptions.IgnoreCase);
            var max = 0;
            foreach (Match match in matches)
            {
                if (int.TryParse(match.Groups[1].Value, out var amount))
                    max = Math.Max(max, amount);
            }
            return max;
        }

        private static int CpuTier(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return 0;

            var v = value.ToLowerInvariant();

            var coreMatch = Regex.Match(v, @"(\d+)\s*(nhân|nhan|core)");
            if (coreMatch.Success && int.TryParse(coreMatch.Groups[1].Value, out var cores) && cores > 0)
            {
                return cores >= 16 ? 5 : cores >= 12 ? 4 : cores >= 8 ? 3 : cores >= 6 ? 2 : 1;
            }

            if (Regex.IsMatch(v, @"i9|ryzen\s*9|threadripper"))
                return 5;
            if (Regex.IsMatch(v, @"i7|ryzen\s*7|apple\s*m[1-4]"))
                return 4;
            if (Regex.IsMatch(v, @"i5|ryzen\s*5"))
                return 3;
            if (Regex.IsMatch(v, @"i3|ryzen\s*3"))
                return 2;
            if (Regex.IsMatch(v, @"pentium|celeron|athlon|fx-"))
                return 1;
            if (Regex.IsMatch(v, @"dual core|quad core|core 2"))
                return 2;
            return 2;
        }

        private static int GpuTier(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
                return 0;

            var v = value.ToLowerInvariant();
            if (Regex.IsMatch(v, @"rtx\s*(4090|4080|3090|3080)"))
                return 6;
            if (Regex.IsMatch(v, @"rtx\s*(4070|4060|3070|3060|2080|2070)|rx\s*(6800|6700|5700)"))
                return 5;
            if (Regex.IsMatch(v, @"rtx\s*(3050|2060)|gtx\s*(1080|1070|1660)|rx\s*(6600|5600)"))
                return 4;
            if (Regex.IsMatch(v, @"gtx\s*(1060|1650|980)|rx\s*(580|570|480)"))
                return 3;
            if (Regex.IsMatch(v, @"gtx\s*(1050|970|960)|rx\s*560|mx\s*\d|iris\s*xe"))
                return 2;
            if (Regex.IsMatch(v, @"intel.*uhd|uhd\s*graphics|vega|integrated|radeon\s*graphics"))
                return 1;
            if (Regex.IsMatch(v, @"directx|opengl|capable|compatible|any\s+(gpu|graphics)"))
                return 1;
            return 2;
        }

        private static string NormalizeSpecsStatus(string? status, string fallback)
        {
            if (string.IsNullOrWhiteSpace(status))
                return fallback;

            return status.Trim().ToLowerInvariant() switch
            {
                "green" => "Green",
                "yellow" => "Yellow",
                "red" => "Red",
                _ => fallback
            };
        }

        private static string Safe(string? value) => string.IsNullOrWhiteSpace(value) ? "—" : value.Trim();

        private static (string Pros, string Cons, string Conclusion) BuildLocalReviewSummary(List<Review> reviews)
        {
            var total = reviews.Count;
            var positive = reviews.Count(r => r.IsRecommended ?? r.Rating >= 4);
            var ratio = total == 0 ? 0 : positive * 100 / total;

            var bestPositive = reviews
                .Where(r => (r.IsRecommended ?? r.Rating >= 4) && !string.IsNullOrWhiteSpace(r.Content))
                .OrderByDescending(r => r.Rating)
                .ThenByDescending(r => r.HelpfulCount)
                .FirstOrDefault();

            var worstNegative = reviews
                .Where(r => !(r.IsRecommended ?? r.Rating >= 4) && !string.IsNullOrWhiteSpace(r.Content))
                .OrderBy(r => r.Rating)
                .ThenByDescending(r => r.HelpfulCount)
                .FirstOrDefault();

            var pros = bestPositive is not null
                ? CleanAndTranslateReviewText(bestPositive.Content, positive: true)
                : "Cộng đồng đánh giá tích cực về trải nghiệm tổng thể của game.";

            var cons = worstNegative is not null
                ? CleanAndTranslateReviewText(worstNegative.Content, positive: false)
                : "Chưa có phản hồi tiêu cực đáng kể trong 10 đánh giá gần nhất.";

            if (string.IsNullOrWhiteSpace(pros))
                pros = "Cộng đồng đánh giá tích cực về trải nghiệm tổng thể của game.";
            if (string.IsNullOrWhiteSpace(cons))
                cons = "Một số điểm chưa hoàn thiện, nên cân nhắc trước khi mua.";

            var conclusion = ratio >= 80
                ? $"{positive}/{total} đánh giá gần nhất rất tích cực (khoảng {ratio}%) — rất đáng mua nếu bạn thích thể loại này."
                : ratio >= 60
                    ? $"{positive}/{total} đánh giá gần nhất tích cực (khoảng {ratio}%) — đáng chơi, nhưng nên xem kỹ thể loại trước khi mua."
                    : $"{positive}/{total} đánh giá gần nhất tích cực (khoảng {ratio}%) — nên cân nhắc và đọc thêm review chi tiết.";

            return (pros, cons, conclusion);
        }

        private static string CleanLine(string? text, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            var cleaned = Regex.Replace(text, @"\s+", " ").Trim();
            return cleaned.Length <= maxLength ? cleaned : cleaned[..maxLength].TrimEnd() + "…";
        }

        /// <summary>
        /// Làm sạch review và bảo đảm đầu ra là tiếng Việt.
        /// Review tiếng Anh thô sẽ được thay bằng nhận xét tiếng Việt chuẩn hóa
        /// dựa trên các từ khóa phổ biến trong seed data.
        /// </summary>
        private static string CleanAndTranslateReviewText(string? text, bool? positive = null)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            var cleaned = text
                .Replace("Product received for free", string.Empty, StringComparison.OrdinalIgnoreCase)
                .Replace("Product refunded", string.Empty, StringComparison.OrdinalIgnoreCase);

            cleaned = Regex.Replace(cleaned, @"https?://\S+", " ");
            cleaned = Regex.Replace(cleaned, @"\s+", " ").Trim(' ', '.', '-', '|');

            if (cleaned.Length == 0)
                return string.Empty;

            // Văn bản đã là tiếng Việt: giữ lại nhưng cắt ngắn cho gọn.
            if (LooksLikeVietnamese(cleaned))
                return ClipVietnamese(cleaned, 220);

            // Văn bản tiếng Anh/không dấu: chuyển thành nhận xét tiếng Việt tự nhiên.
            return TranslateEnglishReview(cleaned, positive);
        }

        private static string TranslateEnglishReview(string text, bool? positive)
        {
            var lower = text.ToLowerInvariant();
            var isNegative = positive == false
                             || (positive is null && Regex.IsMatch(lower,
                                 @"not recommend|don't recommend|do not recommend|bug|crash|boring|repetitive|bad|worst|disappoint|refund|hate|broken|lag|glitch|toxic"));

            if (isNegative)
            {
                if (Regex.IsMatch(lower, @"emotional|troubled|childhood|hurt|sad|depress|trauma|disturbing"))
                    return "Nội dung cảm xúc mạnh, có thể không phù hợp với người chơi nhạy cảm.";
                if (Regex.IsMatch(lower, @"bug|crash|glitch|broken|lag|performance|optimiz"))
                    return "Còn một số lỗi kỹ thuật và vấn đề tối ưu, đôi lúc ảnh hưởng trải nghiệm.";
                if (Regex.IsMatch(lower, @"difficult|hard|punish|frustrat|souls"))
                    return "Độ khó khá cao, có thể gây ức chế với người mới.";
                if (Regex.IsMatch(lower, @"boring|repetitive|grind|tedious|drag"))
                    return "Một số đoạn lặp lại và dễ gây nhàm chán về sau.";
                if (Regex.IsMatch(lower, @"short|too little|not enough content"))
                    return "Thời lượng khá ngắn so với kỳ vọng của nhiều người chơi.";
                if (Regex.IsMatch(lower, @"expensive|price|overpriced|not worth"))
                    return "Mức giá chưa thật sự hợp lý với một số người chơi.";
                if (Regex.IsMatch(lower, @"toxic|community|matchmaking|cheater"))
                    return "Cộng đồng hoặc chế độ ghép trận đôi lúc chưa thân thiện.";
                return "Một số điểm chưa hoàn thiện, nên cân nhắc trước khi mua.";
            }

            if (Regex.IsMatch(lower, @"masterpiece|masterclass|must play|play it now|thank me later|essential|perfect|legendary"))
                return "Được cộng đồng đánh giá rất cao, là tựa game rất đáng trải nghiệm.";
            if (Regex.IsMatch(lower, @"story|plot|narrative|writing|character|emotional|heart"))
                return "Cốt truyện cuốn hút, giàu cảm xúc và được cộng đồng khen ngợi.";
            if (Regex.IsMatch(lower, @"music|soundtrack|ost|sound|audio|voice"))
                return "Âm nhạc và âm thanh được đánh giá rất tốt, góp phần tạo không khí.";
            if (Regex.IsMatch(lower, @"art|visual|graphic|style|design|animation"))
                return "Phong cách đồ họa nổi bật, giàu cá tính và dễ nhận diện.";
            if (Regex.IsMatch(lower, @"gameplay|fun|addictive|combat|mechanic|loop"))
                return "Lối chơi thú vị, dễ gây nghiện và có chiều sâu.";
            if (Regex.IsMatch(lower, @"atmosphere|horror|immersive|world|explore"))
                return "Không khí game ấn tượng, thế giới và bối cảnh rất đáng trải nghiệm.";
            if (Regex.IsMatch(lower, @"masterpiece|amazing|excellent|great|best|love|recommend|perfect"))
                return "Được cộng đồng đánh giá rất cao về trải nghiệm tổng thể.";
            return "Được cộng đồng đánh giá tích cực về trải nghiệm tổng thể.";
        }

        private static bool LooksLikeVietnamese(string? text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return false;

            if (Regex.IsMatch(text, @"[àáảãạăâđêôơưằắẳẵặầấẩẫậèéẻẽẹềếểễệìíỉĩịòóỏõọồốổỗộờớởỡợùúủũụừứửữựỳýỷỹỵ]", RegexOptions.IgnoreCase))
                return true;

            return Regex.IsMatch(text, @"\b(bạn|mình|game|cốt truyện|đồ họa|lối chơi|đánh giá|không|rất|nên|hay)\b", RegexOptions.IgnoreCase)
                   && !Regex.IsMatch(text, @"\b(the|and|this|that|with|from|your|you|have|will|game is|it is)\b", RegexOptions.IgnoreCase);
        }

        private static string EnsureVietnamese(string? candidate, string fallback)
        {
            return LooksLikeVietnamese(candidate) ? candidate!.Trim() : fallback;
        }

        private static string ClipVietnamese(string text, int maxLength)
        {
            var cleaned = Regex.Replace(text, @"\s+", " ").Trim();
            return cleaned.Length <= maxLength ? cleaned : cleaned[..maxLength].TrimEnd() + "…";
        }

        private static string BuildGeneralAnswer(string prompt, GameAiContext? game)
        {
            var lower = (prompt ?? string.Empty).ToLowerInvariant();

            if (game is not null)
            {
                if (Regex.IsMatch(lower, @"giá|bao nhiêu|sale|giảm giá|khuyến mãi"))
                {
                    var discount = game.DiscountPercent > 0
                        ? $" (đang giảm {game.DiscountPercent}% từ giá gốc {game.OriginalPrice.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"))}đ)"
                        : string.Empty;
                    return $"{game.Title} hiện có giá {game.PriceText}{discount} tại Frosty Store. Bạn có thể thêm vào giỏ hoặc mở trang chi tiết để xem thêm nhé!";
                }

                if (Regex.IsMatch(lower, @"thể loại|tags|tag|thuộc loại|kiểu game"))
                {
                    return $"{game.Title} thuộc nhóm {game.TagText}. Giá hiện tại là {game.PriceText}. Bạn muốn mình tóm tắt đánh giá hoặc kiểm tra cấu hình máy với game này không?";
                }

                if (Regex.IsMatch(lower, @"hay không|hay ko|có hay|đáng chơi|đáng mua|review|đánh giá"))
                {
                    var summary = BuildLocalReviewSummary(game.Reviews);
                    return $"Về {game.Title}:\n🟢 Ưu điểm: {summary.Pros}\n🔴 Nhược điểm: {summary.Cons}\n💡 Đánh giá chung: {summary.Conclusion}";
                }

                if (Regex.IsMatch(lower, @"cấu hình|chơi nổi|chạy nổi|máy mình|máy tôi|ram|cpu|gpu|vga"))
                {
                    return $"{game.Title} yêu cầu tối thiểu: {Safe(game.Minimum.Processor)} · {Safe(game.Minimum.Graphics)} · {Safe(game.Minimum.Memory)}. " +
                           $"Khuyến nghị: {Safe(game.Recommended.Processor)} · {Safe(game.Recommended.Graphics)} · {Safe(game.Recommended.Memory)}. " +
                           "Bấm \"⚡ Tự động quét máy tôi\" trong modal AI Check Cấu hình để mình đối chiếu chính xác nhé!";
                }

                return $"Bạn đang xem {game.Title} ({game.PriceText}, thể loại {game.TagText}). Mình có thể tóm tắt đánh giá cộng đồng, kiểm tra cấu hình máy hoặc gợi ý game tương tự — bạn muốn thử mục nào?";
            }

            if (Regex.IsMatch(lower, @"vietqr|chuyển khoản|thanh toán|payment|momo|bank"))
            {
                return "Bạn có thể thanh toán bằng ví Frosty hoặc quét VietQR. Với VietQR, hãy giữ đúng nội dung chuyển khoản là mã đơn; nếu sau 5 phút chưa cập nhật, mở đơn và bấm \"Tôi đã chuyển khoản\" hoặc gửi ticket loại Thanh toán kèm ảnh giao dịch nhé.";
            }

            if (Regex.IsMatch(lower, @"game key|\bkey\b|nhận key|lấy key|kích hoạt"))
            {
                return "Sau khi đơn chuyển sang Completed, bạn mở Lịch sử đơn hàng → chọn đơn → bấm Hóa đơn. Game Key nằm ở cột Game Key trong hóa đơn. Nếu key lỗi, gửi ticket loại Lỗi game để được hỗ trợ đổi key.";
            }

            if (Regex.IsMatch(lower, @"hoàn tiền|refund|trả lại"))
            {
                return "Frosty hỗ trợ hoàn tiền trong 14 ngày kể từ ngày mua; các yêu cầu có thời gian chơi dưới 2 giờ được ưu tiên. Bạn gửi ticket loại Yêu cầu hoàn tiền kèm mã đơn để được xử lý nhé.";
            }

            if (Regex.IsMatch(lower, @"hỗ trợ|liên hệ|ticket|khiếu nại|support"))
            {
                return "Bạn có thể gửi yêu cầu tại Trung tâm Hỗ trợ (/Support). Đội ngũ Frosty phản hồi trong vòng 24 giờ làm việc và bạn sẽ nhận thông báo qua chuông khi có cập nhật.";
            }

            if (Regex.IsMatch(lower, @"mật khẩu|đổi pass|bảo mật|tài khoản|ví"))
            {
                return "Bạn đổi mật khẩu tại Hồ sơ cá nhân và quản lý số dư ví ở mục Nạp tiền. Nếu cần hỗ trợ bảo mật, hãy gửi ticket loại Tài khoản / Bảo mật để đội ngũ kiểm tra giúp bạn.";
            }

            if (Regex.IsMatch(lower, @"mua hàng|đặt hàng|cách mua|hướng dẫn mua"))
            {
                return "Cách mua game tại Frosty: mở trang game → bấm Thêm vào giỏ → vào Giỏ hàng → Thanh toán bằng ví Frosty hoặc VietQR. Sau khi thanh toán thành công, game và Game Key sẽ xuất hiện trong thư viện/lịch sử đơn hàng của bạn.";
            }

            return "Mình là Frosty AI Concierge. Mình có thể gợi ý game theo ngân sách/thể loại, tóm tắt đánh giá cộng đồng hoặc kiểm tra cấu hình PC với game bạn đang xem. Bạn muốn thử mục nào trước?";
        }

        private static string BuildGameContextBlock(GameAiContext game)
        {
            var reviews = game.Reviews.Select((r, index) => new
            {
                index = index + 1,
                rating = r.Rating,
                recommended = r.IsRecommended ?? r.Rating >= 4,
                content = CleanLine(r.Content, 300)
            });

            var reviewsJson = JsonSerializer.Serialize(reviews, new JsonSerializerOptions
            {
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });

            return $"""
THÔNG TIN GAME NGƯỜI DÙNG ĐANG MỞ TRÊN MÀN HÌNH:
- Tên game: {game.Title}
- Giá hiện tại: {game.PriceText} (giá gốc {game.OriginalPrice.ToString("N0", CultureInfo.GetCultureInfo("vi-VN"))}đ)
- Thể loại/Tags: {game.TagText}
- Yêu cầu tối thiểu: CPU {Safe(game.Minimum.Processor)}; GPU {Safe(game.Minimum.Graphics)}; RAM {Safe(game.Minimum.Memory)}
- Yêu cầu khuyến nghị: CPU {Safe(game.Recommended.Processor)}; GPU {Safe(game.Recommended.Graphics)}; RAM {Safe(game.Recommended.Memory)}
- 10 đánh giá gần nhất: {reviewsJson}
""";
        }

        private static string BuildRecommendationPrompt(string userPrompt, List<Game> games, GameAiContext? currentGame)
        {
            var context = games.Select(g => new
            {
                id = g.Id,
                title = g.Title,
                price = g.EffectivePrice,
                originalPrice = g.Price,
                discount = g.EffectiveDiscountPercent,
                tags = GetSearchableTags(g).Take(10),
                group = g.ListGroup
            });

            var contextJson = JsonSerializer.Serialize(context, new JsonSerializerOptions
            {
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });

            var pageBlock = currentGame is null ? string.Empty : BuildGameContextBlock(currentGame);

            return $$"""
Bạn là "Frosty AI Concierge", trợ lý bán game thân thiện của cửa hàng FROSTY STORE.
Chỉ tư vấn các game có trong danh sách dưới đây, không bịa thêm game ngoài danh sách.
Danh sách đã qua bộ lọc cứng theo ngân sách, thể loại và điều kiện loại trừ; tuyệt đối không đề xuất vượt các điều kiện đó.
Trả lời bằng tiếng Việt, ngắn gọn (2-4 câu), giọng thân thiện, không dùng markdown.

{{AiLanguageRules}}

{{pageBlock}}

DANH SÁCH GAME TRONG KHO (JSON):
{{contextJson}}

CÂU HỎI NGƯỜI DÙNG: {{userPrompt}}

Hãy trả về DUY NHẤT một JSON hợp lệ theo đúng cấu trúc:
{"text":"câu trả lời tư vấn ngắn gọn","gameIds":[id1,id2,id3]}
Trong đó gameIds là tối đa 4 id game phù hợp nhất lấy từ danh sách trên. Chỉ trả về ID có trong danh sách.
""";
        }

        private static string BuildReviewPrompt(GameAiContext game)
        {
            var context = game.Reviews.Select((r, index) => new
            {
                index = index + 1,
                rating = r.Rating,
                recommended = r.IsRecommended ?? r.Rating >= 4,
                content = CleanLine(r.Content, 500)
            });

            var contextJson = JsonSerializer.Serialize(context, new JsonSerializerOptions
            {
                Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
            });

            return $$"""
Bạn là "Frosty AI Concierge" của FROSTY STORE. Hãy tóm tắt 10 đánh giá thật của game "{{game.Title}}" dưới đây.
Thông tin game: giá {{game.PriceText}}; thể loại {{game.TagText}}.
Yêu cầu: mỗi mục tối đa 2 câu, tiếng Việt, khách quan, không markdown, không bịa thông tin ngoài dữ liệu.

{{AiLanguageRules}}
5. Với tóm tắt review: "pros" và "cons" mỗi mục 1-2 câu tiếng Việt ngắn gọn; "conclusion" nêu tỷ lệ đánh giá và lời khuyên có nên mua hay không.
6. Tuyệt đối không copy nguyên văn review tiếng Anh; phải diễn đạt lại hoàn toàn bằng tiếng Việt tự nhiên.

DỮ LIỆU ĐÁNH GIÁ (JSON):
{{contextJson}}

Trả về DUY NHẤT JSON hợp lệ:
{"pros":"ưu điểm nổi bật","cons":"nhược điểm đáng lưu ý","conclusion":"kết luận có nên mua không"}
""";
        }

        private static string BuildSpecsPrompt(GameAiContext game, AiRequest request)
        {
            return $$"""
Bạn là "Frosty AI Concierge" của FROSTY STORE, chuyên tư vấn cấu hình PC.
Hãy so sánh cấu hình người dùng với yêu cầu của game "{{game.Title}}" (thể loại {{game.TagText}}, giá {{game.PriceText}}) và trả lời bằng tiếng Việt, tối đa 4 câu, không markdown.

{{AiLanguageRules}}

CẤU HÌNH TỐI THIỂU: CPU={{Safe(game.Minimum.Processor)}}; GPU={{Safe(game.Minimum.Graphics)}}; RAM={{Safe(game.Minimum.Memory)}}
CẤU HÌNH KHUYẾN NGHỊ: CPU={{Safe(game.Recommended.Processor)}}; GPU={{Safe(game.Recommended.Graphics)}}; RAM={{Safe(game.Recommended.Memory)}}
CẤU HÌNH NGƯỜI DÙNG: CPU={{Safe(request.Cpu)}}; GPU={{Safe(request.Gpu)}}; RAM={{request.RamGb?.ToString() ?? "?"}} GB

Quy ước trạng thái:
- Green: đạt hoặc vượt khuyến nghị, chơi mượt 60+ FPS.
- Yellow: chỉ đạt tối thiểu, chơi được ở thiết lập trung bình.
- Red: dưới mức tối thiểu, có thể giật/không chạy ổn định.

Trả về DUY NHẤT JSON hợp lệ:
{"text":"phân tích chi tiết và lời khuyên","specsStatus":"Green|Yellow|Red"}
""";
        }

        private static string BuildGeneralPrompt(string userPrompt, GameAiContext? currentGame)
        {
            var pageBlock = currentGame is null ? string.Empty : BuildGameContextBlock(currentGame);
            var pageInstruction = currentGame is null
                ? string.Empty
                : "Nếu câu hỏi dùng \"game này\", \"tựa này\", \"máy mình có chơi nổi không\"..., hãy trả lời dựa trên THÔNG TIN GAME NGƯỜI DÙNG ĐANG MỞ Ở TRÊN.";

            return $$"""
Bạn là "Frosty AI Concierge", trợ lý của cửa hàng game FROSTY STORE.
Thông tin cửa hàng: thanh toán bằng ví Frosty hoặc VietQR; game key nằm trong hóa đơn đơn Completed;
hỗ trợ hoàn tiền trong 14 ngày (ưu tiên đơn dưới 2 giờ chơi); hỗ trợ tại /Support và phản hồi trong 24 giờ.
Hãy trả lời bằng tiếng Việt, ngắn gọn (tối đa 4 câu), thân thiện, không markdown, không bịa thông tin.

{{AiLanguageRules}}
{{pageInstruction}}

{{pageBlock}}

CÂU HỎI: {{userPrompt}}

Trả về DUY NHẤT JSON hợp lệ: {"text":"câu trả lời"}
""";
        }

        private bool IsGeminiConfigured()
        {
            var key = _configuration["GeminiApi:ApiKey"];
            return !string.IsNullOrWhiteSpace(key)
                   && key.Length > 10
                   && !key.Contains(PlaceholderKey, StringComparison.OrdinalIgnoreCase)
                   && !key.StartsWith("YOUR_", StringComparison.OrdinalIgnoreCase);
        }

        private async Task<string?> CallGeminiAsync(string prompt, CancellationToken cancellationToken)
        {
            try
            {
                var key = _configuration["GeminiApi:ApiKey"];
                var endpoint = _configuration["GeminiApi:Endpoint"];
                if (string.IsNullOrWhiteSpace(endpoint))
                {
                    endpoint = "https://generativelanguage.googleapis.com/v1beta/models/gemini-1.5-flash:generateContent";
                }

                var url = endpoint + (endpoint.Contains('?') ? "&" : "?") + "key=" + Uri.EscapeDataString(key!);

                var payload = new
                {
                    contents = new[]
                    {
                        new
                        {
                            role = "user",
                            parts = new[] { new { text = prompt } }
                        }
                    },
                    generationConfig = new
                    {
                        temperature = 0.5,
                        maxOutputTokens = 1400,
                        responseMimeType = "application/json"
                    }
                };

                var json = JsonSerializer.Serialize(payload);
                using var request = new HttpRequestMessage(HttpMethod.Post, url)
                {
                    Content = new StringContent(json, Encoding.UTF8, "application/json")
                };

                using var response = await _httpClient.SendAsync(request, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning(
                        "Gemini API trả về HTTP {StatusCode}. Chuyển sang Local fallback.",
                        (int)response.StatusCode);
                    return null;
                }

                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                using var document = JsonDocument.Parse(body);

                if (!document.RootElement.TryGetProperty("candidates", out var candidates)
                    || candidates.ValueKind != JsonValueKind.Array
                    || candidates.GetArrayLength() == 0)
                {
                    return null;
                }

                var candidate = candidates[0];
                if (!candidate.TryGetProperty("content", out var content)
                    || !content.TryGetProperty("parts", out var parts)
                    || parts.ValueKind != JsonValueKind.Array)
                {
                    return null;
                }

                var builder = new StringBuilder();
                foreach (var part in parts.EnumerateArray())
                {
                    if (part.TryGetProperty("text", out var textElement))
                    {
                        builder.Append(textElement.GetString());
                    }
                }

                return builder.Length == 0 ? null : StripCodeFence(builder.ToString());
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("Gemini API timeout/huỷ request. Chuyển sang Local fallback.");
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Gemini API lỗi. Chuyển sang Local fallback.");
                return null;
            }
        }

        private static string StripCodeFence(string text)
        {
            var trimmed = text.Trim();
            if (!trimmed.StartsWith("```", StringComparison.Ordinal))
                return trimmed;

            var firstNewLine = trimmed.IndexOf('\n');
            if (firstNewLine >= 0)
            {
                trimmed = trimmed[(firstNewLine + 1)..];
            }

            if (trimmed.EndsWith("```", StringComparison.Ordinal))
            {
                trimmed = trimmed[..^3];
            }

            return trimmed.Trim();
        }

        private static bool TryParseJsonObject(string? raw, out JsonElement root)
        {
            root = default;
            if (string.IsNullOrWhiteSpace(raw))
                return false;

            var cleaned = StripCodeFence(raw);
            var start = cleaned.IndexOf('{');
            var end = cleaned.LastIndexOf('}');
            if (start < 0 || end <= start)
                return false;

            try
            {
                using var document = JsonDocument.Parse(cleaned[start..(end + 1)]);
                root = document.RootElement.Clone();
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string ReadString(JsonElement root, string property)
        {
            return root.TryGetProperty(property, out var element) && element.ValueKind == JsonValueKind.String
                ? element.GetString() ?? string.Empty
                : string.Empty;
        }

        private static List<int> ReadIntArray(JsonElement root, string property)
        {
            var ids = new List<int>();
            if (!root.TryGetProperty(property, out var element) || element.ValueKind != JsonValueKind.Array)
                return ids;

            foreach (var item in element.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.Number && item.TryGetInt32(out var id))
                {
                    ids.Add(id);
                }
                else if (item.ValueKind == JsonValueKind.String
                         && int.TryParse(item.GetString(), out var parsed))
                {
                    ids.Add(parsed);
                }
            }

            return ids;
        }
    }
}
