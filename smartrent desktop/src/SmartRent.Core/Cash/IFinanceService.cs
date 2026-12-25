using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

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
