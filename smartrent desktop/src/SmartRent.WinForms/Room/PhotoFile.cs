using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace SmartRent.WinForms;

/// <summary>Đọc ảnh người dùng chọn, xoay đúng chiều và thu nhỏ. Ghi lại thành JPEG nên vị trí GPS trong ảnh gốc bị bỏ.</summary>
internal static class PhotoFile
{
    private const int FullSize = 1600, ThumbSize = 480;
    internal const string Filter = "Ảnh (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp";

    internal static RoomPhotoInput Read(string path)
    {
        try
        {
            using var stream = File.OpenRead(path);
            using var image = Image.FromStream(stream);
            Rotate(image);
            using var full = Shrink(image, FullSize);
            using var thumb = Shrink(image, ThumbSize);
            return new(Path.GetFileName(path), full.Width, full.Height, Encode(thumb, 80), Encode(full, 85));
        }
        // GDI+ báo OutOfMemoryException khi tệp không phải ảnh.
        catch (Exception ex) when (ex is ArgumentException or OutOfMemoryException or System.Runtime.InteropServices.ExternalException)
        {
            throw new InvalidOperationException($"Không đọc được ảnh {Path.GetFileName(path)}. Hãy dùng tệp JPG hoặc PNG.", ex);
        }
    }

    internal static Bitmap Decode(byte[] data)
    {
        using var stream = new MemoryStream(data);
        using var image = Image.FromStream(stream);
        return new Bitmap(image);
    }

    // Điện thoại chụp dọc thường chỉ ghi chiều xoay vào EXIF.
    private static void Rotate(Image image)
    {
        const int orientation = 0x0112;
        if (!image.PropertyIdList.Contains(orientation) || image.GetPropertyItem(orientation)?.Value is not [var value, ..]) return;
        image.RotateFlip(value switch
        {
            2 => RotateFlipType.RotateNoneFlipX, 3 => RotateFlipType.Rotate180FlipNone, 4 => RotateFlipType.Rotate180FlipX,
            5 => RotateFlipType.Rotate90FlipX, 6 => RotateFlipType.Rotate90FlipNone, 7 => RotateFlipType.Rotate270FlipX,
            8 => RotateFlipType.Rotate270FlipNone, _ => RotateFlipType.RotateNoneFlipNone
        });
    }

    private static Bitmap Shrink(Image image, int max)
    {
        var ratio = Math.Min(1.0, max / (double)Math.Max(image.Width, image.Height));
        var result = new Bitmap(Math.Max(1, (int)Math.Round(image.Width * ratio)), Math.Max(1, (int)Math.Round(image.Height * ratio)), PixelFormat.Format24bppRgb);
        using var g = Graphics.FromImage(result);
        g.Clear(Color.White);
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.DrawImage(image, new Rectangle(Point.Empty, result.Size));
        return result;
    }

    private static byte[] Encode(Image image, long quality)
    {
        using var stream = new MemoryStream();
        using var options = new EncoderParameters(1) { Param = { [0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, quality) } };
        image.Save(stream, ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid), options);
        return stream.ToArray();
    }
}
