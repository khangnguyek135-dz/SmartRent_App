using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Chỉ số điện nước theo kỳ: mỗi công tơ tối đa một chỉ số/kỳ; chỉ số đầu = chỉ số gần nhất (kỳ trước, bàn giao, lắp đặt);
/// sửa chỉ số đã xác nhận phải có lý do và lưu lịch sử; chỉ số đã nằm trong hóa đơn phát hành hoặc kỳ đã chốt thì khóa.
/// </summary>
public sealed class UtilityService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), IUtilityService
{
    public async Task<IReadOnlyList<UtilityRow>> GetPeriodAsync(BillingMonth period, int? propertyId, string? search, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        IReadOnlyList<Room>? matches = Data is ISelectionQueries sql ? await sql.MeterRoomsAsync(ScopedPropertyIds(propertyId).ToArray(), search, period, period.LastDay < Today ? period.LastDay : Today, ct) : null;
        return Data.Read(() =>
        {
            var rm = Mapper();
            return BuildRows(rm, period, propertyId, matches)
                .Where(r => TextSearch.Matches(search, r.RoomCode, r.PropertyName, r.TenantName))
                .OrderBy(r => r.PropertyName).ThenBy(r => r.RoomCode)
                .ToList();
        });
    }

    public async Task<UtilityPeriodSummary> GetSummaryAsync(BillingMonth period, int? propertyId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.3);
        return Data.Read(() =>
        {
            var rm = Mapper();
            var rows = BuildRows(rm, period, propertyId).ToList();
            var locks = ScopedPropertyIds(propertyId, includeArchived: false).Select(pid =>
            {
                var bp = Data.BillingPeriods.Find(b => b.PropertyId == pid && b.Period == period).FirstOrDefault();
                return new PeriodLockInfo(pid, rm.PropertyName(pid), bp?.Status == BillingPeriodStatus.Locked, bp?.LockedAt, bp?.LockedBy);
            }).OrderBy(l => l.PropertyName).ToList();
            return new UtilityPeriodSummary(period, rows.Count, rows.Count(r => r.Status == "missing"), rows.Count(r => r.Status == "entered"),
                rows.Count(r => r.Status == "confirmed"), rows.Count(r => r.Status == "invoiced"),
                rows.Count(r => r.Electricity?.IsAnomaly == true || r.Water?.IsAnomaly == true), locks);
        });
    }

    /// <summary>Phòng cần chỉ số trong kỳ: có lưu trú phủ ngày trong kỳ (tới hôm nay) hoặc đã có chỉ số của kỳ.</summary>
    private IEnumerable<UtilityRow> BuildRows(DtoMapper rm, BillingMonth period, int? propertyId, IReadOnlyList<Room>? matches = null)
    {
        var scope = ScopedPropertyIds(propertyId);
        var end = period.LastDay < Today ? period.LastDay : Today;
        var roomIds = matches?.Select(r => r.Id).ToArray();
        var readings = Data.Readings.Find(r => r.Period == period && (roomIds == null || roomIds.Contains(r.RoomId)));
        foreach (var room in matches ?? rm.Rooms.Find(r => scope.Contains(r.PropertyId)))
        {
            var stay = rm.Occupancies.Find(o => o.RoomId == room.Id && o.CheckInDate <= end && (o.CheckOutDate == null || o.CheckOutDate >= period.FirstDay))
                .OrderByDescending(o => o.IsActive).ThenByDescending(o => o.CheckInDate).FirstOrDefault();
            var roomReadings = readings.Where(r => r.RoomId == room.Id).ToList();
            if (stay is null && roomReadings.Count == 0) continue;

            var locked = UtilityRules.IsLocked(Data, room.PropertyId, period);
            var invoiced = stay is not null && rm.Invoices.Find(i => i.OccupancyId == stay.Id && i.Period == period && i.Status != InvoiceStatus.Cancelled && !i.IsSettlement).Any();
            var lockReason = locked ? "Kỳ đã chốt" : invoiced ? "Đã phát hành hóa đơn kỳ này" : null;
            var elec = Cell(rm, room.Id, MeterKind.Electricity, period, roomReadings, lockReason);
            var water = Cell(rm, room.Id, MeterKind.Water, period, roomReadings, lockReason);
            var status = invoiced ? "invoiced"
                : elec?.ReadingId is null && water?.ReadingId is null ? "missing"
                : (elec?.Status ?? ReadingStatus.Confirmed) == ReadingStatus.Confirmed && (water?.Status ?? ReadingStatus.Confirmed) == ReadingStatus.Confirmed
                  && elec?.ReadingId is not null && water?.ReadingId is not null ? "confirmed"
                : "entered";
            yield return new UtilityRow(room.Id, room.Code, room.PropertyId, rm.PropertyName(room.PropertyId), stay is null ? null : rm.TenantName(stay.TenantId), stay?.Id,
                elec, water, status, locked);
        }
    }

    private MeterReadingCell? Cell(DtoMapper rm, int roomId, MeterKind kind, BillingMonth period, List<UtilityReading> roomReadings, string? lockReason)
    {
        var meter = Data.Meters.Find(m => m.RoomId == roomId && m.Kind == kind && m.Status == MeterStatus.Active).FirstOrDefault();
        if (meter is null) return null;
        var reading = roomReadings.FirstOrDefault(r => r.MeterId == meter.Id);
        var history = Data.Readings.Find(r => r.MeterId == meter.Id && r.Period < period).OrderBy(r => r.Period).Select(r => r.Consumption).ToList();
        var previous = reading?.PreviousValue ?? UtilityRules.PreviousValue(Data, rm, meter, period);
        var consumption = reading?.Consumption;
        var settings = Data.Settings.Billing;
        var anomaly = consumption is { } c && ConsumptionRules.IsAnomaly(c, history, settings.AnomalyFactor,
            kind == MeterKind.Electricity ? settings.AnomalyMinElectricity : settings.AnomalyMinWater);
        return new MeterReadingCell(meter.Id, meter.SerialNumber, previous, reading?.CurrentValue, consumption, reading?.Id, reading?.Status,
            anomaly, ConsumptionRules.AverageOfLast(history), reading?.Note, lockReason is not null, lockReason);
    }

    public async Task<OperationResult<ReadingSaveResult>> SaveReadingsAsync(BillingMonth period, IReadOnlyList<ReadingEntry> entries, CancellationToken ct = default)
    {
        if (Require(Permission.ManageUtilities) is { } denied) return OperationResult<ReadingSaveResult>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct, 1.2);
        if (period > BillingMonth.FromDate(Today)) return OperationResult<ReadingSaveResult>.Fail("Không nhập chỉ số cho kỳ tương lai.");
        var rm = Mapper();
        var problems = new List<string>();
        var plan = new List<(ReadingEntry Entry, UtilityMeter Meter, UtilityReading? Existing, decimal Previous, decimal Carried)>();
        foreach (var e in entries)
        {
            var room = Data.Rooms.GetById(e.RoomId);
            var label = room is null ? $"#{e.RoomId}" : $"{room.Code} ({Labels.Of(e.Kind).ToLowerInvariant()})";
            if (room is null || !InScope(room.PropertyId)) { problems.Add($"{label}: ngoài phạm vi."); continue; }
            if (UtilityRules.IsLocked(Data, room.PropertyId, period)) { problems.Add($"{label}: kỳ {period} đã chốt."); continue; }
            var stay = rm.Occupancies.Find(o => o.RoomId == room.Id).FirstOrDefault(o => o.CoversDate(period.FirstDay) || o.IsActive);
            if (stay is not null && rm.Invoices.Find(i => i.OccupancyId == stay.Id && i.Period == period && i.Status != InvoiceStatus.Cancelled && !i.IsSettlement).Any())
            { problems.Add($"{label}: đã phát hành hóa đơn kỳ {period} — điều chỉnh ở hóa đơn."); continue; }
            var meter = Data.Meters.Find(m => m.RoomId == room.Id && m.Kind == e.Kind && m.Status == MeterStatus.Active).FirstOrDefault();
            if (meter is null) { problems.Add($"{label}: phòng chưa có công tơ đang dùng."); continue; }
            var existing = Data.Readings.Find(r => r.MeterId == meter.Id && r.Period == period).FirstOrDefault();
            var previous = existing?.PreviousValue ?? UtilityRules.PreviousValue(Data, rm, meter, period);
            if (!Validators.IsWhole(e.Current) && existing?.CurrentValue != e.Current) { problems.Add($"{label}: chỉ số phải là số nguyên, ví dụ 428."); continue; }
            if (e.Current < previous) { problems.Add($"{label}: chỉ số mới {Money.FormatNumber(e.Current)} nhỏ hơn chỉ số cũ {Money.FormatNumber(previous)}."); continue; }
            if (existing is not null && existing.CurrentValue == e.Current && existing.Note == e.Note) { plan.Add((e, meter, existing, previous, 0)); continue; }
            if (existing is { Status: ReadingStatus.Confirmed } && string.IsNullOrWhiteSpace(e.Reason))
            { problems.Add($"{label}: sửa chỉ số đã xác nhận cần ghi lý do."); continue; }
            var carried = existing?.CarriedConsumption ?? UtilityRules.CarriedFromReplacedMeter(Data, rm, meter);
            plan.Add((e, meter, existing, previous, carried));
        }
        if (problems.Count > 0 && plan.Count == 0) return OperationResult<ReadingSaveResult>.Fail(string.Join(" ", problems));

        var saved = 0;
        var unchanged = 0;
        Data.Write(() =>
        {
            foreach (var (entry, meter, existing, previous, carried) in plan)
            {
                if (existing is not null && existing.CurrentValue == entry.Current && existing.Note == entry.Note) { unchanged++; continue; }
                if (existing is null)
                {
                    Data.Readings.Add(new UtilityReading
                    {
                        MeterId = meter.Id, RoomId = meter.RoomId, Kind = meter.Kind, Period = period, PreviousValue = previous, CurrentValue = entry.Current,
                        CarriedConsumption = carried, ReadingDate = Today < period.FirstDay ? period.FirstDay : Today > period.LastDay ? period.LastDay : Today,
                        Status = ReadingStatus.Draft, Note = entry.Note?.Trim(), RecordedBy = User.ActorName, UpdatedAt = Now
                    });
                }
                else
                {
                    existing.Revisions.Add(new ReadingRevision { At = Now, By = User.ActorName, OldValue = existing.CurrentValue, NewValue = entry.Current, Reason = entry.Reason?.Trim() ?? "Sửa chỉ số nháp" });
                    existing.CurrentValue = entry.Current;
                    existing.Note = entry.Note?.Trim();
                    existing.UpdatedAt = Now;
                    existing.RecordedBy = User.ActorName;
                }
                saved++;
            }
            if (saved > 0) Audit("Nhập chỉ số điện nước", EntityKind.Reading, null, $"Kỳ {period}", $"Lưu {saved} chỉ số" + (problems.Count > 0 ? $", bỏ qua {problems.Count}" : ""));
        }, EntityKind.Reading);
        return OperationResult<ReadingSaveResult>.Ok(new ReadingSaveResult(saved, unchanged, problems),
            problems.Count == 0 ? $"Đã lưu {saved} chỉ số." : $"Đã lưu {saved} chỉ số, {problems.Count} chỉ số chưa lưu được.");
    }

    public async Task<OperationResult<int>> ConfirmReadingsAsync(BillingMonth period, IReadOnlyList<int> roomIds, CancellationToken ct = default)
    {
        if (Require(Permission.ManageUtilities) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct);
        var targets = Data.Readings.Find(r => r.Period == period && roomIds.Contains(r.RoomId) && r.Status == ReadingStatus.Draft)
            .Where(r => Data.Rooms.GetById(r.RoomId) is { } room && InScope(room.PropertyId) && !UtilityRules.IsLocked(Data, room.PropertyId, period)).ToList();
        if (targets.Count == 0) return OperationResult<int>.Fail("Không có chỉ số nháp nào để xác nhận.");
        Data.Write(() =>
        {
            foreach (var r in targets) { r.Status = ReadingStatus.Confirmed; r.UpdatedAt = Now; }
            Audit("Xác nhận chỉ số", EntityKind.Reading, null, $"Kỳ {period}", $"Xác nhận {targets.Count} chỉ số");
        }, EntityKind.Reading);
        return OperationResult<int>.Ok(targets.Count, $"Đã xác nhận {targets.Count} chỉ số.");
    }

    public async Task<IReadOnlyList<MeterListItem>> GetMetersAsync(int? propertyId, string? search, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Mapper();
            var scope = ScopedPropertyIds(propertyId);
            var roomIds = rm.Rooms.Find(r => scope.Contains(r.PropertyId)).Select(r => r.Id).ToArray();
            return Data.Meters.Find(m => roomIds.Contains(m.RoomId))
                .Select(m =>
                {
                    var room = rm.Rooms[m.RoomId];
                    var last = Data.Readings.Find(r => r.MeterId == m.Id).OrderBy(r => r.Period).LastOrDefault();
                    var value = m.Status == MeterStatus.Active ? rm.LastMeterValue(room.Id, m.Kind) : m.FinalReading ?? last?.CurrentValue ?? m.InitialReading;
                    return new MeterListItem(m.Id, room.Id, room.Code, rm.PropertyName(room.PropertyId), m.Kind, m.SerialNumber, m.InstalledOn, m.Status, m.InitialReading, value, last?.Period);
                })
                .Where(m => TextSearch.Matches(search, m.RoomCode, m.SerialNumber, m.PropertyName))
                .OrderBy(m => m.PropertyName).ThenBy(m => m.RoomCode).ThenBy(m => m.Kind).ThenBy(m => m.Status)
                .ToList();
        });
    }

    public async Task<OperationResult> ReplaceMeterAsync(MeterReplacementInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageUtilities) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var room = Data.Rooms.GetById(input.RoomId);
        if (room is null || !InScope(room.PropertyId)) return OperationResult.Fail("Không tìm thấy phòng.");
        var old = Data.Meters.Find(m => m.RoomId == room.Id && m.Kind == input.Kind && m.Status == MeterStatus.Active).FirstOrDefault();
        if (old is null) return OperationResult.Fail("Phòng chưa có công tơ đang dùng.");
        var rm = Mapper();
        var last = rm.LastMeterValue(room.Id, input.Kind);
        var errors = new ValidationBag();
        if (input.OldFinalReading < last) errors.Add(nameof(input.OldFinalReading), $"Chỉ số cuối công tơ cũ không nhỏ hơn chỉ số gần nhất ({Money.FormatNumber(last)}).");
        if (Validators.Text(input.NewSerialNumber, "số công tơ mới", 40) is { } serialError) errors.Add(nameof(input.NewSerialNumber), serialError);
        else if (Data.Meters.Exists(m => m.SerialNumber.ToUpper() == input.NewSerialNumber.Trim().ToUpper()))
            errors.Add(nameof(input.NewSerialNumber), "Số công tơ đã tồn tại.");
        if (!Validators.IsWhole(input.OldFinalReading)) errors.Add(nameof(input.OldFinalReading), "Chỉ số phải là số nguyên.");
        if (!Validators.IsWhole(input.NewInitialReading)) errors.Add(nameof(input.NewInitialReading), "Chỉ số phải là số nguyên.");
        if (input.NewInitialReading < 0) errors.Add(nameof(input.NewInitialReading), "Chỉ số đầu không được âm.");
        if (input.Date > Today || input.Date < old.InstalledOn) errors.Add(nameof(input.Date), "Ngày thay không hợp lệ.");
        if (Validators.Text(input.Reason, "lý do thay công tơ", 300) is { } reasonError) errors.Add(nameof(input.Reason), reasonError);
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);

        Data.Write(() =>
        {
            var replacement = Data.Meters.Add(new UtilityMeter
            {
                RoomId = room.Id, Kind = input.Kind, SerialNumber = input.NewSerialNumber.Trim(), InstalledOn = input.Date, InitialReading = input.NewInitialReading
            });
            old.Status = MeterStatus.Replaced;
            old.RemovedOn = input.Date;
            old.FinalReading = input.OldFinalReading;
            old.ReplaceReason = input.Reason.Trim();
            old.ReplacedByMeterId = replacement.Id;
            Audit("Thay công tơ", EntityKind.Meter, replacement.Id, $"Phòng {room.Code}",
                $"{Labels.Of(input.Kind)}: {old.SerialNumber} (chốt {Money.FormatNumber(input.OldFinalReading)}) → {replacement.SerialNumber} (đầu {Money.FormatNumber(input.NewInitialReading)})",
                room.PropertyId, input.Reason);
        }, EntityKind.Meter, EntityKind.Reading);
        return OperationResult.Ok("Đã thay công tơ. Lượng tiêu thụ của công tơ cũ từ chỉ số gần nhất đến chỉ số chốt được cộng vào kỳ kế tiếp.");
    }

    public async Task<OperationResult> LockPeriodAsync(int propertyId, BillingMonth period, CancellationToken ct = default)
    {
        if (Require(Permission.LockBillingPeriod) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        if (!InScope(propertyId)) return OperationResult.Fail("Ngoài phạm vi được phân quyền.");
        if (period > BillingMonth.FromDate(Today)) return OperationResult.Fail("Không chốt kỳ tương lai.");
        var rm = Mapper();
        var rows = BuildRows(rm, period, propertyId).ToList();
        var drafts = rows.Count(r => r.Status == "entered");
        if (drafts > 0) return OperationResult.Fail($"Còn {drafts} phòng có chỉ số chưa xác nhận — xác nhận trước khi chốt kỳ.");
        Data.Write(() =>
        {
            var bp = Data.BillingPeriods.Find(b => b.PropertyId == propertyId && b.Period == period).FirstOrDefault()
                     ?? Data.BillingPeriods.Add(new BillingPeriod { PropertyId = propertyId, Period = period });
            bp.Status = BillingPeriodStatus.Locked;
            bp.LockedAt = Now;
            bp.LockedBy = User.ActorName;
            Audit("Chốt kỳ", EntityKind.BillingPeriod, bp.Id, $"Kỳ {period}", $"Chốt kỳ {period.Label} cho {rm.PropertyName(propertyId)} — khóa sửa chỉ số và phát hành hóa đơn", propertyId);
        }, EntityKind.BillingPeriod, EntityKind.Reading);
        var missing = rows.Count(r => r.Status == "missing");
        return OperationResult.Ok(missing == 0 ? $"Đã chốt kỳ {period.Label}." : $"Đã chốt kỳ {period.Label}. Lưu ý: {missing} phòng không có chỉ số kỳ này.");
    }

    public async Task<OperationResult> UnlockPeriodAsync(int propertyId, BillingMonth period, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.LockBillingPeriod) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return OperationResult.Fail("Reason", "Vui lòng ghi lý do mở lại kỳ (ít nhất 5 ký tự).");
        var bp = Data.BillingPeriods.Find(b => b.PropertyId == propertyId && b.Period == period && b.Status == BillingPeriodStatus.Locked).FirstOrDefault();
        if (bp is null || !InScope(propertyId)) return OperationResult.Fail("Kỳ chưa được chốt.");
        Data.Write(() =>
        {
            bp.Status = BillingPeriodStatus.Open;
            Audit("Mở lại kỳ", EntityKind.BillingPeriod, bp.Id, $"Kỳ {period}", $"Mở lại kỳ {period.Label}", propertyId, reason);
        }, EntityKind.BillingPeriod, EntityKind.Reading);
        return OperationResult.Ok($"Đã mở lại kỳ {period.Label}. Hóa đơn đã phát hành vẫn giữ nguyên.");
    }
}

