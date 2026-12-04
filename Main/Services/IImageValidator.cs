namespace Main.Services
{
    /// <summary>Kiểm tra file ảnh bằng phần mở rộng VÀ chữ ký nhị phân (magic bytes).</summary>
    public interface IImageValidator
    {
        bool IsValidImage(Stream stream, string fileName);
    }
}
