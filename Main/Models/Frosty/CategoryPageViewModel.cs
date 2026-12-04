namespace FrostyStore.Models;

/// <summary>ViewModel dùng chung cho 6 trang category (Action, Adventure, ...).</summary>
public class CategoryPageViewModel
{
    public string Key { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public string Color1 { get; set; } = "#1b2838";
    public string Color2 { get; set; } = "#0e1620";

    public List<GameModel> RecommendedGames { get; set; } = new();
    public List<GameModel> PopularGames { get; set; } = new();
    public List<GameModel> RowOne { get; set; } = new();
    public List<GameModel> RowTwo { get; set; } = new();

    public string RowOneTitle { get; set; } = string.Empty;
    public string RowTwoTitle { get; set; } = string.Empty;
}
