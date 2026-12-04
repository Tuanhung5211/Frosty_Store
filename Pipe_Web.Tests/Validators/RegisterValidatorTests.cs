using FluentAssertions;
using Main.Models.ViewModels.Auth;
using Main.Validators;
using Xunit;

namespace Pipe_Web.Tests.Validators;

public class RegisterValidatorTests
{
    private readonly RegisterRequestValidator _validator = new();

    private static RegisterViewModel ValidModel() => new()
    {
        Username = "player_test",
        Email = "test@example.com",
        FullName = "Người chơi test",
        Password = "abc123",
        ConfirmPassword = "abc123"
    };

    [Fact]
    public void ValidModel_PassesValidation()
    {
        _validator.Validate(ValidModel()).IsValid.Should().BeTrue();
    }

    [Fact]
    public void EmptyUsername_Fails()
    {
        var model = ValidModel();
        model.Username = "";

        _validator.Validate(model).IsValid.Should().BeFalse();
    }

    [Fact]
    public void ShortPassword_Fails()
    {
        var model = ValidModel();
        model.Password = "abc";
        model.ConfirmPassword = "abc";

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
    public void PasswordMismatch_Fails()
    {
        var model = ValidModel();
        model.ConfirmPassword = "different123";

        _validator.Validate(model).IsValid.Should().BeFalse();
    }

    [Fact]
    public void UsernameWithSpecialCharacter_Fails()
    {
        var model = ValidModel();
        model.Username = "bad user!";

        _validator.Validate(model).IsValid.Should().BeFalse();
    }
}
