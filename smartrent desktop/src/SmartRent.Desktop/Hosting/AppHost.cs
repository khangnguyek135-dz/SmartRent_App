using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SmartRent.Core;
using SmartRent.Desktop.Features.Authentication;
using SmartRent.Desktop.Features.Dashboard;
using SmartRent.Desktop.Features.Properties;
using SmartRent.Desktop.Features.Rooms;
using SmartRent.Desktop.Features.Tenants;
using SmartRent.Desktop.Features.Contracts;
using SmartRent.Desktop.Features.Stays;
using SmartRent.Desktop.Features.Utilities;
using SmartRent.Desktop.Features.Billing;
using SmartRent.Desktop.Features.Invoices;
using SmartRent.Desktop.Features.Payments;
using SmartRent.Desktop.Features.Deposits;
using SmartRent.Desktop.Features.Finance;
using SmartRent.Desktop.Features.Reports;
using SmartRent.Desktop.Features.Tickets;
using SmartRent.Desktop.Features.Assets;
using SmartRent.Desktop.Features.Notifications;
using SmartRent.Desktop.Features.Users;
using SmartRent.Desktop.Features.Settings;
using SmartRent.Desktop.Features.Website;
using SmartRent.Desktop.Features.Ai;
using SmartRent.Desktop.Features.Shell;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Hosting;

/// <summary>Tùy chọn dòng lệnh.</summary>
/// <param name="CaptureOnly">Chỉ chụp các bước có tên bắt đầu bằng các tiền tố này (<c>--only rooms,room-detail</c>).</param>
public sealed record StartupOptions(string? CaptureDirectory, bool CaptureDark, IReadOnlyList<string> CaptureOnly)
{
    public bool IsCaptureMode => CaptureDirectory is not null;

    public static StartupOptions Parse(string[] args)
    {
        string? capture = null;
        var dark = false;
        IReadOnlyList<string> only = [];
        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--capture" && i + 1 < args.Length) capture = args[++i];
            else if (args[i] == "--dark") dark = true;
            else if (args[i] == "--only" && i + 1 < args.Length) only = args[++i].Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        }
        return new StartupOptions(capture, dark, only);
    }
}

