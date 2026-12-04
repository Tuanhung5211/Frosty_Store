using Main.Data;
using Main.Models.Entities;
using Main.Models.ViewModels.Profile;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Main.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasher<User> _passwordHasher;

        public ProfileController(ApplicationDbContext context, IPasswordHasher<User> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        // ---------- Thông tin cá nhân ----------

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await GetCurrentUserAsync();

            if (user is null)
            {
                return Challenge();
            }

            return View(MapToViewModel(user));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(ProfileViewModel model)
        {
            var user = await GetCurrentUserAsync();

            if (user is null)
            {
                return Challenge();
            }

            // Các trường readonly luôn lấy từ DB, không tin dữ liệu POST.
            model.Username = user.Username;
            model.JoinedAt = user.JoinedAt;
            model.WalletBalance = Math.Max(user.WalletBalance, user.Wallet?.Balance ?? 0m);

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var email = model.Email.Trim();

            if (await _context.Users.AnyAsync(u => u.Email == email && u.Id != user.Id))
            {
                ModelState.AddModelError(nameof(model.Email), "Email đã được sử dụng.");
                return View(model);
            }

            user.Email = email;
            user.FullName = model.FullName.Trim();
            user.Country = string.IsNullOrWhiteSpace(model.Country) ? null : model.Country.Trim();
            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật thông tin thành công";

            return RedirectToAction(nameof(Index));
        }

        // ---------- Đổi mật khẩu ----------

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (model.NewPassword == model.OldPassword)
            {
                ModelState.AddModelError(nameof(model.NewPassword), "Mật khẩu mới phải khác mật khẩu hiện tại.");
                return View(model);
            }

            if (model.NewPassword != model.ConfirmNewPassword)
            {
                ModelState.AddModelError(nameof(model.ConfirmNewPassword), "Mật khẩu nhập lại không khớp.");
                return View(model);
            }

            var user = await GetCurrentUserAsync();

            if (user is null)
            {
                return Challenge();
            }

            var verifyResult = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.OldPassword);

            if (verifyResult == PasswordVerificationResult.Failed)
            {
                ModelState.AddModelError(nameof(model.OldPassword), "Mật khẩu hiện tại không đúng.");
                return View(model);
            }

            user.PasswordHash = _passwordHasher.HashPassword(user, model.NewPassword);
            user.SecurityStamp = Guid.NewGuid().ToString("N");
            user.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            // Mọi cookie cũ chứa SecurityStamp cũ sẽ bị vô hiệu hóa ở middleware.
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            TempData["Success"] = "Đổi mật khẩu thành công. Vui lòng đăng nhập lại.";

            return RedirectToAction("Login", "Auth");
        }

        // ---------- Helper ----------

        private int? GetCurrentUserId()
        {
            var idValue = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            return int.TryParse(idValue, out var userId) ? userId : null;
        }

        private async Task<User?> GetCurrentUserAsync()
        {
            var userId = GetCurrentUserId();

            if (userId is null)
            {
                return null;
            }

            return await _context.Users
                .Include(u => u.Wallet)
                .FirstOrDefaultAsync(u => u.Id == userId.Value);
        }

        private static ProfileViewModel MapToViewModel(User user)
        {
            return new ProfileViewModel
            {
                Username = user.Username,
                Email = user.Email,
                FullName = user.FullName,
                Country = user.Country,
                JoinedAt = user.JoinedAt,
                WalletBalance = Math.Max(user.WalletBalance, user.Wallet?.Balance ?? 0m)
            };
        }
    }
}
