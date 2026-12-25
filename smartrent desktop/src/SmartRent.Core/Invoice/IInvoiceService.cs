using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ═════════════════════════ HÓA ĐƠN & CÔNG NỢ ═════════════════════════

/// <param name="Filter">all · Pending · PartiallyPaid · Overdue · Paid · Cancelled · unpaid (còn nợ)</param>
public sealed record InvoiceQuery(
    string? Search = null, int? PropertyId = null, string Filter = "all", BillingMonth? Period = null, int? TenantId = null,
    int PageIndex = 0, int PageSize = 20, string? SortBy = null, bool Descending = false)
    : ListQuery(Search, PageIndex, PageSize, SortBy, Descending);

public sealed record InvoiceCounts(int All, int Pending, int PartiallyPaid, int Overdue, int Paid, int Cancelled, decimal Receivable, decimal Collected, decimal Outstanding, decimal OverdueAmount);

public sealed class InvoiceDetail
{
    public required Invoice Invoice { get; init; }
    public required InvoiceRow Row { get; init; }
    public required string TenantPhone { get; init; }
    public string? TenantEmail { get; init; }
    public required string RoomName { get; init; }
    public required string PropertyAddress { get; init; }
    public string? ContractCode { get; init; }
    public required IReadOnlyList<PaymentRow> Payments { get; init; }
    public required IReadOnlyList<ActivityItem> Activities { get; init; }
    public int DaysOverdue { get; init; }
    public bool CanRecordPayment { get; init; }
    public bool CanAdjust { get; init; }
    public bool CanCancel { get; init; }
    public string? CancelBlockReason { get; init; }
}

/// <summary>Công nợ theo nhóm (khách / phòng / cơ sở) kèm tuổi nợ.</summary>
public sealed record DebtRow(string Key, string Name, string? Caption, int? TenantId, int? RoomId, int? PropertyId, int Invoices,
    decimal Outstanding, decimal NotDue, decimal Days1To30, decimal Days31To60, decimal Over60, DateOnly? OldestDue);

public sealed record InvoicePrintHeader(string Name, string? Address, string? Phone, string? TaxCode, string? BankInfo);

public interface IInvoiceService
{
    Task<PagedResult<InvoiceRow>> GetListAsync(InvoiceQuery query, CancellationToken ct = default);
    Task<InvoiceCounts> GetCountsAsync(int? propertyId, BillingMonth? period, CancellationToken ct = default);
    Task<InvoiceDetail?> GetDetailAsync(int id, CancellationToken ct = default);
    /// <summary>Điều chỉnh có lý do (âm = giảm trừ). Không sửa khoản gốc của hóa đơn đã phát hành.</summary>
    Task<OperationResult> AdjustAsync(int id, decimal amount, string description, string reason, CancellationToken ct = default);
    /// <summary>Hủy có lý do — chỉ khi chưa có giao dịch hợp lệ. Không bao giờ tự hủy vì quá hạn.</summary>
    Task<OperationResult> CancelAsync(int id, string reason, CancellationToken ct = default);
    /// <summary>Tạo nhắc thanh toán MÔ PHỎNG (không gửi email/SMS thật).</summary>
    Task<OperationResult> RemindAsync(int id, CancellationToken ct = default);
    /// <param name="groupBy">tenant · room · property</param>
    Task<IReadOnlyList<DebtRow>> GetDebtAsync(string groupBy, int? propertyId, CancellationToken ct = default);
    /// <summary>Thông tin đơn vị in trên hóa đơn (từ Cài đặt).</summary>
    InvoicePrintHeader GetPrintHeader();
}
