using System.ComponentModel.DataAnnotations;

namespace Main.Models.ViewModels.Admin
{
    public class GameEditViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Tên game")]
        [Required(ErrorMessage = "Tên game không được để trống.")]
        [StringLength(200, ErrorMessage = "Tên game tối đa 200 ký tự.")]
        public string Title { get; set; } = string.Empty;

        [Display(Name = "Giá (₫)")]
        [Range(0, 1_000_000_000, ErrorMessage = "Giá phải lớn hơn hoặc bằng 0.")]
        public decimal Price { get; set; }

        [Display(Name = "Giá khuyến mãi (₫)")]
        [Range(0, 1_000_000_000, ErrorMessage = "Giá khuyến mãi không hợp lệ.")]
        public decimal? SalePrice { get; set; }

        [Display(Name = "Mô tả")]
        [StringLength(2000, ErrorMessage = "Mô tả tối đa 2000 ký tự.")]
        public string? Description { get; set; }

        [Display(Name = "Trạng thái")]
        [Required(ErrorMessage = "Vui lòng chọn trạng thái.")]
        public string Status { get; set; } = "Approved";

        public string? CoverImagePath { get; set; }
    }
}
