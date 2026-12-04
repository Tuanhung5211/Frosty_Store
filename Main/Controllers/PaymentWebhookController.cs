using System.Text;
using System.Text.Json;
using Main.Data;
using Main.Helpers;
using Main.Models.Enums;
using Main.Models.Payment;
using Main.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Main.Controllers;

/// <summary>
/// IPN nhận thông báo chuyển khoản tự động từ cổng thanh toán (giả lập SePay).
/// Request phải có header X-Frosty-Signature = HMAC-SHA256(rawBody, Payment:WebhookSecret).
/// </summary>
[ApiController]
[Route("api/payment/webhook")]
public class PaymentWebhookController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IOrderFulfillmentService _fulfillmentService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<PaymentWebhookController> _logger;

    public PaymentWebhookController(
        ApplicationDbContext context,
        IOrderFulfillmentService fulfillmentService,
        IConfiguration configuration,
        ILogger<PaymentWebhookController> logger)
    {
        _context = context;
        _fulfillmentService = fulfillmentService;
        _configuration = configuration;
        _logger = logger;
    }

    [HttpPost]
    public async Task<IActionResult> Receive()
    {
        Request.EnableBuffering();
        string rawBody;
        using (var reader = new StreamReader(Request.Body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true))
        {
            rawBody = await reader.ReadToEndAsync();
        }
        Request.Body.Position = 0;

        var secret = _configuration["Payment:WebhookSecret"];
        var signature = Request.Headers["X-Frosty-Signature"].FirstOrDefault()
                        ?? Request.Headers["X-Signature"].FirstOrDefault();

        if (!PaymentWebhookHelper.VerifySignature(rawBody, signature, secret))
        {
            _logger.LogWarning("Webhook thanh toán bị từ chối: chữ ký HMAC không hợp lệ.");
            return Unauthorized(new { success = false, message = "Invalid signature." });
        }

        PaymentWebhookRequest? payload;
        try
        {
            payload = JsonSerializer.Deserialize<PaymentWebhookRequest>(
                rawBody,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        }
        catch (JsonException)
        {
            return BadRequest(new { success = false, message = "Invalid JSON payload." });
        }

        if (payload is null || string.IsNullOrWhiteSpace(payload.OrderCode))
        {
            return BadRequest(new { success = false, message = "Missing orderCode." });
        }

        if (!string.IsNullOrWhiteSpace(payload.Status)
            && !string.Equals(payload.Status, "success", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(payload.Status, "completed", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(payload.Status, "paid", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { success = false, message = "Unsupported payment status." });
        }

        var orderCode = payload.OrderCode.Trim();

        await using var transaction = await _context.Database.BeginTransactionAsync();

        try
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.OrderCode == orderCode);

            if (order is null)
            {
                await transaction.RollbackAsync();
                return NotFound(new { success = false, message = "Order not found." });
            }

            if (string.Equals(order.Status, OrderStatus.Cancelled.ToString(), StringComparison.OrdinalIgnoreCase))
            {
                await transaction.RollbackAsync();
                return Conflict(new { success = false, message = "Order is cancelled." });
            }

            var alreadyCompleted = string.Equals(
                order.Status, OrderStatus.Completed.ToString(), StringComparison.OrdinalIgnoreCase);

            if (!alreadyCompleted)
            {
                // Số tiền QR còn lại phải khớp (đơn có thể đã trừ một phần từ ví).
                var remaining = Math.Max(0, order.TotalAmount - order.WalletAmount);
                if (payload.Amount < remaining)
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new
                    {
                        success = false,
                        message = "Amount does not match the remaining order amount.",
                        expected = remaining,
                        received = payload.Amount
                    });
                }

                if (!string.Equals(order.Status, OrderStatus.PendingPayment.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    await transaction.RollbackAsync();
                    return BadRequest(new { success = false, message = "Order status is not payable." });
                }
            }

            await _fulfillmentService.CompleteAsync(order);

            // Lưu mã giao dịch ngân hàng vào ghi chú để đối soát (chỉ lần xử lý đầu tiên).
            if (!alreadyCompleted && !string.IsNullOrWhiteSpace(payload.TransactionId))
            {
                var note = (string.IsNullOrWhiteSpace(order.Note) ? string.Empty : order.Note + " | ")
                           + "TXN:" + payload.TransactionId.Trim();
                order.Note = note.Length > 500 ? note[..500] : note;
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            var receiptUrl = Url.Action("Receipt", "Order", new { orderCode })
                             ?? $"/Order/Receipt?orderCode={Uri.EscapeDataString(orderCode)}";

            _logger.LogInformation(
                "Webhook xác nhận đơn {OrderCode} ({Amount}), giao dịch {TransactionId}.",
                orderCode, payload.Amount, payload.TransactionId);

            return Ok(new
            {
                success = true,
                orderCode,
                status = OrderStatus.Completed.ToString(),
                alreadyCompleted,
                receiptUrl
            });
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            _logger.LogError(ex, "Xử lý webhook thanh toán đơn {OrderCode} thất bại.", orderCode);
            return StatusCode(500, new { success = false, message = "Webhook processing failed." });
        }
    }
}
