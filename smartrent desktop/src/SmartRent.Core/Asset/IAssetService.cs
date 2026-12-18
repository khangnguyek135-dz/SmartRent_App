using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ═════════════════════════ TÀI SẢN ═════════════════════════

/// <param name="Filter">all · in-room · common · attention (cần sửa/hỏng) · maintenance-due (đến hạn trong 30 ngày/quá hạn) · warranty (bảo hành hết trong 60 ngày) · disposed</param>
public sealed record AssetQuery(
    string? Search = null, int? PropertyId = null, int? RoomId = null, AssetCategory? Category = null, string Filter = "all",
    int PageIndex = 0, int PageSize = 20, string? SortBy = null, bool Descending = false)
    : ListQuery(Search, PageIndex, PageSize, SortBy, Descending);

public sealed record AssetCounts(int All, int InRooms, int Common, int Attention, int MaintenanceDue, int WarrantyExpiring, int Disposed, decimal TotalValue);

public sealed class AssetDetail
{
    public required Asset Asset { get; init; }
    public required AssetRow Row { get; init; }
    public required IReadOnlyList<AssetHistoryEntry> History { get; init; }
    public required IReadOnlyList<TicketItem> RelatedTickets { get; init; }
    public string? CurrentTenant { get; init; }
    public bool CanManage { get; init; }
    public bool IsMaintenanceDue { get; init; }
}

public sealed record AssetInput(string Name, AssetCategory Category, int PropertyId, int? RoomId, string? Brand, string? SerialNumber,
    DateOnly PurchaseDate, decimal PurchaseValue, AssetCondition Condition, DateOnly? WarrantyUntil, int MaintenanceIntervalMonths, string? Note);

public sealed record AssetMaintenanceInput(DateOnly Date, string Description, AssetCondition ConditionAfter, decimal? Cost, bool RecordExpense);

public interface IAssetService
{
    Task<PagedResult<AssetRow>> GetListAsync(AssetQuery query, CancellationToken ct = default);
    Task<AssetCounts> GetCountsAsync(int? propertyId, CancellationToken ct = default);
    Task<AssetDetail?> GetDetailAsync(int id, CancellationToken ct = default);
    Task<OperationResult<int>> CreateAsync(AssetInput input, CancellationToken ct = default);
    Task<OperationResult> UpdateAsync(int id, AssetInput input, CancellationToken ct = default);
    /// <summary>Ghi bảo trì: cập nhật tình trạng, tính lại ngày bảo trì kế tiếp; tùy chọn ghi khoản chi vào Thu chi.</summary>
    Task<OperationResult> RecordMaintenanceAsync(int id, AssetMaintenanceInput input, CancellationToken ct = default);
    Task<OperationResult> ChangeConditionAsync(int id, AssetCondition condition, string note, CancellationToken ct = default);
    Task<OperationResult> MoveAsync(int id, int propertyId, int? roomId, string note, CancellationToken ct = default);
    /// <summary>Thanh lý — giữ lịch sử, không xóa.</summary>
    Task<OperationResult> DisposeAsync(int id, string reason, CancellationToken ct = default);
}
