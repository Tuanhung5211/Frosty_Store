using Main.Models.Enums;

namespace Main.Helpers
{
    public sealed record SupportOption(string Value, string Label);

    /// <summary>Nhãn hiển thị + badge cho ticket hỗ trợ, hỗ trợ cả dữ liệu cũ.</summary>
    public static class SupportTicketDisplay
    {
        public static readonly IReadOnlyList<SupportOption> Categories = new[]
        {
            new SupportOption(SupportTicketCategory.PaymentIssue.ToString(), "Thanh toán / Chưa nhận key"),
            new SupportOption(SupportTicketCategory.AccountIssue.ToString(), "Tài khoản / Bảo mật"),
            new SupportOption(SupportTicketCategory.GameTechnical.ToString(), "Lỗi game / Cấu hình"),
            new SupportOption(SupportTicketCategory.RefundRequest.ToString(), "Yêu cầu hoàn tiền"),
            new SupportOption(SupportTicketCategory.Other.ToString(), "Khác")
        };

        public static readonly IReadOnlyList<SupportOption> Priorities = new[]
        {
            new SupportOption(SupportPriority.Low.ToString(), "Thấp"),
            new SupportOption(SupportPriority.Medium.ToString(), "Trung bình"),
            new SupportOption(SupportPriority.High.ToString(), "Cao"),
            new SupportOption(SupportPriority.Urgent.ToString(), "Khẩn cấp")
        };

        public static readonly IReadOnlyList<SupportOption> Statuses = new[]
        {
            new SupportOption(SupportTicketStatus.Open.ToString(), "Đang chờ xử lý"),
            new SupportOption(SupportTicketStatus.InProgress.ToString(), "Đang tiếp nhận"),
            new SupportOption(SupportTicketStatus.WaitingForUser.ToString(), "Chờ phản hồi từ khách"),
            new SupportOption(SupportTicketStatus.Resolved.ToString(), "Đã giải quyết"),
            new SupportOption(SupportTicketStatus.Closed.ToString(), "Đã đóng")
        };

        private static readonly Dictionary<string, string> CategoryLabels = new(StringComparer.OrdinalIgnoreCase)
        {
            [SupportTicketCategory.PaymentIssue.ToString()] = "Thanh toán / Chưa nhận key",
            [SupportTicketCategory.AccountIssue.ToString()] = "Tài khoản / Bảo mật",
            [SupportTicketCategory.GameTechnical.ToString()] = "Lỗi game / Cấu hình",
            [SupportTicketCategory.RefundRequest.ToString()] = "Yêu cầu hoàn tiền",
            [SupportTicketCategory.Other.ToString()] = "Khác",
            // Giá trị cũ trước khi chuẩn hoá.
            ["Refund"] = "Yêu cầu hoàn tiền",
            ["Technical"] = "Lỗi game / Cấu hình",
            ["Account"] = "Tài khoản / Bảo mật",
            ["Payment"] = "Thanh toán / Chưa nhận key"
        };

        private static readonly Dictionary<string, string> PriorityLabels = new(StringComparer.OrdinalIgnoreCase)
        {
            [SupportPriority.Low.ToString()] = "Thấp",
            [SupportPriority.Medium.ToString()] = "Trung bình",
            [SupportPriority.High.ToString()] = "Cao",
            [SupportPriority.Urgent.ToString()] = "Khẩn cấp"
        };

        private static readonly Dictionary<string, string> StatusLabels = new(StringComparer.OrdinalIgnoreCase)
        {
            [SupportTicketStatus.Open.ToString()] = "Đang chờ xử lý",
            [SupportTicketStatus.InProgress.ToString()] = "Đang tiếp nhận",
            [SupportTicketStatus.WaitingForUser.ToString()] = "Chờ phản hồi từ khách",
            [SupportTicketStatus.Resolved.ToString()] = "Đã giải quyết",
            [SupportTicketStatus.Closed.ToString()] = "Đã đóng"
        };

        public static string NormalizeCategory(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return SupportTicketCategory.Other.ToString();
            }

            return value.Trim().ToLowerInvariant() switch
            {
                "refund" or "refundrequest" => SupportTicketCategory.RefundRequest.ToString(),
                "technical" or "gametechnical" => SupportTicketCategory.GameTechnical.ToString(),
                "account" or "accountissue" => SupportTicketCategory.AccountIssue.ToString(),
                "payment" or "paymentissue" => SupportTicketCategory.PaymentIssue.ToString(),
                _ => SupportTicketCategory.Other.ToString()
            };
        }

        public static string NormalizePriority(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return SupportPriority.Medium.ToString();
            }

            return value.Trim().ToLowerInvariant() switch
            {
                "low" => SupportPriority.Low.ToString(),
                "high" => SupportPriority.High.ToString(),
                "urgent" => SupportPriority.Urgent.ToString(),
                _ => SupportPriority.Medium.ToString()
            };
        }

        public static string CategoryLabel(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "Khác";
            }

            return CategoryLabels.TryGetValue(value.Trim(), out var label) ? label : value;
        }

        public static string PriorityLabel(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "Trung bình";
            }

            return PriorityLabels.TryGetValue(value.Trim(), out var label) ? label : value;
        }

        public static string StatusLabel(string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return "Đang chờ xử lý";
            }

            return StatusLabels.TryGetValue(value.Trim(), out var label) ? label : value;
        }

        public static string PriorityBadgeClass(string? value) =>
            NormalizePriority(value) switch
            {
                "Low" => "bg-secondary",
                "High" => "bg-warning text-dark",
                "Urgent" => "bg-danger",
                _ => "bg-info text-dark"
            };

        public static string StatusBadgeClass(string? value) =>
            value?.Trim().ToLowerInvariant() switch
            {
                "resolved" => "bg-success",
                "closed" => "bg-secondary",
                "inprogress" => "bg-info text-dark",
                "waitingforuser" => "bg-primary",
                _ => "bg-warning text-dark"
            };

        public static bool IsClosed(string? value) =>
            string.Equals(value, SupportTicketStatus.Closed.ToString(), StringComparison.OrdinalIgnoreCase);
    }
}
