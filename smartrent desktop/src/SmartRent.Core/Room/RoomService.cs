using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Quản lý phòng. Quy tắc:
/// • Mã phòng duy nhất trong cơ sở; diện tích &gt; 0.
/// • Trạng thái “Đang thuê” chỉ do quy trình Nhận/Chuyển phòng đặt — form không gán được (không có phòng đang thuê mà không có người).
/// • Không đổi cơ sở khi sửa phòng (lỗi website: đổi cơ sở không được lưu) — khóa trường này.
/// • Đổi giá niêm yết ghi lịch sử giá; không ảnh hưởng hợp đồng/hóa đơn đã có.
/// • Không xóa phòng có lịch sử — dùng Tạm ẩn.
/// </summary>
public sealed class RoomService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), IRoomService
{
    public async Task<PagedResult<RoomListItem>> GetListAsync(RoomQuery q, CancellationToken ct = default)
    {
        if (Data is IPageRepository sql)
        {
            var mapper = Mapper();
            return await QueryPage<RoomListItem>(sql, q, ids =>
                BuildItems(mapper, q.PropertyId, ids).Select(r => (r.Id, r)), ct);
        }
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Mapper();
            var items = BuildItems(rm, q.PropertyId)
                .Where(r => q.FloorId is null || r.FloorId == q.FloorId)
                .Where(r => q.Type is null || r.Type == q.Type)
                .Where(r => q.Status is null || r.Status == q.Status)
                .Where(r => !q.ReservedOnly || r.HasReservation)
                .Where(r => !q.ExcludeReserved || !r.HasReservation)
                .Where(r => TextSearch.Matches(q.Search, r.Code, r.Name, r.PropertyName, r.TenantName, r.TenantPhone, r.TypeLabel));
            items = (q.SortBy, q.Descending) switch
            {
                ("Rent", false) => items.OrderBy(r => r.MonthlyRent),
                ("Rent", true) => items.OrderByDescending(r => r.MonthlyRent),
                ("Area", false) => items.OrderBy(r => r.Area),
                ("Area", true) => items.OrderByDescending(r => r.Area),
                ("Status", false) => items.OrderBy(r => r.Status).ThenBy(r => r.Code),
                ("Status", true) => items.OrderByDescending(r => r.Status).ThenBy(r => r.Code),
                ("Outstanding", false) => items.OrderBy(r => r.Outstanding),
                ("Outstanding", true) => items.OrderByDescending(r => r.Outstanding),
                ("Tenant", false) => items.OrderBy(r => r.TenantName ?? "￿"),
                ("Tenant", true) => items.OrderByDescending(r => r.TenantName ?? string.Empty),
                ("Code", true) => items.OrderByDescending(r => r.PropertyName).ThenByDescending(r => r.Code),
                _ => items.OrderBy(r => r.PropertyName).ThenBy(r => r.FloorLevel).ThenBy(r => r.Code)
            };
            return Page(items, q.PageIndex, q.PageSize);
        });
    }

    public async Task<RoomStatusCounts> GetStatusCountsAsync(int? propertyId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.3);
        return Data.Read(() => Counts(BuildItems(Mapper(), propertyId).ToList()));
    }

    public async Task<RoomMapData?> GetMapAsync(int propertyId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Mapper();
            if (!rm.Properties.TryGetValue(propertyId, out var property) || !InScope(propertyId)) return null;
            var items = BuildItems(rm, propertyId).ToList();
            var floors = Data.Floors.Find(f => f.PropertyId == propertyId).OrderByDescending(f => f.Level)
                .Select(f => new RoomMapFloor(f.Id, f.Name, f.Level, items.Where(r => r.FloorId == f.Id).OrderBy(r => r.Code).ToList()))
                .ToList();
            var loose = items.Where(r => r.FloorId is null || floors.All(f => f.FloorId != r.FloorId)).ToList();
            if (loose.Count > 0) floors.Add(new RoomMapFloor(null, "Chưa gán tầng", -99, loose));
            return new RoomMapData(propertyId, property.Name, floors, Counts(items));
        });
    }

    private static RoomStatusCounts Counts(IReadOnlyCollection<RoomListItem> items) =>
        new(items.Count, items.Count(r => r.Status == RoomStatus.Available), items.Count(r => r.Status == RoomStatus.Occupied),
            items.Count(r => r.Status == RoomStatus.Maintenance), items.Count(r => r.Status == RoomStatus.Hidden), items.Count(r => r.HasReservation))
        { Free = items.Count(r => r.Status == RoomStatus.Available && !r.HasReservation) };

    private IEnumerable<RoomListItem> BuildItems(DtoMapper rm, int? propertyId, int[]? ids = null)
    {
        var scope = ScopedPropertyIds(propertyId);
        var reservations = Data.Reservations.Find(r => r.Status == ReservationStatus.Active && (ids == null || ids.Contains(r.RoomId))).GroupBy(r => r.RoomId).ToDictionary(g => g.Key, g => g.First());
        foreach (var room in rm.Rooms.Find(r => scope.Contains(r.PropertyId) && (ids == null || ids.Contains(r.Id))))
        {
            var property = rm.Properties[room.PropertyId];
            if (property.Status == PropertyStatus.Archived && propertyId is null) continue;
            var floor = room.FloorId is { } fid && rm.Floors.TryGetValue(fid, out var f) ? f : null;
            var occ = rm.ActiveOccupancyOfRoom(room.Id);
            var contract = occ is null ? null : rm.ContractOf(occ);
            var contractStatus = contract is null ? (ContractDisplayStatus?)null : rm.DisplayStatusOf(contract);
            reservations.TryGetValue(room.Id, out var reservation);
            var balance = rm.BalanceOf(roomId: room.Id);
            var tenant = occ is null ? null : rm.Tenants[occ.TenantId];
            yield return new RoomListItem(
                room.Id, room.Code, room.DisplayName, property.Id, property.Name, floor?.Id, floor?.Name, floor?.Level ?? 0,
                room.Area, room.Type, room.MonthlyRent, room.Deposit, room.Capacity,
                occ?.TenantId, tenant?.FullName, occ?.OccupantCountOn(Today) ?? 0,
                room.Status, room.StatusNote, balance.Outstanding,
                reservation is not null, reservation is null ? null : $"Giữ chỗ: {reservation.ContactName} đến {DateFormats.Date(reservation.HoldUntil)}",
                room.Images.FirstOrDefault(i => i.IsCover)?.Source ?? room.Images.FirstOrDefault()?.Source,
                occ is not null && contract is null,
                contractStatus is ContractDisplayStatus.ExpiringSoon or ContractDisplayStatus.Expired,
                balance.Overdue > 0, room.InheritTariff, occ?.Id, tenant?.Phone, reservation?.Id);
        }
    }

    public async Task<RoomDetail?> GetDetailAsync(int id, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Mapper();
            if (!rm.Rooms.TryGetValue(id, out var room) || !InScope(room.PropertyId)) return null;
            var property = rm.Properties[room.PropertyId];
            var occupancy = rm.ActiveOccupancyOfRoom(id);
            var currentContract = occupancy is null ? null : rm.ContractOf(occupancy);
            var meters = Data.Meters.Find(m => m.RoomId == id);
            var readings = Data.Readings.Find(r => r.RoomId == id);
            var anomaly = Data.Settings.Billing;

            var readingRows = readings.OrderByDescending(r => r.Period).ThenBy(r => r.Kind).Select(r =>
            {
                var history = readings.Where(x => x.Kind == r.Kind && x.Period < r.Period).OrderBy(x => x.Period).Select(x => x.Consumption).ToList();
                var isAnomaly = ConsumptionRules.IsAnomaly(r.Consumption, history, anomaly.AnomalyFactor,
                    r.Kind == MeterKind.Electricity ? anomaly.AnomalyMinElectricity : anomaly.AnomalyMinWater);
                return new ReadingRow(r.Id, r.MeterId, r.Period, r.Kind, r.PreviousValue, r.CurrentValue, r.Consumption, r.Status, r.ReadingDate, r.Note, isAnomaly, r.RecordedBy);
            }).ToList();

            var meterInfos = meters.OrderBy(m => m.Kind).ThenByDescending(m => m.Status == MeterStatus.Active).Select(m =>
            {
                var last = readings.Where(r => r.MeterId == m.Id).OrderBy(r => r.Period).LastOrDefault();
                return new MeterInfo(m.Id, m.Kind, m.SerialNumber, m.InstalledOn, m.Status, m.InitialReading, last?.CurrentValue, last?.Period, m.RemovedOn, m.FinalReading, m.ReplaceReason);
            }).ToList();

            var history = rm.Occupancies.Find(o => o.RoomId == id).OrderByDescending(o => o.CheckInDate).Select(rm.ToHistory).ToList();
            var hasHistory = history.Count > 0 || rm.Invoices.Find(i => i.RoomId == id).Any() || readings.Count > 0;
            var assets = Data.Assets.Find(a => a.RoomId == id).Select(rm.ToRow).OrderBy(a => a.Name).ToList();

            return new RoomDetail
            {
                Room = room,
                Property = property,
                Floor = room.FloorId is { } fid && rm.Floors.TryGetValue(fid, out var floor) ? floor : null,
                Prices = rm.PricesForRoom(room, Today),
                PropertyTariff = rm.TariffsOf(room.PropertyId).FirstOrDefault(t => t.State == TariffState.Active),
                CurrentOccupancy = occupancy is null ? null : rm.ToInfo(occupancy),
                CurrentContract = currentContract is null ? null : rm.ToSummary(currentContract),
                Occupancies = history,
                Contracts = rm.Contracts.Find(c => c.RoomId == id).OrderByDescending(c => c.StartDate).Select(rm.ToSummary).ToList(),
                Meters = meterInfos,
                Readings = readingRows,
                Invoices = rm.Invoices.Find(i => i.RoomId == id).OrderByDescending(i => i.Period).ThenByDescending(i => i.CreatedAt).Select(rm.ToRow).ToList(),
                Assets = assets,
                Tickets = Data.Tickets.Find(t => t.RoomId == id).OrderByDescending(t => t.ReportedAt).Select(rm.ToItem).ToList(),
                Reservation = Data.Reservations.Find(r => r.RoomId == id && r.Status == ReservationStatus.Active).FirstOrDefault(),
                Outstanding = rm.OutstandingOfRoom(id),
                CanDelete = !hasHistory && assets.Count == 0,
                DeleteBlockReason = hasHistory ? "Phòng đã có lịch sử thuê, chỉ số hoặc hóa đơn — hãy chuyển sang “Tạm ẩn” thay vì xóa."
                    : assets.Count > 0 ? $"Phòng còn {assets.Count} tài sản — điều chuyển tài sản trước khi xóa." : null
            };
        });
    }

    public async Task<OperationResult<int>> CreateAsync(RoomInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageRooms) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct, 1.5);
        var errors = Validate(input, null);
        if (errors.HasErrors) return OperationResult<int>.Fail(errors.Errors);
        var code = string.IsNullOrWhiteSpace(input.Code) ? SuggestCode(input.PropertyId, input.FloorId) : input.Code.Trim().ToUpperInvariant();

        var id = Data.Write(() =>
        {
            var room = Data.Rooms.Add(new Room
            {
                PropertyId = input.PropertyId, FloorId = input.FloorId, Code = code, Name = string.IsNullOrWhiteSpace(input.Name) ? $"Phòng {code}" : input.Name.Trim(),
                Type = input.Type, Area = input.Area, Capacity = input.Capacity, Position = input.Position?.Trim(),
                MonthlyRent = input.MonthlyRent, Deposit = input.Deposit, InheritTariff = input.InheritTariff,
                CustomTariff = input.InheritTariff ? null : input.CustomTariff?.Clone(),
                Amenities = [.. input.Amenities], CustomAmenities = input.CustomAmenities.Select(a => new CustomAmenity { Name = a.Name.Trim(), Group = a.Group }).ToList(),
                InfoNotes = input.InfoNotes.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim()).ToList(),
                Description = input.Description?.Trim(), Note = input.Note?.Trim(), Images = NormalizeImages(input.Images),
                Status = input.Status, StatusNote = input.Status == RoomStatus.Available ? null : input.StatusNote?.Trim(), CreatedAt = Now
            });
            Data.Meters.Add(new UtilityMeter { RoomId = room.Id, Kind = MeterKind.Electricity, SerialNumber = $"DT-{code}", InstalledOn = Today, InitialReading = input.InitialElectricity });
            Data.Meters.Add(new UtilityMeter { RoomId = room.Id, Kind = MeterKind.Water, SerialNumber = $"NC-{code}", InstalledOn = Today, InitialReading = input.InitialWater });
            Audit("Tạo phòng", EntityKind.Room, room.Id, $"Phòng {room.Code}",
                $"{Labels.Of(room.Type)} {room.Area:0.#} m² · {Money.Format(room.MonthlyRent)}/tháng · {(room.InheritTariff ? "kế thừa giá cơ sở" : "giá riêng")}", room.PropertyId);
            return room.Id;
        }, EntityKind.Room, EntityKind.Meter, EntityKind.Property);
        return OperationResult<int>.Ok(id, $"Đã tạo phòng {code}.");
    }

    public async Task<OperationResult> UpdateAsync(int id, RoomInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageRooms) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 1.2);
        var room = Data.Rooms.GetById(id);
        if (room is null || !InScope(room.PropertyId)) return OperationResult.Fail("Không tìm thấy phòng.");
        if (input.PropertyId != room.PropertyId)
            return OperationResult.Fail("PropertyId", "Không thể đổi cơ sở của phòng khi sửa. Chuyển cơ sở là nghiệp vụ riêng (chưa hỗ trợ).");
        var errors = Validate(input, room);
        var priceChanged = input.MonthlyRent != room.MonthlyRent || input.Deposit != room.Deposit;
        if (priceChanged && string.IsNullOrWhiteSpace(input.PriceChangeReason))
            errors.Add(nameof(RoomInput.PriceChangeReason), "Giá thuê/tiền cọc thay đổi — vui lòng ghi lý do (lưu vào lịch sử giá).");
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);

        Data.Write(() =>
        {
            if (priceChanged)
            {
                room.PriceHistory.Add(new RoomPriceChange
                {
                    EffectiveFrom = Today, OldRent = room.MonthlyRent, NewRent = input.MonthlyRent, OldDeposit = room.Deposit, NewDeposit = input.Deposit,
                    Reason = input.PriceChangeReason!.Trim(), ChangedAt = Now, ChangedBy = User.ActorName
                });
                Audit("Đổi giá niêm yết phòng", EntityKind.Room, id, $"Phòng {room.Code}", "Áp dụng cho hợp đồng mới; hợp đồng đang hiệu lực giữ giá đã ký",
                    room.PropertyId, input.PriceChangeReason, Money.Format(room.MonthlyRent), Money.Format(input.MonthlyRent));
            }
            var oldCode = room.Code;
            room.FloorId = input.FloorId;
            room.Code = string.IsNullOrWhiteSpace(input.Code) ? room.Code : input.Code.Trim().ToUpperInvariant();
            room.Name = string.IsNullOrWhiteSpace(input.Name) ? $"Phòng {room.Code}" : input.Name.Trim();
            room.Type = input.Type;
            room.Area = input.Area;
            room.Capacity = input.Capacity;
            room.Position = input.Position?.Trim();
            room.MonthlyRent = input.MonthlyRent;
            room.Deposit = input.Deposit;
            room.InheritTariff = input.InheritTariff;
            room.CustomTariff = input.InheritTariff ? null : input.CustomTariff?.Clone();
            room.Amenities = [.. input.Amenities];
            room.CustomAmenities = input.CustomAmenities.Select(a => new CustomAmenity { Name = a.Name.Trim(), Group = a.Group }).ToList();
            room.InfoNotes = input.InfoNotes.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n.Trim()).ToList();
            room.Description = input.Description?.Trim();
            room.Note = input.Note?.Trim();
            room.Images = NormalizeImages(input.Images);
            if (room.Status != RoomStatus.Occupied)
            {
                room.Status = input.Status;
                room.StatusNote = input.Status == RoomStatus.Available ? null : input.StatusNote?.Trim();
            }
            Audit("Cập nhật phòng", EntityKind.Room, id, $"Phòng {room.Code}", oldCode == room.Code ? "Cập nhật thông tin phòng" : $"Đổi mã {oldCode} → {room.Code}", room.PropertyId);
        }, EntityKind.Room);
        return OperationResult.Ok("Đã lưu thay đổi phòng.");
    }

    public async Task<OperationResult> ChangeStatusAsync(int id, RoomStatus status, string? note, CancellationToken ct = default)
    {
        if (Require(Permission.ManageRooms) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.6);
        var room = Data.Rooms.GetById(id);
        if (room is null || !InScope(room.PropertyId)) return OperationResult.Fail("Không tìm thấy phòng.");
        if (status == RoomStatus.Occupied) return OperationResult.Fail("Trạng thái “Đang thuê” chỉ được đặt qua quy trình Nhận phòng.");
        if (room.Status == RoomStatus.Occupied || Data.Occupancies.Exists(o => o.RoomId == id && o.Status == OccupancyStatus.Active))
            return OperationResult.Fail("Phòng đang có khách — cần làm thủ tục Trả phòng/Chuyển phòng trước khi đổi trạng thái.");
        if (status != RoomStatus.Available && string.IsNullOrWhiteSpace(note)) return OperationResult.Fail("note", "Vui lòng ghi lý do bảo trì/tạm ẩn.");
        if (status != RoomStatus.Available && Data.Reservations.Exists(r => r.RoomId == id && r.Status == ReservationStatus.Active))
            return OperationResult.Fail("Phòng đang có giữ chỗ — hủy giữ chỗ trước khi chuyển sang bảo trì/tạm ẩn.");
        Data.Write(() =>
        {
            var before = StatusMapper.Map(room.Status).Label;
            room.Status = status;
            room.StatusNote = status == RoomStatus.Available ? null : note?.Trim();
            Audit("Đổi trạng thái phòng", EntityKind.Room, id, $"Phòng {room.Code}", $"{before} → {StatusMapper.Map(status).Label}", room.PropertyId, note, before, StatusMapper.Map(status).Label);
        }, EntityKind.Room);
        return OperationResult.Ok($"Phòng {room.Code}: {StatusMapper.Map(status).Label}.");
    }

    public async Task<OperationResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        if (Require(Permission.ManageRooms) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.8);
        var room = Data.Rooms.GetById(id);
        if (room is null || !InScope(room.PropertyId)) return OperationResult.Fail("Không tìm thấy phòng.");
        if (Data.Occupancies.Exists(o => o.RoomId == id) || Data.Invoices.Exists(i => i.RoomId == id) || Data.Readings.Exists(r => r.RoomId == id))
            return OperationResult.Fail("Phòng đã có lịch sử thuê/chỉ số/hóa đơn — không xóa được. Hãy chuyển sang “Tạm ẩn”.");
        if (Data.Assets.Exists(a => a.RoomId == id)) return OperationResult.Fail("Phòng còn tài sản — điều chuyển tài sản trước khi xóa.");
        Data.Write(() =>
        {
            foreach (var m in Data.Meters.Find(m => m.RoomId == id)) Data.Meters.Remove(m.Id);
            foreach (var r in Data.Reservations.Find(r => r.RoomId == id)) Data.Reservations.Remove(r.Id);
            foreach (var p in Data.RoomPhotos.Find(p => p.RoomId == id)) Data.RoomPhotos.Remove(p.Id);
            Data.Rooms.Remove(id);
            Audit("Xóa phòng", EntityKind.Room, id, $"Phòng {room.Code}", "Xóa phòng chưa phát sinh dữ liệu", room.PropertyId);
        }, EntityKind.Room, EntityKind.Meter, EntityKind.Property);
        return OperationResult.Ok($"Đã xóa phòng {room.Code}.");
    }

    public async Task<OperationResult<int>> CreateReservationAsync(int roomId, ReservationInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageRooms) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct);
        var room = Data.Rooms.GetById(roomId);
        if (room is null || !InScope(room.PropertyId)) return OperationResult<int>.Fail("Không tìm thấy phòng.");
        var errors = new ValidationBag();
        if (room.Status != RoomStatus.Available) errors.Add(null, "Chỉ giữ chỗ được phòng đang Còn trống.");
        if (Data.Reservations.Exists(r => r.RoomId == roomId && r.Status == ReservationStatus.Active)) errors.Add(null, "Phòng đã có giữ chỗ đang hiệu lực.");
        if (Validators.Text(input.ContactName, "tên người giữ chỗ", 120) is { } nameError) errors.Add(nameof(input.ContactName), nameError);
        if (Validators.Phone(input.Phone) is { } phoneError) errors.Add(nameof(input.Phone), phoneError);
        if (input.HoldUntil < Today) errors.Add(nameof(input.HoldUntil), "Hạn giữ chỗ phải từ hôm nay trở đi.");
        if (input.ExpectedMoveIn < Today) errors.Add(nameof(input.ExpectedMoveIn), "Ngày dự kiến vào ở phải từ hôm nay trở đi.");
        if (input.HoldAmount < 0) errors.Add(nameof(input.HoldAmount), "Tiền giữ chỗ không được âm.");
        if (errors.HasErrors) return OperationResult<int>.Fail(errors.Errors);
        var id = Data.Write(() =>
        {
            var reservation = Data.Reservations.Add(new Reservation
            {
                RoomId = roomId, ContactName = input.ContactName.Trim(), Phone = input.Phone.Trim(), ExpectedMoveIn = input.ExpectedMoveIn,
                HoldUntil = input.HoldUntil, HoldAmount = input.HoldAmount, Note = input.Note?.Trim(), CreatedAt = Now
            });
            Audit("Tạo giữ chỗ", EntityKind.Room, roomId, $"Phòng {room.Code}", $"Giữ chỗ cho {reservation.ContactName}, {Money.Format(input.HoldAmount)} (không phải doanh thu)", room.PropertyId);
            return reservation.Id;
        }, EntityKind.Room);
        return OperationResult<int>.Ok(id, $"Đã giữ chỗ phòng {room.Code} đến {DateFormats.Date(input.HoldUntil)}.");
    }

    public async Task<OperationResult> CancelReservationAsync(int reservationId, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.ManageRooms) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.6);
        var reservation = Data.Reservations.GetById(reservationId);
        if (reservation is null) return OperationResult.Fail("Không tìm thấy giữ chỗ.");
        var room = Data.Rooms.GetById(reservation.RoomId);
        if (room is null || !InScope(room.PropertyId)) return OperationResult.Fail("Không tìm thấy phòng.");
        if (string.IsNullOrWhiteSpace(reason)) return OperationResult.Fail("reason", "Vui lòng nhập lý do hủy giữ chỗ.");
        Data.Write(() =>
        {
            reservation.Status = ReservationStatus.Cancelled;
            reservation.Note = string.IsNullOrWhiteSpace(reservation.Note) ? $"Hủy: {reason}" : $"{reservation.Note} · Hủy: {reason}";
            Audit("Hủy giữ chỗ", EntityKind.Room, room.Id, $"Phòng {room.Code}", $"Hủy giữ chỗ của {reservation.ContactName}", room.PropertyId, reason);
        }, EntityKind.Room);
        return OperationResult.Ok("Đã hủy giữ chỗ. Xử lý hoàn tiền giữ chỗ (nếu có) ngoài hệ thống demo.");
    }

    public string SuggestCode(int propertyId, int? floorId) => Data.Read(() =>
    {
        var property = Data.Properties.GetById(propertyId);
        var prefix = property?.Code.FirstOrDefault(char.IsLetter) is { } c ? char.ToUpperInvariant(c).ToString() : "P";
        var level = floorId is { } fid ? Data.Floors.GetById(fid)?.Level ?? 1 : 1;
        var existing = Data.Rooms.Find(r => r.PropertyId == propertyId).Select(r => r.Code).ToHashSet();
        for (var n = 1; n < 100; n++)
        {
            var code = $"{prefix}{Math.Max(level, 0)}{n:00}";
            if (!existing.Contains(code)) return code;
        }
        return $"{prefix}{Guid.NewGuid().ToString("N")[..4].ToUpperInvariant()}";
    });

    public IReadOnlyList<LookupItem> GetFloors(int propertyId) =>
        Data.Floors.Find(f => f.PropertyId == propertyId).OrderBy(f => f.Level).Select(f => new LookupItem(f.Id, f.Name, $"Thứ tự {f.Level}")).ToList();

    private ValidationBag Validate(RoomInput input, Room? existing)
    {
        var errors = new ValidationBag();
        var property = Data.Properties.GetById(input.PropertyId);
        if (property is null || !InScope(input.PropertyId)) errors.Add(nameof(RoomInput.PropertyId), "Vui lòng chọn cơ sở trong phạm vi được phân quyền.");
        else if (existing is null && property.Status == PropertyStatus.Archived) errors.Add(nameof(RoomInput.PropertyId), "Cơ sở đã lưu trữ — không thể thêm phòng.");
        if (input.FloorId is { } floorId)
        {
            var floor = Data.Floors.GetById(floorId);
            if (floor is null) errors.Add(nameof(RoomInput.FloorId), "Tầng không tồn tại.");
            else if (floor.PropertyId != input.PropertyId) errors.Add(nameof(RoomInput.FloorId), "Tầng không thuộc cơ sở đã chọn.");
        }

        var code = input.Code?.Trim().ToUpperInvariant();
        if (!string.IsNullOrEmpty(code))
        {
            if (code.Length > 32 || !code.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '.'))
                errors.Add(nameof(RoomInput.Code), "Mã phòng tối đa 32 ký tự, gồm chữ/số không dấu, “-” hoặc “.”.");
            else if (Data.Rooms.Exists(r => r.PropertyId == input.PropertyId && r.Code == code && r.Id != (existing == null ? (int?)null : existing.Id)))
                errors.Add(nameof(RoomInput.Code), $"Mã {code} đã tồn tại trong cơ sở này.");
        }
        else if (existing is not null) errors.Add(nameof(RoomInput.Code), "Vui lòng nhập mã phòng.");

        if (Validators.Text(input.Name, "tên phòng", 200, required: false) is { } nameError) errors.Add(nameof(RoomInput.Name), nameError);
        if (input.Area <= 0 || input.Area > 1000) errors.Add(nameof(RoomInput.Area), "Diện tích phải lớn hơn 0 và không quá 1.000 m².");
        if (input.Capacity is < 1 or > 20) errors.Add(nameof(RoomInput.Capacity), "Sức chứa phải từ 1 đến 20 người.");
        if (input.MonthlyRent < 0) errors.Add(nameof(RoomInput.MonthlyRent), "Giá thuê không được âm.");
        if (input.Deposit < 0) errors.Add(nameof(RoomInput.Deposit), "Tiền cọc không được âm.");
        if (input.Status == RoomStatus.Occupied && existing?.Status != RoomStatus.Occupied)
            errors.Add(nameof(RoomInput.Status), "Trạng thái “Đang thuê” chỉ được đặt qua quy trình Nhận phòng.");
        if (input.Status is RoomStatus.Maintenance or RoomStatus.Hidden && existing?.Status != RoomStatus.Occupied && string.IsNullOrWhiteSpace(input.StatusNote))
            errors.Add(nameof(RoomInput.StatusNote), "Vui lòng ghi lý do bảo trì/tạm ẩn.");
        if (!input.InheritTariff)
        {
            var t = input.CustomTariff;
            if (t is null) errors.Add("CustomTariff", "Vui lòng nhập đơn giá riêng hoặc bật kế thừa giá cơ sở.");
            else
            {
                if (t.ElectricityPrice < 0 || t.WaterPrice < 0) errors.Add("CustomElectricity", "Đơn giá điện/nước không được âm.");
                if (t.ServiceFee < 0 || t.InternetFee < 0 || t.GarbageFee < 0 || t.ManagementFee < 0) errors.Add("CustomService", "Các khoản phí không được âm.");
                foreach (var fee in t.ExtraFees)
                {
                    if (string.IsNullOrWhiteSpace(fee.Name)) errors.Add("CustomFees", "Phí riêng: có dòng chưa nhập tên.");
                    else if (fee.Amount <= 0) errors.Add("CustomFees", $"Phí riêng “{fee.Name}”: số tiền phải lớn hơn 0.");
                }
            }
        }
        if (input.Images.Count > 12) errors.Add("Images", "Tối đa 12 ảnh mỗi phòng.");
        if (input.InfoNotes.Any(n => n.Length > 100)) errors.Add("InfoNotes", "Mỗi dòng thông tin bổ sung tối đa 100 ký tự.");
        if (input.CustomAmenities.Any(a => string.IsNullOrWhiteSpace(a.Name))) errors.Add("CustomAmenities", "Tiện ích tự thêm: có dòng chưa nhập tên.");
        if (!Validators.IsWhole(input.InitialElectricity) || !Validators.IsWhole(input.InitialWater)) errors.Add("InitialElectricity", "Chỉ số ban đầu phải là số nguyên.");
        if (input.InitialElectricity < 0 || input.InitialWater < 0) errors.Add("InitialElectricity", "Chỉ số ban đầu không được âm.");
        return errors;
    }

    private static List<RoomImage> NormalizeImages(IReadOnlyList<RoomImage> images)
    {
        var list = images.Select(i => new RoomImage { Id = i.Id, Source = i.Source, Caption = i.Caption, IsCover = i.IsCover }).ToList();
        if (list.Count > 0 && list.Count(i => i.IsCover) != 1)
        {
            foreach (var i in list) i.IsCover = false;
            list[0].IsCover = true;
        }
        return list;
    }
}
