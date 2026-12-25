using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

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
