using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Domain;

/// <summary>
/// Chỉ mục số tiền đã thanh toán hợp lệ theo hóa đơn — nguồn duy nhất cho “đã thu/còn nợ”.
/// Công nợ = Tổng phải thu hợp lệ − Tổng thanh toán hợp lệ đã phân bổ.
/// </summary>
public sealed class LedgerIndex
{
    private readonly Dictionary<int, decimal> _paid = [];
    private readonly Dictionary<int, DateTime> _lastPaidAt = [];

    public LedgerIndex(IEnumerable<Payment> payments)
    {
        foreach (var payment in payments.Where(p => p.IsValid))
        {
            foreach (var allocation in payment.Allocations)
            {
                _paid[allocation.InvoiceId] = _paid.GetValueOrDefault(allocation.InvoiceId) + allocation.Amount;
                if (!_lastPaidAt.TryGetValue(allocation.InvoiceId, out var last) || payment.ReceivedAt > last)
                    _lastPaidAt[allocation.InvoiceId] = payment.ReceivedAt;
            }
        }
    }

    private readonly Func<int, (decimal Paid, DateTime? Last)>? load;
    internal LedgerIndex(Func<int, (decimal Paid, DateTime? Last)> load) => this.load = load;
    public decimal PaidFor(int invoiceId)
    {
        if (load != null && !_paid.ContainsKey(invoiceId))
        {
            var (paid, last) = load(invoiceId);
            _paid[invoiceId] = paid;
            if (last.HasValue) _lastPaidAt[invoiceId] = last.Value;
        }
        return _paid.GetValueOrDefault(invoiceId);
    }

    public DateTime? LastPaidAt(int invoiceId)
    {
        _ = PaidFor(invoiceId);
        return _lastPaidAt.TryGetValue(invoiceId, out var d) ? d : null;
    }

    /// <summary>Đã thu được ghi nhận cho hóa đơn hợp lệ (không vượt tổng).</summary>
    public decimal Collected(Invoice invoice) => invoice.IsReceivable ? Math.Min(PaidFor(invoice.Id), invoice.Total) : 0;

    public decimal Outstanding(Invoice invoice) => invoice.IsReceivable ? Math.Max(0, invoice.Total - PaidFor(invoice.Id)) : 0;

    public InvoiceDisplayStatus StatusOf(Invoice invoice, DateOnly today) =>
        InvoiceRules.DisplayStatus(invoice, PaidFor(invoice.Id), today);

    public bool IsOverdue(Invoice invoice, DateOnly today) => StatusOf(invoice, today) == InvoiceDisplayStatus.Overdue;
}

/// <summary>
/// Định nghĩa tài chính thống nhất cho Dashboard, Báo cáo, Hóa đơn và AI.
/// <list type="bullet">
/// <item>Doanh thu theo kỳ: Σ tổng hóa đơn đã phát hành (không tính đã hủy/nháp) có kỳ trong khoảng.</item>
/// <item>Đã thu của kỳ: Σ phần đã thanh toán (≤ tổng) của các hóa đơn thuộc kỳ.</item>
/// <item>Thực thu: Σ giao dịch hợp lệ theo NGÀY GIAO DỊCH, không gồm cấn trừ cọc.</item>
/// <item>Công nợ: Σ phần còn lại của hóa đơn hợp lệ.</item>
/// <item>Tiền cọc đang giữ: số dư sổ cọc — KHÔNG phải doanh thu.</item>
/// <item>Dòng tiền vận hành: thực thu + thu khác − chi phí (theo ngày).</item>
/// <item>Kết quả vận hành tạm tính: doanh thu theo kỳ − chi phí trong cùng tháng (không phải lợi nhuận kế toán).</item>
/// </list>
/// </summary>
public static class FinanceMetrics
{
    public static IEnumerable<Invoice> ReceivableInPeriods(IEnumerable<Invoice> invoices, BillingMonth from, BillingMonth to) =>
        invoices.Where(i => i.IsReceivable && i.Period >= from && i.Period <= to);

    public static decimal Revenue(IEnumerable<Invoice> invoices, BillingMonth from, BillingMonth to) =>
        ReceivableInPeriods(invoices, from, to).Sum(i => i.Total);

