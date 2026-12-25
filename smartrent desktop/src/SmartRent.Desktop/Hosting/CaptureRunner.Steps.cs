using Microsoft.Extensions.DependencyInjection;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Features.Properties;
using SmartRent.Desktop.Features.Rooms;
using SmartRent.Desktop.Features.Tenants;
using SmartRent.Desktop.Features.Contracts;
using SmartRent.Desktop.Features.Billing;
using SmartRent.Desktop.Features.Invoices;
using SmartRent.Desktop.Features.Finance;
using SmartRent.Desktop.Features.Tickets;
using SmartRent.Desktop.Features.Assets;
using SmartRent.Core.Common;
using SmartRent.Core.Models;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;

namespace SmartRent.Desktop.Hosting;

/// <summary>Một màn hình cần chụp: trang + tham số; tùy chọn thao tác bổ sung (mở drawer/hộp thoại) sau khi chụp trang.</summary>
public sealed record CaptureStep(
    string Name,
    PageKey Key,
    Func<IServiceProvider, Task<object?>>? Parameter = null,
    Func<IServiceProvider, Task>? Extra = null,
    string? ExtraName = null,
    bool Scroll = true,
    int? Tab = null,
    int? Step = null);

public sealed partial class CaptureRunner
{
    /// <summary>Các màn hình được chụp — bổ sung khi từng Phase hoàn thiện.</summary>
    public static IReadOnlyList<CaptureStep> Steps { get; } =
    [
        new("dashboard", PageKey.Dashboard),
        new("properties", PageKey.Properties),
        new("property-detail", PageKey.PropertyDetail, _ => Task.FromResult<object?>(FirstPropertyId(App.Services)),
            Extra: async s =>
            {
                var detail = await s.GetRequiredService<IPropertyService>().GetDetailAsync(FirstPropertyId(s));
                var clock = s.GetRequiredService<SmartRent.Core.Common.IClock>();
                _ = s.GetRequiredService<IDialogService>().ShowAsync<bool>(new TariffDialogViewModel(s.GetRequiredService<IPropertyService>(), detail!.Property.Id,
                    detail.Property.Name, detail.CurrentTariff, clock.Today));
            }, ExtraName: "dialog-tariff"),
        new("property-editor", PageKey.PropertyEditor),
        new("rooms", PageKey.Rooms,
            Extra: async s =>
            {
                var room = await OccupiedRoomId(s);
                await ShellDrawer().OpenAsync(ShellScope().GetRequiredService<RoomQuickViewFactory>().Create(room));
            }, ExtraName: "drawer-room"),
        new("room-map", PageKey.RoomMap, _ => Task.FromResult<object?>(FirstPropertyId(App.Services))),
        new("room-detail", PageKey.RoomDetail, async s => await OccupiedRoomId(s),
            Extra: async s =>
            {
                var rooms = s.GetRequiredService<IRoomService>();
                var list = await rooms.GetListAsync(new RoomQuery(Status: RoomStatus.Available, PageSize: 1));
                var clock = s.GetRequiredService<SmartRent.Core.Common.IClock>();
                _ = s.GetRequiredService<IDialogService>().ShowAsync<bool>(new ReservationDialogViewModel(rooms, list.Items[0].Id, list.Items[0].Name, clock.Today));
            }, ExtraName: "dialog-reservation"),
        new("room-editor", PageKey.RoomEditor, async s => new RoomEditorArgs(await OccupiedRoomId(s))),
        new("room-editor-new", PageKey.RoomEditor, _ => Task.FromResult<object?>(new RoomEditorArgs(null, FirstPropertyId(App.Services)))),
        new("room-detail-utilities", PageKey.RoomDetail, async s => await OccupiedRoomId(s), Tab: 3, Scroll: false),
        new("room-detail-invoices", PageKey.RoomDetail, async s => await OccupiedRoomId(s), Tab: 4, Scroll: false),
        new("tenants", PageKey.Tenants),
        new("tenant-detail", PageKey.TenantDetail, async s => await StayingTenantId(s),
            Extra: async s =>
            {
                var id = await StayingTenantId(s);
                var tenants = s.GetRequiredService<ITenantService>();
                var detail = await tenants.GetDetailAsync(id);
                var clock = s.GetRequiredService<SmartRent.Core.Common.IClock>();
                _ = s.GetRequiredService<IDialogService>().ShowAsync<bool>(new CoResidentDialogViewModel(tenants, id, detail!.Current!, 4, clock.Today));
            }, ExtraName: "dialog-coresident"),
        new("tenant-detail-invoices", PageKey.TenantDetail, async s => await StayingTenantId(s), Tab: 3, Scroll: false),
        new("tenant-editor", PageKey.TenantEditor, async s => await StayingTenantId(s)),
        new("tenant-editor-new", PageKey.TenantEditor),
        new("contracts", PageKey.Contracts),
        new("contract-detail", PageKey.ContractDetail, _ => Task.FromResult<object?>(RenewedContractId(App.Services)),
            Extra: s =>
            {
                var data = s.GetRequiredService<IDataContext>();
                var contract = data.Contracts.GetById(RenewedContractId(s))!;
                _ = s.GetRequiredService<IDialogService>().ShowAsync<bool>(new RenewContractDialogViewModel(s.GetRequiredService<IContractService>(), contract));
                return Task.CompletedTask;
            }, ExtraName: "dialog-renew"),
        new("contract-detail-versions", PageKey.ContractDetail, _ => Task.FromResult<object?>(RenewedContractId(App.Services)), Tab: 1, Scroll: false),
        new("contract-editor-new", PageKey.ContractEditor, _ => Task.FromResult<object?>(new ContractEditorArgs())),
        new("stays", PageKey.Occupancy),
        new("check-in", PageKey.CheckIn, s => Task.FromResult<object?>(s.GetRequiredService<IOccupancyService>().GetRoomOptions().First(r => r.Selectable).Id), Step: 2),
        new("check-out", PageKey.CheckOut, async s => (await s.GetRequiredService<IOccupancyService>().GetListAsync(new OccupancyQuery(Status: OccupancyStatus.Active, PageSize: 1))).Items[0].OccupancyId, Step: 5),
        new("transfer", PageKey.Transfer, async s => (await s.GetRequiredService<IOccupancyService>().GetListAsync(new OccupancyQuery(Status: OccupancyStatus.Active, PageSize: 1))).Items[0].OccupancyId, Step: 1),
        // Phase 4
        new("utilities", PageKey.Utilities),
        new("utilities-meters", PageKey.Utilities, Tab: 1),
        new("billing", PageKey.Billing),
        new("billing-room", PageKey.BillingRoom, async s => await BillableArgs(s)),
        new("invoices", PageKey.Invoices,
            Extra: async s =>
            {
                var invoice = await OverdueInvoice(s);
                _ = s.GetRequiredService<IDialogService>().ShowAsync<bool>(new RecordPaymentDialogViewModel(s.GetRequiredService<IPaymentService>(), s.GetRequiredService<IDialogService>(),
                    s.GetRequiredService<IClock>(), invoice.TenantId, invoice.Id));
            }, ExtraName: "dialog-record-payment"),
        new("invoices-debt", PageKey.Invoices, Tab: 1),
        new("invoice-detail", PageKey.InvoiceDetail, async s => (await OverdueInvoice(s)).Id,
            Extra: async s =>
            {
                var invoices = s.GetRequiredService<IInvoiceService>();
                var detail = await invoices.GetDetailAsync((await OverdueInvoice(s)).Id);
                _ = s.GetRequiredService<IDialogService>().ShowAsync<object>(new InvoicePrintDialogViewModel(detail!, invoices.GetPrintHeader()));
            }, ExtraName: "dialog-print"),
        new("payments", PageKey.Payments),
        new("payment-detail", PageKey.PaymentDetail, async s => (await s.GetRequiredService<IPaymentService>().GetListAsync(new PaymentQuery(Filter: "Completed", PageSize: 1))).Items[0].Id),
        new("deposits", PageKey.Deposits),
        new("deposits-ledger", PageKey.Deposits, Tab: 1),
        new("finance", PageKey.Finance,
            Extra: s =>
            {
                _ = s.GetRequiredService<IDialogService>().ShowAsync<bool>(new CashEntryDialogViewModel(s.GetRequiredService<IFinanceService>(), s.GetRequiredService<IOccupancyService>(),
                    s.GetRequiredService<ILookupService>(), s.GetRequiredService<IClock>(), CashDirection.Expense, null));
                return Task.CompletedTask;
            }, ExtraName: "dialog-cash-entry"),
        new("finance-categories", PageKey.Finance, Tab: 1),
        new("reports", PageKey.Reports),
        new("reports-properties", PageKey.Reports, Tab: 1),
        // Phase 5
        new("tickets", PageKey.Tickets,
            Extra: s =>
            {
                _ = s.GetRequiredService<IDialogService>().ShowAsync<bool>(new TicketEditorDialogViewModel(s.GetRequiredService<ITicketService>(), s.GetRequiredService<ILookupService>(),
                    s.GetRequiredService<IOccupancyService>(), s.GetRequiredService<ITenantService>(), null, null));
                return Task.CompletedTask;
            }, ExtraName: "dialog-ticket-new"),
        new("ticket-detail", PageKey.TicketDetail, s => Task.FromResult<object?>(BusyTicketId(s))),
        new("assets", PageKey.Assets),
        new("asset-detail", PageKey.AssetDetail, s => Task.FromResult<object?>(RoomAssetId(s)),
            Extra: s =>
            {
                var asset = s.GetRequiredService<IDataContext>().Assets.GetById(RoomAssetId(s))!;
                _ = s.GetRequiredService<IDialogService>().ShowAsync<bool>(new AssetMaintenanceDialogViewModel(s.GetRequiredService<IAssetService>(), asset, s.GetRequiredService<IClock>().Today));
                return Task.CompletedTask;
            }, ExtraName: "dialog-maintenance"),
        new("notifications", PageKey.Notifications),
        new("users", PageKey.Users),
        new("users-permissions", PageKey.Users, Tab: 1),
        new("users-audit", PageKey.Users, Tab: 2),
        new("settings", PageKey.Settings),
        new("settings-billing", PageKey.Settings, _ => Task.FromResult<object?>("Billing")),
        new("settings-templates", PageKey.Settings, _ => Task.FromResult<object?>("EmailTemplates")),
        new("website", PageKey.Website),
        // Phase 6
        new("ai", PageKey.Ai, async _ =>
            {
                var chat = ShellScope().GetRequiredService<Features.Ai.AiChatViewModel>();
                await chat.AskSuggestionCommand.ExecuteAsync("Tổng quan hôm nay");
                await chat.AskSuggestionCommand.ExecuteAsync("Hóa đơn chưa thanh toán");
                return null;
            }, Scroll: false,
            Extra: async _ =>
            {
                var shell = ShellScope().GetRequiredService<Features.Shell.ShellViewModel>();
                await ShellScope().GetRequiredService<INavigationService>().NavigateAsync(PageKey.Dashboard, root: true);
                shell.AiChat.NewConversationCommand.Execute(null);
                await shell.AiChat.AskSuggestionCommand.ExecuteAsync("Phòng trống");
                shell.IsAiPanelOpen = true;
            }, ExtraName: "ai-panel"),
    ];

