namespace Main.Models.Entities
{
    public class Order
    {
        public int Id { get; set; }

        public string OrderCode { get; set; } = null!;

        public int UserId { get; set; }

        public decimal TotalAmount { get; set; }

        public string Status { get; set; } = null!;

        public string? Note { get; set; }

        /// <summary>Email người nhận key (dùng để tra cứu đơn khách lẻ).</summary>
        public string? CustomerEmail { get; set; }

        /// <summary>Token cookie định danh khách lẻ, mỗi guest một token riêng.</summary>
        public string? GuestToken { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? PaidAt { get; set; }

        /// <summary>Phương thức thanh toán: Wallet, VietQR hoặc Split (ví + QR).</summary>
        public string? PaymentMethod { get; set; }

        /// <summary>Số tiền đã trừ từ ví Frosty cho đơn này (0 nếu trả QR toàn bộ).</summary>
        public decimal WalletAmount { get; set; }

        /// <summary>Khoá chống gửi trùng từ phía checkout (mỗi phiên bấm mua một khoá).</summary>
        public string? IdempotencyKey { get; set; }

        /// <summary>Số điểm đã cộng khi đơn Completed, dùng để trừ lại khi hoàn tiền.</summary>
        public int RewardPointsAwarded { get; set; }

        /// <summary>Thời điểm người dùng chấp nhận Điều khoản dịch vụ & Chính sách hoàn tiền.</summary>
        public DateTime? TermsAcceptedAt { get; set; }

        /// <summary>Thời điểm hoàn tiền/thu hồi (null nếu chưa hoàn).</summary>
        public DateTime? RefundedAt { get; set; }

        public User User { get; set; } = null!;

        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

        public ICollection<GameKey> GameKeys { get; set; } = new List<GameKey>();
    }
}
