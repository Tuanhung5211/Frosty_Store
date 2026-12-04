using FluentValidation;

namespace Main.Validators
{
    public class TopUpValidator : AbstractValidator<decimal>
    {
        public TopUpValidator()
        {
            RuleFor(x => x)
                .InclusiveBetween(10000, 50000000)
                .WithMessage("Số tiền nạp phải từ 10.000 đến 50.000.000 VNĐ.");
        }
    }
}
