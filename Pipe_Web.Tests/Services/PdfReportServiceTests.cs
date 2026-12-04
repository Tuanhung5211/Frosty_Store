using FluentAssertions;
using Main.Services;
using Pipe_Web.Tests.Helpers;
using QuestPDF.Infrastructure;
using Xunit;

namespace Pipe_Web.Tests.Services;

public class PdfReportServiceTests
{
    static PdfReportServiceTests()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    private static (DateTime From, DateTime To) Range() =>
        (DateTime.UtcNow.AddDays(-30), DateTime.UtcNow.AddDays(1));

    [Fact]
    public async Task ValidExport_ReturnsNonEmptyByteArray()
    {
        using var context = TestDbContextFactory.Create();
        TestDbContextFactory.SeedCompletedOrders(
            context,
            DateTime.UtcNow.AddDays(-2),
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow);

        var service = new PdfReportService(context);
        var (from, to) = Range();

        var result = await service.ExportRevenueAsync("month", from, to);

        result.Should().NotBeNull();
        result.Length.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task ValidExport_ProducesPdfHeader()
    {
        using var context = TestDbContextFactory.Create();
        TestDbContextFactory.SeedCompletedOrders(context, DateTime.UtcNow);

        var service = new PdfReportService(context);
        var (from, to) = Range();

        var result = await service.ExportRevenueAsync("month", from, to);

        result[0].Should().Be(0x25); // '%'
        result[1].Should().Be(0x50); // 'P'
        result[2].Should().Be(0x44); // 'D'
        result[3].Should().Be(0x46); // 'F'
    }

    [Fact]
    public async Task EmptyOrders_StillProducesValidPdf()
    {
        using var context = TestDbContextFactory.Create();

        var service = new PdfReportService(context);
        var (from, to) = Range();

        var result = await service.ExportRevenueAsync("month", from, to);

        result.Should().NotBeNull();
        result.Length.Should().BeGreaterThan(0);
        result[0].Should().Be(0x25);
        result[1].Should().Be(0x50);
        result[2].Should().Be(0x44);
        result[3].Should().Be(0x46);
    }
}