    private static IServiceProvider ShellScope() => App.Services.GetRequiredService<SessionService>().Scope?.ServiceProvider
        ?? throw new InvalidOperationException("Chưa có phiên đăng nhập.");

    private static IDrawerService ShellDrawer() => ShellScope().GetRequiredService<IDrawerService>();

    private static int FirstPropertyId(IServiceProvider services) =>
        services.GetRequiredService<ILookupService>().GetProperties().OrderBy(p => p.Id).First().Id;

    /// <summary>Hợp đồng có nhiều phiên bản nhất (đã gia hạn/điều chỉnh) để ảnh chụp có lịch sử phiên bản.</summary>
    private static int RenewedContractId(IServiceProvider services) =>
        services.GetRequiredService<IDataContext>().Contracts.Find(c => c.Status == ContractStatus.Active).OrderByDescending(c => c.Versions.Count).First().Id;

    private static async Task<int> StayingTenantId(IServiceProvider services)
    {
        var list = await services.GetRequiredService<ITenantService>().GetListAsync(new TenantQuery(Residency: TenantResidency.Staying, PageSize: 50));
        return (list.Items.FirstOrDefault(t => t.Outstanding > 0) ?? list.Items[0]).Id;
    }

    /// <summary>Ticket đang mở có nhiều hội thoại nhất.</summary>
    private static int BusyTicketId(IServiceProvider services) =>
        services.GetRequiredService<IDataContext>().Tickets.Find(t => t.Status == TicketStatus.InProgress || t.Status == TicketStatus.AwaitingParts || t.Status == TicketStatus.Acknowledged)
            .OrderByDescending(t => t.Messages.Count).First().Id;

