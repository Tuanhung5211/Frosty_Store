using FluentAssertions;
using Main.Models.ViewModels.Support;
using Main.Validators;
using Xunit;

namespace Pipe_Web.Tests.Validators;

public class SupportTicketValidatorTests
{
    private readonly SupportTicketValidator _validator = new();

    private static SupportTicketViewModel ValidModel() => new()
    {
        Email = "test@example.com",
        Subject = "Không đăng nhập được",
        Message = "Tôi đã thử đăng nhập nhiều lần nhưng không được, xin hỗ trợ.",
        Category = "AccountIssue"
    };

    [Theory]
    [InlineData("PaymentIssue")]
    [InlineData("AccountIssue")]
    [InlineData("GameTechnical")]
    [InlineData("RefundRequest")]
    [InlineData("Other")]
    public void NewCategories_PassValidation(string category)
    {
        var model = ValidModel();
        model.Category = category;

        _validator.Validate(model).IsValid.Should().BeTrue();
    }

    [Fact]
    public void ValidModel_PassesValidation()
    {
        var result = _validator.Validate(ValidModel());

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void EmptyEmail_Fails()
    {
        var model = ValidModel();
        model.Email = "";

        _validator.Validate(model).IsValid.Should().BeFalse();
    }

    [Fact]
    public void InvalidEmail_Fails()
    {
        var model = ValidModel();
        model.Email = "not-an-email";

        _validator.Validate(model).IsValid.Should().BeFalse();
    }

    [Fact]
    public void SubjectTooShort_Fails()
    {
        var model = ValidModel();
        model.Subject = "Hi";

        _validator.Validate(model).IsValid.Should().BeFalse();
    }

    [Fact]
    public void SubjectTooLong_Fails()
    {
        var model = ValidModel();
        model.Subject = new string('a', 201);

        _validator.Validate(model).IsValid.Should().BeFalse();
    }

    [Fact]
    public void MessageTooShort_Fails()
    {
        var model = ValidModel();
        model.Message = "Ngắn quá";

        _validator.Validate(model).IsValid.Should().BeFalse();
    }

    [Fact]
    public void MessageTooLong_Fails()
    {
        var model = ValidModel();
        model.Message = new string('a', 2001);

        _validator.Validate(model).IsValid.Should().BeFalse();
    }

    [Fact]
    public void InvalidCategory_Fails()
    {
        var model = ValidModel();
        model.Category = "Hacked";

        _validator.Validate(model).IsValid.Should().BeFalse();
    }
}
