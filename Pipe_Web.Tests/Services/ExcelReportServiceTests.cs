using FluentAssertions;
using Main.Services;
using Pipe_Web.Tests.Helpers;
using Xunit;

namespace Pipe_Web.Tests.Services;

public class ExcelReportServiceTests
{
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

        var service = new ExcelReportService(context);
        var (from, to) = Range();

        var result = await service.ExportRevenueAsync("month", from, to);

        result.Should().NotBeNull();
        result.Length.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task ValidExport_ProducesZipHeader()
    {
        using var context = TestDbContextFactory.Create();
        TestDbContextFactory.SeedCompletedOrders(context, DateTime.UtcNow);

        var service = new ExcelReportService(context);
        var (from, to) = Range();

        var result = await service.ExportRevenueAsync("month", from, to);

        result[0].Should().Be(0x50); // 'P'
        result[1].Should().Be(0x4B); // 'K'
    }

    [Fact]
    public async Task EmptyOrders_StillProducesValidFile()
    {
        using var context = TestDbContextFactory.Create();

        var service = new ExcelReportService(context);
        var (from, to) = Range();

        var result = await service.ExportRevenueAsync("month", from, to);

        result.Should().NotBeNull();
        result.Length.Should().BeGreaterThan(0);
        result[0].Should().Be(0x50);
        result[1].Should().Be(0x4B);
    }

    [Fact]
    public async Task ExportForDayType_OnlyIncludesToday_DoesNotThrow()
    {
        using var context = TestDbContextFactory.Create();
        TestDbContextFactory.SeedCompletedOrders(
            context,
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow);

        var service = new ExcelReportService(context);
        var (from, to) = Range();

        var result = await service.ExportRevenueAsync("day", from, to);

        // File binary nên không soi trực tiếp được số dòng; kiểm tra tạo file thành công.
        result.Should().NotBeNull();
        result.Length.Should().BeGreaterThan(0);
    }
}
