using FluentValidation;
using Main.Models.ViewModels.Support;

namespace Main.Validators
{
    public class SupportTicketValidator : AbstractValidator<SupportTicketViewModel>
    {
        private static readonly string[] AllowedCategories =
        {
            "PaymentIssue", "AccountIssue", "GameTechnical", "RefundRequest", "Other"
        };

        public SupportTicketValidator()
        {
            RuleFor(x => x.Email)
                .NotEmpty().WithMessage("Vui lòng nhập email.")
                .EmailAddress().WithMessage("Email không hợp lệ.");

            RuleFor(x => x.Subject)
                .NotEmpty().WithMessage("Vui lòng nhập chủ đề.")
                .MinimumLength(5).WithMessage("Chủ đề tối thiểu 5 ký tự.")
                .MaximumLength(200).WithMessage("Chủ đề tối đa 200 ký tự.");

            RuleFor(x => x.Message)
                .NotEmpty().WithMessage("Vui lòng nhập nội dung.")
                .MinimumLength(20).WithMessage("Nội dung tối thiểu 20 ký tự.")
                .MaximumLength(2000).WithMessage("Nội dung tối đa 2000 ký tự.");

            RuleFor(x => x.Category)
                .NotEmpty().WithMessage("Vui lòng chọn danh mục.")
                .Must(category => AllowedCategories.Contains(category))
                .WithMessage("Danh mục không hợp lệ.");

            RuleFor(x => x.OrderCode)
                .MaximumLength(30).WithMessage("Mã đơn tối đa 30 ký tự.");
        }
    }
}
