namespace Main.Models.Entities
{
    public class SupportTicket
    {
        public int Id { get; set; }

        public int? UserId { get; set; }

        public string Email { get; set; } = null!;

        public string Subject { get; set; } = null!;

        public string Message { get; set; } = null!;

        /// <summary>Một trong SupportTicketCategory: PaymentIssue, AccountIssue, GameTechnical, RefundRequest, Other.</summary>
        public string Category { get; set; } = "Other";

        /// <summary>Một trong SupportPriority: Low, Medium, High, Urgent.</summary>
        public string Priority { get; set; } = "Medium";

        /// <summary>Một trong SupportTicketStatus: Open, InProgress, WaitingForUser, Resolved, Closed.</summary>
        public string Status { get; set; } = "Open";

        /// <summary>Mã đơn hàng liên quan (nếu có).</summary>
        public string? OrderCode { get; set; }

        /// <summary>Ảnh minh họa sự cố do người dùng tải lên.</summary>
        public string? AttachmentUrl { get; set; }

        public string? AdminNote { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? UpdatedAt { get; set; }

        public DateTime? ResolvedAt { get; set; }

        public User? User { get; set; }

        public ICollection<SupportTicketMessage> Messages { get; set; } = new List<SupportTicketMessage>();
    }
}
