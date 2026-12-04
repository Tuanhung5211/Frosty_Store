namespace FrostyStore.Models;

/// <summary>Một dòng giỏ hàng Frosty (đọc từ bảng CartItems trong CSDL).</summary>
public class CartItemViewModel : WishlistItemViewModel
{
    public int CartItemId { get; set; }

    public int Quantity { get; set; } = 1;
    public decimal LineTotal => SalePrice * Quantity;
}
