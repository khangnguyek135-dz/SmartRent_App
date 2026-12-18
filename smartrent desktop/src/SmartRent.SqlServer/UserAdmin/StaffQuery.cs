namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    public Task<List<AppUser>> StaffAsync(string? search, UserRole? role, UserStatus? status, CancellationToken ct)
    {
        var rows = Rows<AppUser>();
        if (role != null) rows = rows.Where(u => u.Role == role);
        if (status != null) rows = rows.Where(u => u.Status == status);
        return Search(rows, search, u => u.FullName + " " + u.Email + " " + u.Phone + " " + u.Title)
            .OrderBy(u => u.Status == UserStatus.Locked).ThenBy(u => u.Role).ThenBy(u => u.FullName).ToListAsync(ct);
    }
}
