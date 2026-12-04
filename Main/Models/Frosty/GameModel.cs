namespace FrostyStore.Models;

/// <summary>
/// Thông tin một tựa game dùng cho Landing Page Frosty Store.
/// </summary>
public class GameModel
{
    public string Id { get; set; } = string.Empty;

    /// <summary>Id số trong bảng Games (dùng cho AJAX wishlist/cart).</summary>
    public int DbGameId { get; set; }

    public string Title { get; set; } = string.Empty;
    public string BannerUrl { get; set; } = string.Empty;

    /// <summary>Ảnh capsule dọc dùng cho trang category.</summary>
    public string PortraitUrl { get; set; } = string.Empty;

    public decimal OriginalPrice { get; set; }

    /// <summary>Giá hiệu lực hiện tại (đã tính lịch hẹn sale).</summary>
    public decimal SalePrice { get; set; }
    public int DiscountPercent { get; set; }

    public bool IsSaleActive { get; set; }
    public DateTime? SaleEndDate { get; set; }

    public List<string> Tags { get; set; } = new();

    /// <summary>Thể loại dùng cho sidebar lọc (Action, Indie, Strategy, Horror...).</summary>
    public string Category { get; set; } = string.Empty;

    public bool IsSpotlight { get; set; }
    public bool IsSpecialOffer { get; set; }

    /// <summary>Nhóm tab: hot | new | sale.</summary>
    public string ListGroup { get; set; } = string.Empty;

    public string Platform { get; set; } = "PC";
    public string ReleaseDate { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string TrailerUrl { get; set; } = string.Empty;
    public List<string> Thumbnails { get; set; } = new();

    /// <summary>Số đánh giá và nhãn tổng hợp dùng cho hero spotlight.</summary>
    public int ReviewCount { get; set; }
    public string ReviewSummaryKey { get; set; } = "MostlyPositive";
}
