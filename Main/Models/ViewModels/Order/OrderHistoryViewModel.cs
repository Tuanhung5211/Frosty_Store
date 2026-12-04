namespace Main.Models.ViewModels.Order
{
    public class OrderHistoryViewModel
    {
        public List<OrderHistoryItemViewModel> Orders { get; set; } = new();

        public decimal TotalSpent { get; set; }

        public int TotalOrders { get; set; }
    }
}
