using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ═════════════════════════ NHẬN / TRẢ / CHUYỂN PHÒNG ═════════════════════════

public sealed record OccupancyQuery(
    string? Search = null, int? PropertyId = null, OccupancyStatus? Status = null, bool MissingContract = false,
    int PageIndex = 0, int PageSize = 20, string? SortBy = null, bool Descending = false)
    : ListQuery(Search, PageIndex, PageSize, SortBy, Descending);

public sealed record OccupancyCounts(int Active, int CheckInsThisMonth, int CheckOutsThisMonth, int TransfersThisMonth, int MissingContract, int AvailableRooms);

public sealed record RoomOption(int Id, string Code, string Name, int PropertyId, string PropertyName, RoomStatus Status, decimal MonthlyRent, decimal Deposit,
    int Capacity, string? ReservationText, bool Selectable, string? BlockReason)
{
    public string Display => $"{Code} · {PropertyName}";
}

public sealed record TenantOption(int Id, string Code, string FullName, string Phone, VerificationStatus Verification, bool Selectable, string? BlockReason, int? RoomId)
{
    public string Display => $"{FullName} · {Phone}";
}

public sealed record DraftContractOption(int Id, string Code, int TenantId, int RoomId, DateOnly StartDate, DateOnly EndDate, decimal MonthlyRent, decimal Deposit, bool IsSigned = false)
{
    public string Display => $"{Code} · {(IsSigned ? "đã ký" : "nháp")} · {DateFormats.Date(StartDate)} – {DateFormats.Date(EndDate)}";
}

/// <summary>Dữ liệu bàn giao của phòng: chỉ số công tơ gần nhất, tài sản trong phòng, phí tính theo số lượng, giữ chỗ.</summary>
public sealed record RoomHandoverInfo(
    int RoomId, decimal LastElectricity, decimal LastWater, IReadOnlyList<AssetCheckItem> Assets, ContractDefaults Defaults,
    IReadOnlyList<FeeDefinition> QuantityFees, Reservation? Reservation, int Capacity);

/// <summary>Nhận phòng: lập hợp đồng mới; dùng hợp đồng có sẵn (nháp hoặc đã ký nhưng chưa gắn lưu trú); hoặc chưa có hợp đồng.</summary>
public enum ContractMode { CreateNew, UseExisting, None }

public sealed record CheckInInput(
    int TenantId, int RoomId, DateOnly CheckInDate,
    ContractMode ContractMode, int? DraftContractId, ContractTermsInput? Terms, DateOnly? SignedOn,
    decimal DepositReceived, PaymentMethod DepositMethod,
    decimal ElectricityReading, decimal WaterReading,
    IReadOnlyList<AssetCheckItem> Assets, IReadOnlyList<CoResidentInput> CoResidents,
    IReadOnlyDictionary<string, decimal> FeeQuantities, string? Note);

public sealed record SettlementLine(string Description, decimal Amount, string? Detail = null);

/// <summary>Bảng quyết toán khi trả phòng (xem trước — chưa ghi dữ liệu).</summary>
public sealed class SettlementPreview
{
    /// <summary>Các khoản của hóa đơn quyết toán (tiền phòng kỳ cuối nếu chưa lập, điện nước đến chỉ số trả phòng, phí phát sinh).</summary>
    public required IReadOnlyList<SettlementLine> FinalInvoiceLines { get; init; }
    public decimal FinalInvoiceTotal { get; init; }
    public required IReadOnlyList<InvoiceRow> UnpaidInvoices { get; init; }
    public decimal UnpaidTotal { get; init; }
    public decimal DepositHeld { get; init; }
    /// <summary>Số cấn trừ cọc vào công nợ (nếu chọn cấn trừ).</summary>
    public decimal Offset { get; init; }
    public decimal Refund { get; init; }
    /// <summary>Khách còn phải trả sau cấn trừ (vẫn ghi nhận là công nợ).</summary>
    public decimal RemainingDebt { get; init; }
    public required IReadOnlyList<string> Notes { get; init; }
}

public sealed record CheckOutContext(
    OccupancyInfo Occupancy, ContractSummary? Contract, RoomHandoverInfo Handover, ResolvedPrices Prices, bool FinalPeriodInvoiced);

public sealed record CheckOutInput(
    int OccupancyId, DateOnly CheckOutDate, decimal ElectricityReading, decimal WaterReading,
    IReadOnlyList<AssetCheckItem> Assets, IReadOnlyList<ChargeLine> Charges,
    bool OffsetDeposit, bool RefundNow, PaymentMethod RefundMethod,
    bool TerminateContract, RoomStatus RoomStatusAfter, string? RoomStatusNote, string? Note);

public sealed record TransferInput(
    int OccupancyId, int TargetRoomId, DateOnly TransferDate,
    decimal OldElectricity, decimal OldWater, decimal NewElectricity, decimal NewWater,
    IReadOnlyList<ChargeLine> Charges,
    ContractTermsInput NewTerms, decimal AdditionalDeposit, PaymentMethod DepositMethod,
    RoomStatus OldRoomStatusAfter, string? OldRoomStatusNote, string? Note);

public interface IOccupancyService
{
    Task<PagedResult<OccupancyInfo>> GetListAsync(OccupancyQuery query, CancellationToken ct = default);
    Task<OccupancyCounts> GetCountsAsync(int? propertyId, CancellationToken ct = default);
    Task<OccupancyInfo?> GetAsync(int occupancyId, CancellationToken ct = default);

    /// <summary>Phòng có thể nhận khách (Còn trống, không có người ở) — phòng khác được trả về kèm lý do không chọn được.</summary>
    IReadOnlyList<RoomOption> GetRoomOptions(int? propertyId = null, int? excludeRoomId = null);
    /// <summary>Khách có thể nhận phòng (chưa có lưu trú hiện tại, chưa lưu trữ).</summary>
    IReadOnlyList<TenantOption> GetTenantOptions();
    IReadOnlyList<DraftContractOption> GetDraftContracts(int? tenantId, int? roomId);
    RoomHandoverInfo GetRoomHandover(int roomId, DateOnly date);

    Task<OperationResult<int>> CheckInAsync(CheckInInput input, CancellationToken ct = default);

    Task<CheckOutContext?> GetCheckOutContextAsync(int occupancyId, CancellationToken ct = default);
    SettlementPreview PreviewCheckOut(CheckOutInput input);
    Task<OperationResult> CheckOutAsync(CheckOutInput input, CancellationToken ct = default);

    SettlementPreview PreviewTransfer(TransferInput input);
    Task<OperationResult<int>> TransferAsync(TransferInput input, CancellationToken ct = default);
}
