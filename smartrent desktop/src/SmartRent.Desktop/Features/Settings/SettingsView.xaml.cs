using System.Windows;
using System.Windows.Controls;

namespace SmartRent.Desktop.Features.Settings;

public partial class SettingsView : UserControl
{
    public SettingsView() => InitializeComponent();

    /// <summary>Mật khẩu SMTP không được lưu ở bản demo — chỉ ghi nhận “đã nhập”.</summary>
    private void OnSmtpPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is SettingsViewModel vm && sender is PasswordBox box) vm.PasswordTyped = box.Password.Length > 0 || vm.Model.Smtp.HasPasswordPlaceholder;
    }
}
