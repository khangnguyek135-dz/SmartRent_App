using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ═════════════════════════ CƠ SỞ ═════════════════════════

/// <param name="Filter">all (không gồm lưu trữ) · available · active · inactive · archived</param>
public sealed record PropertyQuery(string? Search = null, string Filter = "all");

public sealed record PropertyListItem(
    int Id, string Code, string Name, string Address, string? Description, PropertyStatus Status, string AccentHex,
    int FloorCount, int Rooms, int Occupied, int Available, int Maintenance, int Hidden, decimal OccupancyRate,
    TariffItem? CurrentTariff, TariffItem? ScheduledTariff, string? ManagerName, decimal RevenueThisPeriod, decimal Outstanding, int OpenTickets,
    DateOnly? OpenedOn, int ActiveTenants);

public sealed record FloorItem(int Id, string Name, int Level, string? Note, IReadOnlyList<RoomChip> Rooms)
{
    public int RoomCount => Rooms.Count;
    public int OccupiedCount => Rooms.Count(r => r.Status == RoomStatus.Occupied);
}

public sealed record RoomChip(int Id, string Code, RoomStatus Status, string? TenantName, decimal MonthlyRent, bool HasReservation, bool HasOverdue);

public sealed record PeriodFinanceRow(BillingMonth Period, decimal Revenue, decimal Collected, decimal Outstanding, decimal Expenses)
{
    public decimal OperatingResult => Revenue - Expenses;
}

public sealed record TenantChip(int TenantId, string FullName, string Phone, string RoomCode, DateOnly CheckInDate, decimal Outstanding, ContractDisplayStatus? ContractStatus);

public sealed class PropertyDetail
{
    public required Property Property { get; init; }
    public string? ManagerName { get; init; }
    public required IReadOnlyList<FloorItem> Floors { get; init; }
    public required IReadOnlyList<TariffItem> Tariffs { get; init; }
    public TariffItem? CurrentTariff { get; init; }
    public int Rooms { get; init; }
    public int Occupied { get; init; }
    public int Available { get; init; }
    public int Maintenance { get; init; }
    public int Hidden { get; init; }
    public decimal OccupancyRate { get; init; }
    public decimal Outstanding { get; init; }
    public decimal DepositsHeld { get; init; }
    public int OpenTickets { get; init; }
    public required IReadOnlyList<TenantChip> Tenants { get; init; }
    public required IReadOnlyList<PeriodFinanceRow> Finance { get; init; }
    public required IReadOnlyList<TicketItem> Tickets { get; init; }
    public required IReadOnlyList<ActivityItem> Activities { get; init; }
    public bool CanDelete { get; init; }
    public string? DeleteBlockReason { get; init; }
    public bool CanArchive { get; init; }
    public string? ArchiveBlockReason { get; init; }
}

public sealed record PropertyInput(
    string Code, string Name, string AddressLine, string Ward, string Province, string? Description,
    string? Hotline, int? ManagerUserId, DateOnly? OpenedOn, string AccentHex);

public sealed record TariffInput(
    DateOnly EffectiveFrom, decimal ElectricityPrice, decimal WaterPrice, decimal ServiceFee, decimal InternetFee,
    decimal GarbageFee, decimal ManagementFee, int InvoiceDay, IReadOnlyList<FeeDefinition> ExtraFees, string? Note);

public interface IPropertyService
{
    Task<IReadOnlyList<PropertyListItem>> GetListAsync(PropertyQuery query, CancellationToken ct = default);
    Task<PropertyDetail?> GetDetailAsync(int id, CancellationToken ct = default);
    Task<OperationResult<int>> CreateAsync(PropertyInput input, TariffInput tariff, int floorCount, CancellationToken ct = default);
    Task<OperationResult> UpdateAsync(int id, PropertyInput input, CancellationToken ct = default);
    Task<OperationResult> ChangeStatusAsync(int id, PropertyStatus status, string reason, CancellationToken ct = default);
    Task<OperationResult> DeleteAsync(int id, CancellationToken ct = default);

    Task<OperationResult<int>> AddFloorAsync(int propertyId, string name, int level, CancellationToken ct = default);
    Task<OperationResult> UpdateFloorAsync(int floorId, string name, int level, string? note, CancellationToken ct = default);
    Task<OperationResult> DeleteFloorAsync(int floorId, CancellationToken ct = default);

    /// <summary>Thêm bảng giá mới có ngày hiệu lực ≥ hôm nay — không hồi tố, hóa đơn đã lập giữ nguyên.</summary>
    Task<OperationResult<int>> AddTariffAsync(int propertyId, TariffInput tariff, CancellationToken ct = default);
    Task<OperationResult> CancelTariffAsync(int tariffId, string reason, CancellationToken ct = default);
    TariffItem? GetEffectiveTariff(int propertyId, DateOnly date);
}

// ═════════════════════════ PHÒNG ═════════════════════════

