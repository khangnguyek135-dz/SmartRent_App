using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ═════════════════════════ GIAO DỊCH THU ═════════════════════════

/// <param name="Filter">all · Completed · Voided · cash (tiền thực thu) · offset (cấn trừ cọc)</param>
public sealed record PaymentQuery(
    string? Search = null, int? PropertyId = null, string Filter = "all", PaymentMethod? Method = null, DateOnly? From = null, DateOnly? To = null,
    int PageIndex = 0, int PageSize = 20, string? SortBy = null, bool Descending = false)
    : ListQuery(Search, PageIndex, PageSize, SortBy, Descending);

public sealed record PaymentTotals(int Count, decimal CashIn, decimal DepositOffset, int Voided, decimal VoidedAmount);

public sealed class PaymentDetail
{
    public required Payment Payment { get; init; }
    public required PaymentRow Row { get; init; }
    public required IReadOnlyList<AllocationRow> Allocations { get; init; }
    public bool CanVoid { get; init; }
}

public sealed record AllocationInput(int InvoiceId, decimal Amount);

public sealed record AllocationRow(InvoiceRow Invoice, decimal Amount);

/// <param name="Allocations">Rỗng = tự phân bổ vào hóa đơn đến hạn sớm nhất.</param>
/// <param name="IdempotencyKey">Khóa chống ghi trùng khi bấm lặp/gửi lại — cùng khóa trả về giao dịch đã ghi.</param>
/// <param name="ConfirmPossibleDuplicate">Xác nhận vẫn ghi dù giống giao dịch gần đây (cùng khách, số tiền, tham chiếu trong 24 giờ).</param>
public sealed record PaymentInput(int TenantId, decimal Amount, PaymentMethod Method, DateTime ReceivedAt, string? Reference, string? Note,
    IReadOnlyList<AllocationInput> Allocations, string IdempotencyKey, bool ConfirmPossibleDuplicate = false);

public interface IPaymentService
{
    Task<PagedResult<PaymentRow>> GetListAsync(PaymentQuery query, CancellationToken ct = default);
    Task<PaymentTotals> GetTotalsAsync(PaymentQuery query, CancellationToken ct = default);
    Task<PaymentDetail?> GetDetailAsync(int id, CancellationToken ct = default);
    Task<IReadOnlyList<InvoiceRow>> GetOpenInvoicesAsync(int tenantId, CancellationToken ct = default);
    IReadOnlyList<LookupItem> GetPayers();
    /// <summary>Ghi nhận thu tiền. Lỗi mã “possible-duplicate” khi nghi trùng (cần xác nhận lại).</summary>
    Task<OperationResult<int>> RecordAsync(PaymentInput input, CancellationToken ct = default);
    Task<OperationResult> VoidAsync(int id, string reason, CancellationToken ct = default);
}