    public static decimal RentRevenue(IEnumerable<Invoice> invoices, BillingMonth from, BillingMonth to) =>
        ReceivableInPeriods(invoices, from, to).SelectMany(i => i.Items).Where(x => x.Kind == InvoiceItemKind.Rent).Sum(x => x.Amount);

    public static decimal CollectedForPeriods(IEnumerable<Invoice> invoices, LedgerIndex ledger, BillingMonth from, BillingMonth to) =>
        ReceivableInPeriods(invoices, from, to).Sum(ledger.Collected);

    public static decimal Outstanding(IEnumerable<Invoice> invoices, LedgerIndex ledger) =>
        invoices.Where(i => i.IsReceivable).Sum(ledger.Outstanding);

    public static decimal OverdueAmount(IEnumerable<Invoice> invoices, LedgerIndex ledger, DateOnly today) =>
        invoices.Where(i => ledger.IsOverdue(i, today)).Sum(ledger.Outstanding);

    public static decimal CashInflow(IEnumerable<Payment> payments, DateOnly from, DateOnly to) =>
        payments.Where(p => p.IsCashInflow && InRange(p.ReceivedAt, from, to)).Sum(p => p.Amount);

    public static decimal OtherIncome(IEnumerable<CashEntry> entries, DateOnly from, DateOnly to) =>
        entries.Where(e => !e.IsVoided && e.Direction == CashDirection.Income && e.Date >= from && e.Date <= to).Sum(e => e.Amount);

    public static decimal Expenses(IEnumerable<CashEntry> entries, DateOnly from, DateOnly to) =>
        entries.Where(e => !e.IsVoided && e.Direction == CashDirection.Expense && e.Date >= from && e.Date <= to).Sum(e => e.Amount);

    public static decimal DepositsHeld(IEnumerable<DepositTransaction> transactions) =>
        transactions.Sum(t => t.SignedAmount);

    /// <summary>Tỷ lệ thanh toán đúng hạn: hóa đơn đã tất toán trước/đúng hạn / hóa đơn đến hạn trong khoảng.</summary>
    public static decimal OnTimeRate(IEnumerable<Invoice> invoices, LedgerIndex ledger, BillingMonth from, BillingMonth to, DateOnly today)
    {
        var due = ReceivableInPeriods(invoices, from, to).Where(i => i.DueDate < today || ledger.Outstanding(i) == 0).ToList();
        if (due.Count == 0) return 0;
        var onTime = due.Count(i => ledger.Outstanding(i) == 0 && ledger.LastPaidAt(i.Id) is { } paidAt && DateOnly.FromDateTime(paidAt) <= i.DueDate);
        return (decimal)onTime / due.Count;
    }

    private static bool InRange(DateTime value, DateOnly from, DateOnly to)
    {
        var d = DateOnly.FromDateTime(value);
        return d >= from && d <= to;
    }
}

public static class OccupancyRules
{
    /// <summary>
    /// “Đã thanh toán đến”: ngày cuối của kỳ liên tiếp xa nhất mà mọi hóa đơn hợp lệ của đợt thuê đã tất toán.
    /// Được TÍNH từ chứng từ, nên bấm thu lặp không làm thay đổi kết quả.
    /// </summary>
    public static DateOnly? PaidThrough(IEnumerable<Invoice> occupancyInvoices, LedgerIndex ledger)
    {
        DateOnly? result = null;
        foreach (var group in occupancyInvoices.Where(i => i.IsReceivable).GroupBy(i => i.Period).OrderBy(g => g.Key))
        {
            if (group.Any(i => ledger.Outstanding(i) > 0)) break;
            result = group.Key.LastDay;
        }
        return result;
    }

    public static TenantResidency Residency(Tenant tenant, IEnumerable<Occupancy> tenantOccupancies)
    {
        if (tenant.IsArchived) return TenantResidency.Archived;
        var list = tenantOccupancies.ToList();
        if (list.Any(o => o.IsActive)) return TenantResidency.Staying;
        return list.Count == 0 ? TenantResidency.NeverAssigned : TenantResidency.MovedOut;
    }
}
