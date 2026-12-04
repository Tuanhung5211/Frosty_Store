using QRCoder;
using System.Globalization;
using System.Text;

namespace Main.Helpers
{
    /// <summary>
    /// Sinh QR chuyển khoản theo chuẩn EMVCo / VietQR (TLV + CRC16-CCITT).
    /// Tham khảo: đặc tả QR Code Payment của EMVCo và định dạng VietQR của NAPAS.
    /// </summary>
    public static class VietQrHelper
    {
        // GUID của NAPAS dùng trong Tag 38 (Merchant Account Information).
        private const string NapasGuid = "A000000727";

        // "Chuyển nhanh tới tài khoản" (QRIBFTTA).
        private const string ServiceCode = "QRIBFTTA";

        public static byte[] GenerateQrCode(
            string bankId,
            string accountNo,
            string accountName,
            decimal amount,
            string description)
        {
            var payload = BuildPayload(bankId, accountNo, accountName, amount, description);

            using var generator = new QRCodeGenerator();
            using var qrData = generator.CreateQrCode(payload, QRCodeGenerator.ECCLevel.Q);

            var pngQrCode = new PngByteQRCode(qrData);

            return pngQrCode.GetGraphic(10);
        }

        /// <summary>
        /// Dựng payload EMVCo:
        /// 00 = "01", 01 = "12", 38 = thông tin tài khoản (NAPAS),
        /// 53 = "704" (VND), 54 = số tiền, 58 = "VN", 62 = nội dung, 63 = CRC16.
        /// </summary>
        public static string BuildPayload(
            string bankId,
            string accountNo,
            string accountName,
            decimal amount,
            string description)
        {
            // Tag 38: 00 = GUID NAPAS, 01 = (00 = Bank BIN, 01 = Số tài khoản), 02 = service code
            var beneficiary = Tlv("00", bankId) + Tlv("01", accountNo);
            var merchantAccount = Tlv("00", NapasGuid) + Tlv("01", beneficiary) + Tlv("02", ServiceCode);

            var builder = new StringBuilder();
            builder.Append(Tlv("00", "01"));                       // Payload Format Indicator
            builder.Append(Tlv("01", "12"));                       // Dynamic QR (dùng 1 lần)
            builder.Append(Tlv("38", merchantAccount));            // Merchant Account Information
            builder.Append(Tlv("53", "704"));                      // Currency: VND
            builder.Append(Tlv("54", FormatAmount(amount)));       // Amount
            builder.Append(Tlv("58", "VN"));                       // Country
            builder.Append(Tlv("62", Tlv("01", description)));     // Additional Data: nội dung CK

            // CRC được tính trên toàn bộ payload + "6304"
            var withoutCrc = builder.ToString() + "6304";
            var crc = ComputeCrc16Ccitt(withoutCrc);

            return withoutCrc + crc;
        }

        private static string Tlv(string tag, string value)
        {
            // Độ dài luôn là 2 chữ số (EMVCo không hỗ trợ value dài hơn 99 ở đây).
            return tag + value.Length.ToString("00", CultureInfo.InvariantCulture) + value;
        }

        private static string FormatAmount(decimal amount)
        {
            if (amount <= 0)
            {
                return string.Empty;
            }

            return amount.ToString("0.##", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// CRC16-CCITT (FALSE): poly 0x1021, init 0xFFFF, không reflect in/out.
        /// </summary>
        public static string ComputeCrc16Ccitt(string data)
        {
            var bytes = Encoding.UTF8.GetBytes(data);
            ushort crc = 0xFFFF;

            foreach (var b in bytes)
            {
                crc ^= (ushort)(b << 8);

                for (var i = 0; i < 8; i++)
                {
                    if ((crc & 0x8000) != 0)
                    {
                        crc = (ushort)((crc << 1) ^ 0x1021);
                    }
                    else
                    {
                        crc = (ushort)(crc << 1);
                    }
                }
            }

            return crc.ToString("X4", CultureInfo.InvariantCulture);
        }
    }
}
