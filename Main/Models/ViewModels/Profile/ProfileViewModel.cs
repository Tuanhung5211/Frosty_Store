using System.ComponentModel.DataAnnotations;

namespace Main.Models.ViewModels.Profile
{
    public class ProfileViewModel
    {
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập email.")]
        [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
        [StringLength(100, ErrorMessage = "Email tối đa 100 ký tự.")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Vui lòng nhập họ tên.")]
        [StringLength(100, ErrorMessage = "Họ tên tối đa 100 ký tự.")]
        [Display(Name = "Họ và tên")]
        public string FullName { get; set; } = string.Empty;

        [StringLength(100, ErrorMessage = "Quốc gia tối đa 100 ký tự.")]
        [Display(Name = "Quốc gia")]
        public string? Country { get; set; }

        public DateTime JoinedAt { get; set; }

        public decimal WalletBalance { get; set; }
    }
}
