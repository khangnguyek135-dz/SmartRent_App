using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ═════════════════════════ ĐIỆN NƯỚC ═════════════════════════

/// <summary>Một công tơ trong bảng nhập chỉ số của kỳ.</summary>
public sealed record MeterReadingCell(
    int MeterId, string SerialNumber, decimal Previous, decimal? Current, decimal? Consumption, int? ReadingId, ReadingStatus? Status,
    bool IsAnomaly, decimal? Average, string? Note, bool Locked, string? LockReason);

/// <param name="Status">missing · entered (nháp) · confirmed · invoiced</param>
public sealed record UtilityRow(
    int RoomId, string RoomCode, int PropertyId, string PropertyName, string? TenantName, int? OccupancyId,
    MeterReadingCell? Electricity, MeterReadingCell? Water, string Status, bool PeriodLocked);

public sealed record UtilityPeriodSummary(
    BillingMonth Period, int Rooms, int Missing, int Draft, int Confirmed, int Invoiced, int Anomalies, IReadOnlyList<PeriodLockInfo> Locks);

public sealed record PeriodLockInfo(int PropertyId, string PropertyName, bool Locked, DateTime? LockedAt, string? LockedBy);

/// <summary>Nhập một chỉ số. <see cref="Reason"/> bắt buộc khi sửa chỉ số đã xác nhận (lưu lịch sử chỉnh sửa).</summary>
public sealed record ReadingEntry(int RoomId, MeterKind Kind, decimal Current, string? Note = null, string? Reason = null);

public sealed record ReadingSaveResult(int Saved, int Unchanged, IReadOnlyList<string> Problems);

public sealed record MeterListItem(int Id, int RoomId, string RoomCode, string PropertyName, MeterKind Kind, string SerialNumber, DateOnly InstalledOn,
    MeterStatus Status, decimal InitialReading, decimal LastValue, BillingMonth? LastPeriod);

public sealed record MeterReplacementInput(int RoomId, MeterKind Kind, DateOnly Date, decimal OldFinalReading, string NewSerialNumber, decimal NewInitialReading, string Reason);

public interface IUtilityService
{
    Task<IReadOnlyList<UtilityRow>> GetPeriodAsync(BillingMonth period, int? propertyId, string? search, CancellationToken ct = default);
    Task<UtilityPeriodSummary> GetSummaryAsync(BillingMonth period, int? propertyId, CancellationToken ct = default);
    /// <summary>Lưu hàng loạt (nháp). Chỉ số đã nằm trong hóa đơn phát hành không sửa được — điều chỉnh ở hóa đơn.</summary>
    Task<OperationResult<ReadingSaveResult>> SaveReadingsAsync(BillingMonth period, IReadOnlyList<ReadingEntry> entries, CancellationToken ct = default);
    Task<OperationResult<int>> ConfirmReadingsAsync(BillingMonth period, IReadOnlyList<int> roomIds, CancellationToken ct = default);
    Task<IReadOnlyList<MeterListItem>> GetMetersAsync(int? propertyId, string? search, CancellationToken ct = default);
    Task<OperationResult> ReplaceMeterAsync(MeterReplacementInput input, CancellationToken ct = default);
    /// <summary>Chốt kỳ: khóa nhập/sửa chỉ số và phát hành hóa đơn của kỳ cho cơ sở.</summary>
    Task<OperationResult> LockPeriodAsync(int propertyId, BillingMonth period, CancellationToken ct = default);
    Task<OperationResult> UnlockPeriodAsync(int propertyId, BillingMonth period, string reason, CancellationToken ct = default);
}

// ═════════════════════════ TÍNH TIỀN ═════════════════════════

/// <param name="State">missing-readings · ready · issued · paid · no-contract (vẫn tính theo giá niêm yết)</param>
public sealed record BillingRow(
    int OccupancyId, int RoomId, string RoomCode, int PropertyId, string PropertyName, int TenantId, string TenantName, string TenantPhone,
    string State, decimal EstimatedTotal, int? InvoiceId, string? InvoiceCode, InvoiceDisplayStatus? InvoiceStatus, decimal InvoiceOutstanding,
    bool HasContract, bool ReadingsComplete, bool IsProrated, string? Attention);

public sealed record BillingSummary(BillingMonth Period, int Rows, decimal EstimatedTotal, int MissingReadings, int Ready, int Issued, int Paid, decimal IssuedTotal);

public sealed class BillingPreview
{
    public required int OccupancyId { get; init; }
    public required BillingMonth Period { get; init; }
    public required string RoomCode { get; init; }
    public required string TenantName { get; init; }
    public required IReadOnlyList<InvoiceItem> Items { get; init; }
    public required IReadOnlyList<string> Notes { get; init; }
    public decimal Total { get; init; }
    public int BilledDays { get; init; }
    public int DaysInMonth { get; init; }
    public required ResolvedPrices Prices { get; init; }
    public MeterUsage? Electricity { get; init; }
    public MeterUsage? Water { get; init; }
    public bool CanIssue { get; init; }
    public string? BlockReason { get; init; }
    public InvoiceRow? ExistingInvoice { get; init; }
    public DateOnly SuggestedIssueDate { get; init; }
    public DateOnly SuggestedDueDate { get; init; }
}

public sealed record IssueResult(int Issued, decimal Total, IReadOnlyList<string> Skipped);

