using SmartRent.Core.Common;
using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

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
