namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    public HashSet<int> PropertyIds(int[]? allowed, int? selected, bool includeArchived)
    {
        var query = Rows<Property>();
        if (allowed != null) query = query.Where(p => allowed.Contains(p.Id));
        if (selected != null) query = query.Where(p => p.Id == selected);
        if (!includeArchived) query = query.Where(p => p.Status != PropertyStatus.Archived);
        return query.Select(p => p.Id).ToHashSet();
    }

    public IReadOnlyList<AppUser> LoginChoices() => Rows<AppUser>().Where(u => u.Status == UserStatus.Active)
        .GroupBy(u => u.Role).Select(g => g.OrderBy(u => u.Id).First()).ToList();

    public IReadOnlyList<AuditEntry> Recent(int[] scope, bool company, int count) => Rows<AuditEntry>()
        .Where(a => a.PropertyId.HasValue ? scope.Contains(a.PropertyId.Value) : company)
        .OrderByDescending(a => a.At).ThenByDescending(a => a.Id).Take(count).ToList();

    public Dictionary<int, int> CategoryCounts() => Rows<CashEntry>()
        .GroupBy(e => e.CategoryId).Select(g => new { g.Key, Count = g.Count() }).ToDictionary(g => g.Key,g => g.Count);
}
