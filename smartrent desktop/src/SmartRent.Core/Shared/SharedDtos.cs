using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

/// <summary>Đợt lưu trú kèm thông tin tổng hợp (phòng, khách, hợp đồng, công nợ, cọc).</summary>
public sealed record OccupancyInfo(
    int OccupancyId, int RoomId, string RoomCode, string RoomName, int PropertyId, string PropertyName,
    int TenantId, string TenantName, string TenantPhone,
    DateOnly CheckInDate, DateOnly? CheckOutDate, OccupancyStatus Status, OccupancyEndReason? EndReason,
    int OccupantCount, IReadOnlyList<CoResident> CoResidents,
    int? ContractId, string? ContractCode, ContractDisplayStatus? ContractStatus,
    DateOnly? PaidThrough, decimal Outstanding, DepositSummary Deposit)
{
    public int StayDays(DateOnly today) => (CheckOutDate ?? today).DayNumber - CheckInDate.DayNumber + 1;
}

public sealed record DepositSummary(decimal Required, decimal Received, decimal Deducted, decimal Refunded, decimal TransferredIn, decimal TransferredOut)
{
    public decimal Held => Received + TransferredIn - Deducted - Refunded - TransferredOut;
    public decimal Shortfall => Math.Max(0, Required - (Received + TransferredIn));
}

public sealed record ContractSummary(
    int Id, string Code, int TenantId, string TenantName, int RoomId, string RoomCode, int PropertyId, string PropertyName,
    DateOnly StartDate, DateOnly EndDate, int VersionCount, decimal MonthlyRent, decimal Deposit,
    ContractDisplayStatus Status, int DaysRemaining, DateTime CreatedAt);

public sealed record InvoiceRow(
    int Id, string Code, BillingMonth Period, int RoomId, string RoomCode, int TenantId, string TenantName, int PropertyId, string PropertyName,
    DateOnly IssueDate, DateOnly DueDate, decimal Total, decimal Paid, decimal Outstanding, InvoiceDisplayStatus Status, DateTime CreatedAt)
{
    public int DaysOverdue(DateOnly today) => Status == InvoiceDisplayStatus.Overdue ? today.DayNumber - DueDate.DayNumber : 0;
}

public sealed record PaymentRow(
    int Id, string Code, DateTime ReceivedAt, int TenantId, string TenantName, string? RoomCode, string? PropertyName,
    decimal Amount, PaymentMethod Method, string? Reference, PaymentStatus Status, string InvoiceCodes, string RecordedBy, string? Note);

public sealed record MeterInfo(int Id, MeterKind Kind, string SerialNumber, DateOnly InstalledOn, MeterStatus Status, decimal InitialReading,
    decimal? LastReading, BillingMonth? LastPeriod, DateOnly? RemovedOn, decimal? FinalReading, string? ReplaceReason);

public sealed record ReadingRow(int Id, int MeterId, BillingMonth Period, MeterKind Kind, decimal Previous, decimal Current, decimal Consumption,
    ReadingStatus Status, DateOnly ReadingDate, string? Note, bool IsAnomaly, string RecordedBy);

public sealed record AssetRow(int Id, string Code, string Name, AssetCategory Category, int PropertyId, string PropertyName, int? RoomId, string? RoomCode,
    AssetCondition Condition, decimal Value, DateOnly PurchaseDate, DateOnly? WarrantyUntil, DateOnly? NextMaintenance, string? Brand);

/// <summary>Tóm tắt bảng giá (đang hiệu lực/đã lên lịch/đã thay thế).</summary>
public sealed record TariffItem(int Id, int PropertyId, DateOnly EffectiveFrom, DateOnly? EffectiveTo, TariffState State, TariffSet Prices,
    int InvoiceDay, string? Note, DateTime CreatedAt, string CreatedBy);

public enum TariffState { Scheduled, Active, Superseded, Cancelled }

/// <summary>Truy vấn danh sách chung: tìm kiếm, phân trang (PageIndex từ 0), sắp xếp.</summary>
public record ListQuery(string? Search = null, int PageIndex = 0, int PageSize = 20, string? SortBy = null, bool Descending = false);
