namespace Main.Models.ViewModels.Library
{
    public class LibraryViewModel
    {
        public List<LibraryItemViewModel> Items { get; set; } = new();

        public int TotalGames { get; set; }
    }
}
