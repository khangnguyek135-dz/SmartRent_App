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
    public string? RenewBlockReason { get; init; }
    public bool CanAmend { get; init; }
    public bool CanTerminate { get; init; }
    public string? ReopenBlockReason { get; init; }
    public string? RevertBlockReason { get; init; }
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
    /// <summary>Kết thúc hợp đồng — KHÔNG phải trả phòng (khách vẫn ở cho tới khi làm thủ tục trả phòng).</summary>
    Task<OperationResult> TerminateAsync(int id, DateOnly date, string reason, CancellationToken ct = default);
    /// <summary>Mở lại hợp đồng kết thúc nhầm. Không mở được khi khách đã trả phòng hoặc phòng đã có hợp đồng khác.</summary>
    Task<OperationResult> ReopenAsync(int id, string reason, CancellationToken ct = default);
    /// <summary>Đưa hợp đồng vừa ký về nháp để sửa. Chỉ khi chưa có hóa đơn, chưa gia hạn hay lập phụ lục.</summary>
    Task<OperationResult> RevertToDraftAsync(int id, string reason, CancellationToken ct = default);
    /// <summary>Nội dung đầy đủ của hợp đồng để xem và in. Giấy tờ của khách chỉ hiện với người có quyền.</summary>
    Task<ContractDocument?> GetDocumentAsync(int id, CancellationToken ct = default);
    /// <summary>Nội dung hợp đồng theo dữ liệu đang nhập, chưa lưu gì.</summary>
    Task<ContractDocument?> PreviewDocumentAsync(ContractDraftInput input, int? contractId, CancellationToken ct = default);
    /// <summary>Hủy hợp đồng nháp lập nhầm (xóa nháp, ghi nhật ký).</summary>
    Task<OperationResult> CancelDraftAsync(int id, string reason, CancellationToken ct = default);
    Task<OperationResult> SetFilesAsync(int id, IReadOnlyList<ContractFile> files, CancellationToken ct = default);
}
