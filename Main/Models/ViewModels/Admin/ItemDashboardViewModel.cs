namespace Main.Models.ViewModels.Admin
{
    public class ItemDashboardViewModel
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string GroupBy { get; set; } = "day";
        public string? ItemTypeFilter { get; set; }

        public decimal TotalRevenue { get; set; }
        public decimal WalletRevenue { get; set; }
        public decimal VietQrRevenue { get; set; }
        public int TotalItemsSold { get; set; }
        public int CompletedSalesCount { get; set; }
        public decimal AverageOrderValue { get; set; }

        public int RefundedSalesCount { get; set; }
        public decimal RefundedRevenue { get; set; }

        public int ActiveCatalogItems { get; set; }
        public int GamesWithItems { get; set; }
        public string TopItemType { get; set; } = "—";

        public string ChartLabelsJson { get; set; } = "[]";
        public string ChartRevenueJson { get; set; } = "[]";
        public string ChartUnitsJson { get; set; } = "[]";

        public List<ItemTypeBreakdownDto> TypeBreakdown { get; set; } = new();
        public List<InGameItemSalesRowDto> ItemSalesBreakdown { get; set; } = new();
    }

    public class ItemTypeBreakdownDto
    {
        public string ItemType { get; set; } = string.Empty;
        public int UnitsSold { get; set; }
        public decimal Revenue { get; set; }
        public decimal SharePercent { get; set; }
    }

    public class InGameItemSalesRowDto
    {
        public int ItemId { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public string GameTitle { get; set; } = string.Empty;
        public string ItemType { get; set; } = string.Empty;
        public string Rarity { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int UnitsSold { get; set; }
        public int OrderCount { get; set; }
        public int RefundCount { get; set; }
        public decimal Revenue { get; set; }
        public decimal RevenueSharePercent { get; set; }
    }
}
