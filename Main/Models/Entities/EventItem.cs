namespace Main.Models.Entities;

/// <summary>Bài tin tức / cập nhật gắn với một game (Frosty Store).</summary>
public class EventItem
{
    public int Id { get; set; }

    public int GameId { get; set; }

    public string Title { get; set; } = null!;

    public string Image { get; set; } = null!;

    public string Date { get; set; } = null!;

    public string Source { get; set; } = "Frosty News";

    public DateTime CreatedAt { get; set; }

    public Game Game { get; set; } = null!;
}
