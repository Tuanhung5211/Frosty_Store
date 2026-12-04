namespace Main.Models.Entities
{
    public class User
    {
        public int Id { get; set; }

        public string Username { get; set; } = null!;

        public string PasswordHash { get; set; } = null!;

        public string Email { get; set; } = null!;

        public string FullName { get; set; } = null!;

        public bool IsActive { get; set; }

        public string? Country { get; set; }

        public DateTime JoinedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public string? SecurityStamp { get; set; }

        public int FailedLoginCount { get; set; } = 0;

        public DateTime? LockoutEnd { get; set; }

        /// <summary>Số dư ví Frosty dùng để thanh toán game (₫).</summary>
        public decimal WalletBalance { get; set; } = 0m;

        /// <summary>Điểm thưởng tích lũy (100 điểm / 10.000đ thanh toán Completed).</summary>
        public int RewardPoints { get; set; }

        public int RoleId { get; set; }

        public Role Role { get; set; } = null!;

        public Wallet? Wallet { get; set; }

        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
