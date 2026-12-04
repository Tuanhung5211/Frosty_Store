using FluentAssertions;
using Main.Services;
using Xunit;

namespace Pipe_Web.Tests.Services;

public class ImageValidatorTests
{
    private readonly ImageValidator _validator = new();

    [Fact]
    public void ValidJpeg_ReturnsTrue()
    {
        var bytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01 };
        using var stream = new MemoryStream(bytes);

        _validator.IsValidImage(stream, "test.jpg").Should().BeTrue();
    }

    [Fact]
    public void ValidPng_ReturnsTrue()
    {
        var bytes = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D };
        using var stream = new MemoryStream(bytes);

        _validator.IsValidImage(stream, "test.png").Should().BeTrue();
    }

    [Fact]
    public void ValidWebp_ReturnsTrue()
    {
        var bytes = new byte[] { 0x52, 0x49, 0x46, 0x46, 0x00, 0x00, 0x00, 0x00, 0x57, 0x45, 0x42, 0x50 };
        using var stream = new MemoryStream(bytes);

        _validator.IsValidImage(stream, "test.webp").Should().BeTrue();
    }

    [Fact]
    public void FakeJpeg_WithTextContent_ReturnsFalse()
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes("This is not an image at all");
        using var stream = new MemoryStream(bytes);

        _validator.IsValidImage(stream, "fake.jpg").Should().BeFalse();
    }

    [Fact]
    public void ExeRenamedToPng_ReturnsFalse()
    {
        var bytes = new byte[] { 0x4D, 0x5A, 0x90, 0x00, 0x03, 0x00, 0x00, 0x00, 0x04, 0x00, 0x00, 0x00 };
        using var stream = new MemoryStream(bytes);

        _validator.IsValidImage(stream, "malware.png").Should().BeFalse();
    }

    [Fact]
    public void UnsupportedExtension_ReturnsFalse()
    {
        var bytes = new byte[20];
        using var stream = new MemoryStream(bytes);

        _validator.IsValidImage(stream, "test.gif").Should().BeFalse();
    }

    [Fact]
    public void EmptyFile_ReturnsFalse()
    {
        using var stream = new MemoryStream();

        _validator.IsValidImage(stream, "empty.jpg").Should().BeFalse();
    }

    [Fact]
    public void FileTooSmall_ReturnsFalse()
    {
        var bytes = new byte[] { 0xFF, 0xD8, 0xFF };
        using var stream = new MemoryStream(bytes);

        _validator.IsValidImage(stream, "tiny.jpg").Should().BeFalse();
    }

    [Fact]
    public void StreamPositionResetsAfterValidation()
    {
        var bytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01 };
        using var stream = new MemoryStream(bytes);

        _validator.IsValidImage(stream, "test.jpg");

        stream.Position.Should().Be(0);
    }

    [Fact]
    public void UppercaseExtension_ReturnsTrue()
    {
        var bytes = new byte[] { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46, 0x00, 0x01 };
        using var stream = new MemoryStream(bytes);

        _validator.IsValidImage(stream, "test.JPG").Should().BeTrue();
    }
}
