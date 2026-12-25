using SmartRent.Core.Common;

namespace SmartRent.Core.Interfaces;

public interface IPageRepository
{
    HashSet<int> PropertyIds(int[]? allowed, int? selected, bool includeArchived);
    IReadOnlyList<SmartRent.Core.Models.AppUser> LoginChoices();
    IReadOnlyList<SmartRent.Core.Models.AuditEntry> Recent(int[] scope, bool company, int count);
    Dictionary<int, int> CategoryCounts();
    Task<PagedResult<int>> KeysAsync(ListQuery query, int[]? allowed, DateTime now, CancellationToken ct);
    SmartRent.Core.Domain.LedgerIndex Ledger();
    (decimal Outstanding, int Overdue) Balance(int? roomId, int? tenantId, int? occupancyId, DateOnly today);
    Task<InvoiceCounts> InvoiceCountsAsync(int[] scope, BillingMonth? month, DateOnly today, CancellationToken ct);
    IReadOnlyList<SmartRent.Core.Models.Payment> PaymentsFor(int invoiceId);
    Task<PagedResult<AssetRow>> PageAsync(AssetQuery q, int[]? allowed, DateOnly today, CancellationToken ct);
}
