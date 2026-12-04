namespace FrostyStore.Models;

/// <summary>Dữ liệu tổng hợp cho trang chủ: Hero, Special Offers và 3 tab danh sách.</summary>
public class HomeViewModel
{
    public IReadOnlyList<GameModel> Spotlight { get; set; } = Array.Empty<GameModel>();
    public IReadOnlyList<GameModel> SpecialOffers { get; set; } = Array.Empty<GameModel>();
    public IReadOnlyList<GameModel> TopSelling { get; set; } = Array.Empty<GameModel>();
    public IReadOnlyList<GameModel> NewReleases { get; set; } = Array.Empty<GameModel>();
    public IReadOnlyList<GameModel> ChristmasDeals { get; set; } = Array.Empty<GameModel>();

    /// <summary>Top game gợi ý riêng cho người dùng (theo tag đã mua/yêu thích).</summary>
    public IReadOnlyList<GameModel> RecommendedGames { get; set; } = Array.Empty<GameModel>();

    /// <summary>Hàng khám phá: 10 game chưa sở hữu/chưa duyệt, lưu seen trong cookie tạm.</summary>
    public IReadOnlyList<GameModel> DiscoveryQueue { get; set; } = Array.Empty<GameModel>();

    /// <summary>Slide "The Community Recommends" lấy từ các đánh giá hữu ích nhất.</summary>
    public IReadOnlyList<CommunityRecommendation> CommunityRecommends { get; set; } = Array.Empty<CommunityRecommendation>();

    /// <summary>Từ khóa tìm kiếm trên thanh Header (nếu có).</summary>
    public string? SearchTerm { get; set; }

    /// <summary>Game khớp tiêu đề với từ khóa tìm kiếm; rỗng nếu không tìm kiếm.</summary>
    public IReadOnlyList<GameModel> SearchResults { get; set; } = Array.Empty<GameModel>();

    // Alias theo đặc tả layout Steam-style (giữ nguyên binding cũ để không hỏng code trước đó)
    public IReadOnlyList<GameModel> SpotlightGames
    {
        get => Spotlight;
        set => Spotlight = value;
    }

    public IReadOnlyList<GameModel> TopSellingGames
    {
        get => TopSelling;
        set => TopSelling = value;
    }

    public IReadOnlyList<GameModel> NewReleaseGames
    {
        get => NewReleases;
        set => NewReleases = value;
    }

    public IReadOnlyList<GameModel> ChristmasSpecialGames
    {
        get => ChristmasDeals;
        set => ChristmasDeals = value;
    }
}
