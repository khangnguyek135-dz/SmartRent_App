using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ───────────────────────── Thông báo ─────────────────────────

public sealed record NotificationItem(int Id, NotificationType Type, NotificationSeverity Severity, string Title, string Message, DateTime CreatedAt,
    bool IsRead, bool IsHandled, DateTime? HandledAt, string? HandledBy, NavigationTarget? Target, string? PropertyName);

public sealed record NotificationQuery(NotificationType? Type = null, bool UnreadOnly = false, bool IncludeHandled = true, string? Search = null);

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
