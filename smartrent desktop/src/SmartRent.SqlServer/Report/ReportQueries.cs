using System.Text.Json;

namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit : IFinancialQueries
{
    // Group before materializing. Keep older unpaid debt, but exclude it from period revenue.
    private IQueryable<InvoiceTotals> GroupInvoices(int[] scope, BillingMonth from, BillingMonth to, DateOnly today)
    {
        var ids = JsonSerializer.Serialize(scope);
        return Database.Database.SqlQuery<InvoiceTotals>($"""
            SELECT i.property_id AS PropertyId, i.room_id AS RoomId, m.period AS Period,
                SUM(CASE WHEN m.period IS NOT NULL THEN b.total ELSE 0 END) AS Revenue,
                SUM(CASE WHEN m.period IS NOT NULL THEN COALESCE(items.rent,0) ELSE 0 END) AS Rent,
                SUM(CASE WHEN m.period IS NOT NULL THEN COALESCE(items.utilities,0) ELSE 0 END) AS Utilities,
                SUM(CASE WHEN m.period IS NULL THEN 0 WHEN b.paid>b.total THEN b.total ELSE b.paid END) AS Collected,
                SUM(b.outstanding) AS Outstanding, COUNT(m.period) AS Invoices,
                SUM(CASE WHEN m.period IS NOT NULL AND (b.due_date<{today} OR b.outstanding=0) THEN 1 ELSE 0 END) AS Due,
                SUM(CASE WHEN m.period IS NOT NULL AND b.outstanding=0 AND CAST(pay.last_paid AS date)<=b.due_date THEN 1 ELSE 0 END) AS OnTime
            FROM dbo.invoices i JOIN dbo.v_invoice_balances b ON b.id=i.id
            CROSS APPLY (SELECT CASE WHEN i.period BETWEEN {from.FirstDay} AND {to.FirstDay} THEN i.period END AS period) m
            OUTER APPLY (SELECT SUM(CASE WHEN kind='Rent' THEN amount ELSE 0 END) AS rent,
                SUM(CASE WHEN kind IN ('Electricity','Water') THEN amount ELSE 0 END) AS utilities
                FROM dbo.v_invoice_items WHERE invoice_id=i.id) items
            OUTER APPLY (SELECT MAX(received_at) AS last_paid FROM dbo.v_payment_allocations
                WHERE invoice_id=i.id AND status='Completed') pay
            WHERE i.status='Issued' AND i.property_id IN (SELECT CONVERT(int,value) FROM OPENJSON({ids}))
                AND (m.period IS NOT NULL OR b.outstanding>0)
            GROUP BY i.property_id,i.room_id,m.period
            """);
    }

    public IReadOnlyList<InvoiceTotals> Totals(int[] scope, BillingMonth from, BillingMonth to, DateOnly today) =>
        GroupInvoices(scope, from, to, today).ToList();

    public IReadOnlyList<Invoice> OpenInvoices(int[] scope, BillingMonth current)
    {
        var ids = JsonSerializer.Serialize(scope);
        return Database.Set<Invoice>().FromSql($"""
            SELECT i.* FROM dbo.invoices i JOIN dbo.v_invoice_balances b ON i.id=b.id
            WHERE i.property_id IN (SELECT CONVERT(int,value) FROM OPENJSON({ids}))
                AND (b.outstanding>0 OR i.period={current.FirstDay})
            """).AsNoTracking().ToList();
    }

    public async Task<ReportData> ReportAsync(int[] scope, bool company, BillingMonth from, BillingMonth to, DateOnly today, CancellationToken ct)
    {
        if (to < from) (from, to) = (to, from);
        var totals = await GroupInvoices(scope, from, to, today).ToListAsync(ct);
        var start = from.FirstDay;
        var end = to.LastDay;
        var rooms = await (from r in Rows<Room>() join p in Rows<Property>() on r.PropertyId equals p.Id
                           where scope.Contains(r.PropertyId)
                           select new { r.Id, r.PropertyId, r.Code, r.Status, p.Name }).ToListAsync(ct);
        var roomIds = rooms.Select(r => r.Id).ToArray();
        var stays = await Rows<Occupancy>().Where(o => roomIds.Contains(o.RoomId) && o.CheckInDate <= end &&
            (o.CheckOutDate == null || o.CheckOutDate >= start)).Select(o => new { o.RoomId, o.CheckInDate, o.CheckOutDate }).ToListAsync(ct);
        var deposits = await Rows<DepositTransaction>().Where(x => !x.IsVoided && roomIds.Contains(x.RoomId))
            .GroupBy(x => x.RoomId).Select(g => new { Id = g.Key, Held = g.Sum(x =>
                x.Type == DepositTxnType.Received || x.Type == DepositTxnType.TransferIn ? x.Amount : -x.Amount) })
            .ToDictionaryAsync(x => x.Id, x => x.Held, ct);
        var inflows = await Rows<Payment>().Where(x => x.PropertyId.HasValue && scope.Contains(x.PropertyId.Value) &&
            x.Status == PaymentStatus.Completed && x.Method != PaymentMethod.DepositOffset &&
            DateOnly.FromDateTime(x.ReceivedAt) >= start && DateOnly.FromDateTime(x.ReceivedAt) <= end)
            .GroupBy(x => new { x.ReceivedAt.Year, x.ReceivedAt.Month })
            .Select(g => new { g.Key.Year,g.Key.Month, Value = g.Sum(x => x.Amount) }).ToListAsync(ct);
        var cash = await (from e in Rows<CashEntry>() join k in Rows<CashCategory>() on e.CategoryId equals k.Id
                          where !e.IsVoided && e.Date >= start && e.Date <= end &&
                              (e.PropertyId.HasValue ? scope.Contains(e.PropertyId.Value) : company)
                          group e by new { e.Date.Year,e.Date.Month,e.PropertyId,e.Direction,e.CategoryId,k.Name,k.ColorHex,
                              Linked = e.TicketId != null } into g
                          select new { g.Key, Amount = g.Sum(e => e.Amount) }).ToListAsync(ct);
        var expenses = cash.Where(e => e.Key.Direction == CashDirection.Expense).ToList();
        var rentable = rooms.Count(r => r.Status != RoomStatus.Hidden);
        static decimal Timely(IEnumerable<InvoiceTotals> rows) =>
            rows.Sum(x => x.Due) is int n && n > 0 ? (decimal)rows.Sum(x => x.OnTime) / n : 0m;
        var months = BillingMonth.Range(from, to).Select(m =>
        {
            ct.ThrowIfCancellationRequested();
            var date = m.LastDay < today ? m.LastDay : today;
            var group = totals.Where(x => x.Period == m.FirstDay).ToList();
            var money = cash.Where(e => e.Key.Year == m.Year && e.Key.Month == m.Month).ToList();
            var costs = money.Where(e => e.Key.Direction == CashDirection.Expense).ToList();
            var revenue = group.Sum(x => x.Revenue);
            var spent = costs.Sum(x => x.Amount);
            var occupied = stays.Where(o => o.CheckInDate <= date && (o.CheckOutDate == null || o.CheckOutDate >= date))
                .Select(o => o.RoomId).Distinct().Count();
            return new ReportMonthRow(m, revenue, group.Sum(x => x.Rent), group.Sum(x => x.Collected),
                inflows.Where(x => x.Year == m.Year && x.Month == m.Month).Sum(x => x.Value),
                money.Where(x => x.Key.Direction == CashDirection.Income).Sum(x => x.Amount), spent,
                costs.Where(x => x.Key.Linked || TextSearch.Normalize(x.Key.Name).Contains("sua chua")).Sum(x => x.Amount),
                revenue-spent, group.Sum(x => x.Outstanding), m.FirstDay > today || rentable == 0 ? 0 : (decimal)occupied/rentable,
                Timely(group), group.Sum(x => x.Invoices));
        }).ToList();
        var properties = rooms.GroupBy(r => r.PropertyId).Select(g =>
        {
            var group = totals.Where(x => x.PropertyId == g.Key).ToList();
            var available = g.Count(x => x.Status != RoomStatus.Hidden);
            var occupied = g.Count(x => x.Status == RoomStatus.Occupied);
            var revenue = group.Sum(x => x.Revenue);
            var spent = expenses.Where(e => e.Key.PropertyId == g.Key).Sum(e => e.Amount);
            return new ReportPropertyRow(g.Key,g.First().Name,g.Count(),occupied,available == 0 ? 0 : (decimal)occupied/available,
                revenue,group.Sum(x => x.Collected),group.Sum(x => x.Outstanding),spent,revenue-spent,g.Sum(x => deposits.GetValueOrDefault(x.Id)));
        }).OrderByDescending(x => x.Revenue).ToList();
        var roomRows = rooms.Select(r =>
        {
            var group = totals.Where(x => x.RoomId == r.Id).ToList();
            var days = stays.Where(o => o.RoomId == r.Id).Sum(o =>
                Math.Max(0, Math.Min((o.CheckOutDate ?? today).DayNumber, Math.Min(today.DayNumber,end.DayNumber)) -
                    Math.Max(start.DayNumber,o.CheckInDate.DayNumber) + 1));
            return new ReportRoomRow(r.Id,r.Code,r.Name,group.Sum(x => x.Revenue),group.Sum(x => x.Collected),
                group.Sum(x => x.Outstanding),days,group.Sum(x => x.Utilities));
        }).OrderByDescending(x => x.Revenue).ToList();
        return new ReportData
        {
            From = from, To = to, Months = months, Properties = properties, Rooms = roomRows,
            Revenue = months.Sum(m => m.Revenue), Collected = months.Sum(m => m.Collected), Expenses = months.Sum(m => m.Expenses),
            Outstanding = totals.Sum(x => x.Outstanding), OperatingResult = months.Sum(m => m.OperatingResult),
            OnTimeRate = Timely(totals), DepositsHeld = deposits.Values.Sum(),
            OccupancyRate = rentable == 0 ? 0 : (decimal)rooms.Count(r => r.Status == RoomStatus.Occupied)/rentable,
            ExpenseByCategory = expenses.GroupBy(e => e.Key.CategoryId).Select(g => new CashCategoryTotal(g.Key,
                g.First().Key.Name,g.First().Key.ColorHex,CashDirection.Expense,g.Sum(e => e.Amount))).OrderByDescending(x => x.Amount).ToList(),
            Definitions = ReportService.Definitions
        };
    }
}
