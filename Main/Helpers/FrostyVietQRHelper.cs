using Microsoft.Extensions.Configuration;

namespace FrostyStore.Helpers;

/// <summary>
/// Sinh URL ảnh VietQR Quick Link cho landing page Frosty Store (không dùng API bên thứ ba).
/// Thông tin tài khoản được đọc từ appsettings.json → khóa "VietQR".
/// Pattern: https://img.vietqr.io/image/{BANK}-{ACCOUNT}-{TEMPLATE}.png?amount=...&addInfo=...&accountName=...
/// </summary>
public static class FrostyVietQRHelper
{
    private static string _bankId = "MB";
    private static string _accountNo = "123456789";
    private static string _accountName = "FROSTY STORE";
    private const string Template = "compact";

    /// <summary>Gọi lúc khởi động để nạp cấu hình từ IConfiguration.</summary>
    public static void Configure(IConfiguration configuration)
    {
        var section = configuration.GetSection("VietQR");
        _bankId = section["BankId"] ?? _bankId;
        _accountNo = section["AccountNo"] ?? _accountNo;
        _accountName = section["AccountName"] ?? _accountName;
    }

    public static string BuildQrUrl(decimal amount, string orderCode)
    {
        string addInfo = $"Thanh toan don hang {orderCode}";
        return "https://img.vietqr.io/image/"
               + $"{_bankId}-{_accountNo}-{Template}.png"
               + $"?amount={amount:0}"
               + $"&addInfo={Uri.EscapeDataString(addInfo)}"
               + $"&accountName={Uri.EscapeDataString(_accountName)}";
    }

    public static string GenerateOrderCode()
        => "FS" + DateTime.Now.ToString("yyMMddHHmmss") + Random.Shared.Next(100, 1000);
}
