using SmartRent.Core.Common;
using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

/// <summary>Giao dịch thu tiền — sự kiện độc lập, phân bổ vào một hoặc nhiều hóa đơn.</summary>
public sealed class Payment : Entity
{
    public string Code { get; set; } = string.Empty;
    public int TenantId { get; set; }
    public int? RoomId { get; set; }
    public int? PropertyId { get; set; }
    public DateTime ReceivedAt { get; set; }
    public decimal Amount { get; set; }
    public PaymentMethod Method { get; set; }
    /// <summary>Mã tham chiếu chuyển khoản/chứng từ.</summary>
    public string? Reference { get; set; }
    public string? Note { get; set; }
    public string RecordedBy { get; set; } = string.Empty;
    public DateTime RecordedAt { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Completed;
    public DateTime? VoidedAt { get; set; }
    public string? VoidedBy { get; set; }
    public string? VoidReason { get; set; }
    public List<PaymentAllocation> Allocations { get; set; } = [];
    /// <summary>Khóa chống ghi nhận lặp khi người dùng bấm nhiều lần/gửi lại.</summary>
    public string IdempotencyKey { get; set; } = string.Empty;

    public bool IsValid => Status == PaymentStatus.Completed;
    /// <summary>Tiền thực nhận (tiền mặt/chuyển khoản) — cấn trừ cọc không phải dòng tiền mới.</summary>
    public bool IsCashInflow => IsValid && Method != PaymentMethod.DepositOffset;
}

public sealed class PaymentAllocation
{
    public int InvoiceId { get; set; }
    public decimal Amount { get; set; }
}
