using Main.Models.DTOs;

namespace Main.Services
{
    /// <summary>
    /// Hybrid engine: ưu tiên Gemini API, tự động rơi về Local Rule Engine khi
    /// thiếu API key / mất mạng / hết quota.
    /// </summary>
    public interface IAiService
    {
        Task<AiResponse> ProcessQueryAsync(AiRequest request, CancellationToken cancellationToken = default);

        Task<AiReviewSummaryDto> SummarizeReviewsAsync(int gameId, CancellationToken cancellationToken = default);

        Task<AiResponse> CheckSpecsAsync(AiRequest request, CancellationToken cancellationToken = default);
    }
}
