using System.Windows;
using System.Windows.Controls;

namespace SmartRent.Desktop.Features.Properties;

public partial class PropertyEditorView : UserControl
{
    public PropertyEditorView() => InitializeComponent();

    /// <summary>Chọn màu nhận diện (RadioButton trong danh sách màu).</summary>
    private void OnAccentChecked(object sender, RoutedEventArgs e)
    {
        if (DataContext is PropertyEditorViewModel vm && (sender as FrameworkElement)?.DataContext is string hex) vm.AccentHex = hex;
    }
}
