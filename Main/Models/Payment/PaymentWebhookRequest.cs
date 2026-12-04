namespace Main.Models.Payment;

/// <summary>Payload IPN giả lập từ cổng thanh toán / SePay.</summary>
public class PaymentWebhookRequest
{
    public string OrderCode { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public string? TransactionId { get; set; }

    public string? Status { get; set; }
}
