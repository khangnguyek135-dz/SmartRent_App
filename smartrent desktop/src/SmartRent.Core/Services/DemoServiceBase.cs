using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Nền tảng chung cho các service demo: mô phỏng độ trễ mạng, phạm vi cơ sở theo phiên,
/// kiểm tra quyền và ghi nhật ký hoạt động.
/// </summary>
public abstract class DemoServiceBase(IDataContext data, IUserContext user, IClock clock)
{
    protected IDataContext Data { get; } = data;
    protected IUserContext User { get; } = user;
    protected IClock Clock { get; } = clock;
    protected DateTime Now => Clock.Now;
    protected DateOnly Today => DateOnly.FromDateTime(Clock.Now);

    protected Task SimulateLatencyAsync(CancellationToken ct, double factor = 1)
    {
        var ms = (int)(Data.Settings.General.SimulatedLatencyMs * factor);
        return ms <= 0 ? Task.CompletedTask : Task.Delay(ms, ct);
    }

    protected bool InScope(int? propertyId) => User.CanAccessProperty(propertyId);

    /// <summary>Ảnh chụp dữ liệu + bộ ánh xạ DTO cho một lần truy vấn.</summary>
    internal ReadModel Snapshot() => new(Data, Today, Now);

    protected static PagedResult<T> Page<T>(IEnumerable<T> source, int pageIndex, int pageSize)
    {
        var list = source as IReadOnlyList<T> ?? source.ToList();
        var size = Math.Clamp(pageSize, 1, 200);
        var pages = Math.Max(1, (int)Math.Ceiling(list.Count / (double)size));
        var index = Math.Clamp(pageIndex, 0, pages - 1);
        return new PagedResult<T>(list.Skip(index * size).Take(size).ToList(), list.Count, index, size);
    }

    /// <summary>Danh sách Id cơ sở trong phạm vi (lọc thêm theo cơ sở được chọn nếu có).</summary>
    protected HashSet<int> ScopedPropertyIds(int? selected = null, bool includeArchived = true) =>
        Data.Properties.GetAll()
            .Where(p => InScope(p.Id) && (includeArchived || p.Status != PropertyStatus.Archived))
            .Where(p => selected is null || p.Id == selected)
            .Select(p => p.Id)
            .ToHashSet();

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
