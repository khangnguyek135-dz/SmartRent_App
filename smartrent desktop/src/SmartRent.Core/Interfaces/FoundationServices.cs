using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ───────────────────────── Xác thực demo ─────────────────────────

public sealed record DemoAccount(string Email, string FullName, UserRole Role, string Title, string ScopeDescription, string AvatarHex);

public interface IAuthService
{
    IReadOnlyList<DemoAccount> GetDemoAccounts();
    /// <summary>Đăng nhập MÔ PHỎNG — không phải cơ chế bảo mật thật, không lưu mật khẩu.</summary>
    Task<OperationResult<AppUser>> LoginAsync(string email, string password, CancellationToken ct = default);
    Task LogoutAsync();
}

// ───────────────────────── Danh mục tra cứu ─────────────────────────

public sealed record LookupItem(int Id, string Name, string? Subtitle = null, string? AccentHex = null)
{
    public override string ToString() => Name;
}

public interface ILookupService
{
    IReadOnlyList<LookupItem> GetProperties(bool includeArchived = false);
    IReadOnlyList<LookupItem> GetStaff();
    IReadOnlyList<LookupItem> GetCashCategories(CashDirection? direction = null);
}

// ───────────────────────── Dashboard ─────────────────────────

public sealed record DashboardFilter(int? PropertyId, PeriodMode Mode, BillingMonth Month, int Year, DateOnly From, DateOnly To);

public sealed record TrendPoint(BillingMonth Period, decimal Primary, decimal Secondary, decimal Tertiary = 0);

public sealed record PropertyPerformance(int PropertyId, string Name, string AccentHex, decimal Revenue, int Rooms, int Occupied, decimal OccupancyRate);

public sealed record OverdueInvoiceItem(int InvoiceId, string Code, string TenantName, string RoomCode, string PropertyName, decimal Outstanding, int DaysOverdue);

public sealed record ExpiringContractItem(int ContractId, string Code, string TenantName, string RoomCode, DateOnly EndDate, int DaysRemaining, ContractDisplayStatus Status);

public sealed record TicketItem(int TicketId, string Code, string Title, string Location, TicketPriority Priority, TicketStatus Status, string SlaText, bool IsBreached, DateTime ReportedAt);

public sealed record AlertItem(string Title, string Description, NotificationSeverity Severity, int Count, NavigationTarget Target, string Icon);

public sealed class DashboardData
{
    public required string PeriodLabel { get; init; }
    public required string ComparisonLabel { get; init; }
    public DateOnly From { get; init; }
    public DateOnly To { get; init; }
    public BillingMonth FirstPeriod { get; init; }
    public BillingMonth LastPeriod { get; init; }

    public int PropertyCount { get; init; }
    public int RoomCount { get; init; }
    public int RentableRooms { get; init; }
    public int OccupiedRooms { get; init; }
    public int AvailableRooms { get; init; }
    public int MaintenanceRooms { get; init; }
    public int HiddenRooms { get; init; }
    public int ReservedRooms { get; init; }
    public decimal OccupancyRate { get; init; }

    /// <summary>Doanh thu theo kỳ (hóa đơn hợp lệ thuộc kỳ).</summary>
    public decimal Revenue { get; init; }
    public decimal RevenuePrevious { get; init; }
    public int InvoiceCount { get; init; }
    /// <summary>Đã thu của các hóa đơn thuộc kỳ.</summary>
    public decimal CollectedForPeriod { get; init; }
    public decimal CollectionRate { get; init; }
    /// <summary>Thực thu theo ngày giao dịch (không gồm cấn trừ cọc).</summary>
    public decimal CashInflow { get; init; }
    public decimal OtherIncome { get; init; }
    public decimal Expenses { get; init; }
    public decimal ExpensesPrevious { get; init; }
    public decimal NetCashFlow { get; init; }
    /// <summary>Doanh thu theo kỳ − chi phí (tạm tính, không phải lợi nhuận kế toán).</summary>
    public decimal OperatingResult { get; init; }
    /// <summary>Công nợ tại thời điểm xem (mọi kỳ).</summary>
    public decimal Outstanding { get; init; }
    public decimal OverdueAmount { get; init; }
    public int OverdueCount { get; init; }
    public decimal DepositsHeld { get; init; }

