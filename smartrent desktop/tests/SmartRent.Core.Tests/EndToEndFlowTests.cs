using Microsoft.Extensions.DependencyInjection;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Tests;

/// <summary>
/// Luồng xuyên module (FLOW 01–05, 09, 12 trong DEMO_SCENARIOS.md) ở tầng service: dữ liệu tạo ở một màn hình
/// phải xuất hiện đúng ở danh sách, tính tiền, công nợ, dashboard và báo cáo với cùng định nghĩa KPI.
/// </summary>
public class EndToEndFlowTests
{
    private static readonly DateTime Now = new(2026, 10, 15, 10, 30, 0);
    private static DateOnly Today => DateOnly.FromDateTime(Now);
    private static BillingMonth Current => BillingMonth.FromDate(Today);

    private static async Task<ServiceProvider> LoginAsync()
    {
        var sp = DemoDataConsistencyTests.Build(Now);
        Assert.True((await sp.GetRequiredService<IAuthService>().LoginAsync("owner@smartrent.test", DemoSeeder.DemoPassword)).Success);
        return sp;
    }

    private static Task<DashboardData> DashboardAsync(ServiceProvider sp) =>
        sp.GetRequiredService<IDashboardService>().GetAsync(new DashboardFilter(null, PeriodMode.Month, Current, Current.Year, Today, Today));

    [Fact]
    public async Task Flow01_to_05_new_property_room_tenant_checkin_invoice_partial_then_full_payment()
    {
        using var sp = await LoginAsync();
        var data = sp.GetRequiredService<IDataContext>();
        var before = await DashboardAsync(sp);

        // FLOW 01 — cơ sở → tầng → phòng → giá
        var property = await sp.GetRequiredService<IPropertyService>().CreateAsync(
            new PropertyInput("MOON", "SmartRent Moon", "1 Đường A", "Phường B", "TP. Hồ Chí Minh", null, null, null, Today.AddDays(-30), "#2563EB"),
            new TariffInput(Today.AddDays(-30), 4_000, 25_000, 150_000, 100_000, 30_000, 0, 5, [], "Bảng giá đầu"), 2);
        Assert.True(property.Success, property.ErrorSummary);
        var room = await sp.GetRequiredService<IRoomService>().CreateAsync(new RoomInput(property.Value, null, "M101", null, RoomType.Studio, 25, 2, null, 3_600_000, 3_600_000,
            true, null, [], [], [], null, null, [], RoomStatus.Available, null, 100, 10, null));
        Assert.True(room.Success, room.ErrorSummary);
        var rooms = await sp.GetRequiredService<IRoomService>().GetListAsync(new RoomQuery(Search: "M101"));
        Assert.Single(rooms.Items);
        Assert.Equal(before.RoomCount + 1, (await DashboardAsync(sp)).RoomCount);

        // FLOW 02 — khách → nhận phòng với hợp đồng mới + cọc → phòng Đang thuê
        var tenant = await sp.GetRequiredService<ITenantService>().CreateAsync(new TenantInput("Khách Kiểm Thử", "0900 765 432", "kiem.thu@mail.test", null, Gender.Male,
            IdDocumentType.Cccd, "099300765432", new DateOnly(2024, 1, 1), "Demo", null, null, null, null, null, null, null, [], null));
        Assert.True(tenant.Success, tenant.ErrorSummary);
        var occupancy = sp.GetRequiredService<IOccupancyService>();
        var handover = occupancy.GetRoomHandover(room.Value, Today.AddDays(-10));
        var start = Today.AddDays(-10);
        var checkIn = await occupancy.CheckInAsync(new CheckInInput(tenant.Value, room.Value, start, ContractMode.CreateNew, null,
            new ContractTermsInput(start, 12, ContractRules.EndDate(start, 12), 3_600_000, 3_600_000, 150_000, false, 0, 0, 5, null),
            start, 3_600_000, PaymentMethod.BankTransfer, handover.LastElectricity, handover.LastWater, handover.Assets, [], new Dictionary<string, decimal>(), null));
        Assert.True(checkIn.Success, checkIn.ErrorSummary);
        Assert.Equal(RoomStatus.Occupied, data.Rooms.GetById(room.Value)!.Status);
        var stay = data.Occupancies.Find(o => o.RoomId == room.Value && o.IsActive).Single();
        Assert.Equal(3_600_000, (await sp.GetRequiredService<IDepositService>().GetBalancesAsync(new DepositQuery(Filter: "all"))).Single(b => b.OccupancyId == stay.Id).Summary.Held);

        // FLOW 03 — tính tiền kỳ hiện tại: nhận phòng giữa kỳ → tiền phòng theo ngày, điện nước tính kỳ sau → phát hành
        var billing = sp.GetRequiredService<IBillingService>();
        var preview = (await billing.PreviewAsync(stay.Id, Current))!;
        Assert.True(preview.CanIssue, preview.BlockReason);
        Assert.True(preview.BilledDays < preview.DaysInMonth);
        Assert.Null(preview.Electricity);
        var issued = await billing.IssueAsync(stay.Id, Current, null, Today, null);
        Assert.True(issued.Success, issued.ErrorSummary);
        Assert.False((await billing.IssueAsync(stay.Id, Current, null, Today, null)).Success); // không phát hành trùng
        var invoice = data.Invoices.GetById(issued.Value)!;
        Assert.Equal(preview.Total, invoice.Total);

        // FLOW 04/05 — thu một phần → còn nợ; thu phần còn lại → Đã thanh toán; dashboard/công nợ cùng định nghĩa
        var payments = sp.GetRequiredService<IPaymentService>();
        var invoiceService = sp.GetRequiredService<IInvoiceService>();
        var outstandingBefore = (await invoiceService.GetCountsAsync(null, null)).Outstanding;
        var part = await payments.RecordAsync(new PaymentInput(tenant.Value, 1_000_000, PaymentMethod.Cash, Now, null, null, [], "flow-1"));
        Assert.True(part.Success, part.ErrorSummary);
        Assert.Equal(InvoiceDisplayStatus.PartiallyPaid, (await invoiceService.GetDetailAsync(invoice.Id))!.Row.Status);
        Assert.Equal(outstandingBefore - 1_000_000, (await invoiceService.GetCountsAsync(null, null)).Outstanding);
        Assert.Equal((await invoiceService.GetCountsAsync(null, null)).Outstanding, (await DashboardAsync(sp)).Outstanding);

        var rest = invoice.Total - 1_000_000;
        var full = await payments.RecordAsync(new PaymentInput(tenant.Value, rest, PaymentMethod.BankTransfer, Now, "FT-FLOW-2", null, [], "flow-2"));
        Assert.True(full.Success, full.ErrorSummary);
        Assert.Equal(InvoiceDisplayStatus.Paid, (await invoiceService.GetDetailAsync(invoice.Id))!.Row.Status);
        // Gửi lại cùng khóa chống trùng không tạo giao dịch thứ hai.
        var replay = await payments.RecordAsync(new PaymentInput(tenant.Value, rest, PaymentMethod.BankTransfer, Now, "FT-FLOW-2", null, [], "flow-2"));
        Assert.Equal(full.Value, replay.Value);
        Assert.Equal(2, data.Payments.Find(p => p.TenantId == tenant.Value).Count);
    }

