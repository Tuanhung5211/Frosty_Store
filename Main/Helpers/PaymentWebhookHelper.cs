using System.Security.Cryptography;
using System.Text;

namespace Main.Helpers;

/// <summary>Xác thực chữ ký HMAC-SHA256 cho webhook thanh toán.</summary>
public static class PaymentWebhookHelper
{
    public static string ComputeSignature(string payload, string secret)
    {
        var key = Encoding.UTF8.GetBytes(secret);
        var body = Encoding.UTF8.GetBytes(payload);
        return Convert.ToHexString(HMACSHA256.HashData(key, body)).ToLowerInvariant();
    }

    public static bool VerifySignature(string payload, string? signature, string? secret)
    {
        if (string.IsNullOrWhiteSpace(payload)
            || string.IsNullOrWhiteSpace(signature)
            || string.IsNullOrWhiteSpace(secret))
        {
            return false;
        }

        var expected = ComputeSignature(payload, secret);
        var provided = signature.Trim().ToLowerInvariant();

        if (expected.Length != provided.Length)
        {
            return false;
        }

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(provided));
    }
}
