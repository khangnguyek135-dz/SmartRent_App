using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ═════════════════════════ TICKET & BẢO TRÌ ═════════════════════════

/// <param name="Filter">open · New · InProgress (gồm Đã tiếp nhận) · AwaitingParts · breached (quá SLA) · unassigned · Resolved · Closed · Cancelled · all</param>
public sealed record TicketQuery(
    string? Search = null, int? PropertyId = null, string Filter = "open", TicketPriority? Priority = null, TicketCategory? Category = null,
    int? AssigneeId = null, int? RoomId = null, int PageIndex = 0, int PageSize = 20, string? SortBy = null, bool Descending = false)
    : ListQuery(Search, PageIndex, PageSize, SortBy, Descending);

public sealed record TicketRow(
    int Id, string Code, string Title, TicketCategory Category, TicketPriority Priority, TicketStatus Status,
    int? PropertyId, string? PropertyName, int? RoomId, string? RoomCode, string Location, string ReporterName, bool ReportedByStaff,
    int? AssigneeId, string? AssigneeName, DateTime ReportedAt, DateTime SlaDueAt, string SlaText, bool IsBreached,
    int MessageCount, decimal? EstimatedCost, decimal? ActualCost, int ReopenCount, DateTime LastActivityAt);

/// <summary>Số đếm theo đúng định nghĩa của bộ lọc.</summary>
public sealed record TicketCounts(int Open, int New, int InProgress, int AwaitingParts, int Breached, int Unassigned,
    int Resolved, int Closed, int Cancelled, int All, decimal RepairCostThisMonth, double? AverageResolveHours);

public sealed class TicketDetail
{
    public required MaintenanceTicket Ticket { get; init; }
    public required TicketRow Row { get; init; }
    public string? ReporterPhone { get; init; }
    public int? ReporterTenantId { get; init; }
    public required IReadOnlyList<TicketStatus> NextStatuses { get; init; }
    public bool CanManage { get; init; }
    public bool CanReopen { get; init; }
    public bool CanRecordCost { get; init; }
    public string? CashEntryCode { get; init; }
    public required IReadOnlyList<AssetRow> RoomAssets { get; init; }
}

public sealed record TicketInput(string Title, string Description, TicketCategory Category, TicketPriority Priority, int PropertyId, int? RoomId,
    int? ReporterTenantId, int? AssigneeId, decimal? EstimatedCost);

/// <summary>Chi phí sửa chữa thực tế → tạo một khoản chi “Sửa chữa” liên kết ticket trong Thu chi (mỗi ticket một khoản).</summary>
public sealed record TicketCostInput(decimal Amount, DateOnly Date, PaymentMethod Method, string? Counterparty, string? Note);

public interface ITicketService
{
    Task<PagedResult<TicketRow>> GetListAsync(TicketQuery query, CancellationToken ct = default);
    Task<TicketCounts> GetCountsAsync(int? propertyId, CancellationToken ct = default);
    Task<TicketDetail?> GetDetailAsync(int id, CancellationToken ct = default);
    /// <summary>Gợi ý loại & mức ưu tiên từ tiêu đề/mô tả (người dùng vẫn được chỉnh).</summary>
    (TicketCategory Category, TicketPriority Priority) Suggest(string title, string? description);
    IReadOnlyList<LookupItem> GetAssignees(int? propertyId);
    Task<OperationResult<int>> CreateAsync(TicketInput input, CancellationToken ct = default);
    Task<OperationResult> UpdateAsync(int id, TicketInput input, CancellationToken ct = default);
    /// <summary>Đổi trạng thái theo ma trận cho phép. Hoàn tất cần ghi chú xử lý; hủy cần lý do.</summary>
    Task<OperationResult> ChangeStatusAsync(int id, TicketStatus next, string? note, CancellationToken ct = default);
    Task<OperationResult> AssignAsync(int id, int? userId, CancellationToken ct = default);
    /// <summary>Phản hồi khách (mô phỏng — không gửi tin thật) hoặc ghi chú nội bộ.</summary>
    Task<OperationResult> AddMessageAsync(int id, string body, bool internalNote, CancellationToken ct = default);
    Task<OperationResult> ReopenAsync(int id, string reason, CancellationToken ct = default);
    Task<OperationResult<int>> RecordCostAsync(int id, TicketCostInput input, CancellationToken ct = default);
}
