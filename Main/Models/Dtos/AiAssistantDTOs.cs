using System.Text.Json.Serialization;

namespace Main.Models.DTOs
{
    /// <summary>Ý định mà Frosty AI nhận diện được từ câu hỏi của người dùng.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public enum AiIntent
    {
        Recommendation,
        GameSearch,
        SpecsCheck,
        ReviewSummary,
        General
    }

    /// <summary>Ngữ cảnh trang mà widget đang mở, giúp AI trả lời đúng game đang xem.</summary>
    public class AiPageContext
    {
        /// <summary>Đường dẫn hiện tại, ví dụ /Home/Detail/steam-omori.</summary>
        public string? Url { get; set; }

        /// <summary>GameDetail | Cart | Library | Wishlist | Home | Other.</summary>
        public string? PageType { get; set; }

        /// <summary>Id game trong bảng Games nếu đang ở trang chi tiết.</summary>
        public int? GameId { get; set; }
    }

    /// <summary>Payload gửi lên các endpoint /api/ai/*.</summary>
    public class AiRequest
    {
        public string Prompt { get; set; } = string.Empty;

        /// <summary>Recent chat turns for resolving short follow-up requests.</summary>
        public List<AiChatMessage> ConversationHistory { get; set; } = new();

        /// <summary>Id game trong bảng Games (dùng cho ReviewSummary / SpecsCheck).</summary>
        public int? GameId { get; set; }

        public string? Cpu { get; set; }

        public string? Gpu { get; set; }

        public int? RamGb { get; set; }

        /// <summary>Ngữ cảnh trang hiện tại do widget gửi kèm.</summary>
        public AiPageContext? PageContext { get; set; }
    }

    public class AiChatMessage
    {
        public string Role { get; set; } = string.Empty;

        public string Content { get; set; } = string.Empty;
    }

    /// <summary>Thẻ game rút gọn để render Rich Card trong khung chat.</summary>
    public class AiGameCardDto
    {
        public int GameId { get; set; }

        public string Title { get; set; } = string.Empty;

        public string CoverUrl { get; set; } = string.Empty;

        /// <summary>Giá đang bán sau khi áp dụng sale.</summary>
        public decimal Price { get; set; }

        public decimal OriginalPrice { get; set; }

        public int DiscountPercent { get; set; }

        public bool IsOnSale { get; set; }

        /// <summary>Đường dẫn trang chi tiết (/Home/Detail/{slug}).</summary>
        public string Url { get; set; } = string.Empty;
    }

    public class AiSpecsResultDto
    {
        /// <summary>Green | Yellow | Red.</summary>
        public string Status { get; set; } = "Yellow";

        public string AnalysisText { get; set; } = string.Empty;
    }

    /// <summary>Kết quả trả về chung cho endpoint chat / check-specs.</summary>
    public class AiResponse
    {
        public string TextResponse { get; set; } = string.Empty;

        public AiIntent Intent { get; set; } = AiIntent.General;

        public List<AiGameCardDto> SuggestedGames { get; set; } = new();

        public AiSpecsResultDto? SpecsResult { get; set; }

        /// <summary>Nguồn trả lời: Gemini | Local.</summary>
        public string Source { get; set; } = "Local";
    }

    /// <summary>Tóm tắt 10 đánh giá gần nhất thành 3 dòng: Ưu điểm / Nhược điểm / Kết luận.</summary>
    public class AiReviewSummaryDto
    {
        public bool Success { get; set; }

        public int GameId { get; set; }

        public string GameTitle { get; set; } = string.Empty;

        public string Pros { get; set; } = string.Empty;

        public string Cons { get; set; } = string.Empty;

        public string Conclusion { get; set; } = string.Empty;

        public int ReviewCount { get; set; }

        public string Source { get; set; } = "Local";
    }
}
