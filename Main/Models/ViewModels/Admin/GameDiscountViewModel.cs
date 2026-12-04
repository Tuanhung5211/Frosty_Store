using System.ComponentModel.DataAnnotations;

namespace Main.Models.ViewModels.Admin;

/// <summary>Form Admin: bật/tắt và hẹn giờ giảm giá cho một game.</summary>
public class GameDiscountViewModel
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    [Display(Name = "Giá gốc (₫)")]
    public decimal Price { get; set; }

    [Display(Name = "Kích hoạt giảm giá")]
    public bool IsOnSale { get; set; }

    [Display(Name = "Phần trăm giảm giá (%)")]
    [Range(0, 100, ErrorMessage = "Phần trăm giảm giá phải từ 0 đến 100.")]
    public int Percent { get; set; }

    [Display(Name = "Thời gian bắt đầu")]
    public DateTime? SaleStartDate { get; set; }

    [Display(Name = "Thời gian kết thúc")]
    public DateTime? SaleEndDate { get; set; }

    public string? PreviewSalePrice { get; set; }
}
