namespace Main.Models.Enums
{
    public enum SupportTicketCategory
    {
        PaymentIssue,
        AccountIssue,
        GameTechnical,
        RefundRequest,
        Other
    }

    public enum SupportPriority
    {
        Low,
        Medium,
        High,
        Urgent
    }

    public enum SupportTicketStatus
    {
        Open,
        InProgress,
        WaitingForUser,
        Resolved,
        Closed
    }
}
