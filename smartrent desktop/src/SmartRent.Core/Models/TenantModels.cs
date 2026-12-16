using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

/// <summary>Hồ sơ khách thuê. Trạng thái “đang ở/đã trả phòng” suy ra từ các đợt lưu trú.</summary>
public sealed class Tenant : Entity
{
    public string Code { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public Gender Gender { get; set; }
    public IdDocumentType IdType { get; set; }
    public string? IdNumber { get; set; }
    public DateOnly? IdIssuedOn { get; set; }
    public string? IdIssuedPlace { get; set; }
    public string? PermanentAddress { get; set; }
    public string? ContactAddress { get; set; }
    public string? Occupation { get; set; }
    public string? EmergencyContactName { get; set; }
    public string? EmergencyContactPhone { get; set; }
    /// <summary>Ảnh giấy tờ demo (đường dẫn cục bộ hoặc "demo:id-front").</summary>
    public string? IdFrontImage { get; set; }
    public string? IdBackImage { get; set; }
    public VerificationStatus Verification { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string? VerifiedBy { get; set; }
    public DateTime CreatedAt { get; set; }
    public string? Note { get; set; }
    public bool IsArchived { get; set; }
    /// <summary>Biển số xe (phục vụ phí gửi xe theo số lượng).</summary>
    public List<string> Vehicles { get; set; } = [];
}

public sealed class CoResident
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string FullName { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string? IdNumber { get; set; }
    public string Relationship { get; set; } = string.Empty;
    public DateOnly FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public bool IsActiveOn(DateOnly date) => FromDate <= date && (ToDate is null || ToDate >= date);
}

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