    public int ExpiringContracts { get; init; }
    public int ExpiredContracts { get; init; }
    public int OccupanciesWithoutContract { get; init; }
    public int OpenTickets { get; init; }
    public int UrgentTickets { get; init; }
    public int NewTickets { get; init; }

    public IReadOnlyList<TrendPoint> RevenueTrend { get; init; } = [];
    public IReadOnlyList<TrendPoint> CashFlowTrend { get; init; } = [];
    public IReadOnlyList<PropertyPerformance> TopProperties { get; init; } = [];
    public IReadOnlyList<OverdueInvoiceItem> OverdueInvoices { get; init; } = [];
    public IReadOnlyList<ExpiringContractItem> ContractsToReview { get; init; } = [];
    public IReadOnlyList<TicketItem> TicketsToHandle { get; init; } = [];
    public IReadOnlyList<ActivityItem> RecentActivities { get; init; } = [];
    public IReadOnlyList<AlertItem> Alerts { get; init; } = [];

    public decimal RevenueChange => RevenuePrevious == 0 ? (Revenue > 0 ? 1 : 0) : (Revenue - RevenuePrevious) / RevenuePrevious;
}

public interface IDashboardService
{
    Task<DashboardData> GetAsync(DashboardFilter filter, CancellationToken ct = default);
}

// ───────────────────────── Nhật ký hoạt động ─────────────────────────

public sealed record ActivityItem(int Id, DateTime At, string Actor, UserRole? ActorRole, string Action, EntityKind Kind, int? EntityId,
    string EntityLabel, string Description, string? Reason, string? Before, string? After, NavigationTarget? Target);

public sealed record AuditQuery(string? Search = null, EntityKind? Kind = null, string? Actor = null, DateOnly? From = null, DateOnly? To = null, int PageIndex = 0, int PageSize = 20);

public interface IAuditService
{
    Task<IReadOnlyList<ActivityItem>> GetRecentAsync(int count, CancellationToken ct = default);
    Task<IReadOnlyList<ActivityItem>> GetForEntityAsync(EntityKind kind, int entityId, CancellationToken ct = default);
    Task<PagedResult<ActivityItem>> QueryAsync(AuditQuery query, CancellationToken ct = default);
}

// ───────────────────────── Thông báo ─────────────────────────

public sealed record NotificationItem(int Id, NotificationType Type, NotificationSeverity Severity, string Title, string Message, DateTime CreatedAt,
    bool IsRead, bool IsHandled, DateTime? HandledAt, string? HandledBy, NavigationTarget? Target, string? PropertyName);

public sealed record NotificationQuery(NotificationType? Type = null, bool UnreadOnly = false, bool IncludeHandled = true);

public interface INotificationService
{
    int GetUnreadCount();
    Task<IReadOnlyList<NotificationItem>> GetAsync(NotificationQuery query, CancellationToken ct = default);
    Task MarkReadAsync(int id, bool read = true, CancellationToken ct = default);
    Task MarkAllReadAsync(CancellationToken ct = default);
    Task MarkHandledAsync(int id, CancellationToken ct = default);
    /// <summary>Quét lại dữ liệu để tạo/giải quyết cảnh báo. Trả về số thông báo mới.</summary>
    Task<int> RefreshAsync(CancellationToken ct = default);
}

// ───────────────────────── Badge của shell ─────────────────────────

public sealed record ShellBadges(int UnreadNotifications, int NewTickets, int OverdueInvoices, int MissingReadings);

public interface IBadgeService
{
    ShellBadges GetBadges();
}

// ───────────────────────── Tìm kiếm toàn cục ─────────────────────────

public sealed record SearchResult(EntityKind Kind, int Id, string Title, string Subtitle, NavigationTarget Target);

public interface ISearchService
{
    Task<IReadOnlyList<SearchResult>> SearchAsync(string text, int limit = 12, CancellationToken ct = default);
}
