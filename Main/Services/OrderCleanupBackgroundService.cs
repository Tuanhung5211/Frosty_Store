using Main.Data;
using Main.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Main.Services;

/// <summary>
/// Hủy các đơn PendingPayment quá 15 phút. Chạy mỗi 1 phút, dùng scope riêng
/// để không giữ DbContext scoped của request.
/// </summary>
public class OrderCleanupBackgroundService : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan OrderTtl = TimeSpan.FromMinutes(15);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OrderCleanupBackgroundService> _logger;

    public OrderCleanupBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<OrderCleanupBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupExpiredOrdersAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi dọn đơn hàng quá hạn.");
            }

            try
            {
                await timer.WaitForNextTickAsync(stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task CleanupExpiredOrdersAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var fulfillment = scope.ServiceProvider.GetRequiredService<IOrderFulfillmentService>();

        var cutoff = DateTime.UtcNow - OrderTtl;
        var expired = await db.Orders
            .Where(o => o.Status == OrderStatus.PendingPayment.ToString() && o.CreatedAt < cutoff)
            .ToListAsync(cancellationToken);

        if (expired.Count == 0)
            return;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var refundedCount = 0;

        foreach (var order in expired)
        {
            if (order.WalletAmount > 0)
            {
                refundedCount++;
            }
            await fulfillment.CancelPendingAsync(order);
        }

        await transaction.CommitAsync(cancellationToken);
        _logger.LogInformation(
            "Đã hủy {Count} đơn PendingPayment quá 15 phút (hoàn ví {Refunded} đơn).",
            expired.Count, refundedCount);
    }
}
