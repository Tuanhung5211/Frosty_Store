using Main.Models.Entities;

namespace Main.Models.ViewModels.Wallet
{
    public class WalletViewModel
    {
        public decimal Balance { get; set; }

        public List<TopUpRequest> History { get; set; } = new();
    }
}
