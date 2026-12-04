using Main.Data;
using Main.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Main.Services
{
    public interface ILibraryService
    {
        /// <summary>
        /// Cấp quyền sở hữu các game trong đơn hàng cho người mua.
        /// Idempotent: mỗi cặp (UserId, GameId) chỉ có tối đa một bản ghi.
        /// </summary>
        Task GrantOrderAsync(Order order);

        Task<bool> OwnsAsync(int userId, int gameId);

        Task<HashSet<int>> GetOwnedGameIdsAsync(int userId, IReadOnlyCollection<int>? gameIds = null);
    }

    public class LibraryService : ILibraryService
    {
        private readonly ApplicationDbContext _context;

        public LibraryService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task GrantOrderAsync(Order order)
        {
            if (order is null || order.UserId <= 0 || order.OrderItems.Count == 0)
            {
                return;
            }

            var gameIds = order.OrderItems
                .Select(item => item.GameId)
                .Distinct()
                .ToList();

            var ownedIds = await _context.LibraryItems
                .Where(item => item.UserId == order.UserId && gameIds.Contains(item.GameId))
                .Select(item => item.GameId)
                .ToListAsync();

            var owned = ownedIds.ToHashSet();
            var acquiredAt = order.PaidAt ?? DateTime.UtcNow;

            foreach (var item in order.OrderItems
                         .GroupBy(orderItem => orderItem.GameId)
                         .Select(group => group.First()))
            {
                if (owned.Contains(item.GameId))
                {
                    continue;
                }

                _context.LibraryItems.Add(new LibraryItem
                {
                    UserId = order.UserId,
                    GameId = item.GameId,
                    OrderId = order.Id > 0 ? order.Id : null,
                    PurchasePrice = item.UnitPrice,
                    AcquiredAt = acquiredAt
                });

                owned.Add(item.GameId);
            }
        }

        public Task<bool> OwnsAsync(int userId, int gameId) =>
            _context.LibraryItems.AnyAsync(item => item.UserId == userId && item.GameId == gameId);

        /// <summary>Lấy nhanh danh sách game đã sở hữu, có thể giới hạn theo tập game cụ thể.</summary>
        public async Task<HashSet<int>> GetOwnedGameIdsAsync(
            int userId,
            IReadOnlyCollection<int>? gameIds = null)
        {
            var query = _context.LibraryItems
                .AsNoTracking()
                .Where(item => item.UserId == userId);

            if (gameIds is { Count: > 0 })
            {
                query = query.Where(item => gameIds.Contains(item.GameId));
            }

            return (await query.Select(item => item.GameId).ToListAsync()).ToHashSet();
        }
    }
}
