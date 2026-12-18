using SmartRent.Core.Domain;

namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    private sealed class Allocation
    {
        public int InvoiceId { get; set; }
        public int PaymentId { get; set; }
        public decimal Amount { get; set; }
        public DateTime ReceivedAt { get; set; }
        public string Status { get; set; } = "";
    }

    private IQueryable<Allocation> Allocations => Database.Database.SqlQuery<Allocation>($"""
        SELECT invoice_id AS InvoiceId, payment_id AS PaymentId, amount AS Amount, received_at AS ReceivedAt, status AS Status
        FROM dbo.v_payment_allocations
        """);
    public IReadOnlyList<Payment> PaymentsFor(int invoiceId) => Rows<Payment>()
        .Where(p => Allocations.Any(a => a.InvoiceId == invoiceId && a.PaymentId == p.Id)).ToList();

    private sealed class BalanceRow
    {
        public int Id { get; set; }
        public int PropertyId { get; set; }
        public int TenantId { get; set; }
        public int OccupancyId { get; set; }
        public int RoomId { get; set; }
        public DateOnly Period { get; set; }
        public DateOnly Due { get; set; }
        public string Status { get; set; } = "";
        public decimal Total { get; set; }
        public decimal Paid { get; set; }
        public decimal Outstanding { get; set; }
    }

    private IQueryable<BalanceRow> Balances => Database.Database.SqlQuery<BalanceRow>($"""
        SELECT i.id AS Id, i.property_id AS PropertyId, i.tenant_id AS TenantId, i.occupancy_id AS OccupancyId,
            i.room_id AS RoomId, i.period AS Period, i.due_date AS Due, i.status AS Status,
            b.total AS Total, b.paid AS Paid, b.outstanding AS Outstanding
        FROM dbo.invoices i JOIN dbo.v_invoice_balances b ON b.id=i.id
        """);

    public async Task<InvoiceCounts> InvoiceCountsAsync(int[] scope, BillingMonth? month, DateOnly today, CancellationToken ct)
    {
        var rows = Balances.Where(b => scope.Contains(b.PropertyId) && b.Status != "Draft");
        if (month.HasValue) rows = rows.Where(b => b.Period == month.Value.FirstDay);
        var totals = await rows.GroupBy(b => 1).Select(g => new InvoiceCounts(g.Count(),
            g.Count(b => b.Outstanding > 0 && b.Due >= today && b.Paid == 0),
            g.Count(b => b.Outstanding > 0 && b.Due >= today && b.Paid > 0),
            g.Count(b => b.Outstanding > 0 && b.Due < today),
            g.Count(b => b.Status == "Issued" && b.Outstanding == 0),g.Count(b => b.Status == "Cancelled"),
            g.Sum(b => b.Status == "Issued" ? b.Total : 0),g.Sum(b => b.Status == "Issued" ? b.Total-b.Outstanding : 0),
            g.Sum(b => b.Outstanding),g.Sum(b => b.Due < today ? b.Outstanding : 0))).SingleOrDefaultAsync(ct);
        return totals ?? new InvoiceCounts(0,0,0,0,0,0,0,0,0,0);
    }

    public (decimal Outstanding, int Overdue) Balance(int? roomId, int? tenantId, int? occupancyId, DateOnly today)
    {
        var rows = Balances.Where(b => b.Outstanding > 0);
        if (roomId.HasValue) rows = rows.Where(b => b.RoomId == roomId);
        if (tenantId.HasValue) rows = rows.Where(b => b.TenantId == tenantId);
        if (occupancyId.HasValue) rows = rows.Where(b => b.OccupancyId == occupancyId);
        var total = rows.GroupBy(b => 1).Select(g => new { Debt = g.Sum(b => b.Outstanding),
            Late = g.Count(b => b.Due < today) }).SingleOrDefault();
        return (total?.Debt ?? 0, total?.Late ?? 0);
    }

    private readonly Dictionary<int,(decimal Paid,DateTime? Last)> payments = [];
    internal void LoadPayments(int[] ids)
    {
        var amounts = Allocations.Where(a => ids.Contains(a.InvoiceId) && a.Status == "Completed")
            .GroupBy(a => a.InvoiceId).Select(g => new { Id = g.Key, Paid = g.Sum(a => a.Amount), Last = g.Max(a => a.ReceivedAt) });
        foreach (var id in ids) payments[id] = (0, null);
        foreach (var row in amounts) payments[row.Id] = (row.Paid, row.Last);
    }

    public LedgerIndex Ledger() => new(id =>
    {
        if (!payments.ContainsKey(id)) LoadPayments([id]);
        return payments[id];
    });
}
