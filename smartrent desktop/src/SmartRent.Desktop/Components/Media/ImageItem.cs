using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;

namespace SmartRent.Desktop.Components.Media;

/// <summary>Ảnh trong bộ chọn ảnh: tệp cục bộ (chỉ lưu đường dẫn trong phiên demo) hoặc ảnh minh họa "demo:n".</summary>
public sealed partial class ImageItem : ObservableObject
{
    public string Id { get; init; } = Guid.NewGuid().ToString("N")[..8];
    public required string Source { get; init; }
    [ObservableProperty] public partial bool IsCover { get; set; }
    [ObservableProperty] public partial string? Caption { get; set; }

    public bool IsDemo => Source.StartsWith("demo:", StringComparison.Ordinal);
    public string DisplayName => IsDemo ? Caption ?? "Ảnh minh họa (demo)" : Path.GetFileName(Source);
}

/// <summary>
/// Đường dẫn ảnh → ImageSource (giải mã thu nhỏ theo ConverterParameter = chiều rộng, có bộ nhớ đệm).
/// Trả null với ảnh demo hoặc tệp không đọc được để template hiển thị ảnh thay thế.
/// </summary>
public sealed class ImagePathConverter : IValueConverter
{
    private static readonly Dictionary<string, ImageSource?> Cache = [];

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string path || path.StartsWith("demo:") || path == "masked") return null;
        var width = parameter is string p && int.TryParse(p, out var w) ? w : 480;
        var key = $"{path}|{width}";
        if (Cache.TryGetValue(key, out var cached)) return cached;
        ImageSource? image = null;
        try
        {
            if (File.Exists(path))
            {
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                bitmap.DecodePixelWidth = width;
                bitmap.UriSource = new Uri(path, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();
                image = bitmap;
            }
        }
        catch (Exception)
        {
            image = null;
        }
        if (Cache.Count > 300) Cache.Clear();
        Cache[key] = image;
        return image;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Nền gradient cho ảnh minh họa/ảnh thay thế ("demo:n" chọn một trong 6 bảng màu).</summary>
public sealed class ImagePlaceholderBrushConverter : IValueConverter
{
    private static readonly (string From, string To)[] Palettes =
    [
        ("#DBEAFE", "#C7D2FE"), ("#E0F2FE", "#A5F3FC"), ("#EDE9FE", "#FBCFE8"),
        ("#DCFCE7", "#BAE6FD"), ("#FEF3C7", "#FED7AA"), ("#E2E8F0", "#CBD5E1")
    ];

    private static readonly Dictionary<int, Brush> Cache = [];

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var index = value is string s && s.StartsWith("demo:") && int.TryParse(s[5..], out var n) ? Math.Abs(n) % Palettes.Length
            : value is string other ? Math.Abs(other.Sum(c => c)) % Palettes.Length : 5;
        if (Cache.TryGetValue(index, out var brush)) return brush;
        var (from, to) = Palettes[index];
        var gradient = new LinearGradientBrush((Color)ColorConverter.ConvertFromString(from), (Color)ColorConverter.ConvertFromString(to), 45);
        gradient.Freeze();
        Cache[index] = gradient;
        return gradient;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}
