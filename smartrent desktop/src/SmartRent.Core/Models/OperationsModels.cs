using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

public sealed class MaintenanceTicket : Entity
{
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TicketCategory Category { get; set; }
    public TicketPriority Priority { get; set; } = TicketPriority.Normal;
    public TicketStatus Status { get; set; } = TicketStatus.New;
    public int? PropertyId { get; set; }
    public int? RoomId { get; set; }
    public int? ReporterTenantId { get; set; }
    public string ReporterName { get; set; } = string.Empty;
    public bool ReportedByStaff { get; set; }
    public int? AssigneeUserId { get; set; }
    public DateTime ReportedAt { get; set; }
    public DateTime SlaDueAt { get; set; }
    public DateTime? AcknowledgedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public decimal? EstimatedCost { get; set; }
    public decimal? ActualCost { get; set; }
    /// <summary>Khoản chi sửa chữa liên kết trong Thu chi (duy nhất).</summary>
    public int? CashEntryId { get; set; }
    public List<string> Images { get; set; } = [];
    public List<TicketMessage> Messages { get; set; } = [];
    public List<TicketEvent> Events { get; set; } = [];
    public int ReopenCount { get; set; }
    public string? ResolutionNote { get; set; }
}

public sealed class TicketMessage
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public DateTime At { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string SenderRole { get; set; } = string.Empty;
    public bool FromTenant { get; set; }
    public bool IsInternalNote { get; set; }
    public string Body { get; set; } = string.Empty;
    public List<string> Images { get; set; } = [];
}

public sealed class TicketEvent
{
    public DateTime At { get; set; }
    public string Actor { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? Detail { get; set; }
}

public sealed class Asset : Entity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public AssetCategory Category { get; set; }
    public int PropertyId { get; set; }
    /// <summary>Null = tài sản khu vực chung của cơ sở.</summary>
    public int? RoomId { get; set; }
    public string? Brand { get; set; }
    public string? SerialNumber { get; set; }
    public DateOnly PurchaseDate { get; set; }
    public decimal PurchaseValue { get; set; }
    public AssetCondition Condition { get; set; } = AssetCondition.Good;
    public DateOnly? WarrantyUntil { get; set; }
    public int MaintenanceIntervalMonths { get; set; }
    public DateOnly? NextMaintenanceDate { get; set; }
    public string? Note { get; set; }
    public List<AssetHistoryEntry> History { get; set; } = [];
}

public sealed class AssetHistoryEntry
{
    public DateTime At { get; set; }
    public AssetEventType Type { get; set; }
    public string Description { get; set; } = string.Empty;
    public AssetCondition? Condition { get; set; }
    public string Actor { get; set; } = string.Empty;
    public int? OccupancyId { get; set; }
    public decimal? Cost { get; set; }
}
