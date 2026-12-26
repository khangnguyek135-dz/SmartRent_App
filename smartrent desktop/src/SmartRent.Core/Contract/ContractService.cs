using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Hợp đồng có phiên bản: nháp → kích hoạt → gia hạn/phụ lục/điều chỉnh giá (phiên bản mới, không ghi đè) → kết thúc.
/// Tách bạch với lưu trú: ký hợp đồng không gán phòng; kết thúc hợp đồng không phải trả phòng; xóa chỉ áp dụng cho nháp lập nhầm.
/// </summary>
public sealed partial class ContractService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), IContractService
{
    public string DefaultTerms =>
        "1. Bên B giữ vệ sinh chung, để xe đúng chỗ và không gây ồn từ 22 giờ đến 6 giờ sáng hôm sau.\n" +
        "2. Bên B báo trước cho Bên A khi có khách ở lại qua đêm.\n" +
        "3. Bên B báo ngay cho Bên A khi thiết bị trong phòng hư hỏng để được sửa chữa.\n" +
        "4. Bên B không tự ý khoan tường, thay ổ khóa hoặc lắp thêm thiết bị điện công suất lớn khi chưa được Bên A đồng ý.";

    // ───────────── Danh sách ─────────────

    public async Task<PagedResult<ContractListItem>> GetListAsync(ContractQuery q, CancellationToken ct = default)
    {
        if (Data is IPageRepository sql)
        {
            var mapper = Mapper();
            return await QueryPage<ContractListItem>(sql, q, ids =>
                BuildItems(mapper, q.PropertyId, ids, q.Filter == "missing").Select(r => (r.ContractId ?? r.OccupancyId!.Value, r)), ct);
        }
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var items = BuildItems(Mapper(), q.PropertyId)
                .Where(i => Matches(i, q.Filter))
                .Where(i => TextSearch.Matches(q.Search, i.Code, i.TenantName, i.TenantPhone, i.RoomCode, i.PropertyName));
            items = (q.SortBy, q.Descending) switch
            {
                ("End", false) => items.OrderBy(i => i.EndDate ?? DateOnly.MaxValue),
                ("End", true) => items.OrderByDescending(i => i.EndDate ?? DateOnly.MinValue),
                ("Start", false) => items.OrderBy(i => i.StartDate ?? DateOnly.MaxValue),
                ("Start", true) => items.OrderByDescending(i => i.StartDate ?? DateOnly.MinValue),
                ("Rent", false) => items.OrderBy(i => i.MonthlyRent),
                ("Rent", true) => items.OrderByDescending(i => i.MonthlyRent),
                ("Tenant", false) => items.OrderBy(i => i.TenantName),
                ("Tenant", true) => items.OrderByDescending(i => i.TenantName),
                ("Code", true) => items.OrderByDescending(i => i.Code),
                ("Code", false) => items.OrderBy(i => i.Code),
                _ => items.OrderBy(i => Priority(i)).ThenBy(i => i.EndDate ?? DateOnly.MaxValue).ThenBy(i => i.RoomCode)
            };
            return Page(items, q.PageIndex, q.PageSize);
        });
    }

    /// <summary>Thứ tự mặc định: cần xử lý trước (thiếu hợp đồng, sắp hết, đã hết khi khách còn ở), rồi đang hiệu lực, nháp, đã kết thúc.</summary>
    private static int Priority(ContractListItem i) => i.Status switch
    {
        null => 0,
        ContractDisplayStatus.ExpiringSoon => 1,
        ContractDisplayStatus.Expired when i.TenantStaying => 2,
        ContractDisplayStatus.Draft => 3,
        ContractDisplayStatus.Active => 4,
        ContractDisplayStatus.Expired => 5,
        _ => 6
    };

    private static bool Matches(ContractListItem i, string filter) => filter switch
    {
        "missing" => i.IsMissing,
        "all" or "" => !i.IsMissing,
        _ => !i.IsMissing && Enum.TryParse<ContractDisplayStatus>(filter, out var s) && i.Status == s
    };

    public async Task<ContractCounts> GetCountsAsync(int? propertyId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.3);
        return Data.Read(() =>
        {
            var items = BuildItems(Mapper(), propertyId).ToList();
            int Count(ContractDisplayStatus s) => items.Count(i => !i.IsMissing && i.Status == s);
            return new ContractCounts(items.Count(i => !i.IsMissing), Count(ContractDisplayStatus.Draft), Count(ContractDisplayStatus.Active),
                Count(ContractDisplayStatus.ExpiringSoon), Count(ContractDisplayStatus.Expired), Count(ContractDisplayStatus.Terminated), items.Count(i => i.IsMissing));
        });
    }

    private IEnumerable<ContractListItem> BuildItems(DtoMapper rm, int? propertyId, int[]? ids = null, bool missing = false)
    {
        var scope = ScopedPropertyIds(propertyId);
        foreach (var c in rm.Contracts.Find(c => !missing && scope.Contains(c.PropertyId) && (ids == null || ids.Contains(c.Id))))
        {
            var tenant = rm.Tenants[c.TenantId];
            var staying = rm.Occupancies.Find(o => o.Status == OccupancyStatus.Active && o.TenantId == c.TenantId && o.RoomId == c.RoomId).Any();
            var summary = rm.ToSummary(c);
            yield return new ContractListItem(c.Id, c.Code, c.TenantId, tenant.FullName, tenant.Phone, c.RoomId, summary.RoomCode, c.PropertyId, summary.PropertyName,
                c.StartDate, c.EndDate, summary.MonthlyRent, summary.Deposit, summary.Status,
                summary.Status is ContractDisplayStatus.Terminated or ContractDisplayStatus.Draft ? null : summary.DaysRemaining,
                c.Versions.Count, staying, c.OccupancyId, c.CreatedAt);
        }

        // Khách đang ở nhưng chưa có hợp đồng hiệu lực (không tính hợp đồng nháp) — website vẫn hiện để vào lập hợp đồng.
        if (ids != null && !missing) yield break;
        foreach (var o in rm.Occupancies.Find(o => o.Status == OccupancyStatus.Active && (ids == null || ids.Contains(o.Id))).Where(o => rm.ContractOf(o) is null))
        {
            var room = rm.Rooms[o.RoomId];
            if (!scope.Contains(room.PropertyId)) continue;
            var tenant = rm.Tenants[o.TenantId];
            yield return new ContractListItem(null, null, tenant.Id, tenant.FullName, tenant.Phone, room.Id, room.Code, room.PropertyId, rm.PropertyName(room.PropertyId),
                o.CheckInDate, null, room.MonthlyRent, room.Deposit, null, null, 0, true, o.Id, rm.Now);
        }
    }

    // ───────────── Chi tiết ─────────────

    public async Task<ContractDetail?> GetDetailAsync(int id, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Mapper();
            if (!rm.Contracts.TryGetValue(id, out var c) || !InScope(c.PropertyId)) return null;
            var tenant = rm.Tenants[c.TenantId];
            var occupancy = c.OccupancyId is { } oid ? rm.Occupancies.GetById(oid) : null;
            var invoices = rm.Invoices.Find(i => i.ContractId == id || (occupancy != null && i.OccupancyId == occupancy.Id))
                .OrderByDescending(i => i.Period).ThenByDescending(i => i.CreatedAt).Select(rm.ToRow).ToList();
            var canManage = User.Can(Permission.ManageContracts);
            var activateBlock = c.Status == ContractStatus.Draft ? ActivationBlock(rm, c) : null;
            var signed = c.Status is ContractStatus.Active or ContractStatus.Expired;
            var renewBlock = signed ? RenewalBlock(rm, c, 1) : null;
            var display = rm.DisplayStatusOf(c);
            var previous = c.PreviousContractId is { } pid && rm.Contracts.TryGetValue(pid, out var p) ? rm.ToSummary(p) : null;
            var next = rm.Contracts.Find(x => x.PreviousContractId == id).FirstOrDefault();

            return new ContractDetail
            {
                Contract = Clone(c),
                Summary = rm.ToSummary(c),
                TenantPhone = tenant.Phone,
                TenantEmail = tenant.Email,
                Room = rm.Rooms[c.RoomId],
                Property = rm.Properties[c.PropertyId],
                Occupancy = occupancy is null ? null : rm.ToInfo(occupancy),
                CurrentTerms = c.VersionAt(Today < c.StartDate ? c.StartDate : Today),
                Invoices = invoices,
                Deposit = occupancy is null ? null : rm.DepositOf(occupancy),
                Activities = Data.Audit.Find(a => a.EntityKind == EntityKind.Contract && a.EntityId == id).OrderByDescending(a => a.At).Take(20)
                    .Select(AuditService.ToItem).ToList(),
                Previous = previous,
                Next = next is null ? null : rm.ToSummary(next),
                CanEditDraft = canManage && c.Status == ContractStatus.Draft,
                CanActivate = canManage && c.Status == ContractStatus.Draft && activateBlock is null,
                ActivateBlockReason = activateBlock,
                CanRenew = canManage && signed && renewBlock is null,
                RenewBlockReason = renewBlock,
                CanAmend = canManage && c.Status == ContractStatus.Active && display != ContractDisplayStatus.Expired,
                CanTerminate = canManage && signed,
                ReopenBlockReason = c.Status == ContractStatus.Terminated ? ReopenBlock(rm, c) : null,
                RevertBlockReason = signed ? RevertBlock(rm, c) : null
            };
        });
    }

    private static Contract Clone(Contract c) => new()
    {
        Id = c.Id, Code = c.Code, TenantId = c.TenantId, RoomId = c.RoomId, PropertyId = c.PropertyId, OccupancyId = c.OccupancyId, Status = c.Status,
        CreatedAt = c.CreatedAt, CreatedBy = c.CreatedBy, SignedOn = c.SignedOn, ActivatedOn = c.ActivatedOn, TerminatedOn = c.TerminatedOn,
        TerminationReason = c.TerminationReason, Terms = c.Terms, PreviousContractId = c.PreviousContractId,
        Versions = c.Versions.Select(v => { var x = v.CloneAs(v.VersionNo, v.Kind); x.Note = v.Note; x.CreatedAt = v.CreatedAt; x.CreatedBy = v.CreatedBy; return x; }).ToList(),
        Files = c.Files.Select(f => new ContractFile { Id = f.Id, FileName = f.FileName, Source = f.Source, AddedAt = f.AddedAt }).ToList()
    };

    public ContractDefaults GetDefaults(int roomId, DateOnly date) => Data.Read(() => RentalPricing.Defaults(Data, roomId, date));

    // ───────────── Nháp ─────────────

    public async Task<OperationResult<int>> CreateDraftAsync(ContractDraftInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageContracts) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct, 1.2);
        var errors = ValidateDraft(input, null);
        if (errors.HasErrors) return OperationResult<int>.Fail(errors.Errors);

        var id = Data.Write(() =>
        {
            var room = Data.Rooms.GetById(input.RoomId)!;
            var contract = Data.Contracts.Add(new Contract
            {
                Code = Data.NextCode("HDT", BillingMonth.FromDate(Today), 3), TenantId = input.TenantId, RoomId = room.Id, PropertyId = room.PropertyId,
                Status = ContractStatus.Draft, CreatedAt = Now, CreatedBy = User.ActorName,
                Terms = string.IsNullOrWhiteSpace(input.TermsText) ? DefaultTerms : input.TermsText.Trim(),
                Versions = [ToVersion(1, ContractVersionKind.Original, input.Terms)],
                Files = input.Files.Select(f => new ContractFile { FileName = f.FileName, Source = f.Source, AddedAt = Now }).ToList()
            });
            Audit("Lập hợp đồng nháp", EntityKind.Contract, contract.Id, contract.Code,
                $"Phòng {room.Code}, {DateFormats.Date(input.Terms.StartDate)} – {DateFormats.Date(input.Terms.EndDate)}, giá {Money.Format(input.Terms.MonthlyRent)}", room.PropertyId);
            return contract.Id;
        }, EntityKind.Contract);
        return OperationResult<int>.Ok(id, "Đã lập hợp đồng nháp — chưa phát sinh công nợ, chưa gán phòng.");
    }

    public async Task<OperationResult> UpdateDraftAsync(int id, ContractDraftInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageContracts) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 1.2);
        var contract = Data.Contracts.GetById(id);
        if (contract is null || !InScope(contract.PropertyId)) return OperationResult.Fail("Không tìm thấy hợp đồng.");
        if (contract.Status != ContractStatus.Draft) return OperationResult.Fail("Chỉ sửa trực tiếp được hợp đồng nháp. Hợp đồng đã ký thay đổi bằng phụ lục/gia hạn.");
        var errors = ValidateDraft(input, contract);
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);

        Data.Write(() =>
        {
            var room = Data.Rooms.GetById(input.RoomId)!;
            contract.TenantId = input.TenantId;
            contract.RoomId = room.Id;
            contract.PropertyId = room.PropertyId;
            contract.Terms = string.IsNullOrWhiteSpace(input.TermsText) ? DefaultTerms : input.TermsText.Trim();
            contract.Versions = [ToVersion(1, ContractVersionKind.Original, input.Terms)];
            contract.Files = input.Files.Select(f => new ContractFile { Id = f.Id, FileName = f.FileName, Source = f.Source, AddedAt = f.AddedAt == default ? Now : f.AddedAt }).ToList();
            Audit("Cập nhật hợp đồng nháp", EntityKind.Contract, id, contract.Code, "Sửa điều khoản hợp đồng nháp", room.PropertyId);
        }, EntityKind.Contract);
        return OperationResult.Ok("Đã lưu hợp đồng nháp.");
    }

    private ContractVersion ToVersion(int no, ContractVersionKind kind, ContractTermsInput t) => new()
    {
        VersionNo = no, Kind = kind, EffectiveFrom = t.StartDate, StartDate = t.StartDate, EndDate = t.EndDate, DurationMonths = t.DurationMonths,
        MonthlyRent = t.MonthlyRent, Deposit = t.Deposit, ServiceFee = t.ServiceFee, FixUtilityPrices = t.FixUtilityPrices,
        ElectricityPrice = t.FixUtilityPrices ? t.ElectricityPrice : 0, WaterPrice = t.FixUtilityPrices ? t.WaterPrice : 0,
        PaymentDay = t.PaymentDay, Note = t.Note?.Trim(), CreatedAt = Now, CreatedBy = User.ActorName
    };

    private ValidationBag ValidateDraft(ContractDraftInput input, Contract? existing)
    {
        var errors = new ValidationBag();
        var tenant = Data.Tenants.GetById(input.TenantId);
        var room = Data.Rooms.GetById(input.RoomId);
        if (tenant is null) errors.Add("TenantId", "Vui lòng chọn khách thuê.");
        else if (tenant.IsArchived) errors.Add("TenantId", "Hồ sơ khách đã lưu trữ.");
        if (room is null || !InScope(room.PropertyId)) errors.Add("RoomId", "Vui lòng chọn phòng trong phạm vi được phân quyền.");
        if (tenant is not null && room is not null)
        {
            var occupant = Data.Occupancies.Find(o => o.RoomId == room.Id && o.Status == OccupancyStatus.Active).FirstOrDefault();
            if (occupant is not null && occupant.TenantId != tenant.Id)
                errors.Add("RoomId", $"Phòng {room.Code} đang có khách khác ở — không lập hợp đồng cho người thứ hai.");
            if (Data.Contracts.Exists(c => c.Id != (existing == null ? (int?)null : existing.Id) && c.Status == ContractStatus.Draft && c.TenantId == tenant.Id && c.RoomId == room.Id))
                errors.Add("RoomId", "Khách đã có hợp đồng nháp cho phòng này — mở hợp đồng nháp đó để tiếp tục.");
        }
        ValidateTerms(input.Terms, errors);
        return errors;
    }

    internal static void ValidateTerms(ContractTermsInput t, ValidationBag errors, DateOnly? today = null)
    {
        if (t.DurationMonths is < 1 or > 60) errors.Add("DurationMonths", "Thời hạn từ 1 đến 60 tháng.");
        if (t.EndDate <= t.StartDate) errors.Add("EndDate", "Ngày kết thúc phải sau ngày bắt đầu.");
        else if (t.EndDate > t.StartDate.AddYears(10)) errors.Add("EndDate", "Thời hạn quá dài (tối đa 10 năm).");
        if (today is { } d && t.StartDate > d.AddYears(5)) errors.Add("StartDate", "Ngày bắt đầu không quá 5 năm kể từ hôm nay.");
        if (t.MonthlyRent <= 0) errors.Add("MonthlyRent", "Giá thuê phải lớn hơn 0.");
        if (t.Deposit < 0) errors.Add("Deposit", "Tiền cọc không được âm.");
        if (t.ServiceFee < 0) errors.Add("ServiceFee", "Phí dịch vụ không được âm.");
        if (t.FixUtilityPrices && (t.ElectricityPrice <= 0 || t.WaterPrice <= 0)) errors.Add("ElectricityPrice", "Cố định đơn giá thì giá điện, nước phải lớn hơn 0.");
        if (t.PaymentDay is < 1 or > 28) errors.Add("PaymentDay", "Ngày thanh toán từ 1 đến 28.");
    }

    // ───────────── Kích hoạt ─────────────

    /// <summary>Lý do không thể kích hoạt (null = được).</summary>
    private string? ActivationBlock(DtoMapper rm, Contract c)
    {
        if (rm.Tenants.TryGetValue(c.TenantId, out var t) && t.IsArchived) return "Hồ sơ khách đã lưu trữ.";
        if (c.EndDate < Today) return $"Thời hạn trong bản nháp đã qua ({DateFormats.Date(c.EndDate)}) — sửa lại ngày trước khi ký.";
        var occupant = rm.ActiveOccupancyOfRoom(c.RoomId);
        if (occupant is not null && occupant.TenantId != c.TenantId) return "Phòng đang có khách khác ở.";
        var tenantStay = rm.ActiveOccupancyOfTenant(c.TenantId);
        if (tenantStay is not null && tenantStay.RoomId != c.RoomId) return "Khách đang ở phòng khác — dùng Chuyển phòng để lập hợp đồng phòng mới.";
        if (tenantStay is not null && rm.ContractOf(tenantStay) is { } linked && linked.EndDate >= c.StartDate)
            return $"Khách đang có hợp đồng {linked.Code} còn hiệu lực đến {DateFormats.Date(linked.EndDate)} — dùng Gia hạn thay vì lập mới.";
        return Overlap(rm, c, c.StartDate, c.EndDate);
    }

    /// <summary>Một phòng không có hai hợp đồng hiệu lực trùng thời gian, kể cả của cùng một khách.</summary>
    private static string? Overlap(DtoMapper rm, Contract c, DateOnly start, DateOnly end) =>
        rm.Contracts.Find(x => x.Id != c.Id && x.RoomId == c.RoomId && x.Status == ContractStatus.Active)
            .FirstOrDefault(x => x.StartDate <= end && x.EndDate >= start) is { } other
            ? $"Phòng đã có hợp đồng {other.Code} hiệu lực trùng thời gian." : null;

    /// <summary>Lý do không thể gia hạn thêm một số tháng (null = được).</summary>
    private static string? RenewalBlock(DtoMapper rm, Contract c, int months)
    {
        if (rm.Tenants.TryGetValue(c.TenantId, out var t) && t.IsArchived) return "Hồ sơ khách đã lưu trữ.";
        if (c.OccupancyId is { } stayId && rm.Occupancies.GetById(stayId) is { IsActive: false }) return "Khách đã rời phòng — lập hợp đồng mới thay vì gia hạn.";
        var occupant = rm.ActiveOccupancyOfRoom(c.RoomId);
        if (occupant is not null && occupant.TenantId != c.TenantId) return "Phòng đang có khách khác ở.";
        var start = c.EndDate.AddDays(1);
        return Overlap(rm, c, start, ContractRules.EndDate(start, months));
    }

    public async Task<OperationResult> ActivateAsync(int id, DateOnly signedOn, CancellationToken ct = default)
    {
        if (Require(Permission.ManageContracts) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var contract = Data.Contracts.GetById(id);
        if (contract is null || !InScope(contract.PropertyId)) return OperationResult.Fail("Không tìm thấy hợp đồng.");
        if (contract.Status != ContractStatus.Draft) return OperationResult.Fail("Hợp đồng đã được kích hoạt trước đó.");
        if (signedOn > Today) return OperationResult.Fail("signedOn", "Ngày ký không được ở tương lai.");
        var rm = Mapper();
        if (ActivationBlock(rm, contract) is { } block) return OperationResult.Fail(block);

        Data.Write(() =>
        {
            contract.Status = ContractStatus.Active;
            contract.SignedOn = signedOn;
            contract.ActivatedOn = Today;
            var stay = Data.Occupancies.Find(o => o.Status == OccupancyStatus.Active && o.TenantId == contract.TenantId && o.RoomId == contract.RoomId).FirstOrDefault();
            if (stay is not null)
            {
                if (stay.ContractId is { } oldId && Data.Contracts.GetById(oldId) is { Status: ContractStatus.Active } old && old.EndDate < contract.StartDate)
                    old.Status = ContractStatus.Expired;
                stay.ContractId = contract.Id;
                contract.OccupancyId = stay.Id;
            }
            Audit("Kích hoạt hợp đồng", EntityKind.Contract, id, contract.Code,
                stay is null ? "Đã ký — khách chưa nhận phòng (gán phòng qua Nhận phòng)" : "Đã ký và gắn vào đợt lưu trú hiện tại", contract.PropertyId);
        }, EntityKind.Contract, EntityKind.Occupancy);
        return OperationResult.Ok($"Đã kích hoạt hợp đồng {contract.Code}.");
    }

    // ───────────── Gia hạn / phụ lục / điều chỉnh giá ─────────────

    private (Contract? Contract, OperationResult? Error) LoadSigned(int id)
    {
        var contract = Data.Contracts.GetById(id);
        if (contract is null || !InScope(contract.PropertyId)) return (null, OperationResult.Fail("Không tìm thấy hợp đồng."));
        if (contract.Status is ContractStatus.Draft) return (null, OperationResult.Fail("Hợp đồng nháp — sửa trực tiếp thay vì tạo phụ lục."));
        if (contract.Status is ContractStatus.Terminated) return (null, OperationResult.Fail("Hợp đồng đã kết thúc — không thể thay đổi."));
        return (contract, null);
    }

    public async Task<OperationResult> RenewAsync(int id, RenewalInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageContracts) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var (contract, error) = LoadSigned(id);
        if (error is not null) return error;
        var errors = new ValidationBag();
        if (input.DurationMonths is < 1 or > 60) errors.Add(nameof(input.DurationMonths), "Thời hạn gia hạn từ 1 đến 60 tháng.");
        if (input.MonthlyRent <= 0) errors.Add(nameof(input.MonthlyRent), "Giá thuê phải lớn hơn 0.");
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);
        if (RenewalBlock(Mapper(), contract!, input.DurationMonths) is { } block) return OperationResult.Fail(block);

        var last = contract!.Current;
        var start = last.EndDate.AddDays(1);
        var version = last.CloneAs(contract.Versions.Count + 1, ContractVersionKind.Renewal);
        version.EffectiveFrom = start;
        version.StartDate = start;
        version.EndDate = ContractRules.EndDate(start, input.DurationMonths);
        version.DurationMonths = input.DurationMonths;
        version.MonthlyRent = input.MonthlyRent;
        version.Note = input.Note?.Trim();
        version.CreatedAt = Now;
        version.CreatedBy = User.ActorName;
        Data.Write(() =>
        {
            contract.Versions.Add(version);
            if (contract.Status == ContractStatus.Expired) contract.Status = ContractStatus.Active;
            Audit("Gia hạn hợp đồng", EntityKind.Contract, id, contract.Code,
                $"Tạo phiên bản v{version.VersionNo}: {DateFormats.Date(version.StartDate)} – {DateFormats.Date(version.EndDate)}, giá {Money.Format(version.MonthlyRent)}",
                contract.PropertyId, input.Note, $"Kết thúc {DateFormats.Date(last.EndDate)}", $"Kết thúc {DateFormats.Date(version.EndDate)}");
        }, EntityKind.Contract);
        return OperationResult.Ok($"Đã gia hạn đến {DateFormats.Date(version.EndDate)} (phiên bản v{version.VersionNo}).");
    }

    /// <summary>Thay đổi từ một ngày phải ≥ hôm nay và ≥ ngày hiệu lực của phiên bản mới nhất (không chen giữa/ghi đè lịch sử).</summary>
    private OperationResult? ValidateEffective(Contract contract, DateOnly effective)
    {
        if (effective < Today) return OperationResult.Fail("EffectiveFrom", "Không áp dụng hồi tố: chọn từ hôm nay trở đi.");
        var latest = contract.Versions.Max(v => v.EffectiveFrom);
        if (effective < latest) return OperationResult.Fail("EffectiveFrom", $"Đã có phiên bản hiệu lực từ {DateFormats.Date(latest)} — chọn từ ngày đó trở đi.");
        if (effective > contract.EndDate) return OperationResult.Fail("EffectiveFrom", $"Ngày hiệu lực sau ngày kết thúc hợp đồng ({DateFormats.Date(contract.EndDate)}) — gia hạn trước.");
        return null;
    }

    public async Task<OperationResult> AmendAsync(int id, AmendmentInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageContracts) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var (contract, error) = LoadSigned(id);
        if (error is not null) return error;
        if (ValidateEffective(contract!, input.EffectiveFrom) is { } invalid) return invalid;
        var errors = new ValidationBag();
        if (input.ServiceFee < 0) errors.Add(nameof(input.ServiceFee), "Phí dịch vụ không được âm.");
        if (input.FixUtilityPrices && (input.ElectricityPrice <= 0 || input.WaterPrice <= 0)) errors.Add(nameof(input.ElectricityPrice), "Giá điện, nước phải lớn hơn 0.");
        if (input.PaymentDay is < 1 or > 28) errors.Add(nameof(input.PaymentDay), "Ngày thanh toán từ 1 đến 28.");
        if (Validators.Text(input.Note, "nội dung phụ lục", 500) is { } noteError) errors.Add(nameof(input.Note), noteError);
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);

        var last = contract!.Current;
        var version = last.CloneAs(contract.Versions.Count + 1, ContractVersionKind.Amendment);
        version.EffectiveFrom = input.EffectiveFrom;
        version.ServiceFee = input.ServiceFee;
        version.FixUtilityPrices = input.FixUtilityPrices;
        version.ElectricityPrice = input.FixUtilityPrices ? input.ElectricityPrice : 0;
        version.WaterPrice = input.FixUtilityPrices ? input.WaterPrice : 0;
        version.PaymentDay = input.PaymentDay;
        version.Note = input.Note.Trim();
        version.CreatedAt = Now;
        version.CreatedBy = User.ActorName;
        Data.Write(() =>
        {
            contract.Versions.Add(version);
            Audit("Lập phụ lục hợp đồng", EntityKind.Contract, id, contract.Code, $"Phụ lục v{version.VersionNo} hiệu lực từ {DateFormats.Date(input.EffectiveFrom)}",
                contract.PropertyId, input.Note);
        }, EntityKind.Contract);
        return OperationResult.Ok($"Đã lập phụ lục v{version.VersionNo}.");
    }

    public async Task<OperationResult> AdjustPriceAsync(int id, DateOnly effectiveFrom, decimal newRent, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.ManageContracts) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var (contract, error) = LoadSigned(id);
        if (error is not null) return error;
        if (ValidateEffective(contract!, effectiveFrom) is { } invalid) return invalid;
        if (newRent <= 0) return OperationResult.Fail("NewRent", "Giá thuê mới phải lớn hơn 0.");
        var last = contract!.Current;
        if (newRent == last.MonthlyRent) return OperationResult.Fail("NewRent", "Giá mới trùng giá hiện tại.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return OperationResult.Fail("Reason", "Vui lòng ghi lý do điều chỉnh (ít nhất 5 ký tự).");

        var version = last.CloneAs(contract.Versions.Count + 1, ContractVersionKind.PriceAdjustment);
        version.EffectiveFrom = effectiveFrom;
        version.MonthlyRent = newRent;
        version.Note = reason.Trim();
        version.CreatedAt = Now;
        version.CreatedBy = User.ActorName;
        Data.Write(() =>
        {
            contract.Versions.Add(version);
            Audit("Điều chỉnh giá hợp đồng", EntityKind.Contract, id, contract.Code,
                $"Giá thuê từ {DateFormats.Date(effectiveFrom)} — hóa đơn đã phát hành giữ nguyên", contract.PropertyId, reason,
                Money.Format(last.MonthlyRent), Money.Format(newRent));
        }, EntityKind.Contract);
        return OperationResult.Ok($"Đã điều chỉnh giá từ {DateFormats.Date(effectiveFrom)} (phiên bản v{version.VersionNo}).");
    }

    // ───────────── Kết thúc / hủy nháp / tệp ─────────────

    public async Task<OperationResult> TerminateAsync(int id, DateOnly date, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.ManageContracts) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var (contract, error) = LoadSigned(id);
        if (error is not null) return error;
        if (date < contract!.StartDate) return OperationResult.Fail("Date", "Ngày kết thúc không được trước ngày bắt đầu hợp đồng.");
        if (date > Today.AddDays(90)) return OperationResult.Fail("Date", "Ngày kết thúc quá xa (tối đa 90 ngày tới).");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return OperationResult.Fail("Reason", "Vui lòng ghi lý do kết thúc (ít nhất 5 ký tự).");
        var staying = Data.Occupancies.Exists(o => o.Status == OccupancyStatus.Active && o.ContractId == id);
        Data.Write(() =>
        {
            contract.Status = ContractStatus.Terminated;
            contract.TerminatedOn = date;
            contract.TerminationReason = reason.Trim();
            Audit("Kết thúc hợp đồng", EntityKind.Contract, id, contract.Code,
                staying ? "Khách vẫn đang ở — cần làm thủ tục Trả phòng riêng" : $"Kết thúc ngày {DateFormats.Date(date)}", contract.PropertyId, reason);
        }, EntityKind.Contract);
        return OperationResult.Ok(staying
            ? $"Đã kết thúc {contract.Code}. Khách vẫn đang ở, làm thủ tục trả phòng khi khách rời đi."
            : $"Đã kết thúc {contract.Code}.");
    }

    public async Task<OperationResult> CancelDraftAsync(int id, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.ManageContracts) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var contract = Data.Contracts.GetById(id);
        if (contract is null || !InScope(contract.PropertyId)) return OperationResult.Fail("Không tìm thấy hợp đồng.");
        if (contract.Status != ContractStatus.Draft) return OperationResult.Fail("Chỉ hủy được hợp đồng nháp. Hợp đồng đã ký thì kết thúc để giữ lịch sử.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return OperationResult.Fail("Reason", "Vui lòng ghi lý do hủy (ít nhất 5 ký tự).");
        Data.Write(() =>
        {
            Data.Contracts.Remove(id);
            Audit("Hủy hợp đồng nháp", EntityKind.Contract, null, contract.Code, "Xóa hợp đồng nháp lập nhầm", contract.PropertyId, reason);
        }, EntityKind.Contract);
        return OperationResult.Ok($"Đã hủy hợp đồng nháp {contract.Code}.");
    }

    public async Task<OperationResult> SetFilesAsync(int id, IReadOnlyList<ContractFile> files, CancellationToken ct = default)
    {
        if (Require(Permission.ManageContracts) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.6);
        var contract = Data.Contracts.GetById(id);
        if (contract is null || !InScope(contract.PropertyId)) return OperationResult.Fail("Không tìm thấy hợp đồng.");
        if (files.Count > 20) return OperationResult.Fail("Tối đa 20 tệp mỗi hợp đồng.");
        Data.Write(() =>
        {
            contract.Files = files.Select(f => new ContractFile { Id = f.Id, FileName = f.FileName, Source = f.Source, AddedAt = f.AddedAt == default ? Now : f.AddedAt }).ToList();
            Audit("Cập nhật ảnh/tệp hợp đồng", EntityKind.Contract, id, contract.Code, $"{files.Count} tệp đính kèm", contract.PropertyId);
        }, EntityKind.Contract);
        return OperationResult.Ok("Đã lưu tệp hợp đồng.");
    }
}

/// <summary>Giá gợi ý khi lập hợp đồng/nhận phòng: giá niêm yết của phòng + bảng giá cơ sở (hoặc giá riêng) đang hiệu lực.</summary>
internal static class RentalPricing
{
    public static ContractDefaults Defaults(IDataContext data, int roomId, DateOnly date)
    {
        var room = data.Rooms.GetById(roomId) ?? throw new InvalidOperationException("Không tìm thấy phòng.");
        var tariff = TariffResolver.EffectiveTariff(data.Tariffs.Find(t => t.PropertyId == room.PropertyId), date);
        var prices = TariffResolver.Resolve(room, tariff, null, null);
        var paymentDay = tariff?.InvoiceDay ?? data.Settings.Billing.DefaultInvoiceDay;
        return new ContractDefaults(room.MonthlyRent, room.Deposit, prices.ServiceFee, prices.ElectricityPrice, prices.WaterPrice, Math.Clamp(paymentDay, 1, 28),
            $"Giá niêm yết phòng {room.Code}; dịch vụ & điện nước theo {prices.UtilitySource.ToLowerInvariant()}");
    }
}
