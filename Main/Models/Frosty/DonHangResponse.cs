namespace FrostyStore.Models;

/// <summary>Kết quả trả về sau khi tạo đơn hàng.</summary>
public class DonHangResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;

    /// <summary>Mã đơn hàng, ví dụ FS23114532.</summary>
    public string OrderCode { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    /// <summary>URL ảnh mã VietQR động.</summary>
    public string QrUrl { get; set; } = string.Empty;

    public string GameTitle { get; set; } = string.Empty;

    /// <summary>true nếu đơn đã thanh toán xong bằng ví (không cần quét QR).</summary>
    public bool WalletPaid { get; set; }

    /// <summary>Số tiền đã trừ từ ví Frosty (thanh toán kết hợp).</summary>
    public decimal WalletApplied { get; set; }

    /// <summary>Tổng giá trị đơn hàng (trước khi trừ ví).</summary>
    public decimal TotalAmount { get; set; }

    /// <summary>Đường dẫn hóa đơn sau khi đơn Completed.</summary>
    public string ReceiptUrl { get; set; } = string.Empty;

    /// <summary>Trang đăng nhập khi thao tác mua game yêu cầu tài khoản.</summary>
    public string LoginUrl { get; set; } = string.Empty;
}
