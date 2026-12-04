namespace FrostyStore.Models;

/// <summary>Một dòng game trong danh sách kết quả tìm kiếm kiểu Steam.</summary>
public class SearchGameItem
{
    public string Id { get; set; } = string.Empty;
    public int DbGameId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CoverUrl { get; set; } = string.Empty;
    public decimal OriginalPrice { get; set; }
    public decimal SalePrice { get; set; }
    public int DiscountPercent { get; set; }
    public bool IsFree => SalePrice <= 0;
    public string ReleaseDate { get; set; } = string.Empty;
    public string Platform { get; set; } = "PC";
    public List<string> Tags { get; set; } = new();
}

public class SearchTagOption
{
    public string Name { get; set; } = string.Empty;
    public int Count { get; set; }
    public bool Selected { get; set; }
}

/// <summary>Dữ liệu cho trang /Search — kết quả + bộ lọc cột phải.</summary>
public class SearchViewModel
{
    public string Term { get; set; } = string.Empty;
    public string Sort { get; set; } = "relevance";

    public decimal PriceCap { get; set; } = 1_000_000m;
    public decimal MaxPrice { get; set; } = 1_000_000m;

    public bool DiscountsOnly { get; set; }
    public bool HideFree { get; set; }
    public bool HideOwned { get; set; }
    public bool HideWishlist { get; set; }

    public string? SelectedTag { get; set; }

    /// <summary>Số kết quả sau khi áp dụng toàn bộ bộ lọc.</summary>
    public int TotalCount { get; set; }

    /// <summary>Số kết quả khớp từ khóa trước khi lọc cột phải (dùng cho gợi ý).</summary>
    public int TermMatchCount { get; set; }

    public IReadOnlyList<SearchGameItem> Results { get; set; } = Array.Empty<SearchGameItem>();
    public IReadOnlyList<SearchTagOption> Tags { get; set; } = Array.Empty<SearchTagOption>();

    public bool IsAnyPrice => MaxPrice >= PriceCap;
}
