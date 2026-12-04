using System.Security.Cryptography;
using Main.Data;
using Main.Models.Entities;
using Main.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Main.Services
{
    /// <summary>
    /// Hoàn tất / hoàn tiền đơn hàng: sinh Game Key, cấp Library, cộng/trừ điểm,
    /// dọn giỏ và hoàn tiền ví. Các thao tác đều idempotent để có thể gọi lại
    /// từ CheckPayment, webhook IPN hoặc Admin mà không nhân đôi dữ liệu.
    /// </summary>
    public interface IOrderFulfillmentService
    {
        Task<bool> CompleteAsync(Order order, string? paymentMethod = null);

        Task EnsureKeysAsync(Order order);

        Task<bool> RefundAsync(Order order);

        Task<bool> CancelPendingAsync(Order order);
    }

    public class OrderFulfillmentService : IOrderFulfillmentService
    {
        private const string KeyAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        private readonly ApplicationDbContext _context;
        private readonly ILibraryService _libraryService;
        private readonly INotificationService _notificationService;
        private readonly ILogger<OrderFulfillmentService> _logger;

        public OrderFulfillmentService(
            ApplicationDbContext context,
            ILibraryService libraryService,
            INotificationService notificationService,
            ILogger<OrderFulfillmentService> logger)
        {
            _context = context;
            _libraryService = libraryService;
            _notificationService = notificationService;
            _logger = logger;
        }

        /// <summary>100 điểm cho mỗi 10.000đ thanh toán Completed.</summary>
        public static int PointsFor(decimal total) => (int)(total / 10000m) * 100;

        public async Task<bool> CompleteAsync(Order order, string? paymentMethod = null)
        {
            await EnsureOrderItemsLoadedAsync(order);

            if (string.Equals(order.Status, OrderStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            var alreadyCompleted = string.Equals(
                order.Status, OrderStatus.Completed.ToString(), StringComparison.OrdinalIgnoreCase);

            if (!alreadyCompleted)
            {
                order.Status = OrderStatus.Completed.ToString();
                order.PaidAt ??= DateTime.UtcNow;
            }

            if (!string.IsNullOrWhiteSpace(paymentMethod))
            {
                order.PaymentMethod = paymentMethod;
            }
            else if (string.IsNullOrWhiteSpace(order.PaymentMethod))
            {
                order.PaymentMethod = order.WalletAmount > 0
                    ? (order.WalletAmount >= order.TotalAmount ? "Wallet" : "Split")
                    : "VietQR";
            }

            // Cộng điểm đúng một lần cho mỗi đơn.
            if (order.RewardPointsAwarded <= 0)
            {
                var points = PointsFor(order.TotalAmount);
                if (points > 0)
                {
                    var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == order.UserId);
                    if (user is not null)
                    {
                        user.RewardPoints += points;
                    }
                }
                order.RewardPointsAwarded = points;
            }

            await _libraryService.GrantOrderAsync(order);
            await EnsureKeysAsync(order);

            // Thanh toán xong => dọn sạch giỏ hàng của user/guest trong CSDL.
            var cartRows = await _context.CartItems
                .Where(c => c.UserId == order.UserId
                            || (order.GuestToken != null && c.GuestToken == order.GuestToken))
                .ToListAsync();
            if (cartRows.Count > 0)
            {
                _context.CartItems.RemoveRange(cartRows);
            }

            await _context.SaveChangesAsync();

            if (!alreadyCompleted && order.UserId > 0)
            {
                await _notificationService.CreateAsync(
                    order.UserId,
                    $"Mua game thành công ({order.OrderCode})",
                    $"Đơn hàng {order.OrderCode} trị giá {order.TotalAmount:N0} ₫ đã thanh toán thành công. Game và Game Key đã được thêm vào Thư viện.",
                    "Order",
                    $"/Order/Receipt/{Uri.EscapeDataString(order.OrderCode)}");
            }

            return !alreadyCompleted;
        }

        public async Task EnsureKeysAsync(Order order)
        {
            await EnsureOrderItemsLoadedAsync(order);
            if (order.OrderItems.Count == 0)
            {
                return;
            }

            if (order.Id <= 0)
            {
                // Đơn chưa được lưu thì chưa thể gắn key theo OrderId.
                return;
            }

            var existingGameIds = await _context.GameKeys
                .Where(k => k.OrderId == order.Id)
                .Select(k => k.GameId)
                .ToListAsync();

            var existing = existingGameIds.ToHashSet();

            foreach (var item in order.OrderItems
                         .GroupBy(orderItem => orderItem.GameId)
                         .Select(group => group.First()))
            {
                if (existing.Contains(item.GameId))
                {
                    continue;
                }

                _context.GameKeys.Add(new GameKey
                {
                    GameId = item.GameId,
                    OrderId = order.Id,
                    Status = "Active",
                    Key = await GenerateUniqueKeyAsync()
                });
                existing.Add(item.GameId);
            }
        }

        public async Task<bool> RefundAsync(Order order)
        {
            await EnsureOrderItemsLoadedAsync(order);

            if (!string.Equals(order.Status, OrderStatus.Completed.ToString(), StringComparison.OrdinalIgnoreCase)
                || order.RefundedAt.HasValue)
            {
                return false;
            }

            // Thu hồi key: giữ lại bản ghi để đối soát, đổi trạng thái Revoked.
            var keys = await _context.GameKeys
                .Where(k => k.OrderId == order.Id)
                .ToListAsync();
            foreach (var key in keys)
            {
                key.Status = "Revoked";
            }

            // Thu hồi quyền sở hữu đã cấp bởi đúng đơn này.
            var libraryItems = await _context.LibraryItems
                .Where(item => item.UserId == order.UserId && item.OrderId == order.Id)
                .ToListAsync();
            if (libraryItems.Count > 0)
            {
                _context.LibraryItems.RemoveRange(libraryItems);
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == order.UserId);
            if (user is not null)
            {
                if (order.RewardPointsAwarded > 0)
                {
                    // Trừ đúng số điểm đã cộng; không để âm nếu user đã tiêu bớt.
                    user.RewardPoints = Math.Max(0, user.RewardPoints - order.RewardPointsAwarded);
                }

                // Hoàn toàn bộ giá trị đơn đã thanh toán (Ví / VietQR / Split) về Ví Frosty khi Admin duyệt hoàn tiền.
                var refundAmount = order.TotalAmount > 0 ? order.TotalAmount : order.WalletAmount;
                if (refundAmount > 0)
                {
                    user.WalletBalance += refundAmount;
                    var wallet = await _context.Wallets.FirstOrDefaultAsync(w => w.UserId == order.UserId);
                    if (wallet is not null)
                    {
                        wallet.Balance = user.WalletBalance;
                    }
                }
            }

            order.Status = OrderStatus.Cancelled.ToString();
            order.RefundedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            _logger.LogInformation(
                "Đã hoàn tiền/thu hồi đơn {OrderCode}: {KeyCount} key, {LibraryCount} library item, ví {WalletAmount}.",
                order.OrderCode, keys.Count, libraryItems.Count, order.WalletAmount);

            return true;
        }

        public async Task<bool> CancelPendingAsync(Order order)
        {
            var isCompleted = string.Equals(
                order.Status, OrderStatus.Completed.ToString(), StringComparison.OrdinalIgnoreCase);
            var isCancelled = string.Equals(
                order.Status, OrderStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase);

            if (isCompleted || isCancelled || order.RefundedAt.HasValue)
            {
                return false;
            }

            // Đơn đã giữ tiền ví (split/wallet) nhưng chưa thanh toán => trả lại ví.
            if (order.WalletAmount > 0)
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == order.UserId);
                if (user is not null)
                {
                    user.WalletBalance += order.WalletAmount;
                    var wallet = await _context.Wallets.FirstOrDefaultAsync(w => w.UserId == order.UserId);
                    if (wallet is not null)
                    {
                        wallet.Balance = user.WalletBalance;
                    }
                }
            }

            order.Status = OrderStatus.Cancelled.ToString();
            order.RefundedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return true;
        }

        private async Task EnsureOrderItemsLoadedAsync(Order order)
        {
            if (!_context.Entry(order).Collection(o => o.OrderItems).IsLoaded)
            {
                await _context.Entry(order).Collection(o => o.OrderItems).LoadAsync();
            }
        }

        private async Task<string> GenerateUniqueKeyAsync()
        {
            for (var attempt = 0; attempt < 10; attempt++)
            {
                var key = BuildKey();
                if (!await _context.GameKeys.AnyAsync(k => k.Key == key))
                {
                    return key;
                }
            }

            return BuildKey() + "-" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        }

        private static string BuildKey()
        {
            Span<char> buffer = stackalloc char[16];
            var bytes = RandomNumberGenerator.GetBytes(buffer.Length);
            for (var i = 0; i < buffer.Length; i++)
            {
                buffer[i] = KeyAlphabet[bytes[i] % KeyAlphabet.Length];
            }

            return $"FS-{new string(buffer[..4])}-{new string(buffer[4..8])}-{new string(buffer[8..12])}-{new string(buffer[12..16])}";
        }
    }
}
