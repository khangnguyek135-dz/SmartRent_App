using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;

namespace SmartRent.Desktop.Components.Forms;

/// <summary>Trình nhập danh sách phí khác (thêm/xóa dòng, chu kỳ, cách tính).</summary>
public partial class FeeListEditor : UserControl
{
    public static readonly DependencyProperty FeesProperty = DependencyProperty.Register(nameof(Fees), typeof(ObservableCollection<FeeRow>), typeof(FeeListEditor));
    public static readonly DependencyProperty IsReadOnlyProperty = DependencyProperty.Register(nameof(IsReadOnly), typeof(bool), typeof(FeeListEditor));

    public FeeListEditor() => InitializeComponent();

    public ObservableCollection<FeeRow>? Fees { get => (ObservableCollection<FeeRow>?)GetValue(FeesProperty); set => SetValue(FeesProperty, value); }
    public bool IsReadOnly { get => (bool)GetValue(IsReadOnlyProperty); set => SetValue(IsReadOnlyProperty, value); }

    private void OnAdd(object sender, RoutedEventArgs e) => Fees?.Add(new FeeRow());

    private void OnRemove(object sender, RoutedEventArgs e)
    {
        if ((sender as FrameworkElement)?.DataContext is FeeRow row) Fees?.Remove(row);
    }
}
