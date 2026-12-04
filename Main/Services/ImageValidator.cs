namespace Main.Services
{
    public class ImageValidator : IImageValidator
    {
        private static readonly Dictionary<string, byte[]> Signatures = new(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = new byte[] { 0xFF, 0xD8, 0xFF },
            [".jpeg"] = new byte[] { 0xFF, 0xD8, 0xFF },
            [".png"] = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }
        };

        private static readonly Dictionary<string, int> MinimumSizes = new(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = 4,
            [".jpeg"] = 4,
            [".png"] = 8,
            [".webp"] = 12
        };

        public bool IsValidImage(Stream stream, string fileName)
        {
            var extension = Path.GetExtension(fileName).ToLowerInvariant();

            // Chữ ký hợp lệ nhưng file quá ngắn vẫn không phải ảnh thật (vd: 3 bytes FF D8 FF).
            if (!MinimumSizes.TryGetValue(extension, out var minSize))
            {
                return false;
            }

            if (stream.CanSeek && stream.Length - stream.Position < minSize)
            {
                return false;
            }

            if (extension == ".webp")
            {
                return HasWebpSignature(stream);
            }

            if (!Signatures.TryGetValue(extension, out var signature))
            {
                return false;
            }

            return HasSignature(stream, signature);
        }

        private static bool HasSignature(Stream stream, byte[] signature)
        {
            var originalPosition = stream.CanSeek ? stream.Position : 0;
            var buffer = new byte[signature.Length];

            var read = stream.Read(buffer, 0, buffer.Length);

            if (stream.CanSeek)
            {
                stream.Position = originalPosition;
            }

            return read == signature.Length && buffer.AsSpan().SequenceEqual(signature);
        }

        private static bool HasWebpSignature(Stream stream)
        {
            var originalPosition = stream.CanSeek ? stream.Position : 0;
            var buffer = new byte[12];

            var read = stream.Read(buffer, 0, buffer.Length);

            if (stream.CanSeek)
            {
                stream.Position = originalPosition;
            }

            return read == buffer.Length
                   && buffer[0] == (byte)'R'
                   && buffer[1] == (byte)'I'
                   && buffer[2] == (byte)'F'
                   && buffer[3] == (byte)'F'
                   && buffer[8] == (byte)'W'
                   && buffer[9] == (byte)'E'
                   && buffer[10] == (byte)'B'
                   && buffer[11] == (byte)'P';
        }
    }
}