    [Fact]
    public async Task Flow09_new_tariff_does_not_change_issued_invoices()
    {
        using var sp = await LoginAsync();
        var data = sp.GetRequiredService<IDataContext>();
        var issued = data.Invoices.Find(i => i.Status == InvoiceStatus.Issued && i.Period == Current).First();
        var totalBefore = issued.Total;
        var tariff = await sp.GetRequiredService<IPropertyService>().AddTariffAsync(issued.PropertyId,
            new TariffInput(Today.AddDays(1), 9_000, 40_000, 300_000, 200_000, 50_000, 0, 5, [], "Tăng giá thử nghiệm"));
        Assert.True(tariff.Success, tariff.ErrorSummary);
        Assert.Equal(totalBefore, data.Invoices.GetById(issued.Id)!.Total);
        Assert.Equal(totalBefore, (await sp.GetRequiredService<IInvoiceService>().GetDetailAsync(issued.Id))!.Row.Total);
    }

    [Fact]
    public async Task Flow12_cash_entry_updates_dashboard_and_report_with_same_numbers()
    {
        using var sp = await LoginAsync();
        var finance = sp.GetRequiredService<IFinanceService>();
        var before = await DashboardAsync(sp);
        var reportBefore = await sp.GetRequiredService<IReportService>().GetAsync(Current, Current, null);
        var category = finance.GetCategories(CashDirection.Expense).First();
        var property = sp.GetRequiredService<IDataContext>().Properties.GetAll().First();
        var created = await finance.CreateEntryAsync(new CashEntryInput(CashDirection.Expense, category.Id, 750_000, Today, property.Id, null, "Mua bóng đèn hành lang",
            PaymentMethod.Cash, "Cửa hàng điện", null));
        Assert.True(created.Success, created.ErrorSummary);
        var after = await DashboardAsync(sp);
        var reportAfter = await sp.GetRequiredService<IReportService>().GetAsync(Current, Current, null);
        Assert.Equal(before.Expenses + 750_000, after.Expenses);
        Assert.Equal(reportBefore.Expenses + 750_000, reportAfter.Expenses);
        Assert.Equal(after.Expenses, reportAfter.Expenses);
        Assert.Equal(after.Revenue, reportAfter.Revenue);
    }

    [Fact]
    public async Task Dashboard_kpis_match_list_counts()
    {
        using var sp = await LoginAsync();
        var dash = await DashboardAsync(sp);
        var invoiceCounts = await sp.GetRequiredService<IInvoiceService>().GetCountsAsync(null, null);
        Assert.Equal(invoiceCounts.Overdue, dash.OverdueCount);
        Assert.Equal(invoiceCounts.OverdueAmount, dash.OverdueAmount);
        var tickets = await sp.GetRequiredService<ITicketService>().GetCountsAsync(null);
        Assert.Equal(tickets.Open, dash.OpenTickets);
        var available = await sp.GetRequiredService<IRoomService>().GetListAsync(new RoomQuery(Status: RoomStatus.Available, PageSize: 200));
        Assert.Equal(available.TotalCount, dash.AvailableRooms);
        var deposits = await sp.GetRequiredService<IDepositService>().GetTotalsAsync(null);
        Assert.Equal(deposits.Held, dash.DepositsHeld);
    }
}
