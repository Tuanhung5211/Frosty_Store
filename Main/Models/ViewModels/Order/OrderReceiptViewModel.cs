namespace Main.Models.ViewModels.Order
{
    public class OrderReceiptViewModel
    {
        public string OrderCode { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public string PaymentMethod { get; set; } = string.Empty;

        public string PaymentMethodLabel { get; set; } = string.Empty;

        public string CustomerName { get; set; } = string.Empty;

        public string CustomerEmail { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public DateTime? PaidAt { get; set; }

        public DateTime? TermsAcceptedAt { get; set; }

        public DateTime? RefundedAt { get; set; }

        public decimal TotalAmount { get; set; }

        public decimal WalletAmount { get; set; }

        public decimal QrAmount { get; set; }

        public int RewardPoints { get; set; }

        public bool IsCompleted { get; set; }

        public bool IsRefunded { get; set; }

        public List<OrderReceiptItemViewModel> Items { get; set; } = new();
    }

    public class OrderReceiptItemViewModel
    {
        public string GameTitle { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal LineTotal => UnitPrice * Quantity;

        public List<OrderReceiptKeyViewModel> Keys { get; set; } = new();
    }

    public class OrderReceiptKeyViewModel
    {
        public string Key { get; set; } = string.Empty;

        public string Status { get; set; } = string.Empty;

        public bool IsActive => string.Equals(Status, "Active", StringComparison.OrdinalIgnoreCase);
    }
}
