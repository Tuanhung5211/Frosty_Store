namespace Main.Models.Entities
{
    /// <summary>
    /// Dòng giỏ hàng của Frosty Store, lưu trong CSDL (khác với Main.Models.CartItem
    /// dùng cho session của phân hệ Bootstrap cũ).
    /// </summary>
    public class CartItem
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        /// <summary>Token cookie frosty_guest (null nếu người dùng đã đăng nhập).</summary>
        public string? GuestToken { get; set; }

        public int GameId { get; set; }

        public int Quantity { get; set; } = 1;

        /// <summary>Giá tại thời điểm thêm vào giỏ (snapshot), tránh thay đổi giá sau đó.</summary>
        public decimal UnitPrice { get; set; }

        public DateTime AddedAt { get; set; }

        public User User { get; set; } = null!;

        public Game Game { get; set; } = null!;
    }
}
