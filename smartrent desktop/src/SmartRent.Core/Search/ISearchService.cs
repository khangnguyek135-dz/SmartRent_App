using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ───────────────────────── Tìm kiếm toàn cục ─────────────────────────

public sealed record SearchResult(EntityKind Kind, int Id, string Title, string Subtitle, NavigationTarget Target);

public interface ISearchService
{
    Task<IReadOnlyList<SearchResult>> SearchAsync(string text, int limit = 12, CancellationToken ct = default);
}
