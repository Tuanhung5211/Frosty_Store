using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Main.Models.Entities
{
    public class InGameItem
    {
        public int Id { get; set; }

        public int GameId { get; set; }
        public Game Game { get; set; } = null!;

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        /// <summary>
        /// Phân loại: Skin, DLC, BattlePass, Currency, Cosmetic, Bundle
        /// </summary>
        [Required]
        [MaxLength(50)]
        public string ItemType { get; set; } = "Cosmetic";

        /// <summary>
        /// Độ hiếm: Common, Rare, Epic, Legendary, Immortal
        /// </summary>
        [MaxLength(50)]
        public string Rarity { get; set; } = "Rare";

        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<InGameItemSale> Sales { get; set; } = new List<InGameItemSale>();
    }
}
