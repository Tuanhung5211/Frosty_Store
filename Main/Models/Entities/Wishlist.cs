namespace Main.Models.Entities
{
    public class Wishlist
    {
        public int Id { get; set; }

        public int UserId { get; set; }

        public int GameId { get; set; }

        public DateTime AddedAt { get; set; }

        public User User { get; set; } = null!;

        public Game Game { get; set; } = null!;
    }
}
