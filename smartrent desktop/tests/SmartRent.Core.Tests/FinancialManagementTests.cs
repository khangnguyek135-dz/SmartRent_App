using Microsoft.Extensions.DependencyInjection;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Tests;

/// <summary>Điện nước, tính tiền, hóa đơn, giao dịch, cọc, thu chi, báo cáo (Phase 4).</summary>
public class FinancialManagementTests
{
    private static readonly DateTime Now = new(2026, 10, 15, 10, 30, 0);
    private static DateOnly Today => DateOnly.FromDateTime(Now);
    private static BillingMonth Current => BillingMonth.FromDate(Today);

    private static async Task<ServiceProvider> LoginAsync(string email = "owner@smartrent.test")
    {
        var sp = DemoDataConsistencyTests.Build(Now);
        Assert.True((await sp.GetRequiredService<IAuthService>().LoginAsync(email, DemoSeeder.DemoPassword)).Success);
        return sp;
    }

    private static IDataContext Data(ServiceProvider sp) => sp.GetRequiredService<IDataContext>();

    /// <summary>Lưu trú cần hóa đơn kỳ hiện tại nhưng chưa có chỉ số: nhập chỉ số (+50 kWh, +4 m³) để sẵn sàng phát hành.</summary>
    private static async Task<BillingRow> ReadyRowAsync(ServiceProvider sp)
    {
        var billing = sp.GetRequiredService<IBillingService>();
        var row = (await billing.GetPeriodAsync(Current, null, null)).First(r => r.State == "missing-readings");
        var utility = (await sp.GetRequiredService<IUtilityService>().GetPeriodAsync(Current, null, row.RoomCode)).First(u => u.RoomId == row.RoomId);
        var saved = await sp.GetRequiredService<IUtilityService>().SaveReadingsAsync(Current,
        [
            new ReadingEntry(row.RoomId, MeterKind.Electricity, utility.Electricity!.Previous + 50),
            new ReadingEntry(row.RoomId, MeterKind.Water, utility.Water!.Previous + 4)
        ]);
        Assert.True(saved.Success, saved.Message);
        return (await billing.GetPeriodAsync(Current, null, null)).First(r => r.OccupancyId == row.OccupancyId);
    }

    [Fact]
    public async Task Reading_below_previous_is_rejected_and_edit_of_confirmed_requires_reason()
    {
        using var sp = await LoginAsync();
        var utility = sp.GetRequiredService<IUtilityService>();
        var row = (await utility.GetPeriodAsync(Current, null, null)).First(r => r.Status == "missing" && r.Electricity is not null);
        var low = await utility.SaveReadingsAsync(Current, [new ReadingEntry(row.RoomId, MeterKind.Electricity, row.Electricity!.Previous - 1)]);
        Assert.False(low.Success);

        Assert.True((await utility.SaveReadingsAsync(Current, [new ReadingEntry(row.RoomId, MeterKind.Electricity, row.Electricity.Previous + 30)])).Success);
        Assert.True((await utility.ConfirmReadingsAsync(Current, [row.RoomId])).Success);
        var noReason = await utility.SaveReadingsAsync(Current, [new ReadingEntry(row.RoomId, MeterKind.Electricity, row.Electricity.Previous + 35)]);
        Assert.False(noReason.Success);
        var withReason = await utility.SaveReadingsAsync(Current, [new ReadingEntry(row.RoomId, MeterKind.Electricity, row.Electricity.Previous + 35, null, "Ghi nhầm số")]);
        Assert.True(withReason.Success, withReason.Message);
        var reading = Data(sp).Readings.Find(r => r.RoomId == row.RoomId && r.Period == Current && r.Kind == MeterKind.Electricity).Single();
        Assert.Single(reading.Revisions);
        Assert.Equal(35, reading.Consumption);
    }

