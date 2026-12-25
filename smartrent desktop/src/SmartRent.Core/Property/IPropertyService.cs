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
