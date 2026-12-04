using Dapper;
using Main.Data;
using Main.Models.Dtos;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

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
        private readonly ApplicationDbContext _context;

        public TopChartRepository(IConfiguration configuration, ApplicationDbContext context)
        {
            _context = context;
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

            if (_context.Database.IsSqlite())
            {
                return _context.OrderItems
                    .AsNoTracking()
                    .Where(item => item.Order.Status == "Completed")
                    .GroupBy(item => new { item.GameId, item.Game.Title, item.Game.CoverImagePath, item.Game.Price })
                    .Select(group => new TopChartItemDto
                    {
                        Id = group.Key.GameId,
                        Title = group.Key.Title,
                        CoverImagePath = group.Key.CoverImagePath,
                        TotalSold = group.Sum(item => item.Quantity),
                        TotalRevenue = group.Sum(item => item.Quantity * item.UnitPrice),
                        Price = group.Key.Price
                    })
                    .OrderByDescending(item => item.TotalSold)
                    .ThenByDescending(item => item.TotalRevenue)
                    .ThenBy(item => item.Id)
                    .Take(top)
                    .ToList();
            }

            using var connection = new SqlConnection(_connectionString);

            return connection.Query<TopChartItemDto>(TopSellingSql, new { Top = top }).AsList();
        }
    }
}
