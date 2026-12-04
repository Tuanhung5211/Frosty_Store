using Dapper;
using Main.Models.Dtos;
using Microsoft.Data.SqlClient;

namespace Main.Data.Dapper
{
    /// <summary>
    /// Truy vấn bảng xếp hạng bằng Dapper + SQL thuần (không dùng EF Core)
    /// để đúng yêu cầu môn học và tối ưu tốc độ.
    /// </summary>
    public class TopChartRepository
    {
        private const string TopSellingSql = """
            SELECT TOP (@Top)
                g.Id,
                g.Title,
                g.CoverImagePath,
                SUM(oi.Quantity)                AS TotalSold,
                SUM(oi.Quantity * oi.UnitPrice) AS TotalRevenue,
                g.Price
            FROM OrderItems AS oi
            INNER JOIN Orders AS o ON o.Id = oi.OrderId
            INNER JOIN Games  AS g ON g.Id = oi.GameId
            WHERE o.Status = 'Completed'
            GROUP BY g.Id, g.Title, g.CoverImagePath, g.Price
            ORDER BY SUM(oi.Quantity) DESC,
                     SUM(oi.Quantity * oi.UnitPrice) DESC,
                     g.Id
            """;

        private readonly string _connectionString;

        public TopChartRepository(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException(
                    "Không tìm thấy connection string 'DefaultConnection' trong cấu hình.");
        }

        public List<TopChartItemDto> GetTopSellingGames(int top = 20)
        {
            if (top <= 0)
            {
                top = 20;
            }

            using var connection = new SqlConnection(_connectionString);

            return connection.Query<TopChartItemDto>(TopSellingSql, new { Top = top }).AsList();
        }
    }
}
