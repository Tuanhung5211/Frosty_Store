namespace Main.Models.ViewModels.Admin
{
    public class RefundDashboardViewModel
    {
        public string StatusFilter { get; set; } = "all";
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }

        public int TotalRequests { get; set; }
        public int PendingCount { get; set; }
        public int ApprovedCount { get; set; }
        public int RejectedCount { get; set; }

        public decimal TotalRefundedAmount { get; set; }
        public decimal PendingRefundAmount { get; set; }

        public List<RefundRequestRowViewModel> Items { get; set; } = new();
    }

    public class RefundRequestRowViewModel
    {
        public int TicketId { get; set; }
        public string Subject { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
        public string TicketStatus { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerEmail { get; set; } = string.Empty;
        public DateTime RequestedAt { get; set; }
        public DateTime? ResolvedAt { get; set; }

        public string OrderCode { get; set; } = string.Empty;
        public string OrderStatus { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public decimal OrderAmount { get; set; }
        public decimal WalletAmount { get; set; }
        public string GamesSummary { get; set; } = string.Empty;
    }
}
