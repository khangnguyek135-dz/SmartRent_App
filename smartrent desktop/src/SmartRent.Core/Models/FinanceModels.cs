using SmartRent.Core.Common;
using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

/// <summary>
/// Hóa đơn của một đợt lưu trú trong một kỳ. Sau khi phát hành, các khoản (Items) là bất biến;
/// mọi thay đổi đi qua <see cref="InvoiceAdjustment"/> có lý do. Trạng thái thanh toán được suy ra
/// từ các <see cref="Payment"/> hợp lệ, không lưu cờ PAID.
/// </summary>
public sealed class Invoice : Entity
{
    public string Code { get; set; } = string.Empty;
    public int PropertyId { get; set; }
    public int RoomId { get; set; }
    public int TenantId { get; set; }
    public int OccupancyId { get; set; }
    public int? ContractId { get; set; }
    public BillingMonth Period { get; set; }
    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public List<InvoiceItem> Items { get; set; } = [];
    public List<InvoiceAdjustment> Adjustments { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime? IssuedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancelledBy { get; set; }
    public string? CancelReason { get; set; }
    public DateTime? LastReminderAt { get; set; }
    public int ReminderCount { get; set; }
    /// <summary>
    /// Hóa đơn quyết toán khi trả/chuyển phòng (chốt điện nước tới chỉ số bàn giao, phí phát sinh). Không tính vào khóa chống trùng
    /// “một hóa đơn định kỳ cho mỗi đợt lưu trú – kỳ”.
    /// </summary>
    public bool IsSettlement { get; set; }
    public string? Note { get; set; }

    public decimal Subtotal => Items.Sum(i => i.Amount);
    public decimal AdjustmentTotal => Adjustments.Sum(a => a.Amount);
    /// <summary>Tổng phải thu hợp lệ (không âm).</summary>
    public decimal Total => Math.Max(0, Subtotal + AdjustmentTotal);
    /// <summary>Hóa đơn được tính vào phải thu/công nợ (đã phát hành, chưa hủy).</summary>
    public bool IsReceivable => Status == InvoiceStatus.Issued;
}

public sealed class InvoiceItem
{
    public InvoiceItemKind Kind { get; set; }
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1;
    public string Unit { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public decimal Amount { get; set; }
    /// <summary>Diễn giải thêm, ví dụ “Chỉ số 1.234 → 1.389”.</summary>
    public string? Detail { get; set; }
    /// <summary>Nguồn đơn giá (bảng giá cơ sở, giá riêng phòng, hợp đồng...).</summary>
    public string? PriceSource { get; set; }
    /// <summary>Khóa phí gốc — dùng chống thu lặp phí một lần.</summary>
    public string? SourceFeeKey { get; set; }

    public InvoiceItem Clone() => (InvoiceItem)MemberwiseClone();
}

public sealed class InvoiceAdjustment
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N")[..8];
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    /// <summary>Số tiền điều chỉnh (âm = giảm trừ, dương = thu thêm).</summary>
    public decimal Amount { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}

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

/// <summary>Sổ tiền cọc — tách khỏi doanh thu.</summary>
public sealed class DepositTransaction : Entity
{
    public string Code { get; set; } = string.Empty;
    public int TenantId { get; set; }
    public int RoomId { get; set; }
    public int? ContractId { get; set; }
    public int OccupancyId { get; set; }
    public DepositTxnType Type { get; set; }
    /// <summary>Luôn dương; chiều tăng/giảm số dư xác định bởi Type.</summary>
    public decimal Amount { get; set; }
    public DateTime Date { get; set; }
    public PaymentMethod? Method { get; set; }
    public string? Note { get; set; }
    public string RecordedBy { get; set; } = string.Empty;
    public int? RelatedInvoiceId { get; set; }
    public int? RelatedPaymentId { get; set; }
    public bool IsVoided { get; set; }

    /// <summary>Ảnh hưởng lên số dư cọc đang giữ.</summary>
    public decimal SignedAmount => IsVoided ? 0 : Type switch
    {
        DepositTxnType.Received or DepositTxnType.TransferIn => Amount,
        _ => -Amount
    };
}

/// <summary>Khoản thu/chi vận hành (ngoài tiền phòng thu qua hóa đơn).</summary>
public sealed class CashEntry : Entity
{
    public string Code { get; set; } = string.Empty;
    public CashDirection Direction { get; set; }
    public int CategoryId { get; set; }
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public int? PropertyId { get; set; }
    public int? RoomId { get; set; }
    public string Description { get; set; } = string.Empty;
    public PaymentMethod Method { get; set; } = PaymentMethod.Cash;
    public string? Counterparty { get; set; }
    public string? Reference { get; set; }
    public string RecordedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    /// <summary>Liên kết ticket — một ticket chỉ có một khoản chi sửa chữa.</summary>
    public int? TicketId { get; set; }
    public bool IsVoided { get; set; }
    public string? VoidReason { get; set; }
}

public sealed class CashCategory : Entity
{
    public string Name { get; set; } = string.Empty;
    public CashDirection Direction { get; set; }
    public string Icon { get; set; } = "Money";
    public string ColorHex { get; set; } = "#64748B";
    public bool IsSystem { get; set; }
    public bool IsArchived { get; set; }
}
