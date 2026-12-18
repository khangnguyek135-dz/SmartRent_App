namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    public Task<PagedResult<AssetRow>> PageAsync(AssetQuery q, int[]? allowed, DateOnly today, CancellationToken ct)
    {
        var assets = Rows<Asset>();
        if (allowed != null) assets = assets.Where(a => allowed.Contains(a.PropertyId));
        if (q.PropertyId != null) assets = assets.Where(a => a.PropertyId == q.PropertyId);
        if (q.RoomId != null) assets = assets.Where(a => a.RoomId == q.RoomId);
        if (q.Category != null) assets = assets.Where(a => a.Category == q.Category);
        assets = q.Filter switch
        {
            "disposed" => assets.Where(a => a.Condition == AssetCondition.Disposed),
            "common" => assets.Where(a => a.Condition != AssetCondition.Disposed && a.RoomId == null),
            "in-room" => assets.Where(a => a.Condition != AssetCondition.Disposed && a.RoomId != null),
            "attention" => assets.Where(a => a.Condition == AssetCondition.Broken || a.Condition == AssetCondition.NeedsRepair),
            "maintenance-due" => assets.Where(a => a.Condition != AssetCondition.Disposed && a.NextMaintenanceDate <= today.AddDays(30)),
            "warranty" => assets.Where(a => a.Condition != AssetCondition.Disposed && a.WarrantyUntil >= today && a.WarrantyUntil <= today.AddDays(60)),
            _ => assets.Where(a => a.Condition != AssetCondition.Disposed)
        };
        var rows = from a in assets
                   join p in Rows<Property>() on a.PropertyId equals p.Id
                   join r in Rows<Room>() on a.RoomId equals r.Id into rooms
                   from r in rooms.DefaultIfEmpty()
                   select new { a, PropertyName = p.Name, RoomCode = r.Code };
        rows = Search(rows, q.Search, x => x.a.Code + " " + x.a.Name + " " + x.a.Brand + " " + x.PropertyName + " " + x.RoomCode);
        var sort = q.SortBy switch
        {
            "Code" => q.Descending ? rows.OrderByDescending(x => x.a.Code) : rows.OrderBy(x => x.a.Code),
            "Name" => q.Descending ? rows.OrderByDescending(x => x.a.Name) : rows.OrderBy(x => x.a.Name),
            "Value" => q.Descending ? rows.OrderByDescending(x => x.a.PurchaseValue) : rows.OrderBy(x => x.a.PurchaseValue),
            "PropertyName" => q.Descending ? rows.OrderByDescending(x => x.PropertyName) : rows.OrderBy(x => x.PropertyName),
            "RoomCode" => q.Descending ? rows.OrderByDescending(x => x.RoomCode) : rows.OrderBy(x => x.RoomCode),
            "Condition" => q.Descending ? rows.OrderByDescending(x => x.a.Condition) : rows.OrderBy(x => x.a.Condition),
            "PurchaseDate" => q.Descending ? rows.OrderByDescending(x => x.a.PurchaseDate) : rows.OrderBy(x => x.a.PurchaseDate),
            "WarrantyUntil" => q.Descending ? rows.OrderByDescending(x => x.a.WarrantyUntil) : rows.OrderBy(x => x.a.WarrantyUntil),
            "Maintenance" => q.Descending ? rows.OrderByDescending(x => x.a.NextMaintenanceDate) : rows.OrderBy(x => x.a.NextMaintenanceDate ?? DateOnly.MaxValue),
            _ => rows.OrderBy(x => x.a.Condition == AssetCondition.Broken || x.a.Condition == AssetCondition.NeedsRepair ? 0 : 1)
                .ThenBy(x => x.PropertyName).ThenBy(x => x.RoomCode ?? "~").ThenBy(x => x.a.Name)
        };
        return Fetch(sort.ThenBy(x => x.a.Id), q, x => new AssetRow(x.a.Id, x.a.Code, x.a.Name, x.a.Category, x.a.PropertyId,
            x.PropertyName, x.a.RoomId, x.RoomCode, x.a.Condition, x.a.PurchaseValue, x.a.PurchaseDate, x.a.WarrantyUntil,
            x.a.NextMaintenanceDate, x.a.Brand), ct);
    }
}
