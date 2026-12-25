using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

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
