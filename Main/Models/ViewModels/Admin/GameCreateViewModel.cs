using System.ComponentModel.DataAnnotations;

namespace Main.Models.ViewModels.Admin
{
    public class GameCreateViewModel
    {
        [Display(Name = "Tên game")]
        [Required(ErrorMessage = "Tên game không được để trống.")]
        [StringLength(200, ErrorMessage = "Tên game tối đa 200 ký tự.")]
        public string Title { get; set; } = string.Empty;

        [Display(Name = "Giá (₫)")]
        [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "Giá không hợp lệ.")]
        public decimal Price { get; set; }

        [Display(Name = "Giá khuyến mãi (₫)")]
        [Range(typeof(decimal), "0", "79228162514264337593543950335", ErrorMessage = "Giá khuyến mãi không hợp lệ.")]
        public decimal? SalePrice { get; set; }

        [Display(Name = "Mô tả")]
        [StringLength(2000, ErrorMessage = "Mô tả tối đa 2000 ký tự.")]
        public string? Description { get; set; }

        [Display(Name = "Trạng thái")]
        [Required(ErrorMessage = "Vui lòng chọn trạng thái.")]
        public string Status { get; set; } = "Approved";

        [Display(Name = "Ảnh bìa")]
        public IFormFile? CoverImage { get; set; }

        public string? CoverImageUrl { get; set; }
        public string? Developer { get; set; }
        public string? PublisherName { get; set; }
        public string? ReleaseDate { get; set; }
        public string? TrailerUrl { get; set; }
        public string? ScreenshotsJson { get; set; }
        public string? CapsuleTagsJson { get; set; }
        public string? SystemRequirementsJson { get; set; }
        public string? AboutThisGameHtml { get; set; }

        [Display(Name = "Thể loại")]
        public List<int> SelectedGenreIds { get; set; } = new();

        public List<Main.Models.Entities.Genre> AllGenres { get; set; } = new();
    }
}
