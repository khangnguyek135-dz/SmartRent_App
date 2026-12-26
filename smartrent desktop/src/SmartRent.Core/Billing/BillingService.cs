using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Tính tiền theo kỳ: danh sách lưu trú cần lập hóa đơn → xem trước bằng công thức DUY NHẤT (<see cref="BillingCalculator"/>) → phát hành.
/// Chống trùng: mỗi lưu trú – kỳ chỉ một hóa đơn định kỳ hợp lệ; phí một lần không thu lặp; hóa đơn phát hành là bản chụp bất biến.
/// Điện nước của kỳ P = chỉ số đọc trong kỳ P (cho phần tiêu thụ trước đó) — khách nhận phòng giữa kỳ được tính điện nước từ kỳ sau.
/// </summary>
public sealed class BillingService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), IBillingService
{
    public async Task<IReadOnlyList<BillingRow>> GetPeriodAsync(BillingMonth period, int? propertyId, string? search, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        IReadOnlyList<Occupancy>? matches = Data is ISelectionQueries sql ? await sql.StaysAsync(ScopedPropertyIds(propertyId).ToArray(), search, period, ct) : null;
        return Data.Read(() =>
        {
            var rm = Mapper();
            return BuildRows(rm, period, propertyId, matches)
                .Where(r => TextSearch.Matches(search, r.RoomCode, r.TenantName, r.TenantPhone, r.PropertyName, r.InvoiceCode))
                .OrderBy(r => r.State switch { "missing-readings" => 0, "ready" => 1, "issued" => 2, _ => 3 }).ThenBy(r => r.PropertyName).ThenBy(r => r.RoomCode)
                .ToList();
        });
    }

