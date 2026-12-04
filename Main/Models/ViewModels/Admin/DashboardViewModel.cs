namespace Main.Models.ViewModels.Admin
{
    public class DashboardViewModel
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string GroupBy { get; set; } = "day";

        public decimal TotalRevenue { get; set; }
        public decimal WalletRevenue { get; set; }
        public decimal VietQrRevenue { get; set; }
        public decimal CancelledRevenue { get; set; }
        public decimal RefundedRevenue { get; set; }
        public decimal AverageOrderValue { get; set; }
        public int TotalUnitsSold { get; set; }

        public int TotalOrders { get; set; }
        public int TotalUsers { get; set; }

        public int CompletedOrders { get; set; }
        public int PendingOrders { get; set; }
        public int CancelledOrders { get; set; }
        public int RefundedOrders { get; set; }
        public int PendingRefundRequests { get; set; }

        /// <summary>Số game đang phát hành (Approved, chưa xóa).</summary>
        public int PublishedGames { get; set; }

        /// <summary>Số game đang có sale hiệu lực hoặc đã bật cờ sale.</summary>
        public int GamesOnSale { get; set; }

        /// <summary>Top 5 game bán chạy nhất (tính trên OrderItems của đơn Completed).</summary>
        public List<TopGameViewModel> TopGames { get; set; } = new();

        /// <summary>Doanh số & chỉ số chi tiết của từng sản phẩm.</summary>
        public List<ProductSalesRowViewModel> ProductSales { get; set; } = new();

        /// <summary>JSON { labels, data, units } để khởi tạo biểu đồ Chart.js.</summary>
        public string RevenueChartData { get; set; } = "{\"labels\":[],\"data\":[],\"units\":[]}";
    }

    public class TopGameViewModel
    {
        public string GameTitle { get; set; } = string.Empty;
        public int UnitsSold { get; set; }
        public decimal Revenue { get; set; }
    }

    public class ProductSalesRowViewModel
    {
        public int GameId { get; set; }
        public string GameTitle { get; set; } = string.Empty;
        public decimal ListPrice { get; set; }
        public decimal CurrentPrice { get; set; }
        public bool IsOnSale { get; set; }

        public int OrderCount { get; set; }
        public int UnitsSold { get; set; }
        public decimal AverageUnitPrice { get; set; }
        public decimal Revenue { get; set; }
        public double RevenueSharePercent { get; set; }

        public int ActiveKeys { get; set; }
        public int RevokedKeys { get; set; }
        public int RefundCount { get; set; }
        public int WishlistCount { get; set; }
        public int ReviewCount { get; set; }
        public double AverageRating { get; set; }
    }

    public class RevenueChartData
    {
        public List<string> Labels { get; set; } = new();
        public List<decimal> Data { get; set; } = new();
        public List<int> Units { get; set; } = new();
    }
}
