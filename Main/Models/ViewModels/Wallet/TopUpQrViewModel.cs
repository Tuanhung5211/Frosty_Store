namespace Main.Models.ViewModels.Wallet
{
    public class TopUpQrViewModel
    {
        public int TopUpId { get; set; }

        public decimal Amount { get; set; }

        public string QrCodeBase64 { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;
    }
}
