using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Quản lý cơ sở, tầng, bảng giá có ngày hiệu lực.
/// Quy tắc: không xóa cơ sở còn phòng/lịch sử (dùng Lưu trữ); bảng giá mới không hồi tố; chỉ hủy bảng giá chưa có hiệu lực.
/// </summary>
public sealed class PropertyService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), IPropertyService
{
    public async Task<IReadOnlyList<PropertyListItem>> GetListAsync(PropertyQuery query, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        if (Data is ISelectionQueries sql)
        {
            var matches = await sql.PropertiesAsync(query, ScopedPropertyIds().ToArray(), ct);
            var ids = matches.Select(p => p.Id).ToArray();
            var open = Data.Tickets.Find(t => t.PropertyId.HasValue && ids.Contains(t.PropertyId.Value) &&
                t.Status != TicketStatus.Resolved && t.Status != TicketStatus.Closed && t.Status != TicketStatus.Cancelled);
            var mapper = Mapper();
            return matches.Select(p => BuildListItem(p, mapper, BillingMonth.FromDate(Today), open)).ToArray();
        }
        return Data.Read(() =>
        {
            var rm = Mapper();
            var period = BillingMonth.FromDate(Today);
            var tickets = Data.Tickets.GetAll();
            return rm.Properties.Values
                .Where(p => InScope(p.Id))
                .Where(p => TextSearch.Matches(query.Search, p.Name, p.Code, p.FullAddress))
                .Select(p => BuildListItem(p, rm, period, tickets))
                .Where(p => query.Filter switch
                {
                    "available" => p.Status != PropertyStatus.Archived && p.Available > 0,
                    "active" => p.Status == PropertyStatus.Active,
                    "inactive" => p.Status == PropertyStatus.Inactive,
                    "archived" => p.Status == PropertyStatus.Archived,
                    _ => p.Status != PropertyStatus.Archived
                })
                .OrderBy(p => p.Status).ThenByDescending(p => p.OpenedOn).ThenBy(p => p.Name)
                .ToList();
        });
    }

    private PropertyListItem BuildListItem(Property p, DtoMapper rm, BillingMonth period, IReadOnlyList<MaintenanceTicket> tickets)
    {
        var rooms = rm.Rooms.Find(r => r.PropertyId == p.Id).ToList();
        var hidden = rooms.Count(r => r.Status == RoomStatus.Hidden);
        var occupied = rooms.Count(r => r.Status == RoomStatus.Occupied);
        var tariffs = rm.TariffsOf(p.Id);
        var totals = (Data as IFinancialQueries)?.Totals([p.Id], period, period, Today);
        var invoices = totals == null ? rm.Invoices.Find(i => i.PropertyId == p.Id) : [];
        return new PropertyListItem(
            p.Id, p.Code, p.Name, p.FullAddress, p.Description, p.Status, p.AccentHex,
            Data.Floors.CountWhere(f => f.PropertyId == p.Id), rooms.Count, occupied,
            rooms.Count(r => r.Status == RoomStatus.Available), rooms.Count(r => r.Status == RoomStatus.Maintenance), hidden,
            rooms.Count - hidden == 0 ? 0 : (decimal)occupied / (rooms.Count - hidden),
            tariffs.FirstOrDefault(t => t.State == TariffState.Active),
            tariffs.Where(t => t.State == TariffState.Scheduled).OrderBy(t => t.EffectiveFrom).FirstOrDefault(),
            p.ManagerUserId is { } mid && rm.Users.TryGetValue(mid, out var m) ? m.FullName : null,
            totals?.Sum(t => t.Revenue) ?? FinanceMetrics.Revenue(invoices, period, period), totals?.Sum(t => t.Outstanding) ?? FinanceMetrics.Outstanding(invoices, rm.Ledger),
            tickets.Count(t => t.PropertyId == p.Id && SlaRules.IsOpen(t.Status)), p.OpenedOn,
            rm.Occupancies.Find(o => o.Status == OccupancyStatus.Active && rooms.Select(r => r.Id).ToArray().Contains(o.RoomId)).Count);
    }

