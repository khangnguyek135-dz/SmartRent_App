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
