using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Authentication;

public sealed record DemoAccountItem(DemoAccount Account)
{
    public string RoleLabel => StatusMapper.Map(Account.Role).Label;
    public SmartRent.Core.Enums.UserRole Role => Account.Role;
}

/// <summary>
/// Đăng nhập MÔ PHỎNG: chọn tài khoản demo theo vai trò. Không lưu mật khẩu; “Ghi nhớ” chỉ nhớ email.
/// </summary>
public sealed partial class LoginViewModel : ViewModelBase
{
    private readonly SessionService _session;
    private readonly IAuthService _auth;
    private readonly IDialogService _dialogs;
    private readonly IThemeService _theme;
    private readonly UiPreferences _preferences;

    public LoginViewModel(SessionService session, IAuthService auth, IDialogService dialogs, IThemeService theme, UiPreferences preferences)
    {
        _session = session;
        _auth = auth;
        _dialogs = dialogs;
        _theme = theme;
        _preferences = preferences;
        RememberMe = preferences.RememberEmail;
        Email = preferences.RememberEmail ? preferences.LastEmail ?? string.Empty : string.Empty;
        _theme.ThemeChanged += (_, _) => OnPropertyChanged(nameof(IsDarkTheme));
    }

    public System.Collections.ObjectModel.ObservableCollection<DemoAccountItem> DemoAccounts { get; } = [];
    public string DemoPassword => DemoSeeder.DemoPassword;
    public bool IsDarkTheme => _theme.IsDark;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    public partial string Email { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    public partial string Password { get; set; } = string.Empty;

    [ObservableProperty] public partial bool RememberMe { get; set; }
    [ObservableProperty] public partial string? ErrorMessage { get; set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    public partial bool IsBusy { get; set; }

    /// <summary>Đang sinh dữ liệu demo lần đầu.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(LoginCommand))]
    public partial bool IsPreparing { get; set; } = true;

    partial void OnEmailChanged(string value)
    {
        ErrorMessage = null;
        ClearError(nameof(Email));
    }

    partial void OnPasswordChanged(string value)
    {
        ErrorMessage = null;
        ClearError(nameof(Password));
    }

    private bool Validate()
    {
        SetError(nameof(Email), Validators.Email(Email, required: true));
        SetError(nameof(Password), string.IsNullOrWhiteSpace(Password) ? "Vui lòng nhập mật khẩu." : null);
        return !HasErrors;
    }

    public void OnDataReady()
    {
        DemoAccounts.Clear();
        foreach (var account in _auth.GetDemoAccounts()) DemoAccounts.Add(new DemoAccountItem(account));
        IsPreparing = false;
    }

    private bool CanLogin() => !IsBusy && !IsPreparing;

    [RelayCommand(CanExecute = nameof(CanLogin))]
    private async Task LoginAsync()
    {
        if (!Validate())
        {
            ErrorMessage = FirstError;
            return;
        }

        IsBusy = true;
        ErrorMessage = null;
        try
        {
            var result = await _session.LoginAsync(Email.Trim(), Password);
            if (!result.Success)
            {
                ErrorMessage = result.ErrorSummary;
                return;
            }
            _preferences.RememberEmail = RememberMe;
            _preferences.LastEmail = RememberMe ? Email.Trim() : null;
            _preferences.Save();
            Password = string.Empty;
            ClearAllErrors();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void UseDemoAccount(DemoAccountItem? item)
    {
        if (item is null) return;
        Email = item.Account.Email;
        Password = DemoSeeder.DemoPassword;
        ClearAllErrors();
        ErrorMessage = null;
    }

    [RelayCommand]
    private Task ForgotPasswordAsync() => _dialogs.AlertAsync(
        "Quên mật khẩu (demo)",
        "Bản desktop hiện chưa kết nối backend nên không gửi email khôi phục mật khẩu thật.",
        DialogTone.Warning,
        $"Dùng mật khẩu demo “{DemoSeeder.DemoPassword}” cho mọi tài khoản demo. Luồng khôi phục thật sẽ được backend xử lý ở giai đoạn sau.");

    [RelayCommand]
    private void ToggleTheme() => _theme.Toggle();
}
