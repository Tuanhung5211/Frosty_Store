using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Main.Models.Entities
{
    public class InGameItemSale
    {
        public int Id { get; set; }

        public int InGameItemId { get; set; }
        public InGameItem InGameItem { get; set; } = null!;

        public int? UserId { get; set; }
        public User? User { get; set; }

        [Required]
        [MaxLength(50)]
        public string OrderCode { get; set; } = string.Empty;

        public int Quantity { get; set; } = 1;

        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPrice { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        /// <summary>
        /// Wallet | VietQR | Mixed
        /// </summary>
        [Required]
        [MaxLength(30)]
        public string PaymentMethod { get; set; } = "Wallet";

        /// <summary>
        /// Completed | Refunded | Pending
        /// </summary>
        [Required]
        [MaxLength(30)]
        public string Status { get; set; } = "Completed";

        public DateTime SoldAt { get; set; } = DateTime.UtcNow;
    }
}
