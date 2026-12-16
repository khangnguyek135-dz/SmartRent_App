using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Extensions.DependencyInjection;
using SmartRent.Desktop.Services;

namespace SmartRent.Desktop.Components.Media;

/// <summary>Bộ xem ảnh: ảnh lớn + dải ảnh nhỏ; bấm ảnh lớn để mở trình xem toàn màn hình (hộp thoại).</summary>
public partial class ImageGallery : UserControl
{
    public static readonly DependencyProperty SourcesProperty = DependencyProperty.Register(
        nameof(Sources), typeof(IEnumerable), typeof(ImageGallery), new PropertyMetadata(null, OnSourcesChanged));

    public static readonly DependencyProperty MainHeightProperty = DependencyProperty.Register(nameof(MainHeight), typeof(double), typeof(ImageGallery), new PropertyMetadata(240d));

    private static readonly DependencyPropertyKey SelectedSourceKey = DependencyProperty.RegisterReadOnly(nameof(SelectedSource), typeof(string), typeof(ImageGallery), new PropertyMetadata(null));
    public static readonly DependencyProperty SelectedSourceProperty = SelectedSourceKey.DependencyProperty;

    private static readonly DependencyPropertyKey SelectedIndexDisplayKey = DependencyProperty.RegisterReadOnly(nameof(SelectedIndexDisplay), typeof(int), typeof(ImageGallery), new PropertyMetadata(0));
    public static readonly DependencyProperty SelectedIndexDisplayProperty = SelectedIndexDisplayKey.DependencyProperty;

    private static readonly DependencyPropertyKey CountKey = DependencyProperty.RegisterReadOnly(nameof(Count), typeof(int), typeof(ImageGallery), new PropertyMetadata(0));
    public static readonly DependencyProperty CountProperty = CountKey.DependencyProperty;

    private static readonly DependencyPropertyKey SourceListKey = DependencyProperty.RegisterReadOnly(nameof(SourceList), typeof(IReadOnlyList<string>), typeof(ImageGallery), new PropertyMetadata(Array.Empty<string>()));
    public static readonly DependencyProperty SourceListProperty = SourceListKey.DependencyProperty;

    public ImageGallery() => InitializeComponent();

    public IEnumerable? Sources { get => (IEnumerable?)GetValue(SourcesProperty); set => SetValue(SourcesProperty, value); }
    public double MainHeight { get => (double)GetValue(MainHeightProperty); set => SetValue(MainHeightProperty, value); }
    public string? SelectedSource => (string?)GetValue(SelectedSourceProperty);
    public int SelectedIndexDisplay => (int)GetValue(SelectedIndexDisplayProperty);
    public int Count => (int)GetValue(CountProperty);
    public IReadOnlyList<string> SourceList => (IReadOnlyList<string>)GetValue(SourceListProperty);

    private static void OnSourcesChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var gallery = (ImageGallery)d;
        var list = (e.NewValue as IEnumerable)?.Cast<object>().Select(o => o switch
        {
            string s => s,
            ImageItem item => item.Source,
            SmartRent.Core.Models.RoomImage image => image.Source,
            _ => o.ToString() ?? string.Empty
        }).Where(s => s.Length > 0).ToList() ?? [];
        if (list.Count == 0) list.Add("demo:5");
        gallery.SetValue(SourceListKey, list);
        gallery.SetValue(CountKey, list.Count);
        gallery.Select(0);
    }

    private void Select(int index)
    {
        if (SourceList.Count == 0) return;
        index = Math.Clamp(index, 0, SourceList.Count - 1);
        SetValue(SelectedSourceKey, SourceList[index]);
        SetValue(SelectedIndexDisplayKey, index + 1);
    }

    private void OnSelect(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is string source) Select(SourceList.ToList().IndexOf(source));
    }

    private void OnOpenViewer(object sender, MouseButtonEventArgs e)
    {
        var dialogs = App.Services.GetRequiredService<IDialogService>();
        _ = dialogs.ShowAsync<bool>(new ImageViewerDialogViewModel(SourceList, SelectedIndexDisplay - 1));
    }
}
