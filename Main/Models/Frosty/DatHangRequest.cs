using System.ComponentModel.DataAnnotations;

namespace FrostyStore.Models;

/// <summary>Payload gửi từ Order Modal lên API đặt hàng.</summary>
public class DatHangRequest
{
    /// <summary>Game đại diện (luồng mua lẻ). Có thể rỗng nếu dùng GameIds.</summary>
    public string GameId { get; set; } = string.Empty;

    /// <summary>Danh sách mã game Frosty khi thanh toán cả giỏ hàng.</summary>
    public List<string> GameIds { get; set; } = new();

    /// <summary>Số lượng từng game trong giỏ (key = FrostyKey); mặc định 1 nếu thiếu.</summary>
    public Dictionary<string, int>? Quantities { get; set; }

    // Không còn form nhập họ tên/email/phone: thanh toán lấy thông tin từ tài khoản.
    public string? FullName { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán.")]
    public string PaymentMethod { get; set; } = "vietqr";

    /// <summary>Dùng số dư ví Frosty cho phần có thể (thanh toán kết hợp ví + QR).</summary>
    public bool UseWallet { get; set; }

    /// <summary>Khoá chống gửi trùng cho một lần checkout (client sinh GUID).</summary>
    public string? IdempotencyKey { get; set; }

    /// <summary>Đã đồng ý điều khoản dịch vụ và chính sách hoàn tiền.</summary>
    public bool AcceptTerms { get; set; }

    public string Note { get; set; } = string.Empty;
}
