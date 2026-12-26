using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Nhận phòng / trả phòng / chuyển phòng — mỗi nghiệp vụ là MỘT thao tác ghi nguyên tử cập nhật đồng bộ: lưu trú, phòng,
/// hợp đồng, sổ cọc, biên bản bàn giao (chỉ số công tơ, tài sản), hóa đơn quyết toán và nhật ký.
/// Quy tắc: không gán hai khách chính vào một phòng; gán phòng ≠ ký hợp đồng; trả phòng ≠ thanh lý (thanh lý là lựa chọn kèm theo);
/// tiền cọc không phải doanh thu — cấn trừ cọc ghi nhận là giao dịch “cấn trừ cọc”, không phải tiền thu mới.
/// </summary>
public sealed class OccupancyService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), IOccupancyService
{
    // ───────────── Danh sách ─────────────

    public async Task<PagedResult<OccupancyInfo>> GetListAsync(OccupancyQuery q, CancellationToken ct = default)
    {
        if (Data is IPageRepository sql)
        {
            var mapper = Mapper();
            return await QueryPage<OccupancyInfo>(sql, q, ids =>
                Data.Occupancies.Find(o => ids.Contains(o.Id)).Select(o => (o.Id, mapper.ToInfo(o))), ct);
        }
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Mapper();
            var scope = ScopedPropertyIds(q.PropertyId);
            var items = rm.Stays(scope)
                .Where(o => q.Status is null || o.Status == q.Status)
                .Where(o => !q.MissingContract || (o.IsActive && rm.ContractOf(o) is null))
                .Select(rm.ToInfo)
                .Where(i => TextSearch.Matches(q.Search, i.TenantName, i.TenantPhone, i.RoomCode, i.PropertyName, i.ContractCode));
            items = (q.SortBy, q.Descending) switch
            {
                ("CheckIn", false) => items.OrderBy(i => i.CheckInDate),
                ("CheckIn", true) => items.OrderByDescending(i => i.CheckInDate),
                ("CheckOut", false) => items.OrderBy(i => i.CheckOutDate ?? DateOnly.MaxValue),
                ("CheckOut", true) => items.OrderByDescending(i => i.CheckOutDate ?? DateOnly.MinValue),
                ("Room", false) => items.OrderBy(i => i.RoomCode),
                ("Room", true) => items.OrderByDescending(i => i.RoomCode),
                ("Outstanding", true) => items.OrderByDescending(i => i.Outstanding),
                ("Outstanding", false) => items.OrderBy(i => i.Outstanding),
                _ => items.OrderBy(i => i.Status).ThenByDescending(i => i.CheckOutDate ?? i.CheckInDate)
            };
            return Page(items, q.PageIndex, q.PageSize);
        });
    }

    public async Task<OccupancyCounts> GetCountsAsync(int? propertyId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.3);
        return Data.Read(() =>
        {
            var rm = Mapper();
            var scope = ScopedPropertyIds(propertyId);
            var list = rm.Stays(scope).ToList();
            var month = BillingMonth.FromDate(Today);
            bool InMonth(DateOnly? d) => d is { } x && BillingMonth.FromDate(x) == month;
            return new OccupancyCounts(
                list.Count(o => o.IsActive),
                list.Count(o => InMonth(o.CheckInDate) && o.TransferredFromId is null),
                list.Count(o => o.EndReason == OccupancyEndReason.CheckOut && InMonth(o.CheckOutDate)),
                list.Count(o => o.EndReason == OccupancyEndReason.Transfer && InMonth(o.CheckOutDate)),
                list.Count(o => o.IsActive && rm.ContractOf(o) is null),
                rm.Rooms.Find(r => scope.Contains(r.PropertyId) && r.Status == RoomStatus.Available).Count(r => rm.ActiveOccupancyOfRoom(r.Id) is null));
        });
    }

    public async Task<OccupancyInfo?> GetAsync(int occupancyId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.5);
        return Data.Read(() =>
        {
            var rm = Mapper();
            var o = rm.Occupancies.GetById(occupancyId);
            return o is null || !InScope(rm.Rooms[o.RoomId].PropertyId) ? null : rm.ToInfo(o);
        });
    }

    // ───────────── Lựa chọn cho wizard ─────────────

    public IReadOnlyList<RoomOption> GetRoomOptions(int? propertyId = null, int? excludeRoomId = null) => Data.Read(() =>
    {
        var rm = Mapper();
        var scope = ScopedPropertyIds(propertyId, includeArchived: false);
        var reservations = Data.Reservations.Find(r => r.Status == ReservationStatus.Active);
        return rm.Rooms.Find(r => scope.Contains(r.PropertyId) && r.Id != excludeRoomId)
            .Select(r =>
            {
                var property = rm.Properties[r.PropertyId];
                var occupant = rm.ActiveOccupancyOfRoom(r.Id);
                var reservation = reservations.FirstOrDefault(x => x.RoomId == r.Id);
                string? block = occupant is not null ? $"Đang có khách {rm.TenantName(occupant.TenantId)}"
                    : property.Status != PropertyStatus.Active ? "Cơ sở ngừng hoạt động"
                    : r.Status == RoomStatus.Maintenance ? $"Đang bảo trì{(r.StatusNote is null ? "" : ": " + r.StatusNote)}"
                    : r.Status == RoomStatus.Hidden ? "Phòng tạm ẩn"
                    : null;
                return new RoomOption(r.Id, r.Code, r.DisplayName, r.PropertyId, property.Name, r.Status, r.MonthlyRent, r.Deposit, r.Capacity,
                    reservation is null ? null : $"Giữ chỗ: {reservation.ContactName} đến {DateFormats.Date(reservation.HoldUntil)}", block is null, block);
            })
            .OrderBy(o => !o.Selectable).ThenBy(o => o.PropertyName).ThenBy(o => o.Code)
            .ToList();
    });

    public IReadOnlyList<TenantOption> GetTenantOptions() => Data.Read(() =>
    {
        var rm = Mapper();
        var scope = ScopedPropertyIds();
        var fullScope = User.ScopedPropertyIds is null;
        if (Data is ISelectionQueries sql) return sql.TenantOptions(scope.ToArray(), fullScope);
        return rm.Tenants.Find(t => !t.IsArchived)
            .Select(t =>
            {
                var stays = rm.Occupancies.Find(o => o.TenantId == t.Id).OrderByDescending(o => o.CheckInDate).ToList();
                var latest = stays.FirstOrDefault();
                var visible = latest is null ? fullScope || rm.Contracts.Find(c => c.TenantId == t.Id && scope.Contains(c.PropertyId)).Any()
                    : scope.Contains(rm.Rooms[latest.RoomId].PropertyId);
                if (!visible) return null;
                var active = stays.FirstOrDefault(o => o.IsActive);
                return new TenantOption(t.Id, t.Code, t.FullName, t.Phone, t.Verification, active is null,
                    active is null ? null : $"Đang ở phòng {rm.RoomCode(active.RoomId)}", active?.RoomId);
            })
            .OfType<TenantOption>()
            .OrderBy(o => !o.Selectable).ThenBy(o => o.FullName)
            .ToList();
    });

    public IReadOnlyList<DraftContractOption> GetDraftContracts(int? tenantId, int? roomId) => Data.Read(() =>
        Data.Contracts.Find(c => (c.Status == ContractStatus.Draft || (c.Status == ContractStatus.Active && c.OccupancyId == null)) && ScopedPropertyIds().Contains(c.PropertyId)
                                 && (tenantId == null || c.TenantId == tenantId) && (roomId == null || c.RoomId == roomId))
            .Select(c => new DraftContractOption(c.Id, c.Code, c.TenantId, c.RoomId, c.StartDate, c.EndDate, c.Current.MonthlyRent, c.Current.Deposit, c.Status == ContractStatus.Active))
            .ToList());

    public RoomHandoverInfo GetRoomHandover(int roomId, DateOnly date) => Data.Read(() => Handover(Mapper(), roomId, date));

    private RoomHandoverInfo Handover(DtoMapper rm, int roomId, DateOnly date)
    {
        var room = rm.Rooms[roomId];
        var tariff = TariffResolver.EffectiveTariff(Data.Tariffs.Find(t => t.PropertyId == room.PropertyId), date);
        var prices = TariffResolver.Resolve(room, tariff, null, null);
        var assets = Data.Assets.Find(a => a.RoomId == roomId && a.Condition != AssetCondition.Disposed)
            .Select(a => new AssetCheckItem { AssetId = a.Id, AssetName = a.Name, Present = true, Condition = a.Condition })
            .ToList();
        var reservation = Data.Reservations.Find(r => r.RoomId == roomId && r.Status == ReservationStatus.Active).FirstOrDefault();
        return new RoomHandoverInfo(roomId, rm.LastMeterValue(roomId, MeterKind.Electricity), rm.LastMeterValue(roomId, MeterKind.Water), assets,
            RentalPricing.Defaults(Data, roomId, date), prices.ExtraFees.Where(f => f.Basis == FeeBasis.PerQuantity).ToList(), reservation, room.Capacity);
    }

    // ───────────── Nhận phòng ─────────────

    public async Task<OperationResult<int>> CheckInAsync(CheckInInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageOccupancy) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct, 1.6);
        var rm = Mapper();
        var errors = new ValidationBag();

        var tenant = Data.Tenants.GetById(input.TenantId);
        var room = Data.Rooms.GetById(input.RoomId);
        if (tenant is null || tenant.IsArchived) errors.Add("TenantId", "Vui lòng chọn khách thuê hợp lệ.");
        else if (rm.ActiveOccupancyOfTenant(tenant.Id) is { } stay) errors.Add("TenantId", $"Khách đang ở phòng {rm.RoomCode(stay.RoomId)} — dùng Chuyển phòng.");
        if (room is null || !InScope(room.PropertyId)) errors.Add("RoomId", "Vui lòng chọn phòng trong phạm vi được phân quyền.");
        else if (GetRoomOptions(null).FirstOrDefault(o => o.Id == room.Id) is { Selectable: false } blocked) errors.Add("RoomId", $"Không nhận khách vào phòng {room.Code}: {blocked.BlockReason}.");
        if (errors.HasErrors) return OperationResult<int>.Fail(errors.Errors);

        if (input.CheckInDate > Today.AddDays(30)) errors.Add("CheckInDate", "Ngày nhận phòng tối đa 30 ngày tới.");
        if (input.CheckInDate < Today.AddDays(-60)) errors.Add("CheckInDate", "Ngày nhận phòng quá xa trong quá khứ (tối đa 60 ngày).");
        var lastCheckout = rm.Occupancies.Find(o => o.RoomId == room!.Id && o.CheckOutDate != null).Max(o => (DateOnly?)o.CheckOutDate);
        if (lastCheckout is { } lc && input.CheckInDate <= lc) errors.Add("CheckInDate", $"Phòng có người ở đến {DateFormats.Date(lc)} — ngày nhận phòng phải sau ngày đó.");

        var lastE = rm.LastMeterValue(room!.Id, MeterKind.Electricity);
        var lastW = rm.LastMeterValue(room.Id, MeterKind.Water);
        if (input.ElectricityReading < lastE) errors.Add("ElectricityReading", $"Chỉ số điện không được nhỏ hơn chỉ số gần nhất ({Money.FormatNumber(lastE)}).");
        if (input.WaterReading < lastW) errors.Add("WaterReading", $"Chỉ số nước không được nhỏ hơn chỉ số gần nhất ({Money.FormatNumber(lastW)}).");
        if (input.CoResidents.Count + 1 > room.Capacity) errors.Add("CoResidents", $"Phòng {room.Code} tối đa {room.Capacity} người.");
        if (input.CoResidents.Any(c => string.IsNullOrWhiteSpace(c.FullName) || string.IsNullOrWhiteSpace(c.Relationship)))
            errors.Add("CoResidents", "Người ở cùng: nhập đủ họ tên và quan hệ.");
        if (input.DepositReceived < 0) errors.Add("DepositReceived", "Tiền cọc nhận không được âm.");
        if (input.FeeQuantities.Values.Any(v => v < 0)) errors.Add("FeeQuantities", "Số lượng tính phí không được âm.");
        if (input.Assets.Any(a => !a.Present && string.IsNullOrWhiteSpace(a.Note))) errors.Add("Assets", "Tài sản thiếu khi bàn giao cần ghi chú.");

        Contract? draft = null;
        switch (input.ContractMode)
        {
            case ContractMode.CreateNew:
                if (input.Terms is null) errors.Add("Terms", "Vui lòng nhập điều khoản hợp đồng.");
                else
                {
                    ContractService.ValidateTerms(input.Terms, errors, Today);
                    if (Math.Abs(input.Terms.StartDate.DayNumber - input.CheckInDate.DayNumber) > 31)
                        errors.Add("StartDate", "Ngày bắt đầu hợp đồng lệch quá 31 ngày so với ngày nhận phòng.");
                }
                if (input.SignedOn is { } signed && signed > Today) errors.Add("SignedOn", "Ngày ký không được ở tương lai.");
                break;
            case ContractMode.UseExisting:
                draft = input.DraftContractId is { } did ? Data.Contracts.GetById(did) : null;
                if (draft is null || draft.TenantId != input.TenantId || draft.RoomId != input.RoomId
                    || !(draft.Status == ContractStatus.Draft || (draft.Status == ContractStatus.Active && draft.OccupancyId is null)))
                    errors.Add("DraftContractId", "Hợp đồng đã chọn không khớp khách/phòng hoặc đã gắn lưu trú khác.");
                break;
        }
        if (errors.HasErrors) return OperationResult<int>.Fail(errors.Errors);

        var id = Data.Write(() =>
        {
            var occupancy = Data.Occupancies.Add(new Occupancy
            {
                RoomId = room.Id, TenantId = tenant!.Id, CheckInDate = input.CheckInDate, Status = OccupancyStatus.Active,
                CoResidents = input.CoResidents.Select(c => new CoResident
                {
                    FullName = c.FullName.Trim(), Phone = c.Phone?.Trim(), IdNumber = c.IdNumber?.Trim(), Relationship = c.Relationship.Trim(),
                    FromDate = c.FromDate < input.CheckInDate ? input.CheckInDate : c.FromDate
                }).ToList(),
                FeeQuantities = input.FeeQuantities.Where(kv => kv.Value > 0).ToDictionary(kv => kv.Key, kv => kv.Value),
                CheckInHandover = new HandoverRecord
                {
                    Date = input.CheckInDate, ElectricityReading = input.ElectricityReading, WaterReading = input.WaterReading,
                    Assets = input.Assets.Select(CopyCheck).ToList(), Note = input.Note?.Trim(), RecordedBy = User.ActorName, RecordedAt = Now
                },
                Note = input.Note?.Trim()
            });

            Contract? contract = null;
            if (input.ContractMode == ContractMode.CreateNew)
            {
                var t = input.Terms!;
                contract = Data.Contracts.Add(new Contract
                {
                    Code = Data.NextCode("HDT", BillingMonth.FromDate(Today), 3), TenantId = tenant.Id, RoomId = room.Id, PropertyId = room.PropertyId,
                    OccupancyId = occupancy.Id, Status = ContractStatus.Active, CreatedAt = Now, CreatedBy = User.ActorName,
                    SignedOn = input.SignedOn ?? input.CheckInDate, ActivatedOn = Today,
                    Terms = new ContractService(Data, User, Clock).DefaultTerms,
                    Versions = [NewVersion(1, ContractVersionKind.Original, t)]
                });
            }
            else if (draft is not null)
            {
                contract = draft;
                if (draft.Status == ContractStatus.Draft)
                {
                    draft.Status = ContractStatus.Active;
                    draft.SignedOn = input.SignedOn ?? Today;
                    draft.ActivatedOn = Today;
                }
                draft.OccupancyId = occupancy.Id;
            }
            occupancy.ContractId = contract?.Id;

            room.Status = RoomStatus.Occupied;
            room.StatusNote = null;

            if (input.DepositReceived > 0)
                Data.Deposits.Add(new DepositTransaction
                {
                    Code = Data.NextCode("COC", BillingMonth.FromDate(Today), 3), TenantId = tenant.Id, RoomId = room.Id, ContractId = contract?.Id,
                    OccupancyId = occupancy.Id, Type = DepositTxnType.Received, Amount = input.DepositReceived, Date = Now, Method = input.DepositMethod,
                    Note = "Nhận tiền cọc khi nhận phòng", RecordedBy = User.ActorName
                });

            foreach (var reservation in Data.Reservations.Find(r => r.RoomId == room.Id && r.Status == ReservationStatus.Active))
            {
                reservation.Status = ReservationStatus.Converted;
                reservation.TenantId = tenant.Id;
            }

            RecordAssets(input.Assets, AssetEventType.CheckIn, occupancy.Id, $"Bàn giao cho {tenant.FullName} khi nhận phòng");

            var required = contract?.Current.Deposit ?? room.Deposit;
            Audit("Nhận phòng", EntityKind.Occupancy, occupancy.Id, $"{tenant.FullName} · phòng {room.Code}",
                $"Nhận phòng {DateFormats.Date(input.CheckInDate)}; {(contract is null ? "CHƯA có hợp đồng" : "hợp đồng " + contract.Code)}; cọc nhận {Money.Format(input.DepositReceived)}/{Money.Format(required)}; điện {Money.FormatNumber(input.ElectricityReading)}, nước {Money.FormatNumber(input.WaterReading)}",
                room.PropertyId);
            return occupancy.Id;
        }, EntityKind.Occupancy, EntityKind.Room, EntityKind.Contract, EntityKind.Deposit, EntityKind.Tenant, EntityKind.Asset);

        return OperationResult<int>.Ok(id, input.ContractMode == ContractMode.None
            ? "Đã nhận phòng. Khách CHƯA có hợp đồng ký — lập hợp đồng ở mục Hợp đồng."
            : "Đã nhận phòng và kích hoạt hợp đồng.");
    }

    private ContractVersion NewVersion(int no, ContractVersionKind kind, ContractTermsInput t) => new()
    {
        VersionNo = no, Kind = kind, EffectiveFrom = t.StartDate, StartDate = t.StartDate, EndDate = t.EndDate, DurationMonths = t.DurationMonths,
        MonthlyRent = t.MonthlyRent, Deposit = t.Deposit, ServiceFee = t.ServiceFee, FixUtilityPrices = t.FixUtilityPrices,
        ElectricityPrice = t.FixUtilityPrices ? t.ElectricityPrice : 0, WaterPrice = t.FixUtilityPrices ? t.WaterPrice : 0,
        PaymentDay = t.PaymentDay, Note = t.Note?.Trim(), CreatedAt = Now, CreatedBy = User.ActorName
    };

    private static AssetCheckItem CopyCheck(AssetCheckItem a) =>
        new() { AssetId = a.AssetId, AssetName = a.AssetName, Present = a.Present, Condition = a.Condition, Note = a.Note?.Trim() };

    private void RecordAssets(IEnumerable<AssetCheckItem> checks, AssetEventType type, int occupancyId, string description)
    {
        foreach (var check in checks)
        {
            if (Data.Assets.GetById(check.AssetId) is not { } asset) continue;
            var changed = asset.Condition != check.Condition;
            asset.Condition = check.Condition;
            asset.History.Add(new AssetHistoryEntry
            {
                At = Now, Type = type, Actor = User.ActorName, OccupancyId = occupancyId, Condition = check.Condition,
                Description = description + (check.Present ? "" : " — THIẾU khi kiểm kê") + (changed ? $" — tình trạng: {StatusMapper.Map(check.Condition).Label}" : "")
                              + (string.IsNullOrWhiteSpace(check.Note) ? "" : $" ({check.Note.Trim()})")
            });
        }
    }

    // ───────────── Trả phòng ─────────────

    public async Task<CheckOutContext?> GetCheckOutContextAsync(int occupancyId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.8);
        return Data.Read(() =>
        {
            var rm = Mapper();
            var occ = rm.Occupancies.GetById(occupancyId);
            if (occ is null || !occ.IsActive || !InScope(rm.Rooms[occ.RoomId].PropertyId)) return null;
            var contract = rm.ContractOf(occ);
            var period = BillingMonth.FromDate(Today);
            return new CheckOutContext(rm.ToInfo(occ), contract is null ? null : rm.ToSummary(contract), Handover(rm, occ.RoomId, Today),
                rm.PricesForRoom(rm.Rooms[occ.RoomId], Today), RegularInvoiceExists(rm, occ.Id, period));
        });
    }

    private static bool RegularInvoiceExists(DtoMapper rm, int occupancyId, BillingMonth period) =>
        rm.Invoices.Find(i => i.OccupancyId == occupancyId && i.Period == period && i.Status != InvoiceStatus.Cancelled && !i.IsSettlement).Any();

    public SettlementPreview PreviewCheckOut(CheckOutInput input) => Data.Read(() =>
    {
        var rm = Mapper();
        var occ = rm.Occupancies.GetById(input.OccupancyId) ?? throw new InvalidOperationException("Không tìm thấy lưu trú.");
        var plan = Settle(rm, occ, input.CheckOutDate, input.ElectricityReading, input.WaterReading, input.Charges);
        return BuildPreview(rm, occ, plan, input.OffsetDeposit);
    });

    /// <summary>Kết quả tính hóa đơn quyết toán (chưa ghi).</summary>
    private sealed record SettlementPlan(List<InvoiceItem> Items, BillingMonth Period, bool PeriodAlreadyInvoiced, List<string> Notes)
    {
        public decimal Total => Math.Max(0, Items.Sum(i => i.Amount));
    }

    /// <summary>
    /// Hóa đơn quyết toán tới ngày rời phòng:
    /// · kỳ của ngày rời CHƯA có hóa đơn định kỳ → tiền phòng/phí tính theo ngày ở thực tế + điện nước tới chỉ số bàn giao + phí phát sinh;
    /// · kỳ đó ĐÃ có hóa đơn định kỳ → chỉ điện nước phát sinh từ chỉ số gần nhất + phí phát sinh (không tự hoàn tiền phòng — điều chỉnh có lý do ở Hóa đơn).
    /// Điện nước luôn tính từ chỉ số gần nhất của công tơ (kỳ hoặc bàn giao) để không tính trùng.
    /// </summary>
    private SettlementPlan Settle(DtoMapper rm, Occupancy occ, DateOnly endDate, decimal elecReading, decimal waterReading, IReadOnlyList<ChargeLine> charges)
    {
        var room = rm.Rooms[occ.RoomId];
        var period = BillingMonth.FromDate(endDate);
        var invoiced = RegularInvoiceExists(rm, occ.Id, period);
        var tariff = TariffResolver.EffectiveTariff(Data.Tariffs.Find(t => t.PropertyId == room.PropertyId), period.FirstDay);
        var contract = rm.ContractOf(occ);
        var termsDate = occ.CheckInDate > period.FirstDay ? occ.CheckInDate : period.FirstDay;
        var terms = contract is not null && contract.StartDate <= endDate ? contract.VersionAt(termsDate) : null;
        var prices = TariffResolver.Resolve(room, tariff, terms, terms is null ? null : contract!.Code);
        var elec = new MeterUsage(rm.LastMeterValue(room.Id, MeterKind.Electricity), elecReading);
        var water = new MeterUsage(rm.LastMeterValue(room.Id, MeterKind.Water), waterReading);
        var manual = charges.Where(c => c.Amount > 0).Select(c => new ManualCharge(InvoiceItemKind.Surcharge, c.Description.Trim(), c.Amount)).ToList();
        var notes = new List<string>();

        List<InvoiceItem> items;
        if (!invoiced)
        {
            var chargedOneTime = rm.Invoices.Find(i => i.OccupancyId == occ.Id && i.Status == InvoiceStatus.Issued)
                .SelectMany(i => i.Items).Where(i => i.Kind == InvoiceItemKind.OneTimeFee && i.SourceFeeKey is not null).Select(i => i.SourceFeeKey!).ToHashSet();
            var result = BillingCalculator.Calculate(new BillingInput(period, prices, occ.CheckInDate, endDate, elec, water, occ.OccupantCountOn(endDate),
                occ.FeeQuantities, chargedOneTime, Data.Settings.Billing.ProrateFirstAndLastMonth, manual));
            items = result.Items;
            notes.AddRange(result.Notes);
            notes.Add($"Kỳ {period.Label} chưa lập hóa đơn — tiền phòng & phí tính {result.BilledDays}/{result.DaysInMonth} ngày đến ngày rời phòng.");
        }
        else
        {
            var only = BillingCalculator.Calculate(new BillingInput(period, prices, occ.CheckInDate, endDate, elec, water, occ.OccupantCountOn(endDate),
                Prorate: true, ManualCharges: manual));
            items = only.Items.Where(i => i.Kind is InvoiceItemKind.Electricity or InvoiceItemKind.Water or InvoiceItemKind.Surcharge).ToList();
            notes.Add($"Kỳ {period.Label} đã lập hóa đơn định kỳ (tiền phòng cả tháng) — hóa đơn quyết toán chỉ gồm điện nước phát sinh và phí phát sinh. " +
                      "Nếu hoàn tiền phòng những ngày không ở, lập điều chỉnh giảm có lý do trên hóa đơn kỳ đó.");
        }
        return new SettlementPlan(items, period, invoiced, notes);
    }

    private static SettlementPreview BuildPreview(DtoMapper rm, Occupancy occ, SettlementPlan plan, bool offsetDeposit, bool keepDeposit = false)
    {
        var unpaid = rm.Invoices.Find(i => i.OccupancyId == occ.Id).Where(i => rm.Ledger.Outstanding(i) > 0).OrderBy(i => i.DueDate).Select(rm.ToRow).ToList();
        var unpaidTotal = unpaid.Sum(i => i.Outstanding);
        var held = rm.DepositOf(occ).Held;
        var debts = unpaidTotal + plan.Total;
        var offset = offsetDeposit && !keepDeposit ? Math.Min(held, debts) : 0;
        var notes = new List<string>(plan.Notes);
        if (!offsetDeposit && held > 0 && !keepDeposit) notes.Add("Không cấn trừ cọc: toàn bộ công nợ giữ nguyên, tiền cọc hoàn đủ (hoặc giữ chờ xử lý).");
        if (debts - offset > 0) notes.Add($"Sau cấn trừ khách còn nợ {Money.Format(debts - offset)} — tiếp tục theo dõi ở Công nợ.");
        return new SettlementPreview
        {
            FinalInvoiceLines = plan.Items.Select(i => new SettlementLine(i.Description, i.Amount, i.Detail)).ToList(),
            FinalInvoiceTotal = plan.Total,
            UnpaidInvoices = unpaid,
            UnpaidTotal = unpaidTotal,
            DepositHeld = held,
            Offset = offset,
            Refund = keepDeposit ? 0 : held - offset,
            RemainingDebt = debts - offset,
            Notes = notes
        };
    }

    public async Task<OperationResult> CheckOutAsync(CheckOutInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageOccupancy) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 1.6);
        var rm = Mapper();
        var occ = Data.Occupancies.GetById(input.OccupancyId);
        if (occ is null || !occ.IsActive || !InScope(rm.Rooms[occ.RoomId].PropertyId)) return OperationResult.Fail("Không tìm thấy lưu trú đang hiệu lực.");
        var room = Data.Rooms.GetById(occ.RoomId)!;
        var tenant = Data.Tenants.GetById(occ.TenantId)!;

        var errors = new ValidationBag();
        if (input.CheckOutDate < occ.CheckInDate) errors.Add("CheckOutDate", "Ngày trả phòng không được trước ngày nhận phòng.");
        if (input.CheckOutDate > Today) errors.Add("CheckOutDate", "Chỉ ghi nhận trả phòng đã diễn ra (ngày trả phòng ≤ hôm nay).");
        ValidateReadings(rm, room.Id, input.ElectricityReading, input.WaterReading, errors, "ElectricityReading", "WaterReading");
        ValidateCharges(input.Charges, errors);
        if (input.RoomStatusAfter is not (RoomStatus.Available or RoomStatus.Maintenance)) errors.Add("RoomStatusAfter", "Sau trả phòng, phòng chỉ có thể Còn trống hoặc Bảo trì.");
        if (input.RoomStatusAfter == RoomStatus.Maintenance && string.IsNullOrWhiteSpace(input.RoomStatusNote)) errors.Add("RoomStatusNote", "Vui lòng ghi lý do bảo trì.");
        if (input.Assets.Any(a => !a.Present && string.IsNullOrWhiteSpace(a.Note))) errors.Add("Assets", "Tài sản thiếu khi bàn giao cần ghi chú.");
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);

        var plan = Settle(rm, occ, input.CheckOutDate, input.ElectricityReading, input.WaterReading, input.Charges);
        var preview = BuildPreview(rm, occ, plan, input.OffsetDeposit);
        var contract = occ.ContractId is { } cid ? Data.Contracts.GetById(cid) : null;

        Data.Write(() =>
        {
            var final = plan.Items.Count > 0 ? CreateSettlementInvoice(occ, room, contract, plan, input.CheckOutDate, "Hóa đơn quyết toán khi trả phòng") : null;
            ApplyDepositSettlement(occ, contract, preview.Offset, final, input.RefundNow ? preview.Refund : 0, input.RefundMethod, "trả phòng");

            occ.Status = OccupancyStatus.Ended;
            occ.CheckOutDate = input.CheckOutDate;
            occ.EndReason = OccupancyEndReason.CheckOut;
            occ.CheckOutHandover = new HandoverRecord
            {
                Date = input.CheckOutDate, ElectricityReading = input.ElectricityReading, WaterReading = input.WaterReading,
                Assets = input.Assets.Select(CopyCheck).ToList(), Charges = input.Charges.Where(c => c.Amount > 0).Select(c => new ChargeLine { Description = c.Description.Trim(), Amount = c.Amount }).ToList(),
                Note = input.Note?.Trim(), RecordedBy = User.ActorName, RecordedAt = Now
            };
            foreach (var co in occ.CoResidents.Where(c => c.ToDate is null || c.ToDate > input.CheckOutDate)) co.ToDate = input.CheckOutDate;

            if (input.TerminateContract && contract is { Status: ContractStatus.Active or ContractStatus.Expired })
            {
                contract.Status = ContractStatus.Terminated;
                contract.TerminatedOn = input.CheckOutDate;
                contract.TerminationReason = "Kết thúc khi khách trả phòng";
            }

            room.Status = input.RoomStatusAfter;
            room.StatusNote = input.RoomStatusAfter == RoomStatus.Available ? null : input.RoomStatusNote?.Trim();
            RecordAssets(input.Assets, AssetEventType.CheckOut, occ.Id, $"Kiểm kê khi {tenant.FullName} trả phòng");

            Audit("Trả phòng", EntityKind.Occupancy, occ.Id, $"{tenant.FullName} · phòng {room.Code}",
                $"Trả phòng {DateFormats.Date(input.CheckOutDate)}; quyết toán {Money.Format(plan.Total)}; cấn trừ cọc {Money.Format(preview.Offset)}; " +
                $"{(input.RefundNow ? "hoàn cọc " + Money.Format(preview.Refund) : "cọc còn giữ " + Money.Format(preview.Refund))}; " +
                $"{(input.TerminateContract && contract is not null ? "đã kết thúc " + contract.Code : "chưa kết thúc hợp đồng")}",
                room.PropertyId, input.Note);
        }, EntityKind.Occupancy, EntityKind.Room, EntityKind.Contract, EntityKind.Deposit, EntityKind.Invoice, EntityKind.Payment, EntityKind.Tenant, EntityKind.Asset);

        return OperationResult.Ok(preview.RemainingDebt > 0
            ? $"Đã trả phòng {room.Code}. Khách còn nợ {Money.Format(preview.RemainingDebt)}."
            : $"Đã trả phòng {room.Code}.");
    }

    private static void ValidateReadings(DtoMapper rm, int roomId, decimal elec, decimal water, ValidationBag errors, string elecField, string waterField)
    {
        var lastE = rm.LastMeterValue(roomId, MeterKind.Electricity);
        var lastW = rm.LastMeterValue(roomId, MeterKind.Water);
        if (!Validators.IsWhole(elec)) errors.Add(elecField, "Chỉ số điện phải là số nguyên, ví dụ 428.");
        if (!Validators.IsWhole(water)) errors.Add(waterField, "Chỉ số nước phải là số nguyên, ví dụ 28.");
        if (elec < lastE) errors.Add(elecField, $"Chỉ số điện không được nhỏ hơn chỉ số gần nhất ({Money.FormatNumber(lastE)}).");
        if (water < lastW) errors.Add(waterField, $"Chỉ số nước không được nhỏ hơn chỉ số gần nhất ({Money.FormatNumber(lastW)}).");
    }

    private static void ValidateCharges(IReadOnlyList<ChargeLine> charges, ValidationBag errors)
    {
        if (charges.Any(c => c.Amount < 0)) errors.Add("Charges", "Phí phát sinh không được âm.");
        if (charges.Any(c => c.Amount > 0 && string.IsNullOrWhiteSpace(c.Description))) errors.Add("Charges", "Phí phát sinh cần ghi nội dung.");
    }

    private Invoice CreateSettlementInvoice(Occupancy occ, Room room, Contract? contract, SettlementPlan plan, DateOnly date, string note) =>
        Data.Invoices.Add(new Invoice
        {
            Code = Data.NextCode("INV", plan.Period), PropertyId = room.PropertyId, RoomId = room.Id, TenantId = occ.TenantId, OccupancyId = occ.Id,
            ContractId = contract?.Id, Period = plan.Period, IssueDate = date, DueDate = date, Status = InvoiceStatus.Issued, Items = plan.Items,
            CreatedAt = Now, IssuedAt = Now, CreatedBy = User.ActorName, IsSettlement = true, Note = note
        });

    /// <summary>
    /// Cấn trừ cọc vào công nợ (giao dịch phương thức “cấn trừ cọc”, phân bổ hóa đơn đến hạn trước) + ghi sổ cọc; hoàn phần còn lại nếu chọn.
    /// </summary>
    private void ApplyDepositSettlement(Occupancy occ, Contract? contract, decimal offset, Invoice? final, decimal refund, PaymentMethod refundMethod, string reason)
    {
        if (offset > 0)
        {
            var ledger = Mapper().Ledger;
            var targets = Data.Invoices.Find(i => i.OccupancyId == occ.Id && i.Status == InvoiceStatus.Issued).OrderBy(i => i.DueDate).ThenBy(i => i.Id).ToList();
            var remaining = offset;
            var allocations = new List<PaymentAllocation>();
            foreach (var invoice in targets)
            {
                if (remaining <= 0) break;
                var due = ledger.Outstanding(invoice);
                if (due <= 0) continue;
                var amount = Math.Min(due, remaining);
                allocations.Add(new PaymentAllocation { InvoiceId = invoice.Id, Amount = amount });
                remaining -= amount;
            }
            var payment = Data.Payments.Add(new Payment
            {
                Code = Data.NextCode("PT", BillingMonth.FromDate(Today)), TenantId = occ.TenantId, RoomId = occ.RoomId, PropertyId = Data.Rooms.GetById(occ.RoomId)?.PropertyId,
                ReceivedAt = Now, Amount = offset - remaining, Method = PaymentMethod.DepositOffset, Note = $"Cấn trừ tiền cọc khi {reason}",
                RecordedBy = User.ActorName, RecordedAt = Now, Allocations = allocations, IdempotencyKey = $"deposit-offset-{occ.Id}-{reason}"
            });
            Data.Deposits.Add(new DepositTransaction
            {
                Code = Data.NextCode("COC", BillingMonth.FromDate(Today), 3), TenantId = occ.TenantId, RoomId = occ.RoomId, ContractId = contract?.Id,
                OccupancyId = occ.Id, Type = DepositTxnType.Deduction, Amount = payment.Amount, Date = Now,
                Note = $"Cấn trừ vào công nợ khi {reason}" + (final is null ? "" : $" (gồm hóa đơn quyết toán {final.Code})"),
                RecordedBy = User.ActorName, RelatedPaymentId = payment.Id, RelatedInvoiceId = final?.Id
            });
        }
        if (refund > 0)
            Data.Deposits.Add(new DepositTransaction
            {
                Code = Data.NextCode("COC", BillingMonth.FromDate(Today), 3), TenantId = occ.TenantId, RoomId = occ.RoomId, ContractId = contract?.Id,
                OccupancyId = occ.Id, Type = DepositTxnType.Refund, Amount = refund, Date = Now, Method = refundMethod,
                Note = $"Hoàn cọc khi {reason}", RecordedBy = User.ActorName
            });
    }

    // ───────────── Chuyển phòng ─────────────

    public SettlementPreview PreviewTransfer(TransferInput input) => Data.Read(() =>
    {
        var rm = Mapper();
        var occ = rm.Occupancies.GetById(input.OccupancyId) ?? throw new InvalidOperationException("Không tìm thấy lưu trú.");
        var plan = Settle(rm, occ, input.TransferDate.AddDays(-1), input.OldElectricity, input.OldWater, input.Charges);
        var preview = BuildPreview(rm, occ, plan, offsetDeposit: false, keepDeposit: true);
        var held = preview.DepositHeld;
        var notes = preview.Notes.ToList();
        notes.Add($"Tiền cọc đang giữ {Money.Format(held)} được chuyển sang đợt ở phòng mới (không hoàn, không cấn trừ).");
        var required = input.NewTerms.Deposit;
        if (required > held + input.AdditionalDeposit)
            notes.Add($"Cọc phòng mới {Money.Format(required)} — còn thiếu {Money.Format(required - held - input.AdditionalDeposit)} sau khi nộp thêm.");
        else if (held > required)
            notes.Add($"Cọc đang giữ cao hơn cọc phòng mới {Money.Format(held - required)} — có thể hoàn phần chênh ở Sổ tiền cọc.");
        return new SettlementPreview
        {
            FinalInvoiceLines = preview.FinalInvoiceLines, FinalInvoiceTotal = preview.FinalInvoiceTotal, UnpaidInvoices = preview.UnpaidInvoices,
            UnpaidTotal = preview.UnpaidTotal, DepositHeld = held, Offset = 0, Refund = 0, RemainingDebt = preview.UnpaidTotal + preview.FinalInvoiceTotal, Notes = notes
        };
    });

    public async Task<OperationResult<int>> TransferAsync(TransferInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageOccupancy) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct, 1.8);
        var rm = Mapper();
        var occ = Data.Occupancies.GetById(input.OccupancyId);
        if (occ is null || !occ.IsActive || !InScope(rm.Rooms[occ.RoomId].PropertyId)) return OperationResult<int>.Fail("Không tìm thấy lưu trú đang hiệu lực.");
        var oldRoom = Data.Rooms.GetById(occ.RoomId)!;
        var tenant = Data.Tenants.GetById(occ.TenantId)!;
        var target = Data.Rooms.GetById(input.TargetRoomId);

        var errors = new ValidationBag();
        if (target is null || !InScope(target.PropertyId)) errors.Add("TargetRoomId", "Vui lòng chọn phòng mới.");
        else if (target.Id == oldRoom.Id) errors.Add("TargetRoomId", "Phòng mới phải khác phòng hiện tại.");
        else if (GetRoomOptions(null).FirstOrDefault(o => o.Id == target.Id) is { Selectable: false } blocked) errors.Add("TargetRoomId", $"Không chuyển vào phòng {target.Code}: {blocked.BlockReason}.");
        else if (occ.OccupantCountOn(input.TransferDate) > target.Capacity) errors.Add("TargetRoomId", $"Phòng {target.Code} tối đa {target.Capacity} người — đang có {occ.OccupantCountOn(input.TransferDate)} người ở.");
        if (input.TransferDate <= occ.CheckInDate) errors.Add("TransferDate", "Ngày chuyển phải sau ngày nhận phòng hiện tại.");
        if (input.TransferDate > Today) errors.Add("TransferDate", "Chỉ ghi nhận chuyển phòng đã diễn ra (ngày chuyển ≤ hôm nay).");
        ValidateReadings(rm, oldRoom.Id, input.OldElectricity, input.OldWater, errors, "OldElectricity", "OldWater");
        if (target is not null) ValidateReadings(rm, target.Id, input.NewElectricity, input.NewWater, errors, "NewElectricity", "NewWater");
        ValidateCharges(input.Charges, errors);
        ContractService.ValidateTerms(input.NewTerms, errors, Today);
        if (input.AdditionalDeposit < 0) errors.Add("AdditionalDeposit", "Tiền cọc nộp thêm không được âm.");
        if (input.OldRoomStatusAfter is not (RoomStatus.Available or RoomStatus.Maintenance)) errors.Add("OldRoomStatusAfter", "Phòng cũ chỉ có thể Còn trống hoặc Bảo trì.");
        if (input.OldRoomStatusAfter == RoomStatus.Maintenance && string.IsNullOrWhiteSpace(input.OldRoomStatusNote)) errors.Add("OldRoomStatusNote", "Vui lòng ghi lý do bảo trì.");
        if (errors.HasErrors) return OperationResult<int>.Fail(errors.Errors);

        var leaveDate = input.TransferDate.AddDays(-1);
        var plan = Settle(rm, occ, leaveDate, input.OldElectricity, input.OldWater, input.Charges);
        var held = rm.DepositOf(occ).Held;
        var oldContract = occ.ContractId is { } cid ? Data.Contracts.GetById(cid) : null;

        var newId = Data.Write(() =>
        {
            if (plan.Items.Count > 0) CreateSettlementInvoice(occ, oldRoom, oldContract, plan, leaveDate, $"Hóa đơn chốt phòng {oldRoom.Code} khi chuyển sang {target!.Code}");

            var next = Data.Occupancies.Add(new Occupancy
            {
                RoomId = target!.Id, TenantId = tenant.Id, CheckInDate = input.TransferDate, Status = OccupancyStatus.Active, TransferredFromId = occ.Id,
                CoResidents = occ.CoResidents.Where(c => c.IsActiveOn(leaveDate)).Select(c => new CoResident
                {
                    FullName = c.FullName, Phone = c.Phone, IdNumber = c.IdNumber, Relationship = c.Relationship, FromDate = input.TransferDate
                }).ToList(),
                FeeQuantities = new Dictionary<string, decimal>(occ.FeeQuantities),
                CheckInHandover = new HandoverRecord
                {
                    Date = input.TransferDate, ElectricityReading = input.NewElectricity, WaterReading = input.NewWater, RecordedBy = User.ActorName, RecordedAt = Now,
                    Assets = Data.Assets.Find(a => a.RoomId == target.Id && a.Condition != AssetCondition.Disposed)
                        .Select(a => new AssetCheckItem { AssetId = a.Id, AssetName = a.Name, Condition = a.Condition }).ToList(),
                    Note = $"Bàn giao khi chuyển từ phòng {oldRoom.Code}"
                },
                Note = input.Note?.Trim()
            });

            occ.Status = OccupancyStatus.Ended;
            occ.CheckOutDate = leaveDate;
            occ.EndReason = OccupancyEndReason.Transfer;
            occ.TransferredToId = next.Id;
            occ.CheckOutHandover = new HandoverRecord
            {
                Date = leaveDate, ElectricityReading = input.OldElectricity, WaterReading = input.OldWater, RecordedBy = User.ActorName, RecordedAt = Now,
                Charges = input.Charges.Where(c => c.Amount > 0).Select(c => new ChargeLine { Description = c.Description.Trim(), Amount = c.Amount }).ToList(),
                Note = $"Chuyển sang phòng {target.Code}"
            };
            foreach (var co in occ.CoResidents.Where(c => c.ToDate is null || c.ToDate > leaveDate)) co.ToDate = leaveDate;

            var newContract = Data.Contracts.Add(new Contract
            {
                Code = Data.NextCode("HDT", BillingMonth.FromDate(Today), 3), TenantId = tenant.Id, RoomId = target.Id, PropertyId = target.PropertyId,
                OccupancyId = next.Id, Status = ContractStatus.Active, CreatedAt = Now, CreatedBy = User.ActorName, SignedOn = input.TransferDate, ActivatedOn = Today,
                Terms = oldContract?.Terms ?? new ContractService(Data, User, Clock).DefaultTerms, PreviousContractId = oldContract?.Id,
                Versions = [NewVersion(1, ContractVersionKind.Original, input.NewTerms)]
            });
            next.ContractId = newContract.Id;
            if (oldContract is { Status: ContractStatus.Active or ContractStatus.Expired })
            {
                oldContract.Status = ContractStatus.Terminated;
                oldContract.TerminatedOn = leaveDate;
                oldContract.TerminationReason = $"Chuyển sang phòng {target.Code} (hợp đồng mới {newContract.Code})";
            }

            if (held > 0)
            {
                Data.Deposits.Add(new DepositTransaction
                {
                    Code = Data.NextCode("COC", BillingMonth.FromDate(Today), 3), TenantId = tenant.Id, RoomId = oldRoom.Id, ContractId = oldContract?.Id,
                    OccupancyId = occ.Id, Type = DepositTxnType.TransferOut, Amount = held, Date = Now, Note = $"Chuyển cọc sang phòng {target.Code}", RecordedBy = User.ActorName
                });
                Data.Deposits.Add(new DepositTransaction
                {
                    Code = Data.NextCode("COC", BillingMonth.FromDate(Today), 3), TenantId = tenant.Id, RoomId = target.Id, ContractId = newContract.Id,
                    OccupancyId = next.Id, Type = DepositTxnType.TransferIn, Amount = held, Date = Now, Note = $"Nhận cọc chuyển từ phòng {oldRoom.Code}", RecordedBy = User.ActorName
                });
            }
            if (input.AdditionalDeposit > 0)
                Data.Deposits.Add(new DepositTransaction
                {
                    Code = Data.NextCode("COC", BillingMonth.FromDate(Today), 3), TenantId = tenant.Id, RoomId = target.Id, ContractId = newContract.Id,
                    OccupancyId = next.Id, Type = DepositTxnType.Received, Amount = input.AdditionalDeposit, Date = Now, Method = input.DepositMethod,
                    Note = "Nộp bổ sung cọc theo phòng mới", RecordedBy = User.ActorName
                });

            oldRoom.Status = input.OldRoomStatusAfter;
            oldRoom.StatusNote = input.OldRoomStatusAfter == RoomStatus.Available ? null : input.OldRoomStatusNote?.Trim();
            target.Status = RoomStatus.Occupied;
            target.StatusNote = null;
            foreach (var reservation in Data.Reservations.Find(r => r.RoomId == target.Id && r.Status == ReservationStatus.Active))
            {
                reservation.Status = ReservationStatus.Converted;
                reservation.TenantId = tenant.Id;
            }
            RecordAssets(next.CheckInHandover!.Assets, AssetEventType.CheckIn, next.Id, $"Bàn giao cho {tenant.FullName} khi chuyển phòng");

            Audit("Chuyển phòng", EntityKind.Occupancy, next.Id, $"{tenant.FullName} · {oldRoom.Code} → {target.Code}",
                $"Chuyển ngày {DateFormats.Date(input.TransferDate)}; hóa đơn chốt phòng cũ {Money.Format(plan.Total)}; cọc chuyển {Money.Format(held)}, nộp thêm {Money.Format(input.AdditionalDeposit)}; hợp đồng mới {newContract.Code}",
                target.PropertyId, input.Note);
            return next.Id;
        }, EntityKind.Occupancy, EntityKind.Room, EntityKind.Contract, EntityKind.Deposit, EntityKind.Invoice, EntityKind.Tenant, EntityKind.Asset);

        return OperationResult<int>.Ok(newId, $"Đã chuyển {tenant.FullName} từ {oldRoom.Code} sang {target!.Code}.");
    }
}
