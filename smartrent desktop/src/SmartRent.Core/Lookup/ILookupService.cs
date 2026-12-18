using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ───────────────────────── Danh mục tra cứu ─────────────────────────

public sealed record LookupItem(int Id, string Name, string? Subtitle = null, string? AccentHex = null)
{
    public override string ToString() => Name;
}

public interface ILookupService
{
    IReadOnlyList<LookupItem> GetRooms(int propertyId);
    IReadOnlyList<LookupItem> GetProperties(bool includeArchived = false);
    IReadOnlyList<LookupItem> GetStaff();
    IReadOnlyList<LookupItem> GetCashCategories(CashDirection? direction = null);
}
