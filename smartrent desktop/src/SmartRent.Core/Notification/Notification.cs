using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

public sealed class Notification : Entity
{
    public NotificationType Type { get; set; }
    public NotificationSeverity Severity { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
    public bool IsHandled { get; set; }
    public DateTime? HandledAt { get; set; }
    public string? HandledBy { get; set; }
    public EntityKind? TargetKind { get; set; }
    public int? TargetId { get; set; }
    public int? PropertyId { get; set; }
    /// <summary>Khóa chống tạo trùng thông báo cho cùng một sự việc.</summary>
    public string? DedupKey { get; set; }
}
