using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Hồ sơ khách thuê. Quy tắc:
/// • Thông tin nhạy cảm (giấy tờ, ngày sinh, địa chỉ thường trú, ảnh giấy tờ) được che; xem đầy đủ cần quyền và được ghi nhật ký.
/// • Trạng thái “đang ở/đã trả phòng” suy ra từ đợt lưu trú — khách mới tạo là “Chưa nhận phòng”, không phải “Đã trả phòng”.
/// • Không xóa khách có lịch sử; chỉ lưu trữ khi không còn ở và không còn nợ.
/// </summary>
public sealed class TenantService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), ITenantService
{
    public async Task<PagedResult<TenantListItem>> GetListAsync(TenantQuery q, CancellationToken ct = default)
    {
        if (Data is IPageRepository sql)
        {
            var mapper = Mapper();
            return await QueryPage<TenantListItem>(sql, q, ids =>
                BuildItems(mapper, q.PropertyId, ids).Select(r => (r.Id, r)), ct);
        }
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var items = BuildItems(Mapper(), q.PropertyId)
                .Where(t => q.Residency is null || t.Residency == q.Residency)
                .Where(t => q.Verification is null || t.Verification == q.Verification)
                .Where(t => !q.DebtOnly || t.Outstanding > 0)
                .Where(t => !q.NeedsVerification || TenantQuery.MatchesNeedsVerification(t))
                .Where(t => TextSearch.Matches(q.Search, t.FullName, t.Code, t.Phone, t.Email, t.RoomCode, t.PropertyName));
            items = (q.SortBy, q.Descending) switch
            {
                ("Outstanding", false) => items.OrderBy(t => t.Outstanding),
                ("Outstanding", true) => items.OrderByDescending(t => t.Outstanding),
                ("Room", false) => items.OrderBy(t => t.RoomCode ?? "￿"),
                ("Room", true) => items.OrderByDescending(t => t.RoomCode ?? string.Empty),
                ("ContractEnd", false) => items.OrderBy(t => t.ContractEnd ?? DateOnly.MaxValue),
                ("ContractEnd", true) => items.OrderByDescending(t => t.ContractEnd ?? DateOnly.MinValue),
                ("Created", true) => items.OrderByDescending(t => t.CreatedAt),
                ("Created", false) => items.OrderBy(t => t.CreatedAt),
                ("Name", true) => items.OrderByDescending(t => LastName(t.FullName)),
                _ => items.OrderBy(t => t.Residency).ThenBy(t => LastName(t.FullName))
            };
            return Page(items, q.PageIndex, q.PageSize);
        });
    }

    private static string LastName(string fullName) => TextSearch.Normalize(fullName.Split(' ').LastOrDefault() ?? fullName) + fullName;

    public async Task<TenantKpis> GetKpisAsync(int? propertyId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.4);
        return Data.Read(() =>
        {
            var items = BuildItems(Mapper(), propertyId).ToList();
            return new TenantKpis(items.Count, items.Count(t => t.Residency == TenantResidency.Staying), items.Count(t => t.Residency == TenantResidency.NeverAssigned),
                items.Count(t => t.Residency == TenantResidency.MovedOut), items.Count(TenantQuery.MatchesNeedsVerification),
                items.Count(t => t.Outstanding > 0), items.Sum(t => t.Outstanding));
        });
    }

    /// <summary>Khách thuộc phạm vi: đang/đã ở phòng trong cơ sở được phép; khách chưa nhận phòng chỉ người dùng toàn phạm vi (hoặc có hợp đồng nháp trong phạm vi) mới thấy.</summary>
    private IEnumerable<TenantListItem> BuildItems(DtoMapper rm, int? propertyId, int[]? ids = null)
    {
        var scope = ScopedPropertyIds(propertyId);
        var fullScope = User.ScopedPropertyIds is null && propertyId is null;
        foreach (var tenant in ids == null ? rm.Tenants.Values : rm.Tenants.Find(t => ids.Contains(t.Id)))
        {
            var occupancies = rm.Occupancies.Find(o => o.TenantId == tenant.Id).OrderByDescending(o => o.CheckInDate).ToList();
            var latest = occupancies.FirstOrDefault();
            var latestRoom = latest is null ? null : rm.Rooms[latest.RoomId];
            var draft = rm.Contracts.Find(c => c.TenantId == tenant.Id && c.Status == ContractStatus.Draft).FirstOrDefault();
            var visible = latestRoom is not null ? scope.Contains(latestRoom.PropertyId) : draft is not null ? scope.Contains(draft.PropertyId) : fullScope;
            if (!visible) continue;

            var residency = OccupancyRules.Residency(tenant, occupancies);
            var active = occupancies.FirstOrDefault(o => o.IsActive);
            var contract = active is null ? null : rm.ContractOf(active);
            var contractStatus = contract is null ? (ContractDisplayStatus?)null : rm.DisplayStatusOf(contract);
            var (outstanding, overdue) = rm.BalanceOf(tenantId: tenant.Id);
            var paidThrough = active is null ? null : OccupancyRules.PaidThrough(rm.Invoices.Find(i => i.OccupancyId == active.Id), rm.Ledger);

            string? attention = null;
            if (overdue > 0) attention = $"{overdue} hóa đơn quá hạn";
            else if (active is not null && contract is null) attention = "Chưa có hợp đồng";
            else if (contractStatus == ContractDisplayStatus.Expired) attention = "Hợp đồng đã hết hạn";
            else if (contractStatus == ContractDisplayStatus.ExpiringSoon) attention = "Hợp đồng sắp hết hạn";
            else if (tenant.Verification != VerificationStatus.Verified && residency != TenantResidency.Archived) attention = "Chưa xác minh hồ sơ";

            var room = active is null ? null : rm.Rooms[active.RoomId];
            yield return new TenantListItem(
                tenant.Id, tenant.Code, tenant.FullName, tenant.Phone, tenant.Email, TextSearch.Mask(tenant.IdNumber),
                room?.Id, room?.Code, room is null ? (draft is null ? null : rm.PropertyName(draft.PropertyId)) : rm.PropertyName(room.PropertyId),
                residency, tenant.Verification, active?.CheckInDate, paidThrough, contract?.EndDate, contractStatus,
                outstanding, overdue, attention, tenant.CreatedAt);
        }
    }

    public async Task<TenantDetail?> GetDetailAsync(int id, bool revealSensitive = false, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Write(() =>
        {
            var rm = Mapper();
            if (!rm.Tenants.TryGetValue(id, out var tenant)) return null;
            var item = BuildItems(rm, null, [id]).FirstOrDefault(t => t.Id == id);
            if (item is null) return null;

            var canReveal = User.Can(Permission.ViewSensitiveTenantData);
            var reveal = revealSensitive && canReveal;
            if (reveal)
                Audit("Xem thông tin nhạy cảm", EntityKind.Tenant, id, tenant.FullName, "Hiển thị đầy đủ giấy tờ và địa chỉ của khách");

            var occupancies = rm.Occupancies.Find(o => o.TenantId == id).OrderByDescending(o => o.CheckInDate).ToList();
            var active = occupancies.FirstOrDefault(o => o.IsActive);
            var contract = active is null ? null : rm.ContractOf(active);
            var invoices = rm.Invoices.Find(i => i.TenantId == id).OrderByDescending(i => i.Period).ThenByDescending(i => i.CreatedAt).ToList();
            var payments = rm.Payments.Find(p => p.TenantId == id).OrderByDescending(p => p.ReceivedAt).ToList();
            var outstanding = rm.OutstandingOfTenant(id);

            return new TenantDetail
            {
                Tenant = reveal ? Clone(tenant) : Masked(tenant),
                SensitiveVisible = reveal,
                CanRevealSensitive = canReveal,
                Residency = item.Residency,
                Current = active is null ? null : rm.ToInfo(active),
                CurrentContract = contract is null ? null : rm.ToSummary(contract),
                History = occupancies.Select(rm.ToHistory).ToList(),
                Contracts = rm.Contracts.Find(c => c.TenantId == id).OrderByDescending(c => c.CreatedAt).Select(rm.ToSummary).ToList(),
                Invoices = invoices.Select(rm.ToRow).ToList(),
                Payments = payments.Select(rm.ToRow).ToList(),
                Tickets = Data.Tickets.Find(t => t.ReporterTenantId == id).OrderByDescending(t => t.ReportedAt).Select(rm.ToItem).ToList(),
                Outstanding = outstanding,
                TotalPaid = payments.Where(p => p.IsValid).Sum(p => p.Amount),
                CanArchive = active is null && outstanding == 0 && !tenant.IsArchived,
                ArchiveBlockReason = active is not null ? "Khách đang ở — cần làm thủ tục trả phòng trước." : outstanding > 0 ? "Khách còn công nợ." : tenant.IsArchived ? "Hồ sơ đã được lưu trữ." : null
            };
        });
    }

    public async Task<Tenant?> GetForEditAsync(int id, CancellationToken ct = default)
    {
        if (!User.Can(Permission.ManageTenants)) return null;
        await SimulateLatencyAsync(ct, 0.6);
        return Data.Read(() => Data.Tenants.GetById(id) is { } t ? Clone(t) : null);
    }

    public async Task<OperationResult<int>> CreateAsync(TenantInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageTenants) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct, 1.3);
        var errors = Validate(input, null);
        if (errors.HasErrors) return OperationResult<int>.Fail(errors.Errors);
        var id = Data.Write(() =>
        {
            var number = Data.Tenants.Count + 1;
            string code;
            do code = $"KH-{number++:0000}"; while (Data.Tenants.Exists(t => t.Code == code));
            var tenant = new Tenant { Code = code, CreatedAt = Now, Verification = VerificationStatus.Unverified };
            Apply(tenant, input);
            if (!string.IsNullOrWhiteSpace(input.IdNumber) && !string.IsNullOrWhiteSpace(input.IdFrontImage)) tenant.Verification = VerificationStatus.Pending;
            Data.Tenants.Add(tenant);
            Audit("Tạo khách thuê", EntityKind.Tenant, tenant.Id, tenant.FullName, $"Hồ sơ {tenant.Code}, chưa nhận phòng");
            return tenant.Id;
        }, EntityKind.Tenant);
        return OperationResult<int>.Ok(id, "Đã tạo hồ sơ khách thuê.");
    }

    public async Task<OperationResult> UpdateAsync(int id, TenantInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageTenants) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 1.1);
        var tenant = Data.Tenants.GetById(id);
        if (tenant is null) return OperationResult.Fail("Không tìm thấy khách thuê.");
        var errors = Validate(input, id);
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);
        Data.Write(() =>
        {
            var identityChanged = tenant.IdNumber != input.IdNumber?.Trim() || tenant.IdType != input.IdType
                                  || tenant.IdFrontImage != input.IdFrontImage || tenant.IdBackImage != input.IdBackImage;
            Apply(tenant, input);
            if (identityChanged && tenant.Verification == VerificationStatus.Verified)
            {
                tenant.Verification = VerificationStatus.Pending;
                tenant.VerifiedAt = null;
                tenant.VerifiedBy = null;
            }
            Audit("Cập nhật hồ sơ khách", EntityKind.Tenant, id, tenant.FullName,
                identityChanged ? "Thông tin giấy tờ thay đổi — cần xác minh lại" : "Cập nhật thông tin liên hệ/hồ sơ");
        }, EntityKind.Tenant);
        return OperationResult.Ok("Đã lưu hồ sơ khách thuê.");
    }

    public async Task<OperationResult> SetVerificationAsync(int id, VerificationStatus status, string? note, CancellationToken ct = default)
    {
        if (Require(Permission.ManageTenants) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.6);
        var tenant = Data.Tenants.GetById(id);
        if (tenant is null) return OperationResult.Fail("Không tìm thấy khách thuê.");
        if (status == VerificationStatus.Verified && (tenant.IdType == IdDocumentType.None || string.IsNullOrWhiteSpace(tenant.IdNumber)))
            return OperationResult.Fail("Chưa có loại và số giấy tờ — không thể xác minh.");
        if (status == VerificationStatus.Rejected && string.IsNullOrWhiteSpace(note)) return OperationResult.Fail("note", "Vui lòng ghi lý do từ chối.");
        Data.Write(() =>
        {
            var before = StatusMapper.Map(tenant.Verification).Label;
            tenant.Verification = status;
            tenant.VerifiedAt = status == VerificationStatus.Verified ? Now : null;
            tenant.VerifiedBy = status == VerificationStatus.Verified ? User.ActorName : null;
            Audit("Xác minh hồ sơ", EntityKind.Tenant, id, tenant.FullName, $"{before} → {StatusMapper.Map(status).Label} (kiểm tra thủ công, không xác thực với cơ quan nhà nước)",
                null, note, before, StatusMapper.Map(status).Label);
        }, EntityKind.Tenant);
        return OperationResult.Ok($"Hồ sơ: {StatusMapper.Map(status).Label}.");
    }

    public async Task<OperationResult> AddCoResidentAsync(int tenantId, CoResidentInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageTenants) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.6);
        var occupancy = Data.Occupancies.Find(o => o.TenantId == tenantId && o.Status == OccupancyStatus.Active).FirstOrDefault();
        if (occupancy is null) return OperationResult.Fail("Khách chưa có đợt lưu trú đang hiệu lực — chỉ thêm người ở cùng khi đang thuê phòng.");
        var room = Data.Rooms.GetById(occupancy.RoomId)!;
        if (!InScope(room.PropertyId)) return OperationResult.Fail("Ngoài phạm vi được phân quyền.");
        var errors = new ValidationBag();
        if (Validators.Text(input.FullName, "họ tên", 120) is { } e1) errors.Add(nameof(input.FullName), e1);
        if (Validators.Phone(input.Phone, required: false) is { } e2) errors.Add(nameof(input.Phone), e2);
        if (Validators.Text(input.Relationship, "quan hệ", 60) is { } e3) errors.Add(nameof(input.Relationship), e3);
        if (input.FromDate < occupancy.CheckInDate) errors.Add(nameof(input.FromDate), "Ngày bắt đầu ở không được trước ngày nhận phòng.");
        if (input.FromDate > Today.AddDays(60)) errors.Add(nameof(input.FromDate), "Ngày bắt đầu ở quá xa so với hiện tại.");
        if (occupancy.OccupantCountOn(input.FromDate) + 1 > room.Capacity)
            errors.Add(null, $"Phòng {room.Code} tối đa {room.Capacity} người — đã đủ số người ở.");
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);
        Data.Write(() =>
        {
            occupancy.CoResidents.Add(new CoResident
            {
                FullName = input.FullName.Trim(), Phone = input.Phone?.Trim(), IdNumber = input.IdNumber?.Trim(), Relationship = input.Relationship.Trim(), FromDate = input.FromDate
            });
            Audit("Thêm người ở cùng", EntityKind.Occupancy, occupancy.Id, $"Phòng {room.Code}", $"{input.FullName.Trim()} ({input.Relationship.Trim()}) từ {DateFormats.Date(input.FromDate)}", room.PropertyId);
        }, EntityKind.Occupancy, EntityKind.Tenant);
        return OperationResult.Ok("Đã thêm người ở cùng. Phí tính theo người sẽ áp dụng từ kỳ tính tiền tiếp theo.");
    }

    public async Task<OperationResult> EndCoResidentAsync(int tenantId, string coResidentId, DateOnly toDate, CancellationToken ct = default)
    {
        if (Require(Permission.ManageTenants) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.6);
        var occupancy = Data.Occupancies.Find(o => o.TenantId == tenantId && o.Status == OccupancyStatus.Active).FirstOrDefault();
        var person = occupancy?.CoResidents.FirstOrDefault(c => c.Id == coResidentId);
        if (occupancy is null || person is null) return OperationResult.Fail("Không tìm thấy người ở cùng.");
        if (toDate < person.FromDate) return OperationResult.Fail("toDate", "Ngày rời đi không được trước ngày bắt đầu ở.");
        Data.Write(() =>
        {
            person.ToDate = toDate;
            var room = Data.Rooms.GetById(occupancy.RoomId)!;
            Audit("Người ở cùng rời đi", EntityKind.Occupancy, occupancy.Id, $"Phòng {room.Code}", $"{person.FullName} rời đi ngày {DateFormats.Date(toDate)}", room.PropertyId);
        }, EntityKind.Occupancy, EntityKind.Tenant);
        return OperationResult.Ok("Đã ghi nhận người ở cùng rời đi (lịch sử được giữ lại).");
    }

    public async Task<OperationResult> ArchiveAsync(int id, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.ManageTenants) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.6);
        var tenant = Data.Tenants.GetById(id);
        if (tenant is null) return OperationResult.Fail("Không tìm thấy khách thuê.");
        if (Data.Occupancies.Exists(o => o.TenantId == id && o.Status == OccupancyStatus.Active)) return OperationResult.Fail("Khách đang ở — cần làm thủ tục trả phòng trước.");
        var ledger = Mapper().Ledger;
        if (Data.Invoices.Find(i => i.TenantId == id).Sum(ledger.Outstanding) > 0) return OperationResult.Fail("Khách còn công nợ — không thể lưu trữ hồ sơ.");
        if (string.IsNullOrWhiteSpace(reason)) return OperationResult.Fail("reason", "Vui lòng nhập lý do.");
        Data.Write(() =>
        {
            tenant.IsArchived = true;
            Audit("Lưu trữ hồ sơ khách", EntityKind.Tenant, id, tenant.FullName, "Hồ sơ chuyển sang lưu trữ (không xóa)", null, reason);
        }, EntityKind.Tenant);
        return OperationResult.Ok("Đã lưu trữ hồ sơ khách thuê.");
    }

    public IReadOnlyList<LookupItem> GetTenantLookup(bool onlyWithoutRoom = false) => Data.Read(() =>
    {
        var active = Data.Occupancies.Find(o => o.Status == OccupancyStatus.Active).Select(o => o.TenantId).ToHashSet();
        return Data.Tenants.Find(t => !t.IsArchived && (!onlyWithoutRoom || !active.Contains(t.Id)))
            .OrderBy(t => t.FullName)
            .Select(t => new LookupItem(t.Id, t.FullName, $"{t.Code} · {t.Phone}"))
            .ToList();
    });

    private ValidationBag Validate(TenantInput input, int? id)
    {
        var errors = new ValidationBag();
        void Check(string field, string? message)
        {
            if (message is not null) errors.Add(field, message);
        }

        Check(nameof(TenantInput.FullName), Validators.Text(input.FullName, "họ tên", 120));
        Check(nameof(TenantInput.Phone), Validators.Phone(input.Phone));
        Check(nameof(TenantInput.Email), Validators.Email(input.Email));
        Check(nameof(TenantInput.EmergencyContactPhone), Validators.Phone(input.EmergencyContactPhone, required: false));
        if (input.DateOfBirth is { } dob && (dob > Today.AddYears(-15) || dob < Today.AddYears(-100)))
            errors.Add(nameof(TenantInput.DateOfBirth), "Ngày sinh không hợp lệ (khách thuê phải từ 15 tuổi).");
        if (input.IdType != IdDocumentType.None)
        {
            var number = input.IdNumber?.Trim() ?? string.Empty;
            if (number.Length == 0) errors.Add(nameof(TenantInput.IdNumber), "Vui lòng nhập số giấy tờ.");
            else if (input.IdType == IdDocumentType.Cccd && (number.Length != 12 || !number.All(char.IsDigit))) errors.Add(nameof(TenantInput.IdNumber), "Số CCCD gồm 12 chữ số.");
            else if (input.IdType == IdDocumentType.Cmnd && (number.Length is not (9 or 12) || !number.All(char.IsDigit))) errors.Add(nameof(TenantInput.IdNumber), "Số CMND gồm 9 hoặc 12 chữ số.");
            if (input.IdIssuedOn is { } issued && issued > Today) errors.Add(nameof(TenantInput.IdIssuedOn), "Ngày cấp không được ở tương lai.");
        }

        var phone = Validators.NormalizePhone(input.Phone ?? string.Empty);
        if (phone.Length > 0 && Data.Tenants.Exists(t => t.Id != id && t.Phone.Replace(" ", "").Replace("-", "").Replace(".", "").Replace("(", "").Replace(")", "").Replace("+", "") == phone))
            errors.Add(nameof(TenantInput.Phone), "Số điện thoại đã được dùng cho khách khác.");
        if (!string.IsNullOrWhiteSpace(input.Email) && Data.Tenants.Exists(t => t.Id != id && (t.Email ?? "").ToUpper() == input.Email.Trim().ToUpper()))
            errors.Add(nameof(TenantInput.Email), "Email đã được dùng cho khách khác.");
        if (!string.IsNullOrWhiteSpace(input.IdNumber) && Data.Tenants.Exists(t => t.Id != id && t.IdNumber == input.IdNumber.Trim()))
            errors.Add(nameof(TenantInput.IdNumber), "Số giấy tờ đã tồn tại ở hồ sơ khác.");
        if (input.Vehicles.Count > 5) errors.Add("Vehicles", "Tối đa 5 phương tiện.");
        return errors;
    }

    private static void Apply(Tenant t, TenantInput input)
    {
        t.FullName = input.FullName.Trim();
        t.Phone = input.Phone.Trim();
        t.Email = string.IsNullOrWhiteSpace(input.Email) ? null : input.Email.Trim().ToLowerInvariant();
        t.DateOfBirth = input.DateOfBirth;
        t.Gender = input.Gender;
        t.IdType = input.IdType;
        t.IdNumber = input.IdType == IdDocumentType.None ? null : input.IdNumber?.Trim();
        t.IdIssuedOn = input.IdIssuedOn;
        t.IdIssuedPlace = input.IdIssuedPlace?.Trim();
        t.PermanentAddress = input.PermanentAddress?.Trim();
        t.ContactAddress = input.ContactAddress?.Trim();
        t.Occupation = input.Occupation?.Trim();
        t.EmergencyContactName = input.EmergencyContactName?.Trim();
        t.EmergencyContactPhone = input.EmergencyContactPhone?.Trim();
        t.IdFrontImage = input.IdFrontImage;
        t.IdBackImage = input.IdBackImage;
        t.Vehicles = input.Vehicles.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v.Trim().ToUpperInvariant()).ToList();
        t.Note = input.Note?.Trim();
    }

    private static Tenant Clone(Tenant t)
    {
        var copy = (Tenant)typeof(Tenant).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(t, null)!;
        copy.Vehicles = [.. t.Vehicles];
        return copy;
    }

    /// <summary>Bản sao đã che thông tin nhạy cảm (chế độ thông thường).</summary>
    private static Tenant Masked(Tenant t)
    {
        var copy = Clone(t);
        copy.IdNumber = TextSearch.Mask(t.IdNumber);
        copy.DateOfBirth = null;
        copy.PermanentAddress = string.IsNullOrWhiteSpace(t.PermanentAddress) ? null : "•••••• (đã che)";
        copy.IdIssuedPlace = string.IsNullOrWhiteSpace(t.IdIssuedPlace) ? null : "••••••";
        copy.IdFrontImage = t.IdFrontImage is null ? null : "masked";
        copy.IdBackImage = t.IdBackImage is null ? null : "masked";
        return copy;
    }
}
