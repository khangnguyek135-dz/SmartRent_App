using Microsoft.Extensions.DependencyInjection;
using SmartRent.Core.Common;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Services;

namespace SmartRent.Core;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Đăng ký toàn bộ tầng dữ liệu demo: Mock Data Store dùng chung + repository in-memory + service demo.
    /// Chỉ dùng cho WPF, kiểm thử bộ nhớ và dữ liệu khởi tạo.
    /// </summary>
    public static IServiceCollection AddSmartRentDemo(this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<DemoDataStore>();
        services.AddSingleton<DemoSeeder>();
        services.AddSingleton<IDataContext, InMemoryDataContext>();
        services.AddSingleton<UserSession>();
        services.AddSingleton<IUserContext>(sp => sp.GetRequiredService<UserSession>());
        services.AddSingleton<IMailSecrets, MemoryMailSecrets>();

        return services.AddBusinessServices();
    }

    public static IServiceCollection AddBusinessServices(this IServiceCollection services)
    {
        services.AddSingleton<IAuthService, AuthService>();
        services.AddSingleton<ILookupService, LookupService>();
        services.AddSingleton<IDashboardService, DashboardService>();
        services.AddSingleton<IAuditService, AuditService>();
        services.AddSingleton<INotificationService, NotificationService>();
        services.AddSingleton<ISearchService, SearchService>();
        services.AddSingleton<IBadgeService, BadgeService>();

        // Phase 2 — Property Management
        services.AddSingleton<IPropertyService, PropertyService>();
        services.AddSingleton<IRoomService, RoomService>();
        services.AddSingleton<IRoomPhotoService, RoomPhotoService>();
        services.AddSingleton<ITenantService, TenantService>();

        // Phase 3 — Rental Management
        services.AddSingleton<IContractService, ContractService>();
        services.AddSingleton<IOccupancyService, OccupancyService>();

        // Phase 4 — Financial Management
        services.AddSingleton<IUtilityService, UtilityService>();
        services.AddSingleton<IBillingService, BillingService>();
        services.AddSingleton<IInvoiceService, InvoiceService>();
        services.AddSingleton<IPaymentService, PaymentService>();
        services.AddSingleton<IDepositService, DepositService>();
        services.AddSingleton<IFinanceService, FinanceService>();
        services.AddSingleton<IReportService, ReportService>();

        // Phase 5 — Operations & System
        services.AddSingleton<ITicketService, TicketService>();
        services.AddSingleton<IAssetService, AssetService>();
        services.AddSingleton<IUserAdminService, UserAdminService>();
        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<IMailService, MailService>();
        services.AddSingleton<IWebsiteIntegrationService, WebsiteIntegrationService>();

        // Phase 6 — AI (mô phỏng, không gọi mô hình thật)
        services.AddSingleton<IAiAssistantService, MockAiAssistantService>();
        return services;
    }
}
