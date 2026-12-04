using Main.Models.Entities;

namespace Main.Models.ViewModels.Support
{
    public class SupportTicketDetailsViewModel
    {
        public SupportTicket Ticket { get; set; } = null!;

        public List<SupportTicketMessage> Messages { get; set; } = new();

        public string? NewMessage { get; set; }

        public bool CanReply => !Main.Helpers.SupportTicketDisplay.IsClosed(Ticket.Status);

        public bool CanConfirmResolved => CanReply;
    }

    public class SupportTicketAdminDetailViewModel
    {
        public SupportTicket Ticket { get; set; } = null!;

        public List<SupportTicketMessage> Messages { get; set; } = new();

        public Main.Models.Entities.Order? RelatedOrder { get; set; }

        public bool CanRefund =>
            RelatedOrder is not null
            && string.Equals(Ticket.Category, "RefundRequest", StringComparison.OrdinalIgnoreCase)
            && (string.Equals(RelatedOrder.Status, "Completed", StringComparison.OrdinalIgnoreCase)
                || string.Equals(RelatedOrder.Status, "PendingPayment", StringComparison.OrdinalIgnoreCase));
    }
}