    [Fact]
    public async Task Issued_invoice_locks_readings_and_cannot_be_issued_twice()
    {
        using var sp = await LoginAsync();
        var billing = sp.GetRequiredService<IBillingService>();
        var row = await ReadyRowAsync(sp);
        Assert.Equal("ready", row.State);
        var preview = (await billing.PreviewAsync(row.OccupancyId, Current))!;
        Assert.True(preview.CanIssue, preview.BlockReason);

        var first = await billing.IssueAsync(row.OccupancyId, Current, null, Today, null);
        Assert.True(first.Success, first.Message);
        Assert.Equal(preview.Total, Data(sp).Invoices.GetById(first.Value)!.Total);
        var second = await billing.IssueAsync(row.OccupancyId, Current, null, Today, null);
        Assert.False(second.Success);
        Assert.Single(Data(sp).Invoices.Find(i => i.OccupancyId == row.OccupancyId && i.Period == Current && i.Status != InvoiceStatus.Cancelled));

        var locked = await sp.GetRequiredService<IUtilityService>().SaveReadingsAsync(Current, [new ReadingEntry(row.RoomId, MeterKind.Electricity, 999_999)]);
        Assert.False(locked.Success);
    }

    [Fact]
    public async Task Locked_period_blocks_issue_until_reopened_with_reason()
    {
        using var sp = await LoginAsync();
        var row = await ReadyRowAsync(sp);
        var utility = sp.GetRequiredService<IUtilityService>();
        Assert.True((await utility.ConfirmReadingsAsync(Current, [row.RoomId])).Success);
        foreach (var draft in (await utility.GetPeriodAsync(Current, row.PropertyId, null)).Where(r => r.Status == "entered"))
            await utility.ConfirmReadingsAsync(Current, [draft.RoomId]);
        var lockResult = await utility.LockPeriodAsync(row.PropertyId, Current);
        Assert.True(lockResult.Success, lockResult.Message);
        Assert.False((await sp.GetRequiredService<IBillingService>().IssueAsync(row.OccupancyId, Current, null, Today, null)).Success);
        Assert.False((await utility.UnlockPeriodAsync(row.PropertyId, Current, "")).Success);
        Assert.True((await utility.UnlockPeriodAsync(row.PropertyId, Current, "Bổ sung hóa đơn còn thiếu")).Success);
        Assert.True((await sp.GetRequiredService<IBillingService>().IssueAsync(row.OccupancyId, Current, null, Today, null)).Success);
    }

