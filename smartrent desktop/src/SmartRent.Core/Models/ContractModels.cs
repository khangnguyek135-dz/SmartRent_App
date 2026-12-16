using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

/// <summary>
/// Hợp đồng thuê. Điều khoản (thời hạn, giá) nằm trong các <see cref="ContractVersion"/>:
/// gia hạn/phụ lục/điều chỉnh giá tạo phiên bản mới, không ghi đè phiên bản cũ.
/// </summary>
public sealed class Contract : Entity
{
    public string Code { get; set; } = string.Empty;
    public int TenantId { get; set; }
    public int RoomId { get; set; }
    public int PropertyId { get; set; }
    public int? OccupancyId { get; set; }
    public ContractStatus Status { get; set; } = ContractStatus.Draft;
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateOnly? SignedOn { get; set; }
    public DateOnly? ActivatedOn { get; set; }
    public DateOnly? TerminatedOn { get; set; }
    public string? TerminationReason { get; set; }
    public string Terms { get; set; } = string.Empty;
    public List<ContractVersion> Versions { get; set; } = [];
    public List<ContractFile> Files { get; set; } = [];
    /// <summary>Hợp đồng trước đó (khi chuyển phòng phát hành hợp đồng mới).</summary>
    public int? PreviousContractId { get; set; }

    public ContractVersion Original => Versions.OrderBy(v => v.VersionNo).First();
    public ContractVersion Current => Versions.OrderBy(v => v.VersionNo).Last();
    public DateOnly StartDate => Original.StartDate;
    public DateOnly EndDate => Current.EndDate;

    /// <summary>Phiên bản có hiệu lực tại một ngày (phiên bản mới nhất có EffectiveFrom ≤ ngày).</summary>
    public ContractVersion VersionAt(DateOnly date) =>
        Versions.Where(v => v.EffectiveFrom <= date).OrderBy(v => v.VersionNo).LastOrDefault() ?? Original;
}

public sealed class ContractVersion
{
    public int VersionNo { get; set; }
    public ContractVersionKind Kind { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public int DurationMonths { get; set; }
    public decimal MonthlyRent { get; set; }
    public decimal Deposit { get; set; }
    public decimal ServiceFee { get; set; }
    /// <summary>Khi true, đơn giá điện/nước cố định theo hợp đồng thay cho bảng giá cơ sở.</summary>
    public bool FixUtilityPrices { get; set; }
    public decimal ElectricityPrice { get; set; }
    public decimal WaterPrice { get; set; }
    /// <summary>Ngày thanh toán hằng tháng theo thỏa thuận.</summary>
    public int PaymentDay { get; set; } = 5;
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;

    public ContractVersion CloneAs(int versionNo, ContractVersionKind kind) => new()
    {
        VersionNo = versionNo,
        Kind = kind,
        EffectiveFrom = EffectiveFrom,
        StartDate = StartDate,
        EndDate = EndDate,
        DurationMonths = DurationMonths,
        MonthlyRent = MonthlyRent,
        Deposit = Deposit,
        ServiceFee = ServiceFee,
        FixUtilityPrices = FixUtilityPrices,
        ElectricityPrice = ElectricityPrice,
        WaterPrice = WaterPrice,
        PaymentDay = PaymentDay
    };
}

public sealed class ContractFile
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public string FileName { get; set; } = string.Empty;
    /// <summary>Đường dẫn cục bộ (chỉ lưu trong phiên demo).</summary>
    public string Source { get; set; } = string.Empty;
    public DateTime AddedAt { get; set; }
}
