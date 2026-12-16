using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace SmartRent.Desktop.Features.Authentication;

public partial class LoginView : UserControl
{
    public LoginView()
    {
        InitializeComponent();
        Loaded += (_, _) => EmailBox.Focus();
        SizeChanged += OnSizeChanged;
    }

    /// <summary>Ẩn khối giới thiệu khi cửa sổ hẹp để form luôn đủ chỗ.</summary>
    private void OnSizeChanged(object sender, SizeChangedEventArgs e)
    {
        var narrow = e.NewSize.Width < 1100;
        BrandPanel.Visibility = narrow ? Visibility.Collapsed : Visibility.Visible;
        BrandColumn.Width = narrow ? new GridLength(0) : new GridLength(5, GridUnitType.Star);
    }

    /// <summary>Enter trong ô mật khẩu → đăng nhập.</summary>
    private void OnPasswordKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && DataContext is LoginViewModel vm && vm.LoginCommand.CanExecute(null))
        {
            vm.LoginCommand.Execute(null);
            e.Handled = true;
        }
    }
}