public static class AppHost
{
    /// <summary>
    /// Cấu hình DI. Lớp dữ liệu (Core) hiện là Mock; khi tích hợp backend thay <c>AddSmartRentDemo()</c>
    /// bằng đăng ký các I*Service gọi REST API (xem docs/FUTURE_BACKEND_INTEGRATION.md).
    /// </summary>
    public static IHost Build(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory });

        builder.Logging.ClearProviders();
        builder.Logging.SetMinimumLevel(LogLevel.Debug);
        builder.Logging.AddDebug();
        builder.Logging.AddProvider(new FileLoggerProvider(LogLevel.Information));

        var services = builder.Services;
        services.AddSingleton(StartupOptions.Parse(args));
        services.AddSingleton(_ => UiPreferences.Load());

        // Tầng dữ liệu demo (Mock Data Store + service demo)
        services.AddSmartRentDemo();

        // Dịch vụ giao diện dùng chung (toàn ứng dụng)
        services.AddSingleton<IToastService, ToastService>();
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IThemeService, ThemeService>();
        services.AddSingleton<IFileSaveService, FileSaveService>();
        services.AddSingleton<SessionService>();
        services.AddSingleton<DataChangedBridge>();
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<LoginViewModel>();
        services.AddSingleton<MainWindow>();

        // Theo phiên đăng nhập (Scoped): điều hướng, shell, trang danh sách giữ bộ lọc
        services.AddScoped<INavigationService, NavigationService>();
        services.AddScoped<IDrawerService, DrawerService>();
        services.AddScoped<Features.Ai.AiChatViewModel>();
        services.AddScoped<ShellViewModel>();
        services.AddScoped<DashboardViewModel>();

        // Phase 2 — Property Management
        AddPage<PropertiesViewModel>(services, PageKey.Properties, keepAlive: true);
        AddPage<PropertyDetailViewModel>(services, PageKey.PropertyDetail);
        AddPage<PropertyEditorViewModel>(services, PageKey.PropertyEditor);
        services.AddScoped<RoomQuickViewFactory>();
        AddPage<RoomsViewModel>(services, PageKey.Rooms, keepAlive: true);
        AddPage<RoomMapViewModel>(services, PageKey.RoomMap, keepAlive: true);
        AddPage<RoomDetailViewModel>(services, PageKey.RoomDetail);
        AddPage<RoomEditorViewModel>(services, PageKey.RoomEditor);
        AddPage<TenantsViewModel>(services, PageKey.Tenants, keepAlive: true);
        AddPage<TenantDetailViewModel>(services, PageKey.TenantDetail);
        AddPage<TenantEditorViewModel>(services, PageKey.TenantEditor);

        // Phase 3 — Rental Management
        AddPage<ContractsViewModel>(services, PageKey.Contracts, keepAlive: true);
        AddPage<ContractDetailViewModel>(services, PageKey.ContractDetail);
        AddPage<ContractEditorViewModel>(services, PageKey.ContractEditor);
        AddPage<StaysViewModel>(services, PageKey.Occupancy, keepAlive: true);
        AddPage<CheckInWizardViewModel>(services, PageKey.CheckIn);
        AddPage<CheckOutWizardViewModel>(services, PageKey.CheckOut);
        AddPage<TransferWizardViewModel>(services, PageKey.Transfer);

        // Phase 4 — Financial Management
        AddPage<UtilitiesViewModel>(services, PageKey.Utilities, keepAlive: true);
        AddPage<BillingViewModel>(services, PageKey.Billing, keepAlive: true);
        AddPage<BillingRoomViewModel>(services, PageKey.BillingRoom);
        AddPage<InvoicesViewModel>(services, PageKey.Invoices, keepAlive: true);
        AddPage<InvoiceDetailViewModel>(services, PageKey.InvoiceDetail);
        AddPage<PaymentsViewModel>(services, PageKey.Payments, keepAlive: true);
        AddPage<PaymentDetailViewModel>(services, PageKey.PaymentDetail);
        AddPage<DepositsViewModel>(services, PageKey.Deposits, keepAlive: true);
        AddPage<FinanceViewModel>(services, PageKey.Finance, keepAlive: true);
        AddPage<ReportsViewModel>(services, PageKey.Reports, keepAlive: true);

        // Phase 5 — Operations & System
        AddPage<TicketsViewModel>(services, PageKey.Tickets, keepAlive: true);
        AddPage<TicketDetailViewModel>(services, PageKey.TicketDetail);
        AddPage<AssetsViewModel>(services, PageKey.Assets, keepAlive: true);
        AddPage<AssetDetailViewModel>(services, PageKey.AssetDetail);
        AddPage<NotificationsViewModel>(services, PageKey.Notifications, keepAlive: true);
        AddPage<UsersViewModel>(services, PageKey.Users, keepAlive: true);
        AddPage<SettingsViewModel>(services, PageKey.Settings);
        AddPage<WebsiteViewModel>(services, PageKey.Website);

        // Phase 6 — AI (mô phỏng)
        AddPage<AiPageViewModel>(services, PageKey.Ai);

        return builder.Build();
    }

    /// <summary>
    /// Gắn ViewModel thật cho trang. keepAlive = trang danh sách giữ theo phiên (giữ bộ lọc khi quay lại);
    /// trang chi tiết/form được tạo mới mỗi lần mở và giải phóng khi rời lịch sử.
    /// </summary>
    private static void AddPage<TViewModel>(IServiceCollection services, PageKey key, bool keepAlive = false) where TViewModel : PageViewModel
    {
        if (keepAlive) services.AddScoped<TViewModel>();
        PageRegistry.Register(key, typeof(TViewModel), keepAlive);
    }
}
