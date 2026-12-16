using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

/// <summary>Tài khoản nhân sự (OWNER/ADMIN/MANAGER/ACCOUNTANT/STAFF) — chỉ dùng cho phiên demo.</summary>
public sealed class AppUser : Entity
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public UserStatus Status { get; set; } = UserStatus.Active;
    /// <summary>Cơ sở được phép quản lý; rỗng = toàn bộ workspace (chỉ áp dụng OWNER/ADMIN/ACCOUNTANT).</summary>
    public List<int> AllowedPropertyIds { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public string AvatarHex { get; set; } = "#2563EB";

    public bool HasFullScope => AllowedPropertyIds.Count == 0;
}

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

/// <summary>Nhật ký thao tác: ai làm gì, lúc nào, trước/sau, lý do.</summary>
public sealed class AuditEntry : Entity
{
    public DateTime At { get; set; }
    public string Actor { get; set; } = string.Empty;
    public UserRole? ActorRole { get; set; }
    public string Action { get; set; } = string.Empty;
    public EntityKind EntityKind { get; set; }
    public int? EntityId { get; set; }
    public string EntityLabel { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public string? Before { get; set; }
    public string? After { get; set; }
    public int? PropertyId { get; set; }
}

public sealed class AiConversation : Entity
{
    public int UserId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public List<AiMessage> Messages { get; set; } = [];
}

public sealed class AiMessage
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public AiRole Role { get; set; }
    public string Text { get; set; } = string.Empty;
    public DateTime At { get; set; }
    public bool IsUnsupported { get; set; }
    public List<AiResultCard> Cards { get; set; } = [];
    public List<string> FollowUps { get; set; } = [];
    public AiProposedAction? ProposedAction { get; set; }
    /// <summary>Tóm tắt nguồn dữ liệu đã dùng để trả lời.</summary>
    public string? SourceSummary { get; set; }
}

public sealed class AiResultCard
{
    public string Title { get; set; } = string.Empty;
    public string? Subtitle { get; set; }
    public string? Value { get; set; }
    public StatusTone Tone { get; set; }
    public EntityKind? TargetKind { get; set; }
    public int? TargetId { get; set; }
    /// <summary>Khóa trang + bộ lọc để mở danh sách liên quan (ví dụ "invoices?status=unpaid").</summary>
    public string? NavigationKey { get; set; }
}

/// <summary>Hành động AI đề xuất — chỉ mô phỏng, cần người dùng xác nhận, không thực thi thật.</summary>
public sealed class AiProposedAction
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    /// <summary>Loại hành động (remind-overdue · draft-email) và đối tượng liên quan — dùng khi xác nhận.</summary>
    public string Kind { get; set; } = string.Empty;
    public List<int> TargetIds { get; set; } = [];
    public string? ResultMessage { get; set; }
    public string ConfirmLabel { get; set; } = "Xác nhận";
    public bool IsConfirmed { get; set; }
    public bool IsDismissed { get; set; }
    public string? Draft { get; set; }
}
