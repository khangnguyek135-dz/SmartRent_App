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
    /// Khi tích hợp backend: thay các dòng đăng ký I*Service bằng implementation gọi REST API.
    /// </summary>
    public static IServiceCollection AddSmartRentDemo(this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<DemoDataStore>();
        services.AddSingleton<DemoSeeder>();
        services.AddSingleton<IDataContext, InMemoryDataContext>();
        services.AddSingleton<DemoUserContext>();
        services.AddSingleton<IUserContext>(sp => sp.GetRequiredService<DemoUserContext>());

        services.AddSingleton<IAuthService, DemoAuthService>();
        services.AddSingleton<ILookupService, DemoLookupService>();
        services.AddSingleton<IDashboardService, DemoDashboardService>();
        services.AddSingleton<IAuditService, DemoAuditService>();
        services.AddSingleton<INotificationService, DemoNotificationService>();
        services.AddSingleton<ISearchService, DemoSearchService>();
        services.AddSingleton<IBadgeService, DemoBadgeService>();

        // Phase 2 — Property Management
        services.AddSingleton<IPropertyService, DemoPropertyService>();
        services.AddSingleton<IRoomService, DemoRoomService>();
        services.AddSingleton<ITenantService, DemoTenantService>();

        // Phase 3 — Rental Management
        services.AddSingleton<IContractService, DemoContractService>();
        services.AddSingleton<IOccupancyService, DemoOccupancyService>();

        // Phase 4 — Financial Management
        services.AddSingleton<IUtilityService, DemoUtilityService>();
        services.AddSingleton<IBillingService, DemoBillingService>();
        services.AddSingleton<IInvoiceService, DemoInvoiceService>();
        services.AddSingleton<IPaymentService, DemoPaymentService>();
        services.AddSingleton<IDepositService, DemoDepositService>();
        services.AddSingleton<IFinanceService, DemoFinanceService>();
        services.AddSingleton<IReportService, DemoReportService>();

        // Phase 5 — Operations & System
        services.AddSingleton<ITicketService, DemoTicketService>();
        services.AddSingleton<IAssetService, DemoAssetService>();
        services.AddSingleton<IUserAdminService, DemoUserAdminService>();
        services.AddSingleton<ISettingsService, DemoSettingsService>();
        services.AddSingleton<IWebsiteIntegrationService, DemoWebsiteIntegrationService>();

        // Phase 6 — AI (mô phỏng, không gọi mô hình thật)
        services.AddSingleton<IAiAssistantService, MockAiAssistantService>();
        return services;
    }
}
