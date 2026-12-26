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

    /// <summary>Chỉ số cũ, chỉ số mới và phần cộng từ công tơ cũ của dòng điện nước, đọc lại từ diễn giải.</summary>
    public (decimal Previous, decimal Current, decimal Carried)? MeterReadings()
    {
        var match = System.Text.RegularExpressions.Regex.Match(Detail ?? "", @"Chỉ số ([\d.,]+) → ([\d.,]+)(?: \(\+([\d.,]+))?");
        if (!match.Success) return null;
        decimal Read(int group) => match.Groups[group].Success
            ? decimal.Parse(match.Groups[group].Value, System.Globalization.NumberStyles.Number, Money.Vietnamese) : 0;
        return (Read(1), Read(2), Read(3));
    }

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
