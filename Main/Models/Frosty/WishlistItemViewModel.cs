namespace FrostyStore.Models;

/// <summary>Dòng game trong danh sách yêu thích / giỏ hàng Frosty.</summary>
public class WishlistItemViewModel
{
    public string Id { get; set; } = string.Empty;

    /// <summary>Id số trong bảng Games, dùng cho thao tác thêm vào giỏ.</summary>
    public int DbGameId { get; set; }

    public string Title { get; set; } = string.Empty;
    public string BannerUrl { get; set; } = string.Empty;
    public DateTime AddedAt { get; set; }
    public int DiscountPercent { get; set; }
    public decimal OriginalPrice { get; set; }
    public decimal SalePrice { get; set; }
}
