using Main.Models.DTOs;
using Main.Services;
using Microsoft.AspNetCore.Mvc;

namespace Main.Controllers
{
    /// <summary>
    /// API cho Frosty AI Assistant. Toàn bộ endpoint đều POST + antiforgery
    /// (token gửi qua header RequestVerificationToken giống các AJAX hiện có).
    /// </summary>
    [ApiController]
    [Route("api/ai")]
    public class AiAssistantController : ControllerBase
    {
        private const int MaxPromptLength = 1000;

        private readonly IAiService _aiService;
        private readonly ILogger<AiAssistantController> _logger;

        public AiAssistantController(IAiService aiService, ILogger<AiAssistantController> logger)
        {
            _aiService = aiService;
            _logger = logger;
        }

        [HttpPost("chat")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Chat([FromBody] AiRequest? request, CancellationToken cancellationToken)
        {
            if (request is null || string.IsNullOrWhiteSpace(request.Prompt))
            {
                return BadRequest(new { success = false, message = "Vui lòng nhập câu hỏi cho Frosty AI." });
            }

            request.Prompt = request.Prompt.Trim();
            if (request.Prompt.Length > MaxPromptLength)
            {
                request.Prompt = request.Prompt[..MaxPromptLength];
            }

            try
            {
                var response = await _aiService.ProcessQueryAsync(request, cancellationToken);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Frosty AI chat thất bại.");
                return StatusCode(500, new
                {
                    success = false,
                    message = "Frosty AI đang bận một chút. Bạn vui lòng thử lại sau nhé!"
                });
            }
        }

        [HttpPost("summarize-reviews")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SummarizeReviews([FromQuery] int gameId, CancellationToken cancellationToken)
        {
            if (gameId <= 0)
            {
                return BadRequest(new { success = false, message = "Game không hợp lệ." });
            }

            try
            {
                var summary = await _aiService.SummarizeReviewsAsync(gameId, cancellationToken);
                return Ok(summary);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Frosty AI tóm tắt review thất bại cho game {GameId}.", gameId);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Chưa thể tóm tắt đánh giá lúc này. Bạn thử lại sau nhé!"
                });
            }
        }

        [HttpPost("check-specs")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CheckSpecs([FromBody] AiRequest? request, CancellationToken cancellationToken)
        {
            if (request is null || !request.GameId.HasValue || request.GameId.Value <= 0)
            {
                return BadRequest(new { success = false, message = "Thiếu thông tin game cần kiểm tra cấu hình." });
            }

            try
            {
                var response = await _aiService.CheckSpecsAsync(request, cancellationToken);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Frosty AI kiểm tra cấu hình thất bại cho game {GameId}.", request.GameId);
                return StatusCode(500, new
                {
                    success = false,
                    message = "Chưa thể kiểm tra cấu hình lúc này. Bạn thử lại sau nhé!"
                });
            }
        }
    }
}