    public async Task<PropertyDetail?> GetDetailAsync(int id, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Mapper();
            if (!rm.Properties.TryGetValue(id, out var p) || !InScope(id)) return null;
            var rooms = rm.Rooms.Find(r => r.PropertyId == id).ToList();
            var roomIds = rooms.Select(r => r.Id).ToHashSet();
            var reservations = Data.Reservations.Find(r => r.Status == ReservationStatus.Active && roomIds.Contains(r.RoomId)).Select(r => r.RoomId).ToHashSet();
            var invoices = rm.Invoices.Find(i => i.PropertyId == id).ToList();

            RoomChip Chip(Room r)
            {
                var occ = rm.ActiveOccupancyOfRoom(r.Id);
                return new RoomChip(r.Id, r.Code, r.Status, occ is null ? null : rm.TenantName(occ.TenantId), r.MonthlyRent,
                    reservations.Contains(r.Id), invoices.Any(i => i.RoomId == r.Id && rm.Ledger.IsOverdue(i, Today)));
            }

            var floors = Data.Floors.Find(f => f.PropertyId == id).OrderBy(f => f.Level)
                .Select(f => new FloorItem(f.Id, f.Name, f.Level, f.Note, rooms.Where(r => r.FloorId == f.Id).OrderBy(r => r.Code).Select(Chip).ToList()))
                .ToList();
            var unassigned = rooms.Where(r => r.FloorId is null || floors.All(f => f.Id != r.FloorId)).ToList();
            if (unassigned.Count > 0) floors.Add(new FloorItem(0, "Chưa gán tầng", 999, null, unassigned.Select(Chip).ToList()));

            var hidden = rooms.Count(r => r.Status == RoomStatus.Hidden);
            var occupied = rooms.Count(r => r.Status == RoomStatus.Occupied);
            var tariffs = rm.TariffsOf(id);
            var cash = Data.CashEntries.Find(e => e.PropertyId == id);
            var current = BillingMonth.FromDate(Today);
            var finance = BillingMonth.Range(current.AddMonths(-5), current)
                .Select(m =>
                {
                    var periodInvoices = invoices.Where(i => i.Period == m).ToList();
                    return new PeriodFinanceRow(m, FinanceMetrics.Revenue(periodInvoices, m, m), FinanceMetrics.CollectedForPeriods(periodInvoices, rm.Ledger, m, m),
                        periodInvoices.Sum(rm.Ledger.Outstanding), FinanceMetrics.Expenses(cash, m.FirstDay, m.LastDay));
                })
                .OrderByDescending(r => r.Period).ToList();

            var tenants = rm.Occupancies.Find(o => o.Status == OccupancyStatus.Active && roomIds.Contains(o.RoomId))
                .Select(o =>
                {
                    var t = rm.Tenants[o.TenantId];
                    var contract = rm.ContractOf(o);
                    return new TenantChip(t.Id, t.FullName, t.Phone, rm.RoomCode(o.RoomId), o.CheckInDate, rm.OutstandingOfOccupancy(o.Id),
                        contract is null ? null : rm.DisplayStatusOf(contract));
                })
                .OrderBy(t => t.RoomCode).ToList();

            var tickets = Data.Tickets.Find(t => t.PropertyId == id).OrderByDescending(t => SlaRules.IsOpen(t.Status)).ThenByDescending(t => t.ReportedAt)
                .Select(rm.ToItem).ToList();
            var activities = Data.Audit.Find(a => a.PropertyId == id).OrderByDescending(a => a.At).Take(12).Select(AuditService.ToItem).ToList();

            var hasHistory = invoices.Count > 0 || rm.Occupancies.Find(o => roomIds.Contains(o.RoomId)).Any();
            var activeOccupancies = rm.Occupancies.Find(o => o.Status == OccupancyStatus.Active && roomIds.Contains(o.RoomId)).Count;

            return new PropertyDetail
            {
                Property = p,
                ManagerName = p.ManagerUserId is { } mid && rm.Users.TryGetValue(mid, out var m) ? m.FullName : null,
                Floors = floors,
                Tariffs = tariffs,
                CurrentTariff = tariffs.FirstOrDefault(t => t.State == TariffState.Active),
                Rooms = rooms.Count,
                Occupied = occupied,
                Available = rooms.Count(r => r.Status == RoomStatus.Available),
                Maintenance = rooms.Count(r => r.Status == RoomStatus.Maintenance),
                Hidden = hidden,
                OccupancyRate = rooms.Count - hidden == 0 ? 0 : (decimal)occupied / (rooms.Count - hidden),
                Outstanding = FinanceMetrics.Outstanding(invoices, rm.Ledger),
                DepositsHeld = FinanceMetrics.DepositsHeld(rm.Deposits.Find(d => roomIds.Contains(d.RoomId))),
                OpenTickets = tickets.Count(t => SlaRules.IsOpen(t.Status)),
                Tenants = tenants,
                Finance = finance,
                Tickets = tickets,
                Activities = activities,
                CanDelete = rooms.Count == 0 && !hasHistory,
                DeleteBlockReason = rooms.Count > 0 ? $"Cơ sở đang có {rooms.Count} phòng. Hãy chuyển sang Lưu trữ thay vì xóa." : hasHistory ? "Cơ sở đã có lịch sử thuê/hóa đơn." : null,
                CanArchive = activeOccupancies == 0,
                ArchiveBlockReason = activeOccupancies > 0 ? $"Còn {activeOccupancies} đợt thuê đang hiệu lực — cần làm thủ tục trả/chuyển phòng trước." : null
            };
        });
    }

    public async Task<OperationResult<int>> CreateAsync(PropertyInput input, TariffInput tariff, int floorCount, CancellationToken ct = default)
    {
        if (Require(Permission.ManageProperties) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct, 1.5);
        var errors = ValidateProperty(input, null);
        errors.Require(floorCount is >= 1 and <= 60, "FloorCount", "Số tầng phải từ 1 đến 60.");
        ValidateTariff(tariff, errors, allowPast: true);
        if (errors.HasErrors) return OperationResult<int>.Fail(errors.Errors);

        var id = Data.Write(() =>
        {
            var property = Data.Properties.Add(new Property
            {
                Code = input.Code.Trim().ToUpperInvariant(), Name = input.Name.Trim(), AddressLine = input.AddressLine.Trim(), Ward = input.Ward.Trim(),
                Province = input.Province, Description = input.Description?.Trim(), HotlinePhone = input.Hotline?.Trim(), ManagerUserId = input.ManagerUserId,
                OpenedOn = input.OpenedOn ?? Today, AccentHex = string.IsNullOrWhiteSpace(input.AccentHex) ? "#2563EB" : input.AccentHex,
                CreatedAt = Now, Status = PropertyStatus.Active
            });
            for (var level = 1; level <= floorCount; level++)
                Data.Floors.Add(new Floor { PropertyId = property.Id, Name = $"Tầng {level}", Level = level });
            Data.Tariffs.Add(ToTariff(property.Id, tariff));
            Audit("Tạo cơ sở", EntityKind.Property, property.Id, property.Name,
                $"{floorCount} tầng · điện {Money.Format(tariff.ElectricityPrice)}/kWh · nước {Money.Format(tariff.WaterPrice)}/m³", property.Id);
            return property.Id;
        }, EntityKind.Property, EntityKind.Floor);
        return OperationResult<int>.Ok(id, "Đã tạo cơ sở.");
    }

    public async Task<OperationResult> UpdateAsync(int id, PropertyInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageProperties) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 1.2);
        var property = Data.Properties.GetById(id);
        if (property is null || !InScope(id)) return OperationResult.Fail("Không tìm thấy cơ sở trong phạm vi được phân quyền.");
        var errors = ValidateProperty(input, id);
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);

        Data.Write(() =>
        {
            var before = $"{property.Name} · {property.FullAddress}";
            property.Name = input.Name.Trim();
            property.AddressLine = input.AddressLine.Trim();
            property.Ward = input.Ward.Trim();
            property.Province = input.Province;
            property.Description = input.Description?.Trim();
            property.HotlinePhone = input.Hotline?.Trim();
            property.ManagerUserId = input.ManagerUserId;
            property.OpenedOn = input.OpenedOn ?? property.OpenedOn;
            if (!string.IsNullOrWhiteSpace(input.AccentHex)) property.AccentHex = input.AccentHex;
            Audit("Cập nhật cơ sở", EntityKind.Property, id, property.Name, "Cập nhật thông tin cơ sở", id, before: before, after: $"{property.Name} · {property.FullAddress}");
        }, EntityKind.Property);
        return OperationResult.Ok("Đã lưu thay đổi.");
    }

    public async Task<OperationResult> ChangeStatusAsync(int id, PropertyStatus status, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.ManageProperties) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var property = Data.Properties.GetById(id);
        if (property is null || !InScope(id)) return OperationResult.Fail("Không tìm thấy cơ sở.");
        if (status != PropertyStatus.Active && string.IsNullOrWhiteSpace(reason)) return OperationResult.Fail("reason", "Vui lòng nhập lý do.");
        if (status == PropertyStatus.Archived)
        {
            var roomIds = Data.Rooms.Find(r => r.PropertyId == id).Select(r => r.Id).ToHashSet();
            var active = Data.Occupancies.CountWhere(o => o.Status == OccupancyStatus.Active && roomIds.Contains(o.RoomId));
            if (active > 0) return OperationResult.Fail($"Còn {active} đợt thuê đang hiệu lực — không thể lưu trữ cơ sở.");
        }
        Data.Write(() =>
        {
            var before = StatusMapper.Map(property.Status).Label;
            property.Status = status;
            Audit("Đổi trạng thái cơ sở", EntityKind.Property, id, property.Name, $"{before} → {StatusMapper.Map(status).Label}", id, reason, before, StatusMapper.Map(status).Label);
        }, EntityKind.Property);
        return OperationResult.Ok($"Cơ sở chuyển sang “{StatusMapper.Map(status).Label}”.");
    }

    public async Task<OperationResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        if (Require(Permission.ManageProperties) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var property = Data.Properties.GetById(id);
        if (property is null || !InScope(id)) return OperationResult.Fail("Không tìm thấy cơ sở.");
        var rooms = Data.Rooms.CountWhere(r => r.PropertyId == id);
        if (rooms > 0) return OperationResult.Fail($"Cơ sở đang có {rooms} phòng. Không xóa được — hãy dùng “Lưu trữ”.");
        if (Data.Invoices.Exists(i => i.PropertyId == id) || Data.Tickets.Exists(t => t.PropertyId == id) || Data.Assets.Exists(a => a.PropertyId == id))
            return OperationResult.Fail("Cơ sở đã có dữ liệu liên quan (hóa đơn/ticket/tài sản). Hãy dùng “Lưu trữ”.");
        Data.Write(() =>
        {
            foreach (var f in Data.Floors.Find(f => f.PropertyId == id)) Data.Floors.Remove(f.Id);
            foreach (var t in Data.Tariffs.Find(t => t.PropertyId == id)) Data.Tariffs.Remove(t.Id);
            Data.Properties.Remove(id);
            Audit("Xóa cơ sở", EntityKind.Property, id, property.Name, "Xóa cơ sở chưa có dữ liệu (tạo nhầm)");
        }, EntityKind.Property, EntityKind.Floor);
        return OperationResult.Ok("Đã xóa cơ sở.");
    }

    // ───────────── Tầng ─────────────

    public async Task<OperationResult<int>> AddFloorAsync(int propertyId, string name, int level, CancellationToken ct = default)
    {
        if (Require(Permission.ManageProperties) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct, 0.6);
        if (Data.Properties.GetById(propertyId) is not { } property || !InScope(propertyId)) return OperationResult<int>.Fail("Không tìm thấy cơ sở.");
        var errors = new ValidationBag()
            .Require(Validators.Text(name, "tên tầng", 60) is null, "Name", Validators.Text(name, "tên tầng", 60) ?? string.Empty)
            .Require(level is >= -5 and <= 99, "Level", "Thứ tự tầng phải từ -5 đến 99.")
            .Require(Data.Floors.CountWhere(f => f.PropertyId == propertyId && f.Level == level) == 0, "Level", $"Đã có tầng thứ tự {level}.");
        if (errors.HasErrors) return OperationResult<int>.Fail(errors.Errors);
        var id = Data.Write(() =>
        {
            var floor = Data.Floors.Add(new Floor { PropertyId = propertyId, Name = name.Trim(), Level = level });
            Audit("Thêm tầng", EntityKind.Floor, floor.Id, $"{property.Name} · {floor.Name}", $"Thứ tự {level}", propertyId);
            return floor.Id;
        }, EntityKind.Floor, EntityKind.Property);
        return OperationResult<int>.Ok(id, "Đã thêm tầng.");
    }

    public async Task<OperationResult> UpdateFloorAsync(int floorId, string name, int level, string? note, CancellationToken ct = default)
    {
        if (Require(Permission.ManageProperties) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.6);
        if (Data.Floors.GetById(floorId) is not { } floor || !InScope(floor.PropertyId)) return OperationResult.Fail("Không tìm thấy tầng.");
        var errors = new ValidationBag()
            .Require(Validators.Text(name, "tên tầng", 60) is null, "Name", Validators.Text(name, "tên tầng", 60) ?? string.Empty)
            .Require(Data.Floors.CountWhere(f => f.PropertyId == floor.PropertyId && f.Level == level && f.Id != floorId) == 0, "Level", $"Đã có tầng thứ tự {level}.");
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);
        Data.Write(() =>
        {
            floor.Name = name.Trim();
            floor.Level = level;
            floor.Note = note?.Trim();
            Audit("Sửa tầng", EntityKind.Floor, floor.Id, floor.Name, $"Thứ tự {level}", floor.PropertyId);
        }, EntityKind.Floor);
        return OperationResult.Ok("Đã cập nhật tầng.");
    }

    public async Task<OperationResult> DeleteFloorAsync(int floorId, CancellationToken ct = default)
    {
        if (Require(Permission.ManageProperties) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.6);
        if (Data.Floors.GetById(floorId) is not { } floor || !InScope(floor.PropertyId)) return OperationResult.Fail("Không tìm thấy tầng.");
        var rooms = Data.Rooms.CountWhere(r => r.FloorId == floorId);
        if (rooms > 0) return OperationResult.Fail($"{floor.Name} đang có {rooms} phòng — chuyển phòng sang tầng khác trước khi xóa.");
        Data.Write(() =>
        {
            Data.Floors.Remove(floorId);
            Audit("Xóa tầng", EntityKind.Floor, floorId, floor.Name, "Xóa tầng không có phòng", floor.PropertyId);
        }, EntityKind.Floor);
        return OperationResult.Ok("Đã xóa tầng.");
    }

    // ───────────── Bảng giá ─────────────

    public async Task<OperationResult<int>> AddTariffAsync(int propertyId, TariffInput tariff, CancellationToken ct = default)
    {
        if (Require(Permission.ManageProperties) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct);
        if (Data.Properties.GetById(propertyId) is not { } property || !InScope(propertyId)) return OperationResult<int>.Fail("Không tìm thấy cơ sở.");
        var errors = new ValidationBag();
        ValidateTariff(tariff, errors, allowPast: false);
        if (Data.Tariffs.Exists(t => t.PropertyId == propertyId && !t.IsCancelled && t.EffectiveFrom == tariff.EffectiveFrom))
            errors.Add("EffectiveFrom", "Đã có bảng giá áp dụng từ ngày này. Hủy bảng giá đó hoặc chọn ngày khác.");
        if (errors.HasErrors) return OperationResult<int>.Fail(errors.Errors);

        var id = Data.Write(() =>
        {
            var previous = TariffResolver.EffectiveTariff(Data.Tariffs.Find(t => t.PropertyId == propertyId), tariff.EffectiveFrom);
            var entity = Data.Tariffs.Add(ToTariff(propertyId, tariff));
            Audit(tariff.EffectiveFrom > Today ? "Lên lịch bảng giá" : "Áp dụng bảng giá mới", EntityKind.Property, propertyId, property.Name,
                $"Hiệu lực từ {DateFormats.Date(tariff.EffectiveFrom)} — chỉ áp dụng cho kỳ tính tiền từ ngày này, hóa đơn đã lập giữ nguyên",
                propertyId, tariff.Note,
                previous is null ? null : $"Điện {Money.Format(previous.Prices.ElectricityPrice)} · nước {Money.Format(previous.Prices.WaterPrice)} · DV {Money.Format(previous.Prices.ServiceFee)}",
                $"Điện {Money.Format(tariff.ElectricityPrice)} · nước {Money.Format(tariff.WaterPrice)} · DV {Money.Format(tariff.ServiceFee)}");
            return entity.Id;
        }, EntityKind.Property);
        return OperationResult<int>.Ok(id, tariff.EffectiveFrom > Today ? $"Đã lên lịch bảng giá từ {DateFormats.Date(tariff.EffectiveFrom)}." : "Bảng giá mới có hiệu lực từ hôm nay.");
    }

    public async Task<OperationResult> CancelTariffAsync(int tariffId, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.ManageProperties) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.6);
        if (Data.Tariffs.GetById(tariffId) is not { } tariff || !InScope(tariff.PropertyId)) return OperationResult.Fail("Không tìm thấy bảng giá.");
        if (tariff.IsCancelled) return OperationResult.Fail("Bảng giá đã được hủy trước đó.");
        if (tariff.EffectiveFrom <= Today) return OperationResult.Fail("Chỉ hủy được bảng giá chưa có hiệu lực. Muốn đổi giá, hãy thêm bảng giá mới.");
        if (string.IsNullOrWhiteSpace(reason)) return OperationResult.Fail("reason", "Vui lòng nhập lý do hủy.");
        Data.Write(() =>
        {
            tariff.IsCancelled = true;
            Audit("Hủy bảng giá đã lên lịch", EntityKind.Property, tariff.PropertyId, Data.Properties.GetById(tariff.PropertyId)?.Name ?? "",
                $"Bảng giá từ {DateFormats.Date(tariff.EffectiveFrom)}", tariff.PropertyId, reason);
        }, EntityKind.Property);
        return OperationResult.Ok("Đã hủy bảng giá đã lên lịch.");
    }

    public TariffItem? GetEffectiveTariff(int propertyId, DateOnly date) => Data.Read(() =>
    {
        var tariff = TariffResolver.EffectiveTariff(Data.Tariffs.Find(t => t.PropertyId == propertyId), date);
        return tariff is null ? null : Mapper().TariffsOf(propertyId).FirstOrDefault(t => t.Id == tariff.Id);
    });

    // ───────────── Kiểm tra dữ liệu ─────────────

    private ValidationBag ValidateProperty(PropertyInput input, int? currentId)
    {
        var errors = new ValidationBag();
        void Check(string field, string? message)
        {
            if (message is not null) errors.Add(field, message);
        }

        Check(nameof(PropertyInput.Name), Validators.Text(input.Name, "tên cơ sở", 160));
        Check(nameof(PropertyInput.AddressLine), Validators.Text(input.AddressLine, "số nhà, tên đường", 200));
        Check(nameof(PropertyInput.Ward), Validators.Text(input.Ward, "phường/xã", 120));
        Check(nameof(PropertyInput.Province), string.IsNullOrWhiteSpace(input.Province) ? "Vui lòng chọn tỉnh/thành phố." : null);
        Check(nameof(PropertyInput.Description), Validators.Text(input.Description, "mô tả", 4000, required: false));
        Check(nameof(PropertyInput.Hotline), Validators.Phone(input.Hotline, required: false));
        if (currentId is null)
        {
            var code = input.Code?.Trim().ToUpperInvariant() ?? string.Empty;
            Check(nameof(PropertyInput.Code), string.IsNullOrEmpty(code) ? "Vui lòng nhập mã cơ sở."
                : code.Length > 12 || !code.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') ? "Mã cơ sở gồm tối đa 12 chữ/số không dấu."
                : Data.Properties.Exists(p => p.Code == code) ? "Mã cơ sở đã tồn tại." : null);
        }
        return errors;
    }

    private void ValidateTariff(TariffInput t, ValidationBag errors, bool allowPast)
    {
        if (t.ElectricityPrice < 0) errors.Add("ElectricityPrice", "Giá điện không được âm.");
        if (t.WaterPrice < 0) errors.Add("WaterPrice", "Giá nước không được âm.");
        if (t.ServiceFee < 0 || t.InternetFee < 0 || t.GarbageFee < 0 || t.ManagementFee < 0) errors.Add("ServiceFee", "Các khoản phí không được âm.");
        if (t.InvoiceDay is < 1 or > 28) errors.Add("InvoiceDay", "Ngày lập hóa đơn phải từ 1 đến 28.");
        if (!allowPast && t.EffectiveFrom < Today)
            errors.Add("EffectiveFrom", "Không áp dụng hồi tố: ngày hiệu lực phải từ hôm nay trở đi để không làm sai hóa đơn đã lập.");
        for (var i = 0; i < t.ExtraFees.Count; i++)
        {
            var fee = t.ExtraFees[i];
            if (string.IsNullOrWhiteSpace(fee.Name)) errors.Add("ExtraFees", $"Phí khác dòng {i + 1}: chưa nhập tên.");
            else if (fee.Amount <= 0) errors.Add("ExtraFees", $"Phí “{fee.Name}”: số tiền phải lớn hơn 0.");
        }
        if (t.ExtraFees.GroupBy(f => TextSearch.Normalize(f.Name)).Any(g => g.Count() > 1)) errors.Add("ExtraFees", "Tên phí khác bị trùng.");
    }

    private PropertyTariff ToTariff(int propertyId, TariffInput t) => new()
    {
        PropertyId = propertyId, EffectiveFrom = t.EffectiveFrom, InvoiceDay = t.InvoiceDay, Note = t.Note?.Trim(), CreatedAt = Now, CreatedBy = User.ActorName,
        Prices = new TariffSet
        {
            ElectricityPrice = t.ElectricityPrice, WaterPrice = t.WaterPrice, ServiceFee = t.ServiceFee, InternetFee = t.InternetFee,
            GarbageFee = t.GarbageFee, ManagementFee = t.ManagementFee, ExtraFees = t.ExtraFees.Select(f => f.Clone()).ToList()
        }
    };
}
