using FluentAssertions;
using Main.Helpers;
using Main.Models.Enums;

namespace Pipe_Web.Tests.Helpers;

public class SupportTicketDisplayTests
{
    [Theory]
    [InlineData("Refund", "RefundRequest")]
    [InlineData("Technical", "GameTechnical")]
    [InlineData("Account", "AccountIssue")]
    [InlineData("Payment", "PaymentIssue")]
    [InlineData("paymentissue", "PaymentIssue")]
    [InlineData("unknown", "Other")]
    public void NormalizeCategory_MapsLegacyAndNewValues(string input, string expected)
    {
        SupportTicketDisplay.NormalizeCategory(input).Should().Be(expected);
    }

    [Fact]
    public void Labels_ReturnVietnameseText()
    {
        SupportTicketDisplay.CategoryLabel("RefundRequest").Should().Contain("hoàn tiền");
        SupportTicketDisplay.PriorityLabel("Urgent").Should().Be("Khẩn cấp");
        SupportTicketDisplay.StatusLabel("WaitingForUser").Should().Contain("Chờ phản hồi");
    }

    [Fact]
    public void StatusAndPriorityBadges_AreMapped()
    {
        SupportTicketDisplay.StatusBadgeClass(SupportTicketStatus.Resolved.ToString()).Should().Be("bg-success");
        SupportTicketDisplay.PriorityBadgeClass(SupportPriority.Urgent.ToString()).Should().Contain("bg-danger");
        SupportTicketDisplay.IsClosed(SupportTicketStatus.Closed.ToString()).Should().BeTrue();
        SupportTicketDisplay.IsClosed(SupportTicketStatus.Resolved.ToString()).Should().BeFalse();
    }
}
