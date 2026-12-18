namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    public Task<List<Occupancy>> StaysAsync(int[] scope, string? search, BillingMonth? period, CancellationToken ct)
    {
        var rows = from o in Rows<Occupancy>()
                   join r in Rows<Room>() on o.RoomId equals r.Id
                   join t in Rows<Tenant>() on o.TenantId equals t.Id
                   join p in Rows<Property>() on r.PropertyId equals p.Id
                   where scope.Contains(p.Id)
                   select new { o, r.Code, t.FullName, t.Phone, p.Name };
        if (period is { } month)
        {
            rows = rows.Where(x => x.o.CheckInDate <= month.LastDay && (x.o.Status == OccupancyStatus.Active ||
                x.o.CheckOutDate >= month.FirstDay && !Database.Set<Invoice>().Any(i => i.OccupancyId == x.o.Id &&
                    i.Period == month && i.Status != InvoiceStatus.Cancelled)));
            var billing = rows.Select(x => new { x.o, x.Code, x.FullName, x.Phone, x.Name,
                Invoice = Database.Set<Invoice>().Where(i => i.OccupancyId == x.o.Id && i.Period == month &&
                    i.Status != InvoiceStatus.Cancelled && !i.IsSettlement).Select(i => i.Code).FirstOrDefault() });
            return Search(billing, search, x => x.Code + " " + x.FullName + " " + x.Phone + " " + x.Name + " " + x.Invoice)
                .Select(x => x.o).ToListAsync(ct);
        }
        return Search(rows, search, x => x.Code + " " + x.FullName + " " + x.Name).Select(x => x.o).ToListAsync(ct);
    }
}
