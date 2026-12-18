using SmartRent.Core.Common;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

public interface IFinancialQueries
{
    IReadOnlyList<InvoiceTotals> Totals(int[] scope, BillingMonth from, BillingMonth to, DateOnly today);
    IReadOnlyList<Invoice> OpenInvoices(int[] scope, BillingMonth current);
    Task<ReportData> ReportAsync(int[] scope, bool company, BillingMonth from, BillingMonth to, DateOnly today, CancellationToken ct);
}

// Period is null for outstanding balances outside the reporting window.
public sealed class InvoiceTotals
{
    public int PropertyId { get; init; }
    public int RoomId { get; init; }
    public DateOnly? Period { get; init; }
    public decimal Revenue { get; init; }
    public decimal Rent { get; init; }
    public decimal Utilities { get; init; }
    public decimal Collected { get; init; }
    public decimal Outstanding { get; init; }
    public int Invoices { get; init; }
    public int Due { get; init; }
    public int OnTime { get; init; }
}
