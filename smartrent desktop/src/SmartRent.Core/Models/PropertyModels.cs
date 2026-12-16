using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

public abstract class Entity
{
    public int Id { get; set; }
}

/// <summary>Cơ sở (tòa nhà/chi nhánh).</summary>
public sealed class Property : Entity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    /// <summary>Số nhà, tên đường.</summary>
    public string AddressLine { get; set; } = string.Empty;
    public string Ward { get; set; } = string.Empty;
    public string Province { get; set; } = string.Empty;
    public string? Description { get; set; }
    public PropertyStatus Status { get; set; } = PropertyStatus.Active;
    public DateTime CreatedAt { get; set; }
    public DateOnly? OpenedOn { get; set; }
    public int? ManagerUserId { get; set; }
    /// <summary>Màu nhận diện (hex) dùng cho card/biểu đồ.</summary>
    public string AccentHex { get; set; } = "#2563EB";
    public string? HotlinePhone { get; set; }

    public string FullAddress => string.Join(", ", new[] { AddressLine, Ward, Province }.Where(s => !string.IsNullOrWhiteSpace(s)));
}

public sealed class Floor : Entity
{
    public int PropertyId { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>Thứ tự tầng (0 = trệt, 1 = tầng 1...).</summary>
    public int Level { get; set; }
    public string? Note { get; set; }
}

/// <summary>Định nghĩa một khoản phí khác (gửi xe, vệ sinh, phí làm thẻ...).</summary>
public sealed class FeeDefinition
{
    /// <summary>Khóa ổn định để theo dõi phí một lần đã thu; không đổi khi đổi tên.</summary>
    public string Key { get; set; } = Guid.NewGuid().ToString("N")[..10];
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public FeeCycle Cycle { get; set; } = FeeCycle.Monthly;
    public FeeBasis Basis { get; set; } = FeeBasis.Fixed;
    /// <summary>Số lượng mặc định khi tính theo số lượng (ví dụ 1 xe).</summary>
    public decimal DefaultQuantity { get; set; } = 1;
    public string Unit { get; set; } = "tháng";

    public FeeDefinition Clone() => (FeeDefinition)MemberwiseClone();
}

/// <summary>Bộ đơn giá dùng cho bảng giá cơ sở hoặc giá riêng của phòng.</summary>
public sealed class TariffSet
{
    public decimal ElectricityPrice { get; set; }
    public decimal WaterPrice { get; set; }
    public decimal ServiceFee { get; set; }
    public decimal InternetFee { get; set; }
    public decimal GarbageFee { get; set; }
    public decimal ManagementFee { get; set; }
    public List<FeeDefinition> ExtraFees { get; set; } = [];

    public TariffSet Clone() => new()
    {
        ElectricityPrice = ElectricityPrice,
        WaterPrice = WaterPrice,
        ServiceFee = ServiceFee,
        InternetFee = InternetFee,
        GarbageFee = GarbageFee,
        ManagementFee = ManagementFee,
        ExtraFees = ExtraFees.Select(f => f.Clone()).ToList()
    };
}

/// <summary>
/// Bảng giá của cơ sở có ngày hiệu lực. Không sửa bảng giá đã có hiệu lực:
/// thay đổi giá = thêm bảng giá mới với ngày bắt đầu áp dụng → hóa đơn lịch sử giữ nguyên.
/// </summary>
public sealed class PropertyTariff : Entity
{
    public int PropertyId { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public TariffSet Prices { get; set; } = new();
    /// <summary>Ngày dự kiến lập hóa đơn hằng tháng (1–28).</summary>
    public int InvoiceDay { get; set; } = 1;
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    /// <summary>Bảng giá đã lên lịch nhưng bị hủy trước khi có hiệu lực.</summary>
    public bool IsCancelled { get; set; }
}
