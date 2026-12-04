namespace FrostyStore.Models;

/// <summary>Trang cửa hàng điểm thưởng (mô phỏng, lưu đồ dùng trong localStorage).</summary>
public class PointsShopViewModel
{
    public int Points { get; set; }

    public List<PointsShopItem> Items { get; set; } = new();
}

public class PointsShopItem
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public int Cost { get; set; }
}
