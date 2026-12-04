namespace FrostyStore.Models;

public class CartViewModel
{
    public List<CartItemViewModel> Items { get; set; } = new();

    public decimal TotalAmount => Items.Sum(i => i.LineTotal);

    /// <summary>Số dư ví hiển thị ở bước Review + Purchase.</summary>
    public decimal WalletBalance { get; set; }

    /// <summary>Mã game đại diện dùng cho modal thanh toán tổng giỏ hàng.</summary>
    public string CheckoutGameId => Items.FirstOrDefault()?.Id ?? "frostbound";
}
