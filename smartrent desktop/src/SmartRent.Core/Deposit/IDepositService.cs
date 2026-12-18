using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ═════════════════════════ SỔ TIỀN CỌC ═════════════════════════

public sealed record DepositRow(int Id, string Code, DateTime Date, int TenantId, string TenantName, int RoomId, string RoomCode, string PropertyName,
    DepositTxnType Type, decimal Amount, decimal SignedAmount, PaymentMethod? Method, string? Note, string RecordedBy, bool IsVoided, int OccupancyId)
{
    /// <summary>“Hình thức · người ghi” (bỏ hình thức khi không có, ví dụ khấu trừ).</summary>
    public string Caption => Method is { } m ? $"{Domain.Labels.Of(m)} · {RecordedBy}" : RecordedBy;
}

public sealed record DepositBalance(int OccupancyId, int TenantId, string TenantName, int RoomId, string RoomCode, string PropertyName, OccupancyStatus StayStatus,
    DateOnly CheckIn, DateOnly? CheckOut, DepositSummary Summary, decimal Outstanding = 0)
{
    /// <summary>Số có thể cấn trừ = min(cọc đang giữ, công nợ của đợt ở).</summary>
    public decimal Offsettable => Math.Min(Summary.Held, Outstanding);
    /// <summary>Hoàn cọc sau khi đợt ở kết thúc (trả/chuyển phòng) và còn giữ cọc.</summary>
    public bool CanRefund => StayStatus != OccupancyStatus.Active && Summary.Held > 0;
}

public sealed record DepositTotals(decimal Held, decimal Received, decimal Refunded, decimal Deducted, decimal Shortfall, int PendingRefunds);

/// <param name="Filter">held (đang giữ &gt; 0) · shortfall (thiếu cọc) · refund (đã trả phòng còn giữ cọc) · all</param>
public sealed record DepositQuery(string? Search = null, int? PropertyId = null, string Filter = "held");

public interface IDepositService
{
    Task<IReadOnlyList<DepositBalance>> GetBalancesAsync(DepositQuery query, CancellationToken ct = default);
    Task<IReadOnlyList<DepositRow>> GetLedgerAsync(int? occupancyId, int? propertyId, string? search, CancellationToken ct = default);
    Task<DepositTotals> GetTotalsAsync(int? propertyId, CancellationToken ct = default);
    /// <summary>Nhận thêm cọc (Received) hoặc hoàn cọc (Refund ≤ số đang giữ). Cấn trừ vào công nợ đi qua <see cref="OffsetToInvoicesAsync"/>.</summary>
    Task<OperationResult<int>> RecordAsync(int occupancyId, DepositTxnType type, decimal amount, PaymentMethod method, string? note, CancellationToken ct = default);
    /// <summary>Cấn trừ cọc vào hóa đơn còn nợ (giao dịch thu “cấn trừ cọc” + ghi sổ cọc).</summary>
    Task<OperationResult<int>> OffsetToInvoicesAsync(int occupancyId, decimal amount, string? note, CancellationToken ct = default);
    Task<OperationResult> VoidAsync(int id, string reason, CancellationToken ct = default);
}
