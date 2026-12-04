namespace FrostyStore.Models;

public class VoteReviewRequest
{
    public int ReviewId { get; set; }

    /// <summary>"helpful" hoặc "funny".</summary>
    public string VoteType { get; set; } = string.Empty;
}
