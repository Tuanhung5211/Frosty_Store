using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace Main.Models.ViewModels.Support
{
    public class SupportTicketViewModel
    {
        [Required(ErrorMessage = "Vui lòng nhập email.")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
        [StringLength(100, ErrorMessage = "Email tối đa 100 ký tự.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập chủ đề.")]
        [StringLength(200, MinimumLength = 5, ErrorMessage = "Chủ đề từ 5 đến 200 ký tự.")]
        [Display(Name = "Chủ đề")]
        public string Subject { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập nội dung.")]
        [StringLength(2000, MinimumLength = 20, ErrorMessage = "Nội dung từ 20 đến 2000 ký tự.")]
        [Display(Name = "Nội dung")]
        public string Message { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng chọn danh mục.")]
        [Display(Name = "Danh mục")]
        public string Category { get; set; } = "Other";

        [StringLength(30, ErrorMessage = "Mã đơn tối đa 30 ký tự.")]
        [Display(Name = "Mã đơn hàng liên quan")]
        public string? OrderCode { get; set; }

        [Display(Name = "Ảnh đính kèm")]
        public IFormFile? Attachment { get; set; }

        public List<Main.Models.Entities.SupportTicket> MyTickets { get; set; } = new();

        public List<string> MyOrderCodes { get; set; } = new();
    }
}