/// <summary>Quy tắc dùng chung giữa Điện nước và Tính tiền.</summary>
internal static class UtilityRules
{
    public static bool IsLocked(IDataContext data, int propertyId, BillingMonth period) =>
        data.BillingPeriods.Exists(b => b.PropertyId == propertyId && b.Period == period && b.Status == BillingPeriodStatus.Locked);

    /// <summary>
    /// Chỉ số cũ cho kỳ: lớn nhất trong chỉ số các kỳ TRƯỚC, chỉ số bàn giao (nhận/trả phòng) trước cuối kỳ và chỉ số lắp đặt của công tơ đang dùng.
    /// </summary>
    public static decimal PreviousValue(IDataContext data, DtoMapper rm, UtilityMeter meter, BillingMonth period)
    {
        var values = new List<decimal> { meter.InitialReading };
        values.AddRange(data.Readings.Find(r => r.MeterId == meter.Id && r.Period < period).Select(r => r.CurrentValue));
        var cutoff = period.LastDay;
        foreach (var o in rm.Occupancies.Find(o => o.RoomId == meter.RoomId))
            foreach (var h in new[] { o.CheckInHandover, o.CheckOutHandover })
                if (h is not null && h.Date >= meter.InstalledOn && h.Date <= cutoff)
                    values.Add(meter.Kind == MeterKind.Electricity ? h.ElectricityReading : h.WaterReading);
        return values.Max();
    }

    /// <summary>Lượng tiêu thụ của công tơ cũ (từ chỉ số gần nhất đến chỉ số chốt) chuyển vào chỉ số đầu tiên của công tơ thay thế.</summary>
    public static decimal CarriedFromReplacedMeter(IDataContext data, DtoMapper rm, UtilityMeter meter)
    {
        if (data.Readings.Exists(r => r.MeterId == meter.Id)) return 0;
        var old = data.Meters.Find(m => m.ReplacedByMeterId == meter.Id).FirstOrDefault();
        if (old?.FinalReading is not { } final) return 0;
        var values = new List<decimal> { old.InitialReading };
        values.AddRange(data.Readings.Find(r => r.MeterId == old.Id).Select(r => r.CurrentValue));
        foreach (var o in rm.Occupancies.Find(o => o.RoomId == old.RoomId))
            foreach (var h in new[] { o.CheckInHandover, o.CheckOutHandover })
                if (h is not null && h.Date >= old.InstalledOn && h.Date < (old.RemovedOn ?? DateOnly.MaxValue))
                    values.Add(old.Kind == MeterKind.Electricity ? h.ElectricityReading : h.WaterReading);
        return Math.Max(0, final - values.Max());
    }
}
