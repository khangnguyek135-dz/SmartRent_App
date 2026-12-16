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

// ═════════════════════════ NHÂN VIÊN & PHÂN QUYỀN ═════════════════════════

public sealed record UserRow(int Id, string FullName, string Email, string Phone, string Title, UserRole Role, UserStatus Status,
    IReadOnlyList<int> AllowedPropertyIds, string ScopeText, DateTime? LastLoginAt, DateTime CreatedAt, string AvatarHex, bool IsCurrentUser);

public sealed record UserInput(string FullName, string Email, string Phone, string Title, UserRole Role, IReadOnlyList<int> AllowedPropertyIds);

public sealed record PermissionCell(UserRole Role, bool Granted, bool Locked);

public sealed record PermissionRow(Permission Permission, string Label, string Group, IReadOnlyList<PermissionCell> Cells);

public sealed record UserCounts(int All, int Active, int Locked, int Invited);

public interface IUserAdminService
{
    Task<IReadOnlyList<UserRow>> GetUsersAsync(string? search, UserRole? role, UserStatus? status, CancellationToken ct = default);
    Task<UserCounts> GetCountsAsync(CancellationToken ct = default);
    /// <summary>Mời nhân viên (mô phỏng — không gửi email thật; tài khoản ở trạng thái “Đã mời”).</summary>
    Task<OperationResult<int>> InviteAsync(UserInput input, CancellationToken ct = default);
    Task<OperationResult> UpdateAsync(int id, UserInput input, CancellationToken ct = default);
    /// <summary>Khóa/mở khóa. Không khóa chính mình; luôn còn ít nhất một Chủ sở hữu hoạt động.</summary>
    Task<OperationResult> SetStatusAsync(int id, UserStatus status, string? reason, CancellationToken ct = default);
    IReadOnlyList<PermissionRow> GetPermissionMatrix();
    /// <summary>Bật/tắt quyền của vai trò. Quyền của Chủ sở hữu khóa cố định.</summary>
    Task<OperationResult> SetPermissionAsync(UserRole role, Permission permission, bool granted, CancellationToken ct = default);
    Task<OperationResult> ResetPermissionsAsync(CancellationToken ct = default);
}

// ═════════════════════════ CÀI ĐẶT ═════════════════════════

/// <summary>Các nhóm cài đặt (tab).</summary>
public enum SettingsSection { General, Organization, Billing, Smtp, EmailTemplates, Reminders, Support, Appearance, Notifications, Website, Ai, Backup }

public interface ISettingsService
{
    /// <summary>Bản sao sâu của cài đặt hiện tại (sửa thoải mái, chỉ ghi khi Lưu).</summary>
    AppSettings GetCopy();
    /// <summary>Lưu một nhóm cài đặt từ bản sao đã sửa (các nhóm khác giữ nguyên). Kiểm tra hợp lệ theo nhóm.</summary>
    Task<OperationResult> SaveSectionAsync(SettingsSection section, AppSettings edited, CancellationToken ct = default);
    /// <summary>Kiểm tra cấu hình SMTP — MÔ PHỎNG: chỉ kiểm tra định dạng, không kết nối máy chủ, không gửi email.</summary>
    Task<OperationResult> TestSmtpAsync(SmtpSettings smtp, string recipient, CancellationToken ct = default);
    /// <summary>Xem trước mẫu email với dữ liệu mẫu (thay biến dạng {TenKhach}).</summary>
    string RenderTemplatePreview(string template);
    IReadOnlyList<string> TemplateVariables { get; }
}

// ═════════════════════════ KẾT NỐI WEBSITE (MÔ PHỎNG) ═════════════════════════

public sealed record IntegrationEndpoint(string Name, string Method, string Path, string Direction, string Status, string Description);

public sealed record SyncPreviewItem(string Entity, int Count, string Note);

public sealed record IntegrationLogItem(DateTime At, string Level, string Message);

public sealed record WebsiteIntegrationStatus(bool Connected, string Mode, string ExpectedBackendUrl, string TenantPortalUrl, string WebhookUrl,
    IReadOnlyList<IntegrationEndpoint> Endpoints, IReadOnlyList<SyncPreviewItem> Pending, IReadOnlyList<IntegrationLogItem> Log);

public interface IWebsiteIntegrationService
{
    Task<WebsiteIntegrationStatus> GetStatusAsync(CancellationToken ct = default);
    /// <summary>Kiểm tra kết nối — Demo Mode không gọi mạng; luôn báo trung thực “chưa có backend”.</summary>
    Task<OperationResult> TestConnectionAsync(CancellationToken ct = default);
}
