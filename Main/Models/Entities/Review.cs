namespace Main.Models.Entities
{
    public class Review
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public int GameId { get; set; }

        public int Rating { get; set; }

        public string? Content { get; set; }

        // Frosty Store display fields (nullable để không phá luồng ReviewController gốc)
        public string? Avatar { get; set; }
        public string? Username { get; set; }
        public string? ReviewCount { get; set; }
        public string? HoursOnRecord { get; set; }
        public bool? IsRecommended { get; set; }
        public string? PostDate { get; set; }
        public int HelpfulCount { get; set; }
        public int FunnyCount { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public User User { get; set; } = null!;

        public Game Game { get; set; } = null!;
    }
}
