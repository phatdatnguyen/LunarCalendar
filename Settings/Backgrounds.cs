using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace LunarCalendar;

internal static class Backgrounds
{
    // Embed a bounded copy rather than keeping the original image file open.
    public static byte[] Import(string path)
    {
        using var input = File.OpenRead(path);
        if (input.Length > 32 * 1024 * 1024)
            throw new InvalidDataException("Vui lòng chọn ảnh có dung lượng tối đa 32 MB.");
        using var bitmap = Read(input);
        using var output = new MemoryStream();
        bitmap.Save(output, ImageFormat.Png);
        return output.ToArray();
    }

    public static Bitmap Decode(byte[] bytes)
    {
        using var input = new MemoryStream(bytes, writable: false);
        return Read(input);
    }

    private static Bitmap Read(Stream input)
    {
        try
        {
            using var image = Image.FromStream(input, useEmbeddedColorManagement: false, validateImageData: false);
            if (image is not Bitmap || (long)image.Width * image.Height > 50_000_000)
                throw new InvalidDataException("Ảnh không hợp lệ hoặc lớn hơn 50 triệu điểm ảnh.");
            double scale = Math.Min(1, 1200.0 / Math.Max(image.Width, image.Height));
            var result = new Bitmap(Math.Max(1, (int)(image.Width * scale)), Math.Max(1, (int)(image.Height * scale)));
            try
            {
                using var graphics = Graphics.FromImage(result);
                graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                graphics.DrawImage(image, 0, 0, result.Width, result.Height);
                return result;
            }
            catch
            {
                result.Dispose();
                throw;
            }
        }
        catch (Exception ex) when (ex is ArgumentException or ExternalException or OutOfMemoryException)
        {
            throw new InvalidDataException("Không thể đọc ảnh. Hãy chọn ảnh PNG, JPEG hoặc BMP hợp lệ.", ex);
        }
    }
}
