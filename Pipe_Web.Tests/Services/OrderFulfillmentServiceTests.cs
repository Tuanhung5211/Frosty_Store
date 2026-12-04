using Main.Models.Entities;
using Main.Models.Enums;
using Main.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Pipe_Web.Tests.Helpers;

namespace Pipe_Web.Tests.Services;

public class OrderFulfillmentServiceTests
{
    private static (OrderFulfillmentService Service, Main.Data.ApplicationDbContext Context) CreateService()
    {
        var context = TestDbContextFactory.Create();
        var service = new OrderFulfillmentService(
            context,
            new LibraryService(context),
            NullLogger<OrderFulfillmentService>.Instance);
        return (service, context);
    }

    private static (Main.Data.ApplicationDbContext Context, Order Order, User User, Game Game) SeedOrder(
        string status = "PendingPayment",
        decimal total = 50_000m,
        decimal walletAmount = 0m)
    {
        var context = TestDbContextFactory.Create();
        var role = new Role { Id = 1, Name = "Player", Description = "Test" };
        var user = new User
        {
            Id = 1,
            Username = "buyer",
            Email = "buyer@example.com",
            FullName = "Buyer",
            PasswordHash = "hash",
            IsActive = true,
            RoleId = role.Id,
            Role = role,
            JoinedAt = DateTime.UtcNow,
            WalletBalance = 100_000m
        };
        var game = new Game
        {
            Id = 1,
            Title = "Frosty Test Game",
            Status = "Approved",
            FrostyKey = "steam-test",
            Price = total,
            IsFrosty = true
        };
        var order = new Order
        {
            Id = 1,
            OrderCode = "FSTEST0001",
            UserId = user.Id,
            User = user,
            TotalAmount = total,
            WalletAmount = walletAmount,
            PaymentMethod = walletAmount > 0 ? "Split" : "VietQR",
            Status = status,
            CreatedAt = DateTime.UtcNow
        };
        order.OrderItems.Add(new OrderItem
        {
            Id = 1,
            OrderId = order.Id,
            Order = order,
            GameId = game.Id,
            Game = game,
            Quantity = 1,
            UnitPrice = total
        });

        context.Roles.Add(role);
        context.Users.Add(user);
        context.Games.Add(game);
        context.Orders.Add(order);
        context.Wallets.Add(new Wallet { Id = 1, UserId = user.Id, User = user, Balance = user.WalletBalance });
        context.CartItems.Add(new CartItem
        {
            Id = 1,
            UserId = user.Id,
            GameId = game.Id,
            Quantity = 1,
            UnitPrice = total,
            AddedAt = DateTime.UtcNow
        });
        context.SaveChanges();

        return (context, order, user, game);
    }

    [Fact]
    public async Task CompleteAsync_GrantsLibraryKeyPointsAndClearsCart_Once()
    {
        var (context, order, user, game) = SeedOrder();
        var service = new OrderFulfillmentService(
            context,
            new LibraryService(context),
            NullLogger<OrderFulfillmentService>.Instance);

        var changed = await service.CompleteAsync(order, "VietQR");
        var again = await service.CompleteAsync(order, "VietQR");

        Assert.True(changed);
        Assert.False(again);
        Assert.Equal(OrderStatus.Completed.ToString(), order.Status);
        Assert.NotNull(order.PaidAt);
        Assert.Equal(500, order.RewardPointsAwarded);
        Assert.Equal(500, user.RewardPoints);

        Assert.Single(context.LibraryItems.Where(item => item.UserId == user.Id && item.GameId == game.Id));
        Assert.Single(context.GameKeys.Where(key => key.OrderId == order.Id));
        Assert.Empty(context.CartItems.Where(item => item.UserId == user.Id));

        // Gọi lại không được nhân đôi key/điểm.
        Assert.Single(context.GameKeys.Where(key => key.OrderId == order.Id));
        Assert.Equal(500, user.RewardPoints);
    }

    [Fact]
    public async Task RefundAsync_RevokesKeyLibraryPointsAndRefundsWallet()
    {
        var (context, order, user, _) = SeedOrder(total: 50_000m, walletAmount: 20_000m);
        var service = new OrderFulfillmentService(
            context,
            new LibraryService(context),
            NullLogger<OrderFulfillmentService>.Instance);

        await service.CompleteAsync(order, "Split");
        var walletBefore = user.WalletBalance;

        var refunded = await service.RefundAsync(order);

        Assert.True(refunded);
        Assert.Equal(OrderStatus.Cancelled.ToString(), order.Status);
        Assert.NotNull(order.RefundedAt);
        Assert.Equal(0, user.RewardPoints);
        Assert.Equal(walletBefore + 20_000m, user.WalletBalance);
        Assert.Empty(context.LibraryItems.Where(item => item.UserId == user.Id));
        Assert.All(
            context.GameKeys.Where(key => key.OrderId == order.Id),
            key => Assert.Equal("Revoked", key.Status));

        // Hoàn tiền lần 2 không làm thay đổi số dư/điểm.
        var walletAfter = user.WalletBalance;
        Assert.False(await service.RefundAsync(order));
        Assert.Equal(walletAfter, user.WalletBalance);
    }

    [Fact]
    public async Task RefundAsync_ClampsPointsAtZero_WhenUserAlreadySpentSome()
    {
        var (context, order, user, _) = SeedOrder();
        var service = new OrderFulfillmentService(
            context,
            new LibraryService(context),
            NullLogger<OrderFulfillmentService>.Instance);

        await service.CompleteAsync(order, "VietQR");
        Assert.Equal(500, user.RewardPoints);

        // Giả lập user đã đổi quà, chỉ còn 100 điểm.
        user.RewardPoints = 100;
        await context.SaveChangesAsync();

        Assert.True(await service.RefundAsync(order));
        Assert.Equal(0, user.RewardPoints);
        Assert.Equal(500, order.RewardPointsAwarded);
    }

    [Fact]
    public async Task CancelPendingAsync_RefundsHeldWalletAmount_Once()
    {
        var (context, order, user, _) = SeedOrder(total: 50_000m, walletAmount: 20_000m);
        var service = new OrderFulfillmentService(
            context,
            new LibraryService(context),
            NullLogger<OrderFulfillmentService>.Instance);

        var before = user.WalletBalance;
        var cancelled = await service.CancelPendingAsync(order);
        var second = await service.CancelPendingAsync(order);

        Assert.True(cancelled);
        Assert.False(second);
        Assert.Equal(OrderStatus.Cancelled.ToString(), order.Status);
        Assert.Equal(before + 20_000m, user.WalletBalance);
    }
}
