using Main.Models.Entities;

namespace FrostyStore.Models;

public class FrostyProfileViewModel
{
    public string Username { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public DateTime JoinedAt { get; set; }
    public decimal WalletBalance { get; set; }
    public bool IsGuest { get; set; }

    public List<FrostyOrderSummary> Orders { get; set; } = new();

    public int TotalOrders => Orders.Count;
    public int CompletedOrders => Orders.Count(o => o.Status == "Completed");
    public int PendingOrders => Orders.Count(o => o.Status == "PendingPayment");
    public decimal TotalSpent => Orders.Where(o => o.Status == "Completed").Sum(o => o.TotalAmount);
    public int GamesOwned => Orders.SelectMany(o => o.GameTitles).Distinct().Count();
}

public class FrostyOrderSummary
{
    public string OrderCode { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<string> GameTitles { get; set; } = new();
    public int ItemCount => GameTitles.Count;
}
