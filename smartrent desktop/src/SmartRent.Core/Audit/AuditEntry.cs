using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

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
