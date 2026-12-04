namespace Main.Services
{
    public interface IEmailService
    {
        Task SendOrderConfirmationAsync(
            string toEmail,
            string orderCode,
            decimal totalAmount,
            string customerName);
    }
}
