using SmartRent.Core.Common;
using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

public sealed class UtilityMeter : Entity
{
    public int RoomId { get; set; }
    public MeterKind Kind { get; set; }
    public string SerialNumber { get; set; } = string.Empty;
    public DateOnly InstalledOn { get; set; }
    public decimal InitialReading { get; set; }
    public MeterStatus Status { get; set; } = MeterStatus.Active;
    public DateOnly? RemovedOn { get; set; }
    public decimal? FinalReading { get; set; }
    public string? ReplaceReason { get; set; }
    public int? ReplacedByMeterId { get; set; }
}

/// <summary>Chỉ số của một công tơ trong một kỳ. Mỗi công tơ chỉ có tối đa một chỉ số/kỳ.</summary>
public sealed class UtilityReading : Entity
{
    public int MeterId { get; set; }
    public int RoomId { get; set; }
    public MeterKind Kind { get; set; }
    public BillingMonth Period { get; set; }
    public decimal PreviousValue { get; set; }
    public decimal CurrentValue { get; set; }
    /// <summary>Lượng tiêu thụ chuyển từ công tơ cũ khi thay công tơ trong kỳ.</summary>
    public decimal CarriedConsumption { get; set; }
    public DateOnly ReadingDate { get; set; }
    public ReadingStatus Status { get; set; } = ReadingStatus.Draft;
    public string? Note { get; set; }
    public string RecordedBy { get; set; } = string.Empty;
    public DateTime UpdatedAt { get; set; }
    public List<ReadingRevision> Revisions { get; set; } = [];

    public decimal Consumption => Math.Max(0, CurrentValue - PreviousValue) + CarriedConsumption;
}

public sealed class ReadingRevision
{
    public DateTime At { get; set; }
    public string By { get; set; } = string.Empty;
    public decimal OldValue { get; set; }
    public decimal NewValue { get; set; }
    public string Reason { get; set; } = string.Empty;
}

/// <summary>Kỳ tính tiền của một cơ sở. Khi Locked: chặn sửa chỉ số/phát hành mới.</summary>
public sealed class BillingPeriod : Entity
{
    public int PropertyId { get; set; }
    public BillingMonth Period { get; set; }
    public BillingPeriodStatus Status { get; set; } = BillingPeriodStatus.Open;
    public DateTime? LockedAt { get; set; }
    public string? LockedBy { get; set; }
}
