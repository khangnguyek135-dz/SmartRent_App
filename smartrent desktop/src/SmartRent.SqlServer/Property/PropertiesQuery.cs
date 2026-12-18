namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    public Task<List<Property>> PropertiesAsync(PropertyQuery query, int[] scope, CancellationToken ct)
    {
        var rows = Rows<Property>().Where(p => scope.Contains(p.Id));
        rows = query.Filter switch
        {
            "active" => rows.Where(p => p.Status == PropertyStatus.Active),
            "inactive" => rows.Where(p => p.Status == PropertyStatus.Inactive),
            "archived" => rows.Where(p => p.Status == PropertyStatus.Archived),
            "available" => rows.Where(p => p.Status != PropertyStatus.Archived &&
                Database.Set<Room>().Any(r => r.PropertyId == p.Id && r.Status == RoomStatus.Available)),
            _ => rows.Where(p => p.Status != PropertyStatus.Archived)
        };
        return Search(rows, query.Search, p => p.Code + " " + p.Name + " " + p.AddressLine + " " + p.Ward + " " + p.Province)
            .OrderBy(p => p.Status == PropertyStatus.Active ? 0 : 1).ThenByDescending(p => p.OpenedOn).ThenBy(p => p.Name).ToListAsync(ct);
    }
}