    [Fact]
    public async Task One_time_fees_are_never_charged_twice_for_the_same_stay()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var row = await ReadyRowAsync(sp);
        var stay = data.Occupancies.GetById(row.OccupancyId)!;
        var charged = data.Invoices.Find(i => i.OccupancyId == stay.Id && i.IsReceivable).SelectMany(i => i.Items)
            .Where(i => i.Kind == InvoiceItemKind.OneTimeFee).Select(i => i.SourceFeeKey).ToHashSet();
        var preview = (await sp.GetRequiredService<IBillingService>().PreviewAsync(stay.Id, Current))!;
        Assert.DoesNotContain(preview.Items, i => i.Kind == InvoiceItemKind.OneTimeFee && charged.Contains(i.SourceFeeKey));
    }

    [Fact]
    public async Task Payment_is_idempotent_and_partial_payments_update_status_from_ledger()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var payments = sp.GetRequiredService<IPaymentService>();
        var invoice = (await sp.GetRequiredService<IInvoiceService>().GetListAsync(new InvoiceQuery(Filter: "unpaid", PageSize: 200))).Items.First(i => i.Outstanding > 100_000);
        var paidThroughBefore = OccupancyRules.PaidThrough(data.Invoices.Find(i => i.OccupancyId == data.Invoices.GetById(invoice.Id)!.OccupancyId), new LedgerIndex(data.Payments.GetAll()));
        var input = new PaymentInput(invoice.TenantId, 100_000, PaymentMethod.Cash, Now, null, null, [new AllocationInput(invoice.Id, 100_000)], "test-key-1");

        var first = await payments.RecordAsync(input);
        Assert.True(first.Success, first.Message);
        var again = await payments.RecordAsync(input);
        Assert.True(again.Success);
        Assert.Equal(first.Value, again.Value);
        Assert.Single(data.Payments.Find(p => p.IdempotencyKey == "test-key-1"));

        var detail = (await sp.GetRequiredService<IInvoiceService>().GetDetailAsync(invoice.Id))!;
        Assert.Equal(invoice.Outstanding - 100_000, detail.Row.Outstanding);
        Assert.True(detail.Row.Status is InvoiceDisplayStatus.PartiallyPaid or InvoiceDisplayStatus.Overdue);
        // Thu một phần không đẩy “đã thanh toán đến” qua kỳ còn nợ.
        var paidThroughAfter = OccupancyRules.PaidThrough(data.Invoices.Find(i => i.OccupancyId == data.Invoices.GetById(invoice.Id)!.OccupancyId), new LedgerIndex(data.Payments.GetAll()));
        Assert.Equal(paidThroughBefore, paidThroughAfter);

        // Bấm lại với khóa mới nhưng cùng số tiền → nghi trùng, phải xác nhận.
        var suspicious = await payments.RecordAsync(input with { IdempotencyKey = "test-key-2" });
        Assert.False(suspicious.Success);
        Assert.Contains(suspicious.Errors, e => e.Field == "possible-duplicate");
    }

    [Fact]
    public async Task Allocation_limit_applies_to_the_sum_per_invoice_and_valid_splits_are_merged()
    {
        using var sp = await LoginAsync();
        var payments = sp.GetRequiredService<IPaymentService>();
        var invoices = sp.GetRequiredService<IInvoiceService>();
        var invoice = (await invoices.GetListAsync(new InvoiceQuery(Filter: "unpaid", PageSize: 200)))
            .Items.First(i => i.Outstanding > 100_000);
        var total = invoice.Outstanding;
        var input = new PaymentInput(invoice.TenantId, total + 1, PaymentMethod.Cash, Now, null, null,
            [new(invoice.Id, total), new(invoice.Id, 1)], "split-per-invoice");
        var invalid = await payments.RecordAsync(input);
        Assert.False(invalid.Success);
        Assert.Contains(invalid.Errors, e => e.Field == "Allocations");
        Assert.Empty(Data(sp).Payments.Find(p => p.IdempotencyKey == input.IdempotencyKey));
        Assert.Equal(total, (await invoices.GetDetailAsync(invoice.Id))!.Row.Outstanding);

        var paid = await payments.RecordAsync(input with
        {
            Amount = total, Allocations = [new(invoice.Id, total - 1), new(invoice.Id, 1)]
        });
        Assert.True(paid.Success, paid.ErrorSummary);
        Assert.Equal(total, Assert.Single(Data(sp).Payments.GetById(paid.Value)!.Allocations).Amount);
        Assert.Equal(0m, (await invoices.GetDetailAsync(invoice.Id))!.Row.Outstanding);
    }

    [Fact]
    public async Task Overpayment_is_rejected_and_void_restores_outstanding()
    {
        using var sp = await LoginAsync();
        var payments = sp.GetRequiredService<IPaymentService>();
        var invoices = sp.GetRequiredService<IInvoiceService>();
        var invoice = (await invoices.GetListAsync(new InvoiceQuery(Filter: "unpaid", PageSize: 200))).Items.First();
        var open = await payments.GetOpenInvoicesAsync(invoice.TenantId);
        var total = open.Sum(i => i.Outstanding);
        Assert.False((await payments.RecordAsync(new PaymentInput(invoice.TenantId, total + 1, PaymentMethod.Cash, Now, null, null, [], "over"))).Success);

        var paid = await payments.RecordAsync(new PaymentInput(invoice.TenantId, total, PaymentMethod.BankTransfer, Now, "FT-TEST", null, [], "full"));
        Assert.True(paid.Success, paid.Message);
        Assert.Empty(await payments.GetOpenInvoicesAsync(invoice.TenantId));
        Assert.True((await payments.VoidAsync(paid.Value, "Nhập nhầm khách")).Success);
        Assert.Equal(total, (await payments.GetOpenInvoicesAsync(invoice.TenantId)).Sum(i => i.Outstanding));
    }

    [Fact]
    public async Task Paid_invoice_cannot_be_cancelled_and_adjustment_cannot_go_below_paid()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var invoices = sp.GetRequiredService<IInvoiceService>();
        var paid = (await invoices.GetListAsync(new InvoiceQuery(Filter: "Paid", PageSize: 1))).Items.Single();
        Assert.False((await invoices.CancelAsync(paid.Id, "Hủy thử hóa đơn đã thu")).Success);
        Assert.False((await invoices.AdjustAsync(paid.Id, -10_000, "Giảm trừ", "Giảm trừ sự cố")).Success);
        Assert.True((await invoices.AdjustAsync(paid.Id, 20_000, "Phụ thu", "Phụ thu vệ sinh")).Success);
        Assert.Equal(paid.Total + 20_000, data.Invoices.GetById(paid.Id)!.Total);
        Assert.Equal(paid.Total, data.Invoices.GetById(paid.Id)!.Subtotal);

        var unpaid = (await invoices.GetListAsync(new InvoiceQuery(Filter: "Pending", PageSize: 200))).Items.FirstOrDefault(i => i.Paid == 0)
                     ?? (await invoices.GetListAsync(new InvoiceQuery(Filter: "Overdue", PageSize: 200))).Items.First(i => i.Paid == 0);
        var before = (await invoices.GetCountsAsync(null, null)).Outstanding;
        Assert.True((await invoices.CancelAsync(unpaid.Id, "Lập sai kỳ hóa đơn")).Success);
        var after = (await invoices.GetCountsAsync(null, null)).Outstanding;
        Assert.Equal(before - unpaid.Outstanding, after);
    }

    [Fact]
    public async Task Overdue_invoices_are_never_auto_cancelled()
    {
        using var sp = await LoginAsync();
        var overdue = (await sp.GetRequiredService<IInvoiceService>().GetListAsync(new InvoiceQuery(Filter: "Overdue", PageSize: 200))).Items;
        Assert.NotEmpty(overdue);
        Assert.All(overdue, i => Assert.Equal(InvoiceStatus.Issued, Data(sp).Invoices.GetById(i.Id)!.Status));
    }

    [Fact]
    public async Task Deposit_offset_is_not_cash_inflow_and_refund_cannot_exceed_held()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var deposits = sp.GetRequiredService<IDepositService>();
        var balance = (await deposits.GetBalancesAsync(new DepositQuery(Filter: "held"))).First(b => b.StayStatus == OccupancyStatus.Active
            && data.Invoices.Find(i => i.OccupancyId == b.OccupancyId && i.IsReceivable).Sum(i => new LedgerIndex(data.Payments.GetAll()).Outstanding(i)) > 0);
        Assert.False((await deposits.RecordAsync(balance.OccupancyId, DepositTxnType.Refund, balance.Summary.Held + 1, PaymentMethod.Cash, "Hoàn")).Success);

        var cashBefore = FinanceMetrics.CashInflow(data.Payments.GetAll(), Today, Today);
        var offset = await deposits.OffsetToInvoicesAsync(balance.OccupancyId, 50_000, null);
        Assert.True(offset.Success, offset.Message);
        Assert.Equal(cashBefore, FinanceMetrics.CashInflow(data.Payments.GetAll(), Today, Today));
        var after = (await deposits.GetBalancesAsync(new DepositQuery(Filter: "all"))).First(b => b.OccupancyId == balance.OccupancyId);
        Assert.Equal(balance.Summary.Held - 50_000, after.Summary.Held);

        Assert.True((await deposits.VoidAsync(offset.Value, "Cấn trừ nhầm đợt")).Success);
        var restored = (await deposits.GetBalancesAsync(new DepositQuery(Filter: "all"))).First(b => b.OccupancyId == balance.OccupancyId);
        Assert.Equal(balance.Summary.Held, restored.Summary.Held);
    }

    [Fact]
    public async Task Repair_expense_is_unique_per_ticket_and_summary_uses_shared_definitions()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var finance = sp.GetRequiredService<IFinanceService>();
        var linked = data.CashEntries.Find(e => e.TicketId is not null && !e.IsVoided).First();
        var category = finance.GetCategories(CashDirection.Expense).First();
        var duplicate = await finance.CreateEntryAsync(new CashEntryInput(CashDirection.Expense, category.Id, 100_000, Today, linked.PropertyId, null, "Chi thêm", PaymentMethod.Cash, null, null, linked.TicketId));
        Assert.False(duplicate.Success);

        var from = Current.FirstDay;
        var summary = await finance.GetSummaryAsync(from, Today, null);
        Assert.Equal(summary.RentCollected + summary.OtherIncome - summary.Expenses, summary.NetCashflow);
        Assert.Equal(FinanceMetrics.CashInflow(data.Payments.GetAll(), from, Today), summary.RentCollected);
    }

    [Fact]
    public async Task Report_matches_dashboard_definitions_and_exports_csv()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var report = await sp.GetRequiredService<IReportService>().GetAsync(Current.AddMonths(-2), Current, null);
        var month = report.Months.Last();
        Assert.Equal(FinanceMetrics.Revenue(data.Invoices.GetAll(), Current, Current), month.Revenue);
        var dashboard = await sp.GetRequiredService<IDashboardService>().GetAsync(new DashboardFilter(null, PeriodMode.Month, Current, Current.Year, Today, Today));
        Assert.Equal(dashboard.Revenue, month.Revenue);

        var csv = await sp.GetRequiredService<IReportService>().ExportCsvAsync("months", Current.AddMonths(-2), Current, null);
        Assert.True(csv.Success);
        var lines = csv.Value!.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(4, lines.Length);
        Assert.StartsWith("Kỳ,Doanh thu", lines[0]);
    }

    [Fact]
    public async Task Meter_replacement_carries_unbilled_consumption_to_new_meter()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var utility = sp.GetRequiredService<IUtilityService>();
        var row = (await utility.GetPeriodAsync(Current, null, null)).First(r => r.Status == "missing" && r.Electricity is not null);
        var last = row.Electricity!.Previous;
        var result = await utility.ReplaceMeterAsync(new MeterReplacementInput(row.RoomId, MeterKind.Electricity, Today, last + 20, $"DT-TEST-{row.RoomId}", 0, "Công tơ hỏng"));
        Assert.True(result.Success, result.Message);
        Assert.True((await utility.SaveReadingsAsync(Current, [new ReadingEntry(row.RoomId, MeterKind.Electricity, 15)])).Success);
        var reading = data.Readings.Find(r => r.RoomId == row.RoomId && r.Period == Current && r.Kind == MeterKind.Electricity).Single();
        Assert.Equal(20, reading.CarriedConsumption);
        Assert.Equal(35, reading.Consumption);
    }

    [Fact]
    public async Task Staff_cannot_issue_invoices_or_record_payments()
    {
        using var sp = await LoginAsync("staff@smartrent.test");
        var row = (await sp.GetRequiredService<IBillingService>().GetPeriodAsync(Current, null, null)).FirstOrDefault();
        if (row is not null) Assert.False((await sp.GetRequiredService<IBillingService>().IssueAsync(row.OccupancyId, Current, null, Today, null)).Success);
        Assert.False((await sp.GetRequiredService<IPaymentService>().RecordAsync(new PaymentInput(1, 1000, PaymentMethod.Cash, Now, null, null, [], "staff"))).Success);
    }
}
