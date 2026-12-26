using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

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
    public string TenantPhone { get; init; } = "";
    public string RoomName { get; init; } = "";
    public string PropertyName { get; init; } = "";
    public string PropertyAddress { get; init; } = "";
    public string? ContractCode { get; init; }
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
