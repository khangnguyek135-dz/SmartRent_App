using System.Windows;
using System.Windows.Controls;

namespace SmartRent.Desktop.Components.Forms;

/// <summary>Chọn khoảng ngày với các mốc nhanh (tháng này, tháng trước, 30 ngày qua, quý này, năm nay).</summary>
public partial class DateRangePicker : UserControl
{
    public static readonly DependencyProperty FromProperty = DependencyProperty.Register(
        nameof(From), typeof(DateTime?), typeof(DateRangePicker), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public static readonly DependencyProperty ToProperty = DependencyProperty.Register(
        nameof(To), typeof(DateTime?), typeof(DateRangePicker), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    private bool _applying;

    private static readonly (string Label, Func<DateTime, (DateTime, DateTime)> Range)[] Presets =
    [
        ("Tùy chọn", today => (today, today)),
        ("Tháng này", today => (new DateTime(today.Year, today.Month, 1), new DateTime(today.Year, today.Month, 1).AddMonths(1).AddDays(-1))),
        ("Tháng trước", today => (new DateTime(today.Year, today.Month, 1).AddMonths(-1), new DateTime(today.Year, today.Month, 1).AddDays(-1))),
        ("30 ngày qua", today => (today.AddDays(-29), today)),
        ("Quý này", today =>
        {
            var start = new DateTime(today.Year, (today.Month - 1) / 3 * 3 + 1, 1);
            return (start, start.AddMonths(3).AddDays(-1));
        }),
        ("Năm nay", today => (new DateTime(today.Year, 1, 1), new DateTime(today.Year, 12, 31))),
    ];

    public DateRangePicker()
    {
        InitializeComponent();
        PresetBox.ItemsSource = Presets.Select(p => p.Label).ToList();
        PresetBox.SelectedIndex = 0;
    }

    public DateTime? From { get => (DateTime?)GetValue(FromProperty); set => SetValue(FromProperty, value); }
    public DateTime? To { get => (DateTime?)GetValue(ToProperty); set => SetValue(ToProperty, value); }

    private void OnPresetChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_applying || PresetBox.SelectedIndex <= 0) return;
        _applying = true;
        var (from, to) = Presets[PresetBox.SelectedIndex].Range(DateTime.Today);
        From = from;
        To = to;
        _applying = false;
    }
}
