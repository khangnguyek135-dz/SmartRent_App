using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

// Sửa trạng thái hợp đồng khi thao tác nhầm: mở lại hợp đồng đã kết thúc, đưa hợp đồng vừa ký về nháp.
public sealed partial class ContractService
{
    private static string? ReopenBlock(DtoMapper rm, Contract c)
    {
        if (rm.Tenants.TryGetValue(c.TenantId, out var tenant) && tenant.IsArchived) return "Hồ sơ khách đã lưu trữ.";
        if (c.OccupancyId is { } id && rm.Occupancies.GetById(id) is { IsActive: false }) return "Khách đã trả phòng — lập hợp đồng mới thay vì mở lại.";
        if (rm.ActiveOccupancyOfRoom(c.RoomId) is { } stay && stay.TenantId != c.TenantId) return "Phòng đang có khách khác ở.";
        if (rm.ActiveOccupancyOfTenant(c.TenantId) is { } other && other.RoomId != c.RoomId) return "Khách đang ở phòng khác.";
        return Overlap(rm, c, c.StartDate, c.EndDate);
    }

    public async Task<OperationResult> ReopenAsync(int id, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.ManageContracts) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var contract = Data.Contracts.GetById(id);
        if (contract is null || !InScope(contract.PropertyId)) return OperationResult.Fail("Không tìm thấy hợp đồng.");
        if (contract.Status != ContractStatus.Terminated) return OperationResult.Fail("Chỉ mở lại được hợp đồng đã kết thúc.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return OperationResult.Fail("Reason", "Vui lòng ghi lý do mở lại (ít nhất 5 ký tự).");
        var rm = Mapper();
        if (ReopenBlock(rm, contract) is { } block) return OperationResult.Fail(block);
        Data.Write(() =>
        {
            contract.Status = ContractStatus.Active;
            contract.TerminatedOn = null;
            contract.TerminationReason = null;
            if (Data.Occupancies.Find(o => o.Status == OccupancyStatus.Active && o.TenantId == contract.TenantId && o.RoomId == contract.RoomId).FirstOrDefault() is { } stay)
            {
                stay.ContractId = contract.Id;
                contract.OccupancyId = stay.Id;
            }
            Audit("Mở lại hợp đồng", EntityKind.Contract, id, contract.Code, "Hợp đồng có hiệu lực trở lại", contract.PropertyId, reason);
        }, EntityKind.Contract, EntityKind.Occupancy);
        return OperationResult.Ok($"Đã mở lại {contract.Code}.");
    }

    private static string? RevertBlock(DtoMapper rm, Contract c)
    {
        if (c.Versions.Count > 1) return "Hợp đồng đã gia hạn hoặc có phụ lục.";
        if (c.PreviousContractId is not null) return "Hợp đồng lập khi chuyển phòng nên không đưa về nháp được.";
        return rm.Invoices.Find(i => i.ContractId == c.Id && i.Status != InvoiceStatus.Cancelled).Any() ? "Hợp đồng đã có hóa đơn." : null;
    }

    public async Task<OperationResult> RevertToDraftAsync(int id, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.ManageContracts) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var (contract, error) = LoadSigned(id);
        if (error is not null) return error;
        if (RevertBlock(Mapper(), contract!) is { } block) return OperationResult.Fail(block);
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return OperationResult.Fail("Reason", "Vui lòng ghi lý do đưa về nháp (ít nhất 5 ký tự).");
        Data.Write(() =>
        {
            contract!.Status = ContractStatus.Draft;
            contract.SignedOn = null;
            contract.ActivatedOn = null;
            contract.OccupancyId = null;
            // Khách đang ở quay về hợp đồng trước đó nếu có, không thì vào mục chưa có hợp đồng.
            foreach (var stay in Data.Occupancies.Find(o => o.ContractId == id))
                stay.ContractId = Data.Contracts.Find(c => c.OccupancyId == stay.Id && c.Id != id && c.Status == ContractStatus.Expired)
                    .OrderByDescending(c => c.Id).FirstOrDefault()?.Id;
            Audit("Đưa hợp đồng về nháp", EntityKind.Contract, id, contract.Code, "Sửa lại điều khoản rồi ký lại", contract.PropertyId, reason);
        }, EntityKind.Contract, EntityKind.Occupancy);
        return OperationResult.Ok($"{contract!.Code} đã về nháp, sửa xong thì ký lại.");
    }
}
