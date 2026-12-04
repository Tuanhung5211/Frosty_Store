namespace Main.Models.Entities
{
    /// <summary>
    /// Một game người dùng sở hữu trong thư viện. Được tạo ngay khi đơn hàng
    /// thanh toán thành công (không còn phát sinh key kích hoạt).
    /// </summary>
    public class LibraryItem
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public int GameId { get; set; }

        /// <summary>Đơn hàng đã cấp quyền sở hữu (có thể null với dữ liệu cũ).</summary>
        public int? OrderId { get; set; }

        public decimal PurchasePrice { get; set; }

        public DateTime AcquiredAt { get; set; }

        public User User { get; set; } = null!;

        public Game Game { get; set; } = null!;

        public Order? Order { get; set; }
    }
}
