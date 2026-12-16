using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace SmartRent.Desktop.Components.Media;

/// <summary>
/// Bộ chọn ảnh: chọn tệp hoặc kéo thả, xem trước, đặt ảnh bìa, bỏ ảnh; kiểm tra định dạng, dung lượng, kích thước tối thiểu.
/// Trạng thái: Empty → Selected → Preview → Added / Removed / Error (lỗi hiển thị theo từng tệp).
/// </summary>
public partial class ImageUploader : UserControl
{
    private static readonly string[] Allowed = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxBytes = 10 * 1024 * 1024;

    public static readonly DependencyProperty ItemsProperty = DependencyProperty.Register(nameof(Items), typeof(ObservableCollection<ImageItem>), typeof(ImageUploader));
    public static readonly DependencyProperty MaxCountProperty = DependencyProperty.Register(nameof(MaxCount), typeof(int), typeof(ImageUploader), new PropertyMetadata(12));
    public static readonly DependencyProperty AllowCoverProperty = DependencyProperty.Register(nameof(AllowCover), typeof(bool), typeof(ImageUploader), new PropertyMetadata(true));
    public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(nameof(IsReadOnly), typeof(bool), typeof(ImageUploader));

    private static string? _lastFolder;

    public ImageUploader() => InitializeComponent();

    public ObservableCollection<ImageItem>? Items { get => (ObservableCollection<ImageItem>?)GetValue(ItemsProperty); set => SetValue(ItemsProperty, value); }
    public int MaxCount { get => (int)GetValue(MaxCountProperty); set => SetValue(MaxCountProperty, value); }
    public bool AllowCover { get => (bool)GetValue(AllowCoverProperty); set => SetValue(AllowCoverProperty, value); }
    public bool IsReadOnly { get => (bool)GetValue(IsReadOnlyProperty); set => SetValue(IsReadOnlyProperty, value); }

    public ObservableCollection<string> Errors { get; } = [];

    private void OnPickFiles(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Chọn ảnh",
            Multiselect = true,
            Filter = "Ảnh (*.jpg;*.jpeg;*.png;*.webp)|*.jpg;*.jpeg;*.png;*.webp",
            InitialDirectory = _lastFolder ?? Environment.GetFolderPath(Environment.SpecialFolder.MyPictures)
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
        _lastFolder = Path.GetDirectoryName(dialog.FileNames.FirstOrDefault());
        AddFiles(dialog.FileNames);
    }

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = !IsReadOnly && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        if (IsReadOnly || e.Data.GetData(DataFormats.FileDrop) is not string[] files) return;
        AddFiles(files);
    }

    private void AddFiles(IEnumerable<string> files)
    {
        if (Items is null) return;
        Errors.Clear();
        foreach (var file in files)
        {
            var name = Path.GetFileName(file);
            if (Items.Count >= MaxCount)
            {
                Errors.Add($"Đã đủ {MaxCount} ảnh — bỏ qua “{name}”.");
                continue;
            }
            if (Items.Any(i => string.Equals(i.Source, file, StringComparison.OrdinalIgnoreCase)))
            {
                Errors.Add($"“{name}” đã được chọn.");
                continue;
            }
            var error = ValidateFile(file);
            if (error is not null)
            {
                Errors.Add($"“{name}”: {error}");
                continue;
            }
            Items.Add(new ImageItem { Source = file, IsCover = Items.Count == 0 && AllowCover });
        }
    }

    /// <summary>Kiểm tra tệp ảnh; trả về thông điệp lỗi hoặc null.</summary>
    public static string? ValidateFile(string file)
    {
        try
        {
            var info = new FileInfo(file);
            if (!info.Exists) return "không tìm thấy tệp.";
            if (!Allowed.Contains(info.Extension.ToLowerInvariant())) return "chỉ hỗ trợ JPG, PNG, WEBP.";
            if (info.Length > MaxBytes) return $"dung lượng {info.Length / 1024d / 1024:0.0} MB vượt quá 10 MB.";
            if (info.Extension.ToLowerInvariant() is ".jpg" or ".jpeg" or ".png")
            {
                using var stream = File.OpenRead(file);
                var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.DelayCreation, BitmapCacheOption.None);
                var frame = decoder.Frames[0];
                if (frame.PixelWidth < 240 || frame.PixelHeight < 140) return $"ảnh {frame.PixelWidth}×{frame.PixelHeight} px nhỏ hơn mức tối thiểu 240×140.";
            }
            return null;
        }
        catch (Exception)
        {
            return "không đọc được ảnh (tệp hỏng hoặc định dạng không hợp lệ).";
        }
    }

    private void OnRemove(object sender, RoutedEventArgs e)
    {
        if (Items is null || (sender as FrameworkElement)?.DataContext is not ImageItem item) return;
        var wasCover = item.IsCover;
        Items.Remove(item);
        if (wasCover && Items.Count > 0 && AllowCover) Items[0].IsCover = true;
    }

    private void OnSetCover(object sender, RoutedEventArgs e)
    {
        if (Items is null || (sender as FrameworkElement)?.DataContext is not ImageItem item) return;
        foreach (var other in Items) other.IsCover = ReferenceEquals(other, item);
    }
}
