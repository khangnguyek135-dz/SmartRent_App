using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Website;

/// <summary>
/// Kết nối website/cổng thanh toán — MÔ PHỎNG: trạng thái “chưa kết nối” trung thực, endpoint dự kiến, dữ liệu sẽ đồng bộ, nhật ký kiểm tra.
/// Không gọi mạng, không gọi API website, không xử lý thanh toán thật.
/// </summary>
public sealed partial class WebsiteViewModel : PageViewModel, ITransientPage
{
    private readonly IWebsiteIntegrationService _website;
    private readonly INavigationService _navigation;
    private readonly IToastService _toast;
    private readonly IUserContext _user;

    public WebsiteViewModel(IWebsiteIntegrationService website, INavigationService navigation, IToastService toast, IUserContext user, ILogger<WebsiteViewModel> logger)
    {
        _website = website;
        _navigation = navigation;
        _toast = toast;
        _user = user;
        Logger = logger;
        Title = "Kết nối Website";
    }

    [ObservableProperty] public partial WebsiteIntegrationStatus? Status { get; set; }
    [ObservableProperty] public partial bool IsTesting { get; set; }
    public bool CanManage => _user.Can(Permission.ManageWebsiteIntegration);

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack) => ReloadAsync();

    protected override async Task LoadAsync(CancellationToken ct)
    {
        Status = await _website.GetStatusAsync(ct);
        Subtitle = Status.Mode;
        State = ViewState.Loaded;
    }

    [RelayCommand]
    private async Task TestConnectionAsync()
    {
        IsTesting = true;
        try
        {
            var result = await _website.TestConnectionAsync();
            if (result.Success) _toast.Success("Kết nối được", result.Message);
            else _toast.Warning("Chưa kết nối", result.Message ?? result.ErrorSummary);
            await ReloadAsync();
        }
        finally
        {
            IsTesting = false;
        }
    }

    [RelayCommand] private Task OpenSettingsAsync() => _navigation.NavigateAsync(PageKey.Settings, "Website");
}
