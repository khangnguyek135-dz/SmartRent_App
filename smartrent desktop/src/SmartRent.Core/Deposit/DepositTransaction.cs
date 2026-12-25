using SmartRent.Core.Common;
using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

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
