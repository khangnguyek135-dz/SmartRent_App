using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ───────────────────────── Nhật ký hoạt động ─────────────────────────

public sealed record ActivityItem(int Id, DateTime At, string Actor, UserRole? ActorRole, string Action, EntityKind Kind, int? EntityId,
    string EntityLabel, string Description, string? Reason, string? Before, string? After, NavigationTarget? Target);

public sealed record AuditQuery(string? Search = null, EntityKind? Kind = null, string? Actor = null, DateOnly? From = null, DateOnly? To = null, int PageIndex = 0, int PageSize = 20, string? SortBy = null, bool Descending = false)
    : ListQuery(Search, PageIndex, PageSize, SortBy, Descending);

public interface IAuditService
{
    Task<IReadOnlyList<ActivityItem>> GetRecentAsync(int count, CancellationToken ct = default);
    Task<IReadOnlyList<ActivityItem>> GetForEntityAsync(EntityKind kind, int entityId, CancellationToken ct = default);
    Task<PagedResult<ActivityItem>> QueryAsync(AuditQuery query, CancellationToken ct = default);
}
