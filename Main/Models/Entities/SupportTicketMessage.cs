namespace Main.Models.Entities
{
    /// <summary>Một dòng trao đổi trong ticket hỗ trợ (user hoặc admin).</summary>
    public class SupportTicketMessage
    {
        public int Id { get; set; }

        public int SupportTicketId { get; set; }

        public int? SenderUserId { get; set; }

        /// <summary>true nếu là phản hồi của Support Admin.</summary>
        public bool IsFromAdmin { get; set; }

        public string Content { get; set; } = null!;

        public DateTime CreatedAt { get; set; }

        public SupportTicket SupportTicket { get; set; } = null!;

        public User? SenderUser { get; set; }
    }
}