public sealed record RoomQuery(
    string? Search = null, int? PropertyId = null, int? FloorId = null, RoomType? Type = null, RoomStatus? Status = null,
    bool ReservedOnly = false, int PageIndex = 0, int PageSize = 20, string? SortBy = null, bool Descending = false)
    : ListQuery(Search, PageIndex, PageSize, SortBy, Descending);

public sealed record RoomListItem(
    int Id, string Code, string Name, int PropertyId, string PropertyName, int? FloorId, string? FloorName, int FloorLevel,
    decimal Area, RoomType Type, decimal MonthlyRent, decimal Deposit, int Capacity,
    int? TenantId, string? TenantName, int Occupants, RoomStatus Status, string? StatusNote, decimal Outstanding,
    bool HasReservation, string? ReservationText, string? CoverImage, bool ContractMissing, bool ContractExpiring, bool HasOverdue, bool InheritTariff)
{
    public string TypeLabel => Labels.Of(Type);
}

public sealed record RoomStatusCounts(int All, int Available, int Occupied, int Maintenance, int Hidden, int Reserved);

public sealed record RoomMapFloor(int? FloorId, string FloorName, int Level, IReadOnlyList<RoomListItem> Rooms)
{
    public int Occupied => Rooms.Count(r => r.Status == RoomStatus.Occupied);
}

public sealed record RoomMapData(int PropertyId, string PropertyName, IReadOnlyList<RoomMapFloor> Floors, RoomStatusCounts Counts);

public sealed record OccupancyHistoryItem(int OccupancyId, int TenantId, string TenantName, int RoomId, string RoomCode, DateOnly CheckIn, DateOnly? CheckOut,
    OccupancyStatus Status, OccupancyEndReason? EndReason, string? ContractCode, int Occupants, string? TransferNote);

public sealed class RoomDetail
{
    public required Room Room { get; init; }
    public required Property Property { get; init; }
    public Floor? Floor { get; init; }
    public required ResolvedPrices Prices { get; init; }
    public TariffItem? PropertyTariff { get; init; }
    public OccupancyInfo? CurrentOccupancy { get; init; }
    public ContractSummary? CurrentContract { get; init; }
    public required IReadOnlyList<OccupancyHistoryItem> Occupancies { get; init; }
    public required IReadOnlyList<ContractSummary> Contracts { get; init; }
    public required IReadOnlyList<MeterInfo> Meters { get; init; }
    public required IReadOnlyList<ReadingRow> Readings { get; init; }
    public required IReadOnlyList<InvoiceRow> Invoices { get; init; }
    public required IReadOnlyList<AssetRow> Assets { get; init; }
    public required IReadOnlyList<TicketItem> Tickets { get; init; }
    public Reservation? Reservation { get; init; }
    public decimal Outstanding { get; init; }
    public bool CanDelete { get; init; }
    public string? DeleteBlockReason { get; init; }
}

public sealed record RoomInput(
    int PropertyId, int? FloorId, string? Code, string? Name, RoomType Type, decimal Area, int Capacity, string? Position,
    decimal MonthlyRent, decimal Deposit, bool InheritTariff, TariffSet? CustomTariff,
    IReadOnlyList<string> Amenities, IReadOnlyList<CustomAmenity> CustomAmenities, IReadOnlyList<string> InfoNotes,
    string? Description, string? Note, IReadOnlyList<RoomImage> Images, RoomStatus Status, string? StatusNote,
    decimal InitialElectricity = 0, decimal InitialWater = 0, string? PriceChangeReason = null);

public sealed record ReservationInput(string ContactName, string Phone, DateOnly ExpectedMoveIn, DateOnly HoldUntil, decimal HoldAmount, string? Note);

public interface IRoomService
{
    Task<PagedResult<RoomListItem>> GetListAsync(RoomQuery query, CancellationToken ct = default);
    Task<RoomStatusCounts> GetStatusCountsAsync(int? propertyId, CancellationToken ct = default);
    Task<RoomMapData?> GetMapAsync(int propertyId, CancellationToken ct = default);
    Task<RoomDetail?> GetDetailAsync(int id, CancellationToken ct = default);
    Task<OperationResult<int>> CreateAsync(RoomInput input, CancellationToken ct = default);
    Task<OperationResult> UpdateAsync(int id, RoomInput input, CancellationToken ct = default);
    Task<OperationResult> ChangeStatusAsync(int id, RoomStatus status, string? note, CancellationToken ct = default);
    Task<OperationResult> DeleteAsync(int id, CancellationToken ct = default);
    Task<OperationResult<int>> CreateReservationAsync(int roomId, ReservationInput input, CancellationToken ct = default);
    Task<OperationResult> CancelReservationAsync(int reservationId, string reason, CancellationToken ct = default);
    /// <summary>Gợi ý mã phòng tiếp theo cho tầng.</summary>
    string SuggestCode(int propertyId, int? floorId);
    IReadOnlyList<LookupItem> GetFloors(int propertyId);
}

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
