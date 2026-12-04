namespace FrostyStore.Models;

/// <summary>Kết quả tra cứu đơn hàng cho khách lẻ (không cần đăng nhập).</summary>
public class TrackOrderViewModel
{
    // --- Form ---
    public string OrderCode { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;

    // --- Trạng thái tra cứu ---
    public bool Searched { get; set; }
    public bool Found { get; set; }
    public string? Error { get; set; }

    // --- Thông tin đơn ---
    public string Status { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PaidAt { get; set; }

    public List<TrackedOrderItem> Items { get; set; } = new();

    /// <summary>Đơn đã thanh toán xong và game đã được cấp vào thư viện.</summary>
    public bool ShowLibrary { get; set; }
}

public class TrackedOrderItem
{
    public string GameTitle { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public bool InLibrary { get; set; }
}
