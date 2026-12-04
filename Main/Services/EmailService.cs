using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using System.Net;

namespace Main.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IConfiguration configuration, ILogger<EmailService> logger)
        {
            _configuration = configuration;
            _logger = logger;
        }

        public async Task SendOrderConfirmationAsync(
            string toEmail,
            string orderCode,
            decimal totalAmount,
            string customerName)
        {
            var smtp = _configuration.GetSection("Smtp");

            var enabled = smtp.GetValue<bool>("Enabled");
            var host = smtp["Host"];
            var userName = smtp["UserName"];
            var password = smtp["Password"];
            var fromEmail = smtp["FromEmail"];

            if (!enabled
                || string.IsNullOrWhiteSpace(host)
                || string.IsNullOrWhiteSpace(userName)
                || string.IsNullOrWhiteSpace(password)
                || string.IsNullOrWhiteSpace(fromEmail))
            {
                // Chưa cấu hình SMTP => bỏ qua, không làm chết luồng đặt hàng.
                _logger.LogWarning(
                    "SMTP chưa được cấu hình đầy đủ. Bỏ qua gửi email xác nhận cho đơn {OrderCode} ({Email}).",
                    orderCode,
                    toEmail);
                return;
            }

            var port = smtp.GetValue("Port", 587);
            var fromName = smtp["FromName"] ?? "FROSTY STORE";
            var useStartTls = smtp.GetValue("UseStartTls", true);

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(fromName, fromEmail));
            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = $"[FROSTY STORE] Xác nhận đơn hàng {orderCode}";

            var body = new BodyBuilder
            {
                HtmlBody = BuildHtmlBody(orderCode, totalAmount, customerName)
            };

            message.Body = body.ToMessageBody();

            using var client = new SmtpClient();

            await client.ConnectAsync(
                host,
                port,
                useStartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto);

            await client.AuthenticateAsync(userName, password);
            await client.SendAsync(message);
            await client.DisconnectAsync(quit: true);

            _logger.LogInformation("Đã gửi email xác nhận đơn {OrderCode} tới {Email}.", orderCode, toEmail);
        }

        private static string BuildHtmlBody(string orderCode, decimal totalAmount, string customerName)
        {
            var amountText = totalAmount.ToString("N0");
            var safeName = WebUtility.HtmlEncode(customerName);

            return $"""
                <div style="font-family:Segoe UI,Arial,sans-serif;background:#1b2838;padding:24px;color:#c7d5e0;">
                  <div style="max-width:560px;margin:0 auto;background:#16202d;border:1px solid #24384c;border-radius:6px;padding:24px;">
                    <h2 style="color:#66c0f4;margin-top:0;">FROSTY STORE</h2>
                    <p>Xin chào <strong>{safeName}</strong>,</p>
                    <p>Cảm ơn bạn đã đặt hàng. Đơn hàng của bạn đã được ghi nhận.</p>
                    <table style="width:100%;border-collapse:collapse;margin:16px 0;">
                      <tr>
                        <td style="padding:8px 0;color:#8ba6b8;">Mã đơn hàng</td>
                        <td style="padding:8px 0;text-align:right;color:#ffffff;"><strong>{orderCode}</strong></td>
                      </tr>
                      <tr>
                        <td style="padding:8px 0;color:#8ba6b8;">Tổng tiền</td>
                        <td style="padding:8px 0;text-align:right;color:#66c0f4;"><strong>{amountText} ₫</strong></td>
                      </tr>
                      <tr>
                        <td style="padding:8px 0;color:#8ba6b8;">Trạng thái</td>
                        <td style="padding:8px 0;text-align:right;color:#ffffff;">Chờ thanh toán</td>
                      </tr>
                    </table>
                    <p>Vui lòng quét mã QR trên trang xác nhận để hoàn tất thanh toán.
                       Đơn hàng sẽ được xử lý sau khi chúng tôi nhận được tiền.</p>
                    <p style="color:#8ba6b8;font-size:12px;margin-bottom:0;">
                      Email tự động, vui lòng không trả lời.
                    </p>
                  </div>
                </div>
                """;
        }
    }
}
