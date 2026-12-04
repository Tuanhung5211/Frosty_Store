namespace Main.Models.Dtos
{
    /// <summary>Một dòng trong bảng xếp hạng game bán chạy (truy vấn bằng Dapper).</summary>
    public class TopChartItemDto
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string? CoverImagePath { get; set; }

        public int TotalSold { get; set; }

        public decimal TotalRevenue { get; set; }

        public decimal Price { get; set; }
    }
}
