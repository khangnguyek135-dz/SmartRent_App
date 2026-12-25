namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    public Task<List<Room>> MeterRoomsAsync(int[] scope, string? search, BillingMonth period, DateOnly end, CancellationToken ct)
    {
        var rows = from r in Rows<Room>()
                   join p in Rows<Property>() on r.PropertyId equals p.Id
                   where scope.Contains(p.Id)
                   let tenant = (from o in Database.Set<Occupancy>()
                                 join t in Database.Set<Tenant>() on o.TenantId equals t.Id
                                 where o.RoomId == r.Id && o.CheckInDate <= end &&
                                     (o.CheckOutDate == null || o.CheckOutDate >= period.FirstDay)
                                 orderby o.Status == OccupancyStatus.Active descending, o.CheckInDate descending
                                 select t.FullName).FirstOrDefault()
                   where tenant != null || Database.Set<UtilityReading>().Any(v => v.RoomId == r.Id && v.Period == period)
                   select new { r, p.Name, tenant };
        return Search(rows, search, x => x.r.Code + " " + x.Name + " " + x.tenant)
            .OrderBy(x => x.Name).ThenBy(x => x.r.Code).Select(x => x.r).ToListAsync(ct);
    }
}
