namespace Main.Models.ViewModels.Order
{
    public class OrderHistoryItemViewModel
    {
        public int Id { get; set; }

        public string OrderCode { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }

        public decimal TotalAmount { get; set; }

        public string Status { get; set; } = string.Empty;

        public int ItemCount { get; set; }

        public List<OrderHistoryItemDetail> Items { get; set; } = new();
    }

    public class OrderHistoryItemDetail
    {
        public string GameTitle { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }
    }
}
