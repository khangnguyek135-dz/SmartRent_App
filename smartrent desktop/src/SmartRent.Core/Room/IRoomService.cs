using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ═════════════════════════ PHÒNG ═════════════════════════

public sealed record RoomQuery(
    string? Search = null, int? PropertyId = null, int? FloorId = null, RoomType? Type = null, RoomStatus? Status = null,
    bool ReservedOnly = false, int PageIndex = 0, int PageSize = 20, string? SortBy = null, bool Descending = false, bool ExcludeReserved = false)
    : ListQuery(Search, PageIndex, PageSize, SortBy, Descending);

public sealed record RoomListItem(
    int Id, string Code, string Name, int PropertyId, string PropertyName, int? FloorId, string? FloorName, int FloorLevel,
    decimal Area, RoomType Type, decimal MonthlyRent, decimal Deposit, int Capacity,
    int? TenantId, string? TenantName, int Occupants, RoomStatus Status, string? StatusNote, decimal Outstanding,
    bool HasReservation, string? ReservationText, string? CoverImage, bool ContractMissing, bool ContractExpiring, bool HasOverdue, bool InheritTariff,
    int? OccupancyId = null, string? TenantPhone = null, int? ReservationId = null)
{
    public string TypeLabel => Labels.Of(Type);
}

public sealed record RoomStatusCounts(int All, int Available, int Occupied, int Maintenance, int Hidden, int Reserved)
{
    /// <summary>Phòng trống thật sự: chưa có ai đặt cọc giữ chỗ.</summary>
    public int Free { get; init; }
}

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