public interface IBillingService
{
    Task<IReadOnlyList<BillingRow>> GetPeriodAsync(BillingMonth period, int? propertyId, string? search, CancellationToken ct = default);
    Task<BillingSummary> GetSummaryAsync(BillingMonth period, int? propertyId, CancellationToken ct = default);
    Task<BillingPreview?> PreviewAsync(int occupancyId, BillingMonth period, IReadOnlyList<ManualCharge>? charges = null, CancellationToken ct = default);
    /// <summary>Phát hành hóa đơn kỳ cho một lưu trú. Chống trùng: mỗi lưu trú – kỳ chỉ một hóa đơn định kỳ hợp lệ.</summary>
    Task<OperationResult<int>> IssueAsync(int occupancyId, BillingMonth period, IReadOnlyList<ManualCharge>? charges, DateOnly issueDate, string? note, CancellationToken ct = default);
    Task<OperationResult<IssueResult>> IssueBulkAsync(BillingMonth period, IReadOnlyList<int> occupancyIds, DateOnly issueDate, CancellationToken ct = default);
}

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

// ═════════════════════════ THU CHI ═════════════════════════

public sealed record CashEntryRow(int Id, string Code, DateOnly Date, CashDirection Direction, int CategoryId, string CategoryName, string CategoryColor,
    decimal Amount, int? PropertyId, string? PropertyName, string? RoomCode, string Description, PaymentMethod Method, string? Counterparty,
    string? Reference, string RecordedBy, int? TicketId, bool IsVoided, string? VoidReason, int? RoomId = null);

/// <param name="Direction">null = cả thu và chi</param>
public sealed record CashQuery(string? Search = null, int? PropertyId = null, CashDirection? Direction = null, int? CategoryId = null,
    DateOnly? From = null, DateOnly? To = null, bool IncludeVoided = false, int PageIndex = 0, int PageSize = 20, string? SortBy = null, bool Descending = false)
    : ListQuery(Search, PageIndex, PageSize, SortBy, Descending);

public sealed record CashCategoryTotal(int CategoryId, string Name, string ColorHex, CashDirection Direction, decimal Amount);

/// <summary>Tổng hợp thu chi trong khoảng — tách bạch doanh thu (theo kỳ), thực thu (theo ngày), thu khác, chi, cọc.</summary>
public sealed record CashSummary(DateOnly From, DateOnly To, decimal RentCollected, decimal OtherIncome, decimal Expenses, decimal NetCashflow,
    decimal DepositIn, decimal DepositOut, IReadOnlyList<CashCategoryTotal> ByCategory);

public sealed record CashEntryInput(CashDirection Direction, int CategoryId, decimal Amount, DateOnly Date, int? PropertyId, int? RoomId,
    string Description, PaymentMethod Method, string? Counterparty, string? Reference, int? TicketId = null);

public sealed record CategoryItem(int Id, string Name, CashDirection Direction, string Icon, string ColorHex, bool IsSystem, bool IsArchived, int Entries);

public interface IFinanceService
{
    Task<PagedResult<CashEntryRow>> GetEntriesAsync(CashQuery query, CancellationToken ct = default);
    Task<CashSummary> GetSummaryAsync(DateOnly from, DateOnly to, int? propertyId, CancellationToken ct = default);
    IReadOnlyList<CategoryItem> GetCategories(CashDirection? direction = null, bool includeArchived = false);
    Task<OperationResult<int>> CreateEntryAsync(CashEntryInput input, CancellationToken ct = default);
    Task<OperationResult> UpdateEntryAsync(int id, CashEntryInput input, CancellationToken ct = default);
    /// <summary>Hủy khoản thu/chi có lý do (giữ chứng từ, không xóa).</summary>
    Task<OperationResult> VoidEntryAsync(int id, string reason, CancellationToken ct = default);
    Task<OperationResult<int>> SaveCategoryAsync(int? id, string name, CashDirection direction, string colorHex, CancellationToken ct = default);
    Task<OperationResult> ArchiveCategoryAsync(int id, CancellationToken ct = default);
}

// ═════════════════════════ BÁO CÁO ═════════════════════════

public sealed record ReportMonthRow(BillingMonth Period, decimal Revenue, decimal RentRevenue, decimal Collected, decimal CashIn, decimal OtherIncome, decimal Expenses,
    decimal RepairCost, decimal OperatingResult, decimal Outstanding, decimal OccupancyRate, decimal OnTimeRate, int Invoices);

public sealed record ReportPropertyRow(int PropertyId, string PropertyName, int Rooms, int Occupied, decimal OccupancyRate, decimal Revenue, decimal Collected,
    decimal Outstanding, decimal Expenses, decimal OperatingResult, decimal DepositsHeld);

public sealed record ReportRoomRow(int RoomId, string RoomCode, string PropertyName, decimal Revenue, decimal Collected, decimal Outstanding, int OccupiedDays, decimal Utilities);

public sealed class ReportData
{
    public required BillingMonth From { get; init; }
    public required BillingMonth To { get; init; }
    public required IReadOnlyList<ReportMonthRow> Months { get; init; }
    public required IReadOnlyList<ReportPropertyRow> Properties { get; init; }
    public required IReadOnlyList<ReportRoomRow> Rooms { get; init; }
    public required IReadOnlyList<CashCategoryTotal> ExpenseByCategory { get; init; }
    public decimal Revenue { get; init; }
    public decimal Collected { get; init; }
    public decimal Outstanding { get; init; }
    public decimal Expenses { get; init; }
    public decimal OperatingResult { get; init; }
    public decimal DepositsHeld { get; init; }
    public decimal OnTimeRate { get; init; }
    public decimal OccupancyRate { get; init; }
    public required IReadOnlyList<string> Definitions { get; init; }
}

public interface IReportService
{
    Task<ReportData> GetAsync(BillingMonth from, BillingMonth to, int? propertyId, CancellationToken ct = default);
    /// <param name="table">months · properties · rooms · invoices · payments · debt</param>
    Task<OperationResult<string>> ExportCsvAsync(string table, BillingMonth from, BillingMonth to, int? propertyId, CancellationToken ct = default);
}
