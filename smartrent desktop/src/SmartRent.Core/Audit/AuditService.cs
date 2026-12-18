using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

public sealed class AuditService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), IAuditService
{
    public async Task<IReadOnlyList<ActivityItem>> GetRecentAsync(int count, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.5);
        if (Data is IPageRepository sql)
            return sql.Recent(ScopedPropertyIds().ToArray(), User.ScopedPropertyIds == null, count).Select(ToItem).ToList();
        return Visible().OrderByDescending(a => a.At).Take(count).Select(ToItem).ToList();
    }

    public async Task<IReadOnlyList<ActivityItem>> GetForEntityAsync(EntityKind kind, int entityId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.5);
        var scope = ScopedPropertyIds();
        var company = User.ScopedPropertyIds == null;
        var rows = await Data.Audit.FindAsync(a => a.EntityKind == kind && a.EntityId == entityId &&
            (a.PropertyId.HasValue ? scope.Contains(a.PropertyId.Value) : company), ct);
        return rows.OrderByDescending(a => a.At).Select(ToItem).ToList();
    }

    public async Task<PagedResult<ActivityItem>> QueryAsync(AuditQuery q, CancellationToken ct = default)
    {
        if (Data is IPageRepository sql)
        {
            var mapper = Mapper();
            return await QueryPage<ActivityItem>(sql, q, ids =>
                Data.Audit.Find(a => ids.Contains(a.Id)).Select(a => (a.Id, ToItem(a))), ct);
        }
        await SimulateLatencyAsync(ct);
        var items = Visible()
            .Where(a => q.Kind is null || a.EntityKind == q.Kind)
            .Where(a => string.IsNullOrWhiteSpace(q.Actor) || a.Actor == q.Actor)
            .Where(a => q.From is null || DateOnly.FromDateTime(a.At) >= q.From)
            .Where(a => q.To is null || DateOnly.FromDateTime(a.At) <= q.To)
            .Where(a => TextSearch.Matches(q.Search, a.Action, a.EntityLabel, a.Description, a.Actor, a.Reason))
            .OrderByDescending(a => a.At)
            .ToList();
        var page = items.Skip(q.PageIndex * q.PageSize).Take(q.PageSize).Select(ToItem).ToList();
        return new PagedResult<ActivityItem>(page, items.Count, q.PageIndex, q.PageSize);
    }

    private IEnumerable<AuditEntry> Visible() => Data.Audit.GetAll().Where(a => a.PropertyId is null ? User.ScopedPropertyIds is null : InScope(a.PropertyId));

    internal static ActivityItem ToItem(AuditEntry a) => new(a.Id, a.At, a.Actor, a.ActorRole, a.Action, a.EntityKind, a.EntityId, a.EntityLabel,
        a.Description, a.Reason, a.Before, a.After, a.EntityId is { } id ? new NavigationTarget(a.EntityKind, id) : null);
}
