namespace Main.Models.ViewModels.Library
{
    public class LibraryItemViewModel
    {
        public int GameId { get; set; }

        /// <summary>Slug/FrostyKey dùng cho URL chi tiết game.</summary>
        public string GameKey { get; set; } = string.Empty;

        public string Title { get; set; } = string.Empty;

        public string? CoverImagePath { get; set; }

        public string GenresText { get; set; } = string.Empty;

        public DateTime PurchasedAt { get; set; }

        public decimal PurchasePrice { get; set; }
    }
}