    private static int RoomAssetId(IServiceProvider services) =>
        services.GetRequiredService<IDataContext>().Assets.Find(a => a.RoomId != null && a.MaintenanceIntervalMonths > 0 && a.History.Count > 2).OrderBy(a => a.Id).First().Id;

    private static async Task<InvoiceRow> OverdueInvoice(IServiceProvider services)
    {
        var invoices = services.GetRequiredService<IInvoiceService>();
        var overdue = await invoices.GetListAsync(new InvoiceQuery(Filter: "Overdue", PageSize: 1));
        return overdue.Items.FirstOrDefault() ?? (await invoices.GetListAsync(new InvoiceQuery(Filter: "unpaid", PageSize: 1))).Items[0];
    }

    private static async Task<object?> BillableArgs(IServiceProvider services)
    {
        var period = BillingMonth.FromDate(services.GetRequiredService<IClock>().Today);
        var rows = await services.GetRequiredService<IBillingService>().GetPeriodAsync(period, null, null);
        var row = rows.FirstOrDefault(r => r.State == "ready") ?? rows.FirstOrDefault(r => r.InvoiceId is null) ?? rows[0];
        return new BillingRoomArgs(row.OccupancyId, period);
    }

    private static async Task<int> OccupiedRoomId(IServiceProvider services)
    {
        var list = await services.GetRequiredService<IRoomService>().GetListAsync(new RoomQuery(Status: RoomStatus.Occupied, PageSize: 50));
        // Ưu tiên phòng có nhiều dữ liệu (công nợ) để ảnh chụp đầy đủ các tab.
        return (list.Items.FirstOrDefault(r => r.Outstanding > 0) ?? list.Items[0]).Id;
    }
}
