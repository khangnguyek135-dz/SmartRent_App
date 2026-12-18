namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    public Task<List<Notification>> NotificationsAsync(NotificationQuery query, int[] scope, CancellationToken ct)
    {
        var rows = Rows<Notification>().Where(n => !n.PropertyId.HasValue || scope.Contains(n.PropertyId.Value));
        if (query.Type != null) rows = rows.Where(n => n.Type == query.Type);
        if (query.UnreadOnly) rows = rows.Where(n => !n.IsRead);
        if (!query.IncludeHandled) rows = rows.Where(n => !n.IsHandled);
        return Search(rows, query.Search, n => n.Title + " " + n.Message)
            .OrderByDescending(n => n.CreatedAt).ToListAsync(ct);
    }
}
