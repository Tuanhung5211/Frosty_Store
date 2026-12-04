using FluentValidation;
using Main.Models.ViewModels.Auth;

namespace Main.Validators
{
    public class RegisterRequestValidator : AbstractValidator<RegisterViewModel>
    {
        public RegisterRequestValidator()
        {
            RuleFor(x => x.Username)
                .NotEmpty().WithMessage("Vui lòng nhập tên đăng nhập.")
                .MinimumLength(3).WithMessage("Tên đăng nhập phải từ 3 ký tự.")
                .MaximumLength(50).WithMessage("Tên đăng nhập tối đa 50 ký tự.")
                .Matches(@"^[a-zA-Z0-9_]+$")
                .WithMessage("Tên đăng nhập chỉ được chứa chữ, số và gạch dưới.");

            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Vui lòng nhập email.")
                .EmailAddress().WithMessage("Email không hợp lệ.");

            RuleFor(x => x.Password)
                .NotEmpty().WithMessage("Vui lòng nhập mật khẩu.")
                .MinimumLength(6).WithMessage("Mật khẩu phải từ 6 ký tự.")
                .Must(password => password.Any(char.IsLetter) && password.Any(char.IsDigit))
                .WithMessage("Mật khẩu phải có ít nhất 1 chữ và 1 số.");

            RuleFor(x => x.ConfirmPassword)
                .NotEmpty().WithMessage("Vui lòng nhập lại mật khẩu.")
                .Equal(x => x.Password).WithMessage("Mật khẩu nhập lại không khớp.");

            RuleFor(x => x.FullName)
                .NotEmpty().WithMessage("Vui lòng nhập họ tên.")
                .MaximumLength(100).WithMessage("Họ tên tối đa 100 ký tự.");
        }
    }
}
