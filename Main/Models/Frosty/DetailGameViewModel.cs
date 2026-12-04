namespace FrostyStore.Models;

/// <summary>ViewModel cho trang chi tiết game chuẩn Steam (Frosty Store).</summary>
public class DetailGameViewModel
{
    public string Id { get; set; } = string.Empty;

    /// <summary>Id bản ghi Game trong Pipe_Web_DB, dùng cho AJAX wishlist/cart.</summary>
    public int DbGameId { get; set; }

    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string HeaderImage { get; set; } = string.Empty;
    public string ShortDescription { get; set; } = string.Empty;
    public string AboutThisGameHtml { get; set; } = string.Empty;

    public string Developer { get; set; } = string.Empty;
    public string Publisher { get; set; } = string.Empty;
    public string ReleaseDate { get; set; } = string.Empty;

    public string OverallReviews { get; set; } = "Very Positive";
    public string RecentReviews { get; set; } = "Very Positive";
    public string OverallReviewCount { get; set; } = "118,465";
    public string RecentReviewCount { get; set; } = "1,785";

    public decimal OriginalPrice { get; set; }
    public decimal SalePrice { get; set; }
    public int DiscountPercent { get; set; }

    public bool IsSaleActive { get; set; }
    public DateTime? SaleEndDate { get; set; }

    /// <summary>Người dùng đang đăng nhập đã sở hữu game này trong thư viện.</summary>
    public bool IsOwned { get; set; }

    /// <summary>Chỉ user đã sở hữu game mới được gửi/cập nhật đánh giá của mình.</summary>
    public bool CanReview { get; set; }

    public int MyReviewRating { get; set; }
    public string MyReviewContent { get; set; } = string.Empty;

    /// <summary>Game đang nằm trong wishlist của người xem (user hoặc guest).</summary>
    public bool IsWishlisted { get; set; }

    public List<string> CapsuleTags { get; set; } = new();
    public List<string> Screenshots { get; set; } = new();
    public string TrailerVideoUrl { get; set; } = string.Empty;

    public SystemRequirements Minimum { get; set; } = new();
    public SystemRequirements Recommended { get; set; } = new();

    public List<SupportedLanguage> SupportedLanguages { get; set; } = new();
    public List<string> Features { get; set; } = new();

    public List<CustomerReview> CustomerReviews { get; set; } = new();
    public List<NewsItem> RecentEvents { get; set; } = new();

    /// <summary>Các game cùng thể loại/tag dùng cho khối "More Like This".</summary>
    public List<GameModel> SimilarGames { get; set; } = new();

    public SocialLinks SocialLinks { get; set; } = new();
}

public class SystemRequirements
{
    public string OS { get; set; } = string.Empty;
    public string Processor { get; set; } = string.Empty;
    public string Memory { get; set; } = string.Empty;
    public string Graphics { get; set; } = string.Empty;
    public string DirectX { get; set; } = string.Empty;
    public string Storage { get; set; } = string.Empty;
    public string AdditionalNotes { get; set; } = string.Empty;
}

public class SupportedLanguage
{
    public string Name { get; set; } = string.Empty;
    public bool Interface { get; set; }
    public bool FullAudio { get; set; }
    public bool Subtitles { get; set; }
}

public class CustomerReview
{
    public int Id { get; set; }
    public string Avatar { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string ReviewCount { get; set; } = string.Empty;
    public string HoursOnRecord { get; set; } = string.Empty;
    public bool IsRecommended { get; set; }
    public string ReviewText { get; set; } = string.Empty;
    public string PostDate { get; set; } = string.Empty;
    public int HelpfulCount { get; set; }
    public int FunnyCount { get; set; }

    /// <summary>1-5, dùng cho biểu đồ phân bố đánh giá.</summary>
    public int Rating { get; set; }

    /// <summary>frosty | other — lọc theo nguồn mua.</summary>
    public string PurchaseType { get; set; } = "other";

    /// <summary>vi | en — tự nhận diện để lọc ngôn ngữ.</summary>
    public string Language { get; set; } = "en";

    /// <summary>Số ngày từ khi đăng, dùng cho bộ lọc 30 ngày gần đây.</summary>
    public int DaysAgo { get; set; }

    /// <summary>Số giờ chơi (đã parse từ HoursOnRecord).</summary>
    public double PlaytimeHours { get; set; }

    /// <summary>Vote hiện tại của người xem: helpful | funny | null.</summary>
    public string? CurrentUserVote { get; set; }

    /// <summary>Cấu hình PC hiển thị dạng Steam "Reviewer's PC Specs".</summary>
    public string ReviewerSpecs { get; set; } = string.Empty;
}

public class NewsItem
{
    public string Image { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Date { get; set; } = string.Empty;
}

public class SocialLinks
{
    public string Website { get; set; } = "#";
    public string Discord { get; set; } = "#";
    public string Youtube { get; set; } = "#";
    public string X { get; set; } = "#";
    public string Community { get; set; } = "#";
}
