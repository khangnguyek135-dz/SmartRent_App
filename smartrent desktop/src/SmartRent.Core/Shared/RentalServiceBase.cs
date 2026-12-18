using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Nền tảng chung cho các service, giới hạn phạm vi theo phiên,
/// kiểm tra quyền và ghi nhật ký hoạt động.
/// </summary>
public abstract class RentalServiceBase(IDataContext data, IUserContext user, IClock clock)
{
    protected IDataContext Data { get; } = data;
    protected IUserContext User { get; } = user;
    protected IClock Clock { get; } = clock;
    protected DateTime Now => Clock.Now;
    protected DateOnly Today => DateOnly.FromDateTime(Clock.Now);

    protected Task SimulateLatencyAsync(CancellationToken ct, double factor = 1)
    {
        ct.ThrowIfCancellationRequested();
        if (Data is IPageRepository) return Task.CompletedTask;
        var ms = (int)(Data.Settings.General.SimulatedLatencyMs * factor);
        return ms <= 0 ? Task.CompletedTask : Task.Delay(ms, ct);
    }

    protected bool InScope(int? propertyId) => User.CanAccessProperty(propertyId);

    /// <summary>Ánh xạ DTO với truy vấn theo khóa và quan hệ.</summary>
    internal DtoMapper Mapper() => new(Data, Today, Now);

    private protected async Task<PagedResult<T>> QueryPage<T>(IPageRepository sql, ListQuery q,
        Func<int[], IEnumerable<(int Id, T Row)>> project, CancellationToken ct)
    {
        var keys = await sql.KeysAsync(q, User.ScopedPropertyIds?.ToArray() ?? (User.IsAuthenticated ? null : []), Now, ct);
        var items = new List<T>();
        if (keys.Items.Count > 0)
        {
            ct.ThrowIfCancellationRequested();
            var mapped = project(keys.Items.ToArray()).ToDictionary(x => x.Id, x => x.Row);
            foreach (var key in keys.Items)
                if (mapped.TryGetValue(key, out var row)) items.Add(row);
        }
        return new(items, keys.TotalCount, keys.PageIndex, keys.PageSize);
    }

    protected static PagedResult<T> Page<T>(IEnumerable<T> source, int pageIndex, int pageSize)
    {
        var list = source as IReadOnlyList<T> ?? source.ToList();
        var size = Math.Clamp(pageSize, 1, 200);
        var pages = Math.Max(1, (int)Math.Ceiling(list.Count / (double)size));
        var index = Math.Clamp(pageIndex, 0, pages - 1);
        return new PagedResult<T>(list.Skip(index * size).Take(size).ToList(), list.Count, index, size);
    }

    /// <summary>Danh sách Id cơ sở trong phạm vi (lọc thêm theo cơ sở được chọn nếu có).</summary>
    protected HashSet<int> ScopedPropertyIds(int? selected = null, bool includeArchived = true)
    {
        if (!User.IsAuthenticated) return [];
        var allowed = User.ScopedPropertyIds?.ToArray();
        if (Data is IPageRepository sql) return sql.PropertyIds(allowed, selected, includeArchived);
        return Data.Properties.Find(p => (allowed == null || allowed.Contains(p.Id)) &&
            (includeArchived || p.Status != PropertyStatus.Archived) && (selected == null || p.Id == selected))
            .Select(p => p.Id).ToHashSet();
    }

    protected OperationResult? Require(Permission permission) =>
        User.Can(permission) ? null : OperationResult.Fail($"Vai trò hiện tại không có quyền: {Domain.Labels.Of(permission)} (phân quyền demo).");

    protected void Audit(string action, EntityKind kind, int? entityId, string label, string description,
        int? propertyId = null, string? reason = null, string? before = null, string? after = null)
    {
        Data.Audit.Add(new AuditEntry
        {
            At = Now, Actor = User.ActorName, ActorRole = User.Role, Action = action, EntityKind = kind, EntityId = entityId,
            EntityLabel = label, Description = description, PropertyId = propertyId, Reason = reason, Before = before, After = after
        });
    }
}
