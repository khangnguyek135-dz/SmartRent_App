using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ═════════════════════════ HỢP ĐỒNG ═════════════════════════

/// <param name="Filter">all · Draft · Active · ExpiringSoon · Expired · Terminated · missing (khách đang ở chưa có hợp đồng hiệu lực)</param>
public sealed record ContractQuery(
    string? Search = null, int? PropertyId = null, string Filter = "all",
    int PageIndex = 0, int PageSize = 20, string? SortBy = null, bool Descending = false)
    : ListQuery(Search, PageIndex, PageSize, SortBy, Descending);

/// <summary>
/// Một dòng danh sách hợp đồng. Dòng “khách đang ở chưa có hợp đồng” có <see cref="ContractId"/> = null
/// (website liệt kê theo khách đang được gán phòng — desktop giữ ý đó qua bộ lọc riêng, không trộn vào số hợp đồng).
/// </summary>
public sealed record ContractListItem(
    int? ContractId, string? Code, int TenantId, string TenantName, string TenantPhone, int RoomId, string RoomCode, int PropertyId, string PropertyName,
    DateOnly? StartDate, DateOnly? EndDate, decimal MonthlyRent, decimal Deposit, ContractDisplayStatus? Status, int? DaysRemaining, int VersionCount,
    bool TenantStaying, int? OccupancyId, DateTime CreatedAt)
{
    public bool IsMissing => ContractId is null;
    public string? RemainingText => DaysRemaining is not { } d ? null : d >= 0 ? $"còn {d} ngày" : $"quá hạn {-d} ngày";
    /// <summary>Ghi chú khi khách không còn ở theo hợp đồng này.</summary>
    public string? StayNote => TenantStaying ? null : OccupancyId is null ? "Chưa nhận phòng" : "Khách đã rời phòng";
}

/// <summary>Số liệu KPI — mỗi số bằng đúng số dòng của bộ lọc cùng tên.</summary>
public sealed record ContractCounts(int All, int Draft, int Active, int ExpiringSoon, int Expired, int Terminated, int Missing);

public sealed class ContractDetail
{
    public required Contract Contract { get; init; }
    public required ContractSummary Summary { get; init; }
    public required string TenantPhone { get; init; }
    public string? TenantEmail { get; init; }
    public required Room Room { get; init; }
    public required Property Property { get; init; }
    public OccupancyInfo? Occupancy { get; init; }
    /// <summary>Phiên bản đang áp dụng hôm nay (hoặc phiên bản đầu nếu chưa bắt đầu).</summary>
    public required ContractVersion CurrentTerms { get; init; }
    public required IReadOnlyList<InvoiceRow> Invoices { get; init; }
    public DepositSummary? Deposit { get; init; }
    public required IReadOnlyList<ActivityItem> Activities { get; init; }
    public ContractSummary? Previous { get; init; }
    public ContractSummary? Next { get; init; }
    public bool CanEditDraft { get; init; }
    public bool CanActivate { get; init; }
    public string? ActivateBlockReason { get; init; }
    public bool CanRenew { get; init; }
    public bool CanAmend { get; init; }
    public bool CanTerminate { get; init; }
}

public sealed record ContractTermsInput(
    DateOnly StartDate, int DurationMonths, DateOnly EndDate, decimal MonthlyRent, decimal Deposit, decimal ServiceFee,
    bool FixUtilityPrices, decimal ElectricityPrice, decimal WaterPrice, int PaymentDay, string? Note);

public sealed record ContractDraftInput(int TenantId, int RoomId, ContractTermsInput Terms, string? TermsText, IReadOnlyList<ContractFile> Files);

public sealed record RenewalInput(int DurationMonths, decimal MonthlyRent, string? Note);

/// <summary>Phụ lục: thay đổi điều khoản phí/đơn giá/ngày thanh toán từ một ngày (không hồi tố).</summary>
public sealed record AmendmentInput(DateOnly EffectiveFrom, decimal ServiceFee, bool FixUtilityPrices, decimal ElectricityPrice, decimal WaterPrice, int PaymentDay, string Note);

/// <summary>Giá trị gợi ý khi lập hợp đồng cho một phòng (giá niêm yết + bảng giá đang hiệu lực).</summary>
public sealed record ContractDefaults(decimal MonthlyRent, decimal Deposit, decimal ServiceFee, decimal ElectricityPrice, decimal WaterPrice, int PaymentDay, string PriceNote);

public interface IContractService
{
    Task<PagedResult<ContractListItem>> GetListAsync(ContractQuery query, CancellationToken ct = default);
    Task<ContractCounts> GetCountsAsync(int? propertyId, CancellationToken ct = default);
    Task<ContractDetail?> GetDetailAsync(int id, CancellationToken ct = default);
    ContractDefaults GetDefaults(int roomId, DateOnly date);
    string DefaultTerms { get; }

    /// <summary>Lập hợp đồng nháp. Nháp không tạo công nợ, không đổi trạng thái phòng.</summary>
    Task<OperationResult<int>> CreateDraftAsync(ContractDraftInput input, CancellationToken ct = default);
    Task<OperationResult> UpdateDraftAsync(int id, ContractDraftInput input, CancellationToken ct = default);
    /// <summary>Ký/kích hoạt hợp đồng nháp. Không tự gán phòng — gán phòng đi qua Nhận phòng.</summary>
    Task<OperationResult> ActivateAsync(int id, DateOnly signedOn, CancellationToken ct = default);
    /// <summary>Gia hạn = phiên bản mới nối tiếp ngày kết thúc hiện tại (không ghi đè phiên bản cũ).</summary>
    Task<OperationResult> RenewAsync(int id, RenewalInput input, CancellationToken ct = default);
    Task<OperationResult> AmendAsync(int id, AmendmentInput input, CancellationToken ct = default);
    /// <summary>Điều chỉnh giá thuê từ một ngày ≥ hôm nay; hóa đơn đã phát hành giữ nguyên.</summary>
    Task<OperationResult> AdjustPriceAsync(int id, DateOnly effectiveFrom, decimal newRent, string reason, CancellationToken ct = default);
    /// <summary>Thanh lý hợp đồng — KHÔNG phải trả phòng (khách vẫn ở cho tới khi làm thủ tục trả phòng).</summary>
    Task<OperationResult> TerminateAsync(int id, DateOnly date, string reason, CancellationToken ct = default);
    /// <summary>Hủy hợp đồng nháp lập nhầm (xóa nháp, ghi nhật ký).</summary>
    Task<OperationResult> CancelDraftAsync(int id, string reason, CancellationToken ct = default);
    Task<OperationResult> SetFilesAsync(int id, IReadOnlyList<ContractFile> files, CancellationToken ct = default);
}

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

public sealed record TenantOption(int Id, string Code, string FullName, string Phone, VerificationStatus Verification, bool Selectable, string? BlockReason)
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
