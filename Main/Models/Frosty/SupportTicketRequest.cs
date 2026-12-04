using System.ComponentModel.DataAnnotations;

namespace FrostyStore.Models;

public class SupportTicketRequest
{
    [Required(ErrorMessage = "Vui lòng nhập email.")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập tiêu đề.")]
    [StringLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng mô tả vấn đề.")]
    [StringLength(2000)]
    public string Message { get; set; } = string.Empty;

    [Required]
    public string Category { get; set; } = "Refund";
}

public class SupportTicketResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TicketId { get; set; }
}