    public async Task<BillingSummary> GetSummaryAsync(BillingMonth period, int? propertyId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.3);
        return Data.Read(() =>
        {
            var rows = BuildRows(Mapper(), period, propertyId).ToList();
            return new BillingSummary(period, rows.Count, rows.Sum(r => r.EstimatedTotal), rows.Count(r => r.State == "missing-readings"),
                rows.Count(r => r.State == "ready"), rows.Count(r => r.State is "issued" or "paid"), rows.Count(r => r.State == "paid"),
                rows.Where(r => r.InvoiceId is not null).Sum(r => r.EstimatedTotal));
        });
    }

    /// <summary>Lưu trú cần hóa đơn kỳ: đang ở và đã nhận phòng trước cuối kỳ; hoặc đã kết thúc trong kỳ nhưng chưa có hóa đơn nào của kỳ.</summary>
    private IEnumerable<Occupancy> Candidates(DtoMapper rm, BillingMonth period, HashSet<int> scope) =>
        rm.Stays(scope).Where(o => o.CheckInDate <= period.LastDay
                                  && (o.IsActive || (o.CheckOutDate is { } co && co >= period.FirstDay
                                                     && !rm.Invoices.Find(i => i.OccupancyId == o.Id && i.Period == period && i.Status != InvoiceStatus.Cancelled).Any())));

    private IEnumerable<BillingRow> BuildRows(DtoMapper rm, BillingMonth period, int? propertyId, IReadOnlyList<Occupancy>? matches = null)
    {
        var scope = ScopedPropertyIds(propertyId);
        foreach (var o in matches ?? Candidates(rm, period, scope))
        {
            var room = rm.Rooms[o.RoomId];
            var tenant = rm.Tenants[o.TenantId];
            var invoice = RegularInvoice(rm, o.Id, period);
            var plan = Plan(rm, o, period, null);
            var contract = rm.ContractOf(o);
            string state;
            decimal total;
            if (invoice is not null)
            {
                var outstanding = rm.Ledger.Outstanding(invoice);
                state = outstanding == 0 ? "paid" : "issued";
                total = invoice.Total;
            }
            else
            {
                state = plan.ReadingsComplete ? "ready" : "missing-readings";
                total = plan.Result.Total;
            }
            string? attention = invoice is null && !plan.ReadingsComplete ? "Thiếu chỉ số kỳ này"
                : contract is null ? "Chưa có hợp đồng — tính theo giá niêm yết"
                : plan.DraftReadings ? "Chỉ số chưa xác nhận"
                : null;
            yield return new BillingRow(o.Id, room.Id, room.Code, room.PropertyId, rm.PropertyName(room.PropertyId), tenant.Id, tenant.FullName, tenant.Phone,
                state, total, invoice?.Id, invoice?.Code, invoice is null ? null : rm.Ledger.StatusOf(invoice, Today), invoice is null ? 0 : rm.Ledger.Outstanding(invoice),
                contract is not null, plan.ReadingsComplete, plan.Result.IsProrated, attention);
        }
    }

    private static Invoice? RegularInvoice(DtoMapper rm, int occupancyId, BillingMonth period) =>
        rm.Invoices.Find(i => i.OccupancyId == occupancyId && i.Period == period && i.Status != InvoiceStatus.Cancelled && !i.IsSettlement).FirstOrDefault();

    private sealed record BillingPlan(BillingResult Result, ResolvedPrices Prices, MeterUsage? Elec, MeterUsage? Water, bool ReadingsComplete, bool DraftReadings, List<string> Notes);

    /// <summary>Dựng dữ liệu tính tiền một lưu trú cho kỳ (dùng chung cho danh sách, xem trước và phát hành).</summary>
    private BillingPlan Plan(DtoMapper rm, Occupancy o, BillingMonth period, IReadOnlyList<ManualCharge>? charges)
    {
        var room = rm.Rooms[o.RoomId];
        var notes = new List<string>();
        var tariff = TariffResolver.EffectiveTariff(Data.Tariffs.Find(t => t.PropertyId == room.PropertyId), period.FirstDay);
        var contract = rm.ContractOf(o);
        var termsDate = o.CheckInDate > period.FirstDay ? o.CheckInDate : period.FirstDay;
        var terms = contract is not null && contract.StartDate <= period.LastDay ? contract.VersionAt(termsDate) : null;
        var prices = TariffResolver.Resolve(room, tariff, terms, terms is null ? null : contract!.Code);
        if (contract is null) notes.Add("Khách chưa có hợp đồng hiệu lực — tính theo giá niêm yết của phòng và bảng giá cơ sở.");

        // Khách đã ở từ trước kỳ thì cần chỉ số đọc trong kỳ (phần tiêu thụ kỳ trước); nhận phòng trong kỳ thì điện nước tính ở kỳ sau.
        var needsReadings = o.CheckInDate < period.FirstDay;
        var readings = Data.Readings.Find(r => r.RoomId == room.Id && r.Period == period);
        MeterUsage? Usage(MeterKind kind)
        {
            var meter = Data.Meters.Find(m => m.RoomId == room.Id && m.Kind == kind && m.Status == MeterStatus.Active).FirstOrDefault();
            var reading = readings.FirstOrDefault(r => r.Kind == kind && (meter is null || r.MeterId == meter.Id)) ?? readings.FirstOrDefault(r => r.Kind == kind);
            if (reading is null || reading.ReadingDate < o.CheckInDate) return null;
            var handover = o.CheckInHandover is { } h && h.Date <= reading.ReadingDate ? (kind == MeterKind.Electricity ? h.ElectricityReading : h.WaterReading) : 0;
            var previous = Math.Max(reading.PreviousValue, handover);
            return new MeterUsage(previous, reading.CurrentValue, reading.CarriedConsumption, reading.Note);
        }
        var elec = Usage(MeterKind.Electricity);
        var water = Usage(MeterKind.Water);
        var hasElecMeter = Data.Meters.Exists(m => m.RoomId == room.Id && m.Kind == MeterKind.Electricity && m.Status == MeterStatus.Active);
        var hasWaterMeter = Data.Meters.Exists(m => m.RoomId == room.Id && m.Kind == MeterKind.Water && m.Status == MeterStatus.Active);
        var complete = !needsReadings || ((elec is not null || !hasElecMeter) && (water is not null || !hasWaterMeter));
        if (!needsReadings) notes.Add("Khách nhận phòng trong kỳ — điện nước từ ngày nhận phòng được tính ở kỳ sau.");
        var drafts = readings.Any(r => r.Status == ReadingStatus.Draft);

        var chargedOneTime = rm.Invoices.Find(i => i.OccupancyId == o.Id && i.Status == InvoiceStatus.Issued && i.Period != period)
            .SelectMany(i => i.Items).Where(i => i.Kind == InvoiceItemKind.OneTimeFee && i.SourceFeeKey is not null).Select(i => i.SourceFeeKey!).ToHashSet();
        var issueDate = SuggestedIssueDate(period, tariff);
        var result = BillingCalculator.Calculate(new BillingInput(period, prices, o.CheckInDate, o.CheckOutDate, elec, water, o.OccupantCountOn(issueDate),
            o.FeeQuantities, chargedOneTime, Data.Settings.Billing.ProrateFirstAndLastMonth, charges));
        if (!needsReadings) result.Notes.RemoveAll(n => n.StartsWith("Chưa có chỉ số"));
        notes.AddRange(result.Notes);
        return new BillingPlan(result, prices, elec, water, complete, drafts, notes);
    }

    private DateOnly SuggestedIssueDate(BillingMonth period, PropertyTariff? tariff)
    {
        var current = BillingMonth.FromDate(Today);
        if (period == current) return Today;
        var day = Math.Clamp(tariff?.InvoiceDay ?? Data.Settings.Billing.DefaultInvoiceDay, 1, period.DaysInMonth);
        return new DateOnly(period.Year, period.Month, day);
    }

    private string? IssueBlock(DtoMapper rm, Occupancy o, BillingMonth period, BillingPlan plan)
    {
        if (period > BillingMonth.FromDate(Today)) return "Không phát hành hóa đơn cho kỳ tương lai.";
        if (RegularInvoice(rm, o.Id, period) is { } existing) return $"Kỳ {period} đã có hóa đơn {existing.Code} — không phát hành trùng.";
        if (UtilityRules.IsLocked(Data, rm.Rooms[o.RoomId].PropertyId, period)) return $"Kỳ {period} đã chốt.";
        if (!plan.ReadingsComplete) return "Thiếu chỉ số điện/nước của kỳ — nhập chỉ số trước khi phát hành.";
        if (plan.Result.Total <= 0) return "Tổng hóa đơn bằng 0.";
        return null;
    }

    public async Task<BillingPreview?> PreviewAsync(int occupancyId, BillingMonth period, IReadOnlyList<ManualCharge>? charges = null, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.6);
        return Data.Read(() =>
        {
            var rm = Mapper();
            var o = rm.Occupancies.GetById(occupancyId);
            if (o is null || !InScope(rm.Rooms[o.RoomId].PropertyId)) return null;
            var plan = Plan(rm, o, period, charges);
            var block = IssueBlock(rm, o, period, plan);
            var tariff = TariffResolver.EffectiveTariff(Data.Tariffs.Find(t => t.PropertyId == rm.Rooms[o.RoomId].PropertyId), period.FirstDay);
            var issue = SuggestedIssueDate(period, tariff);
            var existing = RegularInvoice(rm, o.Id, period);
            var room = rm.Rooms[o.RoomId];
            var property = rm.Properties[room.PropertyId];
            return new BillingPreview
            {
                TenantPhone = rm.Tenants[o.TenantId].Phone, RoomName = room.DisplayName, PropertyName = property.Name,
                PropertyAddress = property.FullAddress, ContractCode = rm.ContractOf(o)?.Code,
                OccupancyId = o.Id, Period = period, RoomCode = rm.RoomCode(o.RoomId), TenantName = rm.TenantName(o.TenantId),
                Items = plan.Result.Items, Notes = plan.Notes, Total = plan.Result.Total, BilledDays = plan.Result.BilledDays, DaysInMonth = plan.Result.DaysInMonth,
                Prices = plan.Prices, Electricity = plan.Elec, Water = plan.Water, CanIssue = block is null && User.Can(Permission.ManageBilling),
                BlockReason = block ?? (User.Can(Permission.ManageBilling) ? null : "Vai trò hiện tại không được phát hành hóa đơn."),
                ExistingInvoice = existing is null ? null : rm.ToRow(existing),
                SuggestedIssueDate = issue, SuggestedDueDate = issue.AddDays(Data.Settings.Billing.DueDays)
            };
        });
    }

    public async Task<OperationResult<int>> IssueAsync(int occupancyId, BillingMonth period, IReadOnlyList<ManualCharge>? charges, DateOnly issueDate, string? note, CancellationToken ct = default)
    {
        if (Require(Permission.ManageBilling) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct, 1.2);
        if (charges?.Any(c => string.IsNullOrWhiteSpace(c.Description) || c.Amount <= 0) == true)
            return OperationResult<int>.Fail("Charges", "Khoản phụ thu/giảm trừ cần nội dung và số tiền lớn hơn 0.");
        if (issueDate > Today) return OperationResult<int>.Fail("IssueDate", "Ngày phát hành không được ở tương lai.");
        return Issue(occupancyId, period, charges, issueDate, note);
    }

    private OperationResult<int> Issue(int occupancyId, BillingMonth period, IReadOnlyList<ManualCharge>? charges, DateOnly issueDate, string? note)
    {
        var rm = Mapper();
        var o = Data.Occupancies.GetById(occupancyId);
        if (o is null || !InScope(rm.Rooms[o.RoomId].PropertyId)) return OperationResult<int>.Fail("Không tìm thấy lưu trú.");
        var plan = Plan(rm, o, period, charges);
        if (IssueBlock(rm, o, period, plan) is { } block) return OperationResult<int>.Fail(block);
        var room = rm.Rooms[o.RoomId];
        var contract = rm.ContractOf(o);
        var id = Data.Write(() =>
        {
            // Kiểm tra lại trong khóa ghi: chống phát hành trùng khi bấm lặp.
            if (Data.Invoices.Exists(i => i.OccupancyId == o.Id && i.Period == period && i.Status != InvoiceStatus.Cancelled && !i.IsSettlement)) return -1;
            var invoice = Data.Invoices.Add(new Invoice
            {
                Code = Data.NextCode("INV", period), PropertyId = room.PropertyId, RoomId = room.Id, TenantId = o.TenantId, OccupancyId = o.Id, ContractId = contract?.Id,
                Period = period, IssueDate = issueDate, DueDate = issueDate.AddDays(Data.Settings.Billing.DueDays), Status = InvoiceStatus.Issued,
                Items = plan.Result.Items.Select(i => i.Clone()).ToList(), CreatedAt = Now, IssuedAt = Now, CreatedBy = User.ActorName, Note = note?.Trim()
            });
            foreach (var r in Data.Readings.Find(r => r.RoomId == room.Id && r.Period == period && r.Status == ReadingStatus.Draft)) r.Status = ReadingStatus.Confirmed;
            Audit("Phát hành hóa đơn", EntityKind.Invoice, invoice.Id, invoice.Code, $"Kỳ {period.Label} · phòng {room.Code} · {Money.Format(invoice.Total)}", room.PropertyId);
            return invoice.Id;
        }, EntityKind.Invoice, EntityKind.Reading);
        return id < 0 ? OperationResult<int>.Fail($"Kỳ {period} đã có hóa đơn — không phát hành trùng.") : OperationResult<int>.Ok(id, "Đã phát hành hóa đơn.");
    }

    public async Task<OperationResult<IssueResult>> IssueBulkAsync(BillingMonth period, IReadOnlyList<int> occupancyIds, DateOnly issueDate, CancellationToken ct = default)
    {
        if (Require(Permission.ManageBilling) is { } denied) return OperationResult<IssueResult>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct, 2);
        if (issueDate > Today) return OperationResult<IssueResult>.Fail("Ngày phát hành không được ở tương lai.");
        var skipped = new List<string>();
        var issued = 0;
        decimal total = 0;
        foreach (var id in occupancyIds.Distinct())
        {
            var result = Issue(id, period, null, issueDate, null);
            if (result.Success)
            {
                issued++;
                total += Data.Invoices.GetById(result.Value)!.Total;
            }
            else skipped.Add($"{Data.Rooms.GetById(Data.Occupancies.GetById(id)?.RoomId ?? 0)?.Code ?? $"#{id}"}: {result.Message ?? result.ErrorSummary}");
        }
        if (issued == 0) return OperationResult<IssueResult>.Fail(skipped.Count == 0 ? "Không có hóa đơn nào được phát hành." : string.Join(" ", skipped.Take(5)));
        return OperationResult<IssueResult>.Ok(new IssueResult(issued, total, skipped),
            skipped.Count == 0 ? $"Đã phát hành {issued} hóa đơn ({Money.Format(total)})." : $"Đã phát hành {issued} hóa đơn, bỏ qua {skipped.Count}.");
    }
}
