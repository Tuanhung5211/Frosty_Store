namespace Main.Models.Enums;

/// <summary>
/// Trạng thái đơn hàng dùng chung cho cả luồng Frosty Store và luồng checkout gốc.
/// Giá trị được lưu dưới dạng string trong CSDL (Order.Status).
/// </summary>
public enum OrderStatus
{
    PendingPayment,
    Completed,
    Cancelled
}
