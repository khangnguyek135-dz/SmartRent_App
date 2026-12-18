using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

/// <summary>
/// Đợt lưu trú: khách chính ở một phòng trong một khoảng thời gian.
/// Đây là nguồn sự thật cho “phòng đang có người thuê”.
/// </summary>
public sealed class Occupancy : Entity
{
    public int RoomId { get; set; }
    public int TenantId { get; set; }
    public int? ContractId { get; set; }
    public DateOnly CheckInDate { get; set; }
    public DateOnly? CheckOutDate { get; set; }
    public OccupancyStatus Status { get; set; } = OccupancyStatus.Active;
    public OccupancyEndReason? EndReason { get; set; }
    public int? TransferredFromId { get; set; }
    public int? TransferredToId { get; set; }
    public List<CoResident> CoResidents { get; set; } = [];
    public HandoverRecord? CheckInHandover { get; set; }
    public HandoverRecord? CheckOutHandover { get; set; }
    /// <summary>Số lượng cho các phí tính theo số lượng (khóa = FeeDefinition.Key).</summary>
    public Dictionary<string, decimal> FeeQuantities { get; set; } = [];
    public string? Note { get; set; }

    public bool IsActive => Status == OccupancyStatus.Active;

    public int OccupantCountOn(DateOnly date) => 1 + CoResidents.Count(c => c.IsActiveOn(date));

    public bool CoversDate(DateOnly date) => CheckInDate <= date && (CheckOutDate is null || CheckOutDate >= date);
}

/// <summary>Biên bản bàn giao khi nhận/trả/chuyển phòng.</summary>
public sealed class HandoverRecord
{
    public DateOnly Date { get; set; }
    public decimal ElectricityReading { get; set; }
    public decimal WaterReading { get; set; }
    public List<AssetCheckItem> Assets { get; set; } = [];
    public List<ChargeLine> Charges { get; set; } = [];
    public string? Note { get; set; }
    public string RecordedBy { get; set; } = string.Empty;
    public DateTime RecordedAt { get; set; }
}

public sealed class AssetCheckItem
{
    public int AssetId { get; set; }
    public string AssetName { get; set; } = string.Empty;
    public bool Present { get; set; } = true;
    public AssetCondition Condition { get; set; } = AssetCondition.Good;
    public string? Note { get; set; }
}

/// <summary>Khoản phát sinh khi bàn giao (hư hỏng, vệ sinh...).</summary>
public sealed class ChargeLine
{
    public string Description { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}
