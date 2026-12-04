using System.ComponentModel.DataAnnotations.Schema;

namespace Main.Models.Entities
{
    public class Game
    {
        public int Id { get; set; }

        public string Title { get; set; } = null!;

        public string? Description { get; set; }

        public string? CoverImagePath { get; set; }

        public decimal Price { get; set; }

        public decimal? SalePrice { get; set; }

        // ===== Lịch giảm giá (Admin cấu hình) =====
        public bool IsOnSale { get; set; } = false;
        public DateTime? SaleStartDate { get; set; }
        public DateTime? SaleEndDate { get; set; }

        public string Status { get; set; } = null!;

        public bool IsDeleted { get; set; }

        // Chưa có entity Publisher: giữ scalar, sẽ bổ sung quan hệ FK khi có entity tương ứng.
        public int PublisherId { get; set; }

        // ===== Frosty Store metadata (lưu dạng JSON string / scalar) =====
        public bool IsFrosty { get; set; }
        public string? FrostyKey { get; set; }
        public bool IsSpotlight { get; set; }
        public bool IsSpecialOffer { get; set; }
        public string? ListGroup { get; set; }
        public string? Platform { get; set; }
        public int DiscountPercent { get; set; }
        public string? Developer { get; set; }
        public string? PublisherName { get; set; }
        public string? ReleaseDate { get; set; }
        public string? TrailerUrl { get; set; }
        public string? ScreenshotsJson { get; set; }
        public string? SystemRequirementsJson { get; set; }
        public string? CapsuleTagsJson { get; set; }

        /// <summary>Tổng số đánh giá thật hiển thị trên Steam Store.</summary>
        public int SteamReviewCount { get; set; }

        /// <summary>Sale đang trong khung giờ hẹn (tính bằng giờ máy chủ).</summary>
        [NotMapped]
        public bool IsSaleActive =>
            IsOnSale
            && (!SaleStartDate.HasValue || DateTime.Now >= SaleStartDate.Value)
            && (!SaleEndDate.HasValue || DateTime.Now <= SaleEndDate.Value);

        /// <summary>Giá thực tế khách thấy: sale khi còn hạn, ngược lại giá gốc.</summary>
        [NotMapped]
        public decimal EffectivePrice =>
            IsSaleActive ? (SalePrice ?? Price) : Price;

        [NotMapped]
        public int EffectiveDiscountPercent => IsSaleActive ? DiscountPercent : 0;

        public ICollection<Genre> Genres { get; set; } = new List<Genre>();

        public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();

        public ICollection<GameKey> GameKeys { get; set; } = new List<GameKey>();
    }
}
