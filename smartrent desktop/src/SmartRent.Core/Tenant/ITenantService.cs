using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ═════════════════════════ KHÁCH THUÊ ═════════════════════════

public sealed record TenantQuery(
    string? Search = null, int? PropertyId = null, TenantResidency? Residency = null, VerificationStatus? Verification = null,
    bool DebtOnly = false, int PageIndex = 0, int PageSize = 20, string? SortBy = null, bool Descending = false,
    bool NeedsVerification = false)
    : ListQuery(Search, PageIndex, PageSize, SortBy, Descending)
{
    /// <summary>Cùng định nghĩa với KPI “Cần xác minh”: hồ sơ chưa ở trạng thái Đã xác minh và chưa lưu trữ.</summary>
    public static bool MatchesNeedsVerification(TenantListItem t) => t.Verification != VerificationStatus.Verified && t.Residency != TenantResidency.Archived;
}

public sealed record TenantListItem(
    int Id, string Code, string FullName, string Phone, string? Email, string MaskedIdNumber,
    int? RoomId, string? RoomCode, string? PropertyName, TenantResidency Residency, VerificationStatus Verification,
    DateOnly? CheckInDate, DateOnly? PaidThrough, DateOnly? ContractEnd, ContractDisplayStatus? ContractStatus,
    decimal Outstanding, int OverdueInvoices, string? Attention, DateTime CreatedAt);

public sealed record TenantKpis(int Total, int Staying, int NeverAssigned, int MovedOut, int NeedsVerification, int WithDebt, decimal TotalOutstanding);

public sealed class TenantDetail
{
    /// <summary>Hồ sơ — các trường nhạy cảm đã được che nếu <see cref="SensitiveVisible"/> = false.</summary>
    public required Tenant Tenant { get; init; }
    public bool SensitiveVisible { get; init; }
    public bool CanRevealSensitive { get; init; }
    public TenantResidency Residency { get; init; }
    public OccupancyInfo? Current { get; init; }
    public ContractSummary? CurrentContract { get; init; }
    public required IReadOnlyList<OccupancyHistoryItem> History { get; init; }
    public required IReadOnlyList<ContractSummary> Contracts { get; init; }
    public required IReadOnlyList<InvoiceRow> Invoices { get; init; }
    public required IReadOnlyList<PaymentRow> Payments { get; init; }
    public required IReadOnlyList<TicketItem> Tickets { get; init; }
    public decimal Outstanding { get; init; }
    public decimal TotalPaid { get; init; }
    public bool CanArchive { get; init; }
    public string? ArchiveBlockReason { get; init; }
}

public sealed record TenantInput(
    string FullName, string Phone, string? Email, DateOnly? DateOfBirth, Gender Gender,
    IdDocumentType IdType, string? IdNumber, DateOnly? IdIssuedOn, string? IdIssuedPlace,
    string? PermanentAddress, string? ContactAddress, string? Occupation,
    string? EmergencyContactName, string? EmergencyContactPhone, string? IdFrontImage, string? IdBackImage,
    IReadOnlyList<string> Vehicles, string? Note);

public sealed record CoResidentInput(string FullName, string? Phone, string? IdNumber, string Relationship, DateOnly FromDate);

public interface ITenantService
{
    Task<PagedResult<TenantListItem>> GetListAsync(TenantQuery query, CancellationToken ct = default);
    Task<TenantKpis> GetKpisAsync(int? propertyId, CancellationToken ct = default);
    Task<TenantDetail?> GetDetailAsync(int id, bool revealSensitive = false, CancellationToken ct = default);
    /// <summary>Hồ sơ đầy đủ để chỉnh sửa (yêu cầu quyền quản lý khách thuê).</summary>
    Task<Tenant?> GetForEditAsync(int id, CancellationToken ct = default);
    Task<OperationResult<int>> CreateAsync(TenantInput input, CancellationToken ct = default);
    Task<OperationResult> UpdateAsync(int id, TenantInput input, CancellationToken ct = default);
    Task<OperationResult> SetVerificationAsync(int id, VerificationStatus status, string? note, CancellationToken ct = default);
    Task<OperationResult> AddCoResidentAsync(int tenantId, CoResidentInput input, CancellationToken ct = default);
    Task<OperationResult> EndCoResidentAsync(int tenantId, string coResidentId, DateOnly toDate, CancellationToken ct = default);
    Task<OperationResult> ArchiveAsync(int id, string reason, CancellationToken ct = default);
    IReadOnlyList<LookupItem> GetTenantLookup(bool onlyWithoutRoom = false);
}
