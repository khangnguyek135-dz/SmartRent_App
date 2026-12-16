using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SmartRent.Core.MockData;
using SmartRent.Desktop.Features.Authentication;
using SmartRent.Desktop.Features.Shell;
using SmartRent.Desktop.Services;

namespace SmartRent.Desktop.ViewModels;

/// <summary>Gốc của cửa sổ: hiển thị Đăng nhập hoặc Shell; chứa host hộp thoại và toast.</summary>
public sealed partial class MainWindowViewModel : ObservableObject
{
    private readonly IServiceProvider _services;
    private readonly SessionService _session;
    private readonly DemoSeeder _seeder;
    private readonly ILogger<MainWindowViewModel> _logger;
    private ShellViewModel? _shell;

    public MainWindowViewModel(IServiceProvider services, SessionService session, DemoSeeder seeder, IDialogService dialogs, IToastService toasts,
        ILogger<MainWindowViewModel> logger)
    {
        _services = services;
        _session = session;
        _seeder = seeder;
        _logger = logger;
        Dialogs = dialogs;
        Toasts = toasts;
        _session.LoggedIn += OnLoggedIn;
        _session.LoggedOut += OnLoggedOut;
    }

    public IDialogService Dialogs { get; }
    public IToastService Toasts { get; }

    [ObservableProperty] public partial object? CurrentContent { get; set; }

    public ShellViewModel? Shell => _shell;

    public async Task InitializeAsync()
    {
        var login = _services.GetRequiredService<LoginViewModel>();
        CurrentContent = login;
        try
        {
            await Task.Run(_seeder.Seed);
            login.OnDataReady();
        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Không tạo được dữ liệu demo");
            Toasts.Error("Không tạo được dữ liệu demo", ex.Message);
        }
    }

    private async void OnLoggedIn(object? sender, EventArgs e)
    {
        try
        {
            _shell = _session.Scope!.ServiceProvider.GetRequiredService<ShellViewModel>();
            OnPropertyChanged(nameof(Shell));
            CurrentContent = _shell;
            await _shell.InitializeAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Không khởi tạo được shell");
            Toasts.Error("Không mở được ứng dụng", ex.Message);
        }
    }

    private void OnLoggedOut(object? sender, EventArgs e)
    {
        Dialogs.CloseAll();
        _shell = null;
        OnPropertyChanged(nameof(Shell));
        var login = _services.GetRequiredService<LoginViewModel>();
        login.OnDataReady();
        CurrentContent = login;
        Toasts.Info("Đã đăng xuất", "Phiên demo đã kết thúc.");
    }
}
