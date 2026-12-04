namespace FrostyStore.Models;

/// <summary>Một slide "The Community Recommends" trên trang chủ.</summary>
public class CommunityRecommendation
{
    public GameModel Game { get; set; } = new();
    public string Quote { get; set; } = string.Empty;
    public string ReviewerName { get; set; } = string.Empty;
    public string ReviewerAvatar { get; set; } = string.Empty;
    public string Hours { get; set; } = string.Empty;
    public int HelpfulCount { get; set; }
}
