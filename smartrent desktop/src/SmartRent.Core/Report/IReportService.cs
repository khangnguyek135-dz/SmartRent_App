using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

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
