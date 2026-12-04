namespace Main.Models.Entities
{
    public class GameKey
    {
        public int Id { get; set; }

        public string Key { get; set; } = null!;

        public string Status { get; set; } = null!;

        public int GameId { get; set; }

        public int? OrderId { get; set; }

        public Game Game { get; set; } = null!;

        public Order? Order { get; set; }
    }
}
