using Main.Data;
using Main.Models.Entities;
using Main.Models.ViewModels.Auth;
using FluentValidation;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Main.Controllers
{
    public class AuthController : Controller
    {
        private const string PlayerRoleName = "Player";
        private const int MaxFailedLoginAttempts = 5;
        private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasher<User> _hasher;
        private readonly IValidator<RegisterViewModel> _registerValidator;

        public AuthController(
            ApplicationDbContext context,
            IPasswordHasher<User> hasher,
            IValidator<RegisterViewModel> registerValidator)
        {
            _context = context;
            _hasher = hasher;
            _registerValidator = registerValidator;
        }

        // ---------- Đăng nhập ----------

        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var user = await _context.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Username == model.Username);

            if (user is null)
            {
                ModelState.AddModelError(string.Empty, "Tên đăng nhập hoặc mật khẩu không đúng.");
                return View(model);
            }

            if (!user.IsActive)
            {
                ModelState.AddModelError(string.Empty, "Tài khoản đã bị khóa.");
                return View(model);
            }

            var now = DateTime.UtcNow;

            if (user.LockoutEnd.HasValue && user.LockoutEnd.Value > now)
            {
                ModelState.AddModelError(string.Empty,
                    $"Tài khoản tạm bị khóa do đăng nhập sai quá nhiều. Vui lòng thử lại sau (mở khóa lúc {user.LockoutEnd.Value.ToLocalTime():HH:mm dd/MM}).");
                return View(model);
            }

            if (user.LockoutEnd.HasValue && user.LockoutEnd.Value <= now)
            {
                // Hết thời gian khóa: reset bộ đếm để user có lại 5 lần thử.
                user.LockoutEnd = null;
                user.FailedLoginCount = 0;
            }

            var verifyResult = _hasher.VerifyHashedPassword(user, user.PasswordHash, model.Password);

            if (verifyResult == PasswordVerificationResult.Failed)
            {
                user.FailedLoginCount++;

                if (user.FailedLoginCount >= MaxFailedLoginAttempts)
                {
                    user.FailedLoginCount = MaxFailedLoginAttempts;
                    user.LockoutEnd = now.Add(LockoutDuration);
                    ModelState.AddModelError(string.Empty,
                        "Bạn đã đăng nhập sai 5 lần. Tài khoản bị khóa trong 15 phút.");
                }
                else
                {
                    ModelState.AddModelError(string.Empty,
                        $"Tên đăng nhập hoặc mật khẩu không đúng. Còn {MaxFailedLoginAttempts - user.FailedLoginCount} lần thử.");
                }

                await _context.SaveChangesAsync();
                return View(model);
            }

            // Đăng nhập thành công: reset bộ đếm thất bại.
            user.FailedLoginCount = 0;
            user.LockoutEnd = null;

            // Hash cũ dùng tham số yếu hơn => hash lại theo cấu hình hiện tại.
            if (verifyResult == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _hasher.HashPassword(user, model.Password);
            }

            await _context.SaveChangesAsync();

            await SignInUserAsync(user, model.RememberMe);

            return RedirectToLocal(returnUrl);
        }

        // ---------- Đăng ký ----------

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // FluentValidation: kiểm tra server-side (username, email, mật khẩu mạnh, ...).
            var validation = await _registerValidator.ValidateAsync(model);

            if (!validation.IsValid)
            {
                foreach (var error in validation.Errors)
                {
                    ModelState.AddModelError(error.PropertyName, error.ErrorMessage);
                }

                return View(model);
            }

            if (await _context.Users.AnyAsync(u => u.Username == model.Username))
            {
                ModelState.AddModelError(nameof(model.Username), "Tên đăng nhập đã tồn tại.");
                return View(model);
            }

            if (await _context.Users.AnyAsync(u => u.Email == model.Email))
            {
                ModelState.AddModelError(nameof(model.Email), "Email đã được sử dụng.");
                return View(model);
            }

            var playerRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == PlayerRoleName);

            if (playerRole is null)
            {
                ModelState.AddModelError(string.Empty, "Hệ thống chưa có role 'Player'. Vui lòng liên hệ quản trị viên.");
                return View(model);
            }

            var user = new User
            {
                Username = model.Username,
                Email = model.Email,
                FullName = model.FullName,
                JoinedAt = DateTime.UtcNow,
                IsActive = true,
                SecurityStamp = Guid.NewGuid().ToString("N"),
                Role = playerRole
            };

            user.PasswordHash = _hasher.HashPassword(user, model.Password);
            user.Wallet = new Wallet { Balance = 0m };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            // Đăng ký xong đăng nhập luôn.
            await SignInUserAsync(user, isPersistent: false);

            return RedirectToAction("Index", "Home");
        }

        // ---------- Đăng xuất ----------

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        // ---------- Không đủ quyền ----------

        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        // ---------- Helper ----------

        private async Task SignInUserAsync(User user, bool isPersistent)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.Username),
                new(ClaimTypes.Role, user.Role.Name),
                new("SecurityStamp", user.SecurityStamp ?? string.Empty)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            var properties = new AuthenticationProperties
            {
                IsPersistent = isPersistent
            };

            if (isPersistent)
            {
                properties.ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30);
            }

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                properties);
        }

        private IActionResult RedirectToLocal(string? returnUrl)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }
    }
}
