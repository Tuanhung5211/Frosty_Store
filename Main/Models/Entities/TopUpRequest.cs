namespace Main.Models.Entities
{
    public class TopUpRequest
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public decimal Amount { get; set; }

        public string Status { get; set; } = "Pending";

        public string? Description { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? CompletedAt { get; set; }

        public User User { get; set; } = null!;
    }
}
