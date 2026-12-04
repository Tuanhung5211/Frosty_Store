namespace Main.Models.Entities
{
    /// <summary>
    /// Một lượt bình chọn Hữu ích / Vui nhộn cho đánh giá.
    /// Mỗi người dùng hoặc khách (theo cookie) chỉ có tối đa một vote cho mỗi review.
    /// </summary>
    public class ReviewVote
    {
        public int Id { get; set; }

        public int ReviewId { get; set; }

        public int? UserId { get; set; }

        public string? GuestToken { get; set; }

        /// <summary>true = vote Hữu ích; null/false = không phải Hữu ích.</summary>
        public bool? IsHelpful { get; set; }

        /// <summary>true = vote Vui nhộn.</summary>
        public bool IsFunny { get; set; }

        public DateTime CreatedAt { get; set; }

        public Review Review { get; set; } = null!;

        public User? User { get; set; }
    }
}
