using System.Windows;
using System.Windows.Controls;
using SmartRent.Core.Common;

namespace SmartRent.Desktop.Components.Forms;

/// <summary>Chọn kỳ tháng/năm (kiểu <see cref="BillingMonth"/>), có nút kỳ trước/kỳ sau.</summary>
public partial class MonthYearPicker : UserControl
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(BillingMonth), typeof(MonthYearPicker),
        new FrameworkPropertyMetadata(BillingMonth.FromDate(DateTime.Today), FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged));

    public static readonly DependencyProperty MinYearProperty = DependencyProperty.Register(nameof(MinYear), typeof(int), typeof(MonthYearPicker), new PropertyMetadata(DateTime.Today.Year - 4, OnRangeChanged));
    public static readonly DependencyProperty MaxYearProperty = DependencyProperty.Register(nameof(MaxYear), typeof(int), typeof(MonthYearPicker), new PropertyMetadata(DateTime.Today.Year + 1, OnRangeChanged));

    private bool _syncing;

    public MonthYearPicker()
    {
        InitializeComponent();
        MonthBox.ItemsSource = Enumerable.Range(1, 12).Select(m => new KeyValuePair<int, string>(m, $"Tháng {m}")).ToList();
        MonthBox.DisplayMemberPath = "Value";
        MonthBox.SelectedValuePath = "Key";
        FillYears();
        Sync();
    }

    public BillingMonth Value { get => (BillingMonth)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public int MinYear { get => (int)GetValue(MinYearProperty); set => SetValue(MinYearProperty, value); }
    public int MaxYear { get => (int)GetValue(MaxYearProperty); set => SetValue(MaxYearProperty, value); }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => ((MonthYearPicker)d).Sync();

    private static void OnRangeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var picker = (MonthYearPicker)d;
        picker.FillYears();
        picker.Sync();
    }

    private void FillYears()
    {
        var min = Math.Min(MinYear, Value.Year);
        var max = Math.Max(MaxYear, Value.Year);
        YearBox.ItemsSource = Enumerable.Range(min, max - min + 1).ToList();
    }

    private void Sync()
    {
        _syncing = true;
        if (YearBox.ItemsSource is List<int> years && !years.Contains(Value.Year)) FillYears();
        MonthBox.SelectedValue = Value.Month;
        YearBox.SelectedItem = Value.Year;
        _syncing = false;
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_syncing || MonthBox.SelectedValue is not int month || YearBox.SelectedItem is not int year) return;
        Value = new BillingMonth(year, month);
    }

    private void OnPrevious(object sender, RoutedEventArgs e) => Value = Value.Previous;
    private void OnNext(object sender, RoutedEventArgs e) => Value = Value.Next;
}
