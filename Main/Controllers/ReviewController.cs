using Main.Data;
using Main.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Main.Controllers
{
    [Authorize]
    public class ReviewController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ReviewController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SubmitReview(int gameId, int rating, string? content)
        {
            var userId = GetCurrentUserId();

            var detailSlug = await _context.Games
                .AsNoTracking()
                .Where(g => g.Id == gameId)
                .Select(g => g.FrostyKey ?? g.Id.ToString())
                .FirstOrDefaultAsync() ?? gameId.ToString();
            var reviewUrl = $"/Home/Detail/{detailSlug}#reviews";

            if (userId is null)
            {
                return Challenge();
            }

            // Chỉ 2 lựa chọn: tích cực (5) hoặc không tích cực (1).
            if (rating != 1 && rating != 5)
            {
                TempData["Error"] = "Chọn Tích cực hoặc Không tích cực.";
                return Redirect(reviewUrl);
            }

            if (!string.IsNullOrWhiteSpace(content) && content.Length > 1000)
            {
                TempData["Error"] = "Nhận xét tối đa 1000 ký tự.";
                return Redirect(reviewUrl);
            }

            // Chỉ user đã sở hữu game trong thư viện mới được đánh giá.
            var purchased = await _context.LibraryItems
                .AsNoTracking()
                .AnyAsync(item => item.GameId == gameId && item.UserId == userId.Value);

            if (!purchased)
            {
                TempData["Error"] = "Bạn cần mua game để đánh giá.";
                return Redirect(reviewUrl);
            }

            var existing = await _context.Reviews
                .FirstOrDefaultAsync(r => r.UserId == userId.Value && r.GameId == gameId);

            var cleanedContent = string.IsNullOrWhiteSpace(content) ? null : content.Trim();

            if (existing is null)
            {
                _context.Reviews.Add(new Review
                {
                    UserId = userId.Value,
                    GameId = gameId,
                    Rating = rating,
                    IsRecommended = rating >= 4,
                    Content = cleanedContent,
                    CreatedAt = DateTime.UtcNow
                });
            }
            else
            {
                existing.Rating = rating;
                existing.IsRecommended = rating >= 4;
                existing.Content = cleanedContent;
                existing.UpdatedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = "Cảm ơn bạn đã đánh giá!";

            return Redirect(reviewUrl);
        }

        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VoteReview([FromBody] FrostyStore.Models.VoteReviewRequest request)
        {
            if (request is null || request.ReviewId <= 0)
            {
                return BadRequest(new { success = false, message = "Đánh giá không hợp lệ." });
            }

            var voteType = (request.VoteType ?? string.Empty).Trim().ToLowerInvariant();
            if (voteType != "helpful" && voteType != "funny")
            {
                return BadRequest(new { success = false, message = "Loại bình chọn không hợp lệ." });
            }

            var review = await _context.Reviews.FirstOrDefaultAsync(r => r.Id == request.ReviewId);
            if (review is null)
            {
                return NotFound(new { success = false, message = "Không tìm thấy đánh giá." });
            }

            var userId = GetCurrentUserId();
            string? guestToken = null;
            ReviewVote? existing;

            if (userId.HasValue)
            {
                existing = await _context.ReviewVotes
                    .FirstOrDefaultAsync(v => v.ReviewId == review.Id && v.UserId == userId.Value);
            }
            else
            {
                guestToken = ResolveGuestToken();
                existing = await _context.ReviewVotes
                    .FirstOrDefaultAsync(v => v.ReviewId == review.Id && v.GuestToken == guestToken);
            }

            var currentVote = existing is null
                ? null
                : existing.IsHelpful == true ? "helpful" : existing.IsFunny ? "funny" : null;

            var helpfulDelta = 0;
            var funnyDelta = 0;
            string? resultVote;

            if (currentVote == voteType)
            {
                // Bấm lại đúng loại đã chọn => hủy vote.
                _context.ReviewVotes.Remove(existing!);
                if (voteType == "helpful") helpfulDelta--;
                else funnyDelta--;
                resultVote = null;
            }
            else
            {
                if (currentVote == "helpful") helpfulDelta--;
                if (currentVote == "funny") funnyDelta--;

                if (existing is null)
                {
                    existing = new ReviewVote
                    {
                        ReviewId = review.Id,
                        UserId = userId,
                        GuestToken = guestToken,
                        CreatedAt = DateTime.UtcNow
                    };
                    _context.ReviewVotes.Add(existing);
                }

                existing.IsHelpful = voteType == "helpful" ? true : null;
                existing.IsFunny = voteType == "funny";
                existing.CreatedAt = DateTime.UtcNow;

                if (voteType == "helpful") helpfulDelta++;
                else funnyDelta++;
                resultVote = voteType;
            }

            // Giữ nguyên phần đếm seed ban đầu, chỉ cộng/trừ phần chênh lệch vote thật.
            review.HelpfulCount = Math.Max(0, review.HelpfulCount + helpfulDelta);
            review.FunnyCount = Math.Max(0, review.FunnyCount + funnyDelta);
            review.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            return Ok(new
            {
                success = true,
                reviewId = review.Id,
                helpfulCount = review.HelpfulCount,
                funnyCount = review.FunnyCount,
                vote = resultVote
            });
        }

        private string ResolveGuestToken()
        {
            var token = Request.Cookies["frosty_guest"];
            if (!string.IsNullOrWhiteSpace(token) && token.Length <= 64)
            {
                return token;
            }

            token = Guid.NewGuid().ToString("N");
            Response.Cookies.Append("frosty_guest", token, new CookieOptions
            {
                Expires = DateTimeOffset.UtcNow.AddDays(30),
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = Request.IsHttps
            });
            return token;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteReview(int reviewId)
        {
            var userId = GetCurrentUserId();

            if (userId is null)
            {
                return Challenge();
            }

            var review = await _context.Reviews.FirstOrDefaultAsync(r => r.Id == reviewId);

            if (review is null)
            {
                return NotFound();
            }

            if (review.UserId != userId.Value)
            {
                return Forbid();
            }

            var gameId = review.GameId;

            _context.Reviews.Remove(review);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã xóa đánh giá.";

            return Redirect($"/Home/Detail/{gameId}#reviews");
        }

        private int? GetCurrentUserId()
        {
            var value = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return int.TryParse(value, out var id) ? id : null;
        }
    }
}
