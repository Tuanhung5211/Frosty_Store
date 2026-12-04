using Main.Data;
using Main.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Pipe_Web.Tests.Helpers;

public static class TestDbContextFactory
{
    public static ApplicationDbContext Create()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }

    /// <summary>Tạo các đơn Completed kèm User/OrderItem để test report service.</summary>
    public static void SeedCompletedOrders(ApplicationDbContext context, params DateTime[] createdAt)
    {
        var role = new Role { Id = 1, Name = "Player", Description = "Test" };
        context.Roles.Add(role);

        for (var i = 0; i < createdAt.Length; i++)
        {
            var user = new User
            {
                Id = i + 1,
                Username = $"tester{i}",
                Email = $"tester{i}@example.com",
                FullName = $"Tester {i}",
                PasswordHash = "hash",
                RoleId = role.Id,
                Role = role,
                JoinedAt = DateTime.UtcNow
            };

            var order = new Order
            {
                Id = i + 1,
                OrderCode = $"ORD-TEST-{i}",
                UserId = user.Id,
                User = user,
                TotalAmount = 200_000m * (i + 1),
                Status = "Completed",
                CreatedAt = createdAt[i]
            };

            order.OrderItems.Add(new OrderItem
            {
                Id = i + 1,
                OrderId = order.Id,
                GameId = i + 1,
                Quantity = i + 1,
                UnitPrice = 200_000m,
                Order = order
            });

            context.Orders.Add(order);
        }

        context.SaveChanges();
    }
}
