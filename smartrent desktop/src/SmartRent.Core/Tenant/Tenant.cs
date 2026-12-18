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
