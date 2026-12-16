using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.MockData;

public sealed partial class DemoSeeder
{
    private enum PayProfile { Good, Late, Partial, Problem, ProblemPartial, Settled }

    private sealed class RentalPlan
    {
        public required Occupancy Occupancy { get; init; }
        public required PayProfile Profile { get; init; }
        public Contract? Contract { get; set; }
        public HashSet<string> ChargedOneTime { get; } = [];
        public decimal ElecBase { get; init; }
        public decimal WaterPerPerson { get; init; }
        public List<ManualCharge> FirstInvoiceCharges { get; } = [];
        public List<ManualCharge> FinalInvoiceCharges { get; } = [];
    }

    private readonly List<RentalPlan> _plans = [];

    // ───────────────────────── Khách thuê ─────────────────────────

    private void SeedTenants()
    {
        (string Name, Gender G, int Year, string Job)[] people =
        [
            ("Nguyễn Văn An", Gender.Male, 1990, "Kỹ sư phần mềm"),
            ("Trần Thị Bích Ngọc", Gender.Female, 1996, "Nhân viên ngân hàng"),
            ("Lê Hoàng Phúc", Gender.Male, 1998, "Nhân viên kinh doanh"),
            ("Phạm Minh Châu", Gender.Female, 1994, "Giáo viên"),
            ("Võ Thanh Tùng", Gender.Male, 1992, "Tài xế công nghệ"),
            ("Đặng Ngọc Hân", Gender.Female, 2000, "Sinh viên cao học"),
            ("Bùi Quốc Khánh", Gender.Male, 1997, "Thiết kế đồ họa"),
            ("Huỳnh Mai Anh", Gender.Female, 1993, "Dược sĩ"),
            ("Ngô Đức Thịnh", Gender.Male, 1995, "Kinh doanh tự do"),
            ("Mai Phương Thảo", Gender.Female, 1991, "Kế toán"),
            ("Đinh Công Minh", Gender.Male, 1999, "Kỹ thuật viên"),
            ("Hoàng Gia Huy", Gender.Male, 1996, "Nhân viên IT"),
            ("Phan Thị Kim Oanh", Gender.Female, 1989, "Buôn bán"),
            ("Tạ Quang Vinh", Gender.Male, 2001, "Sinh viên"),
            ("Lâm Nhật Hào", Gender.Male, 1993, "Kiến trúc sư"),
            ("Châu Bảo Ngọc", Gender.Female, 1998, "Biên tập viên"),
            ("Kiều Minh Đức", Gender.Male, 1990, "Bác sĩ"),
            ("Dương Thùy Linh", Gender.Female, 2002, "Nhân viên marketing"),
            ("La Văn Khôi", Gender.Male, 1988, "Hướng dẫn viên du lịch"),
            ("Từ Ngọc Diệp", Gender.Female, 1997, "Nhân viên khách sạn"),
            ("Lý Minh Tuấn", Gender.Male, 1994, "Nhân viên văn phòng"),
            ("Trịnh Thu Trang", Gender.Female, 1999, "Chuyên viên nhân sự"),
            ("Đỗ Khánh Linh", Gender.Female, 2000, "Nhân viên thiết kế"),
            ("Bùi Thanh Sơn", Gender.Male, 1995, "Kỹ sư xây dựng"),
        ];

        for (var i = 0; i < people.Length; i++)
        {
            var (name, gender, year, job) = people[i];
            var ascii = TextSearch.Normalize(name).Split(' ');
            var verified = i % 5 != 3 && i < 22;
            var tenant = Add(store.Tenants, new Tenant
            {
                Code = $"KH-{i + 1:0000}",
                FullName = name,
                Gender = gender,
                DateOfBirth = new DateOnly(year, Next(1, 12), Next(1, 28)),
                Phone = $"0900 000 {i + 110:000}",
                Email = $"{ascii[^1]}.{ascii[0]}{i + 1}@mail.test",
                IdType = i == 18 ? IdDocumentType.Passport : IdDocumentType.Cccd,
                IdNumber = i == 18 ? $"P99{Next(100000, 999999)}" : $"099{(gender == Gender.Male ? 2 : 3)}{year % 100:00}{Next(100000, 999999)}",
                IdIssuedOn = new DateOnly(Math.Max(2021, year + 18), Next(1, 12), Next(1, 28)),
                IdIssuedPlace = "Cục Cảnh sát QLHC về TTXH (demo)",
                PermanentAddress = Pick(["Xã Demo, Tỉnh Đồng Tháp", "Phường Demo, TP. Huế", "Xã Demo, Tỉnh Nghệ An", "Phường Demo, Tỉnh Khánh Hòa", "Xã Demo, Tỉnh An Giang"]),
                Occupation = job,
                EmergencyContactName = gender == Gender.Male ? "Người thân (demo)" : "Người thân (demo)",
                EmergencyContactPhone = $"0900 000 {i + 610:000}",
                IdFrontImage = "demo:id-front",
                IdBackImage = i % 7 == 2 ? null : "demo:id-back",
                Verification = verified ? VerificationStatus.Verified : (i >= 22 ? VerificationStatus.Unverified : VerificationStatus.Pending),
                VerifiedBy = verified ? _manager.FullName : null,
                CreatedAt = _now.AddMonths(-24)
            });
            if (verified) tenant.VerifiedAt = tenant.CreatedAt.AddDays(1);
            _tenants.Add(tenant);
        }

        _tenants[22].CreatedAt = _now.AddDays(-4).AddHours(-3);
        _tenants[23].CreatedAt = _now.AddDays(-1).AddHours(-2);
        _tenants[23].Note = "Đang tìm phòng studio khu Bình Thạnh, dự kiến vào ở tháng tới.";
        _tenants[0].Vehicles = ["59X1-000.01"];
        _tenants[4].Vehicles = ["59X1-000.05", "59X1-000.15"];
        _tenants[7].Vehicles = ["59X1-000.08"];
        _tenants[8].Vehicles = ["59X1-000.09"];
    }

    // ───────────────────────── Đợt thuê, hợp đồng, cọc, hóa đơn ─────────────────────────

    private void SeedRentals()
    {
        // (phòng, khách, số tháng trước, ngày, số người ở cùng, thời hạn HĐ (0 = chưa có HĐ), hồ sơ thanh toán)
        Plan("L101", 0, 18, 5, 1, 12, PayProfile.Good);
        Plan("L102", 1, 11, 1, 0, 12, PayProfile.Good);
        Plan("L103", 2, 7, 15, 1, 12, PayProfile.Late);
        Plan("L201", 3, 13, 1, 0, 12, PayProfile.Good);
        Plan("L202", 4, 11, 10, 2, 12, PayProfile.Problem);
        Plan("L203", 5, 6, 1, 0, 6, PayProfile.Good);
        Plan("L301", 6, 4, 20, 0, 12, PayProfile.Good);
        Plan("L302", 7, 16, 1, 1, 24, PayProfile.Good);
        Plan("L401", 8, 3, 1, 0, 0, PayProfile.Partial);
        Plan("R101", 9, 20, 5, 1, 12, PayProfile.Good);
        Plan("R102", 10, 8, 1, 0, 12, PayProfile.Late);
        Plan("R202", 12, 11, 5, 1, 12, PayProfile.ProblemPartial);
        Plan("R301", 13, 2, 10, 0, 6, PayProfile.Good);
        Plan("G101", 14, 15, 1, 1, 12, PayProfile.Good);
        Plan("G102", 15, 9, 12, 0, 12, PayProfile.Good);
        Plan("G201", 16, 6, 1, 1, 12, PayProfile.Late);
        Plan("G202", 17, 1, 15, 0, 12, PayProfile.Good);
        Plan("S101", 18, 4, 1, 1, 12, PayProfile.Good);
        Plan("S201", 19, 3, 10, 0, 6, PayProfile.Good);

        // Khách chuyển phòng: R203 → R201
        var huyOld = Plan("R203", 11, 14, 8, 0, 12, PayProfile.Good, end: MonthDay(5, 15), endReason: OccupancyEndReason.Transfer);
        var huyNew = Plan("R201", 11, 5, 16, 0, 12, PayProfile.Good, transferFrom: huyOld);

        // Khách đã trả phòng
        var tuan = Plan("L403", 20, 14, 1, 0, 12, PayProfile.Settled, end: MonthDay(2, 20), endReason: OccupancyEndReason.CheckOut);
        tuan.FinalInvoiceCharges.Add(new ManualCharge(InvoiceItemKind.Surcharge, "Bồi thường rèm cửa bị rách khi trả phòng", 300_000));
        var trang = Plan("G203", 21, 9, 1, 0, 12, PayProfile.Settled, end: MonthDay(1, 28), endReason: OccupancyEndReason.CheckOut);

        // Ưu đãi khai trương Sunrise cho hóa đơn đầu tiên
        foreach (var plan in _plans.Where(p => store.Rooms.First(r => r.Id == p.Occupancy.RoomId).PropertyId == _sunrise.Id))
            plan.FirstInvoiceCharges.Add(new ManualCharge(InvoiceItemKind.Discount, "Ưu đãi khai trương cơ sở Sunrise", 300_000));

        // Hợp đồng: phiên bản gia hạn/điều chỉnh
        Renew(_plans.First(p => Room(p).Code == "L101"), 12, 200_000, "Gia hạn 12 tháng, điều chỉnh giá theo giá niêm yết mới", _manager);
        Renew(_plans.First(p => Room(p).Code == "L201"), 6, 0, "Gia hạn thêm 6 tháng, giữ nguyên giá", _manager);
        var r101 = _plans.First(p => Room(p).Code == "R101");
        Renew(r101, 12, 0, "Gia hạn 12 tháng", _manager);
        AdjustPrice(r101, MonthDay(2, 1), 300_000, "Điều chỉnh giá sau khi lắp thêm máy lạnh mới (phụ lục số 01)");
        var g101 = _plans.First(p => Room(p).Code == "G101");
        g101.Contract!.Versions[0].FixUtilityPrices = true;
        g101.Contract.Versions[0].ElectricityPrice = 3_500;
        g101.Contract.Versions[0].WaterPrice = 25_000;
        g101.Contract.Versions[0].Note = "Đơn giá điện nước cố định theo thỏa thuận ký kết";
        Renew(g101, 12, 150_000, "Gia hạn 12 tháng; tiếp tục cố định đơn giá điện nước", _manager);

        // Kết thúc hợp đồng cho khách đã trả phòng/chuyển phòng
        Terminate(huyOld, MonthDay(5, 15), $"Khách chuyển sang phòng R201 (cùng cơ sở)");
        huyNew.Contract!.PreviousContractId = huyOld.Contract!.Id;
        Terminate(tuan, MonthDay(2, 20), "Hết hạn hợp đồng, khách không gia hạn");
        Terminate(trang, MonthDay(1, 28), "Khách chấm dứt trước hạn (chuyển công tác), đã báo trước 30 ngày");

        // Tiền cọc
        foreach (var plan in _plans) SeedDeposit(plan, huyOld, huyNew);

        // Hợp đồng nháp cho khách chưa nhận phòng (FLOW 02 có thể tiếp tục)
        var linh = _tenants[22];
        var s102 = _rooms["S102"];
        var draftStart = _today.AddDays(5);
        Add(store.Contracts, new Contract
        {
            Code = store.NextCode("HDT", BillingMonth.FromDate(_today), 3), TenantId = linh.Id, RoomId = s102.Id, PropertyId = s102.PropertyId,
            Status = ContractStatus.Draft, CreatedAt = _now.AddDays(-3), CreatedBy = _staffOps.FullName, Terms = DefaultTerms,
            Versions = [new ContractVersion
            {
                VersionNo = 1, Kind = ContractVersionKind.Original, EffectiveFrom = draftStart, StartDate = draftStart,
                EndDate = ContractRules.EndDate(draftStart, 12), DurationMonths = 12, MonthlyRent = s102.MonthlyRent, Deposit = s102.Deposit,
                ServiceFee = 200_000, PaymentDay = 10, CreatedAt = _now.AddDays(-3), CreatedBy = _staffOps.FullName,
                Note = "Chờ khách xác nhận và nộp cọc"
            }]
        });

        SimulateBilling();
    }

    private Room Room(RentalPlan plan) => store.Rooms.First(r => r.Id == plan.Occupancy.RoomId);

    private RentalPlan Plan(string roomCode, int tenantIndex, int monthsAgo, int day, int coResidents, int contractMonths, PayProfile profile,
        DateOnly? end = null, OccupancyEndReason? endReason = null, RentalPlan? transferFrom = null)
    {
        var room = _rooms[roomCode];
        var tenant = _tenants[tenantIndex];
        var checkIn = MonthDay(monthsAgo, day);
        var elecMeter = store.Meters.First(m => m.RoomId == room.Id && m.Kind == MeterKind.Electricity);
        var waterMeter = store.Meters.First(m => m.RoomId == room.Id && m.Kind == MeterKind.Water);
        var lastElec = store.Readings.Where(r => r.MeterId == elecMeter.Id).OrderBy(r => r.Period).LastOrDefault()?.CurrentValue ?? elecMeter.InitialReading;
        var lastWater = store.Readings.Where(r => r.MeterId == waterMeter.Id).OrderBy(r => r.Period).LastOrDefault()?.CurrentValue ?? waterMeter.InitialReading;

        var occupancy = Add(store.Occupancies, new Occupancy
        {
            RoomId = room.Id, TenantId = tenant.Id, CheckInDate = checkIn,
            TransferredFromId = transferFrom?.Occupancy.Id,
            CheckInHandover = new HandoverRecord
            {
                Date = checkIn, ElectricityReading = lastElec, WaterReading = lastWater, RecordedBy = _manager.FullName, RecordedAt = At(checkIn, 10),
                Assets = store.Assets.Where(a => a.RoomId == room.Id).Select(a => new AssetCheckItem { AssetId = a.Id, AssetName = a.Name, Condition = AssetCondition.Good }).ToList(),
                Note = transferFrom is null ? "Bàn giao phòng đầy đủ, khách đã kiểm tra." : "Bàn giao khi chuyển phòng."
            }
        });
        if (transferFrom is not null) transferFrom.Occupancy.TransferredToId = occupancy.Id;

        string[] relations = ["Vợ/chồng", "Bạn cùng phòng", "Em ruột", "Đồng nghiệp"];
        string[] coNames = ["Nguyễn Thị Hồng", "Trần Văn Lực", "Lê Thị Mỹ", "Phạm Văn Nam", "Võ Thị Lan", "Hồ Văn Tâm"];
        for (var i = 0; i < coResidents; i++)
        {
            occupancy.CoResidents.Add(new CoResident
            {
                FullName = coNames[(tenantIndex + i) % coNames.Length], Phone = $"0900 000 {700 + tenantIndex * 2 + i:000}",
                IdNumber = $"0991{Next(10, 99)}{Next(100000, 999999)}", Relationship = relations[(tenantIndex + i) % relations.Length], FromDate = checkIn
            });
        }

        if (tenant.Vehicles.Count > 0 && room.PropertyId == _lotus.Id)
            occupancy.FeeQuantities["lotus-parking"] = tenant.Vehicles.Count;

        if (end is not null)
        {
            occupancy.Status = OccupancyStatus.Ended;
            occupancy.CheckOutDate = end;
            occupancy.EndReason = endReason;
        }

        var plan = new RentalPlan
        {
            Occupancy = occupancy, Profile = profile,
            ElecBase = room.Type switch { RoomType.Penthouse or RoomType.Apartment => Next(170, 230), RoomType.Double => Next(140, 190), _ => Next(85, 150) },
            WaterPerPerson = Next(3, 5)
        };

        if (contractMonths > 0)
        {
            var contract = Add(store.Contracts, new Contract
            {
                Code = store.NextCode("HDT", BillingMonth.FromDate(checkIn), 3), TenantId = tenant.Id, RoomId = room.Id, PropertyId = room.PropertyId,
                OccupancyId = occupancy.Id, Status = ContractStatus.Active, CreatedAt = At(checkIn.AddDays(-2), 15), CreatedBy = _manager.FullName,
                SignedOn = checkIn.AddDays(-1), ActivatedOn = checkIn, Terms = DefaultTerms,
                Files = [new ContractFile { FileName = $"hop-dong-{room.Code.ToLowerInvariant()}-trang-1.jpg", Source = "demo:contract-1", AddedAt = At(checkIn, 11) }],
                Versions = [new ContractVersion
                {
                    VersionNo = 1, Kind = ContractVersionKind.Original, EffectiveFrom = checkIn, StartDate = checkIn,
                    EndDate = ContractRules.EndDate(checkIn, contractMonths), DurationMonths = contractMonths,
                    MonthlyRent = PriceAt(room, checkIn), Deposit = PriceAt(room, checkIn),
                    ServiceFee = ServiceFeeAt(room, checkIn), PaymentDay = 5, CreatedAt = At(checkIn.AddDays(-2), 15), CreatedBy = _manager.FullName
                }]
            });
            occupancy.ContractId = contract.Id;
            plan.Contract = contract;
        }

        if (occupancy.IsActive) room.Status = RoomStatus.Occupied;
        _plans.Add(plan);
        return plan;
    }

    /// <summary>Giá niêm yết tại thời điểm (dựa vào lịch sử giá phòng).</summary>
    private static decimal PriceAt(Room room, DateOnly date)
    {
        var change = room.PriceHistory.Where(c => c.EffectiveFrom > date).OrderBy(c => c.EffectiveFrom).FirstOrDefault();
        return change?.OldRent ?? room.MonthlyRent;
    }

    private decimal ServiceFeeAt(Room room, DateOnly date)
    {
        if (!room.InheritTariff && room.CustomTariff is not null) return room.CustomTariff.ServiceFee;
        return TariffResolver.EffectiveTariff(store.Tariffs.Where(t => t.PropertyId == room.PropertyId), date)?.Prices.ServiceFee ?? 0;
    }

    private void Renew(RentalPlan plan, int months, decimal rentIncrease, string note, AppUser by)
    {
        var contract = plan.Contract!;
        var last = contract.Current;
        var start = last.EndDate.AddDays(1);
        var v = last.CloneAs(contract.Versions.Count + 1, ContractVersionKind.Renewal);
        v.EffectiveFrom = start;
        v.StartDate = start;
        v.EndDate = ContractRules.EndDate(start, months);
        v.DurationMonths = months;
        v.MonthlyRent = last.MonthlyRent + rentIncrease;
        v.Note = note;
        v.CreatedAt = At(start.AddDays(-12), 10);
        v.CreatedBy = by.FullName;
        contract.Versions.Add(v);
        Audit(v.CreatedAt, by, "Gia hạn hợp đồng", EntityKind.Contract, contract.Id, contract.Code,
            $"Tạo phiên bản v{v.VersionNo}: {DateFormats.Date(v.StartDate)} – {DateFormats.Date(v.EndDate)}, giá {Money.Format(v.MonthlyRent)}",
            contract.PropertyId, before: $"Kết thúc {DateFormats.Date(last.EndDate)}", after: $"Kết thúc {DateFormats.Date(v.EndDate)}");
    }

    private void AdjustPrice(RentalPlan plan, DateOnly effective, decimal increase, string note)
    {
        var contract = plan.Contract!;
        var last = contract.Current;
        var v = last.CloneAs(contract.Versions.Count + 1, ContractVersionKind.PriceAdjustment);
        v.EffectiveFrom = effective;
        v.MonthlyRent = last.MonthlyRent + increase;
        v.Note = note;
        v.CreatedAt = At(effective.AddDays(-7), 14);
        v.CreatedBy = _owner.FullName;
        contract.Versions.Add(v);
    }

    private void Terminate(RentalPlan plan, DateOnly date, string reason)
    {
        var contract = plan.Contract!;
        contract.Status = ContractStatus.Terminated;
        contract.TerminatedOn = date;
        contract.TerminationReason = reason;
    }

    private void SeedDeposit(RentalPlan plan, RentalPlan transferOld, RentalPlan transferNew)
    {
        var occ = plan.Occupancy;
        var room = Room(plan);
        var required = plan.Contract?.Original.Deposit ?? room.Deposit;
        var date = At(occ.CheckInDate.AddDays(-1), 16);

        DepositTransaction Txn(DepositTxnType type, decimal amount, DateTime at, string note, PaymentMethod? method = PaymentMethod.BankTransfer, int? invoiceId = null) =>
            Add(store.Deposits, new DepositTransaction
            {
                Code = store.NextCode("COC", BillingMonth.FromDate(at), 3), TenantId = occ.TenantId, RoomId = occ.RoomId, ContractId = plan.Contract?.Id,
                OccupancyId = occ.Id, Type = type, Amount = amount, Date = at, Method = method, Note = note, RecordedBy = _accountant.FullName,
                RelatedInvoiceId = invoiceId
            });

        if (plan == transferNew)
        {
            var moved = store.Deposits.Where(d => d.OccupancyId == transferOld.Occupancy.Id).Sum(d => d.SignedAmount);
            Txn(DepositTxnType.TransferIn, moved, At(occ.CheckInDate, 9), $"Chuyển cọc từ phòng {Room(transferOld).Code}", null);
            if (required > moved) Txn(DepositTxnType.Received, required - moved, At(occ.CheckInDate, 10), "Nộp bổ sung cọc theo giá phòng mới");
            return;
        }

        var received = room.Code == "L301" ? Money.Round(required / 2) : required;
        Txn(DepositTxnType.Received, received, date,
            room.Code == "L301" ? "Khách nộp trước 50% tiền cọc, phần còn lại hẹn nộp sau" : "Nhận cọc khi ký hợp đồng",
            Chance(0.6) ? PaymentMethod.BankTransfer : PaymentMethod.Cash);

        if (plan == transferOld)
            Txn(DepositTxnType.TransferOut, received, At(occ.CheckOutDate!.Value.AddDays(1), 9), "Chuyển cọc sang phòng R201", null);
    }

    // ───────────────────────── Mô phỏng tính tiền ─────────────────────────

    private void SimulateBilling()
    {
        var l101ElecReplaceAt = _current.AddMonths(-4);
        foreach (var plan in _plans.OrderBy(p => p.Occupancy.CheckInDate))
        {
            var occ = plan.Occupancy;
            var room = Room(plan);
            var property = store.Properties.First(p => p.Id == room.PropertyId);
            var tenant = store.Tenants.First(t => t.Id == occ.TenantId);
            var firstPeriod = BillingMonth.FromDate(occ.CheckInDate);
            var lastPeriod = occ.CheckOutDate is { } co ? BillingMonth.FromDate(co) : _current;

            foreach (var period in BillingMonth.Range(firstPeriod, lastPeriod))
            {
                var tariffs = store.Tariffs.Where(t => t.PropertyId == property.Id).ToList();
                var invoiceDay = TariffResolver.EffectiveTariff(tariffs, period.FirstDay)?.InvoiceDay ?? 5;
                var isFinal = occ.CheckOutDate is { } checkout && period == BillingMonth.FromDate(checkout);
                var issueDate = isFinal ? occ.CheckOutDate!.Value : new DateOnly(period.Year, period.Month, Math.Min(invoiceDay, period.DaysInMonth));
                var isFirst = period == firstPeriod;
                if (isFirst && issueDate < occ.CheckInDate) issueDate = occ.CheckInDate;

                if (period == _current)
                {
                    // Garden: đã nhập nháp chỉ số một phần; Sunrise: chưa nhập → có việc cho FLOW 03.
                    if (property.Id == _garden.Id)
                    {
                        if (room.Code is "G101" or "G102") CreateReadings(plan, room, period, _today.AddDays(-1), ReadingStatus.Draft, _staffOps);
                        continue;
                    }
                    if (property.Id == _sunrise.Id) continue;
                }
                if (issueDate > _today) continue;

                // Chỉ số kỳ (kỳ đầu phát hành ngay ngày nhận phòng thì chưa có tiêu thụ → chỉ thu tiền phòng)
                MeterUsage? elec = null, water = null;
                if (!(isFirst && issueDate == occ.CheckInDate))
                    (elec, water) = CreateReadings(plan, room, period, issueDate, ReadingStatus.Confirmed, _staffTech);

                if (room.Code == "L101" && period == l101ElecReplaceAt) ReplaceMeter(room, issueDate);

                var charges = new List<ManualCharge>();
                if (isFirst) charges.AddRange(plan.FirstInvoiceCharges);
                if (isFinal) charges.AddRange(plan.FinalInvoiceCharges);

                var invoice = CreateInvoice(plan, room, property, tenant, period, issueDate, elec, water, charges);

                // Hóa đơn bị hủy do nhập sai chỉ số, đã lập lại (minh họa hủy có lý do).
                if (room.Code == "L302" && period == _current.AddMonths(-3))
                    CreateCancelledDuplicate(invoice);

                // Điều chỉnh có lý do (giảm trừ do sự cố)
                if (room.Code == "R202" && period == _current.AddMonths(-2))
                {
                    invoice.Adjustments.Add(new InvoiceAdjustment
                    {
                        Amount = -100_000, Reason = "Giảm trừ do sự cố mất nước 2 ngày",
                        Description = "Phiếu điều chỉnh giảm phí dịch vụ", CreatedAt = At(issueDate.AddDays(3), 10), CreatedBy = _accountant.FullName
                    });
                }

                CreatePayments(plan, invoice, isFinal);
            }
        }
    }

    private (MeterUsage Elec, MeterUsage Water) CreateReadings(RentalPlan plan, Room room, BillingMonth period, DateOnly date, ReadingStatus status, AppUser by)
    {
        var occ = plan.Occupancy;
        var seasonal = period.Month switch { 3 => 1.0m, 4 => 1.2m, 5 => 1.25m, 6 => 1.15m, 7 => 1.05m, 8 => 1.0m, 9 => 0.95m, 10 => 0.95m, 11 => 0.9m, _ => 0.85m };
        var people = occ.OccupantCountOn(date);
        var startDate = period == BillingMonth.FromDate(occ.CheckInDate) ? occ.CheckInDate : period.Previous.FirstDay.AddDays(Math.Min(date.Day, period.Previous.DaysInMonth) - 1);
        var days = Math.Clamp(date.DayNumber - startDate.DayNumber, 1, 31);
        var ratio = days / 30m;

        var elecConsumption = Math.Round(plan.ElecBase * seasonal * (1 + 0.15m * (people - 1)) * ratio * (0.9m + (decimal)_rng.NextDouble() * 0.2m));
        // Tiêu thụ bất thường để minh họa cảnh báo: R102 kỳ trước (máy lạnh hỏng chạy liên tục).
        if (room.Code == "R102" && period == _current.AddMonths(-1)) elecConsumption = Math.Round(elecConsumption * 2.6m);
        var waterConsumption = Math.Max(1, Math.Round(plan.WaterPerPerson * people * ratio * (0.85m + (decimal)_rng.NextDouble() * 0.3m)));

        return (Reading(MeterKind.Electricity, elecConsumption), Reading(MeterKind.Water, waterConsumption));

        MeterUsage Reading(MeterKind kind, decimal consumption)
        {
            var meter = store.Meters.First(m => m.RoomId == room.Id && m.Kind == kind && m.Status == MeterStatus.Active);
            var previous = store.Readings.Where(r => r.MeterId == meter.Id && r.Period < period).OrderBy(r => r.Period).LastOrDefault()?.CurrentValue
                           ?? (meter.InstalledOn > occ.CheckInDate ? meter.InitialReading
                               : kind == MeterKind.Electricity ? occ.CheckInHandover!.ElectricityReading : occ.CheckInHandover!.WaterReading);
            var reading = Add(store.Readings, new UtilityReading
            {
                MeterId = meter.Id, RoomId = room.Id, Kind = kind, Period = period, PreviousValue = previous, CurrentValue = previous + consumption,
                ReadingDate = date, Status = status, RecordedBy = by.FullName, UpdatedAt = At(date, 8, Next(0, 59))
            });
            return new MeterUsage(reading.PreviousValue, reading.CurrentValue);
        }
    }

    private void ReplaceMeter(Room room, DateOnly date)
    {
        var old = store.Meters.First(m => m.RoomId == room.Id && m.Kind == MeterKind.Electricity && m.Status == MeterStatus.Active);
        var finalReading = store.Readings.Where(r => r.MeterId == old.Id).OrderBy(r => r.Period).Last().CurrentValue;
        var replacement = Add(store.Meters, new UtilityMeter
        {
            RoomId = room.Id, Kind = MeterKind.Electricity, SerialNumber = $"DT-{room.Code}-{Next(1000, 9999)}N", InstalledOn = date, InitialReading = 0
        });
        old.Status = MeterStatus.Replaced;
        old.RemovedOn = date;
        old.FinalReading = finalReading;
        old.ReplaceReason = "Công tơ cũ chạy sai, điện lực thay mới (biên bản demo)";
        old.ReplacedByMeterId = replacement.Id;
    }

    private Invoice CreateInvoice(RentalPlan plan, Room room, Property property, Tenant tenant, BillingMonth period, DateOnly issueDate,
        MeterUsage? elec, MeterUsage? water, IReadOnlyList<ManualCharge> charges)
    {
        var occ = plan.Occupancy;
        var tariff = TariffResolver.EffectiveTariff(store.Tariffs.Where(t => t.PropertyId == property.Id), period.FirstDay);
        var contract = plan.Contract;
        var termsDate = occ.CheckInDate > period.FirstDay ? occ.CheckInDate : period.FirstDay;
        var terms = contract is not null && contract.StartDate <= period.LastDay ? contract.VersionAt(termsDate) : null;
        var prices = TariffResolver.Resolve(room, tariff, terms, terms is null ? null : contract!.Code);

        var result = BillingCalculator.Calculate(new BillingInput(
            period, prices, occ.CheckInDate, occ.CheckOutDate, elec, water, occ.OccupantCountOn(issueDate),
            occ.FeeQuantities, plan.ChargedOneTime, store.Settings.Billing.ProrateFirstAndLastMonth, charges));

        foreach (var key in result.Items.Where(i => i.Kind == InvoiceItemKind.OneTimeFee && i.SourceFeeKey is not null).Select(i => i.SourceFeeKey!))
            plan.ChargedOneTime.Add(key);

        var issuedAt = At(issueDate, 9, Next(0, 40));
        return Add(store.Invoices, new Invoice
        {
            Code = store.NextCode("INV", period), PropertyId = property.Id, RoomId = room.Id, TenantId = tenant.Id, OccupancyId = occ.Id,
            ContractId = contract?.Id, Period = period, IssueDate = issueDate, DueDate = issueDate.AddDays(store.Settings.Billing.DueDays),
            Status = InvoiceStatus.Issued, Items = result.Items, CreatedAt = issuedAt, IssuedAt = issuedAt, CreatedBy = _accountant.FullName,
            Note = occ.CheckOutDate is { } co && BillingMonth.FromDate(co) == period
                ? (occ.EndReason == OccupancyEndReason.Transfer ? "Hóa đơn chốt khi chuyển phòng" : "Hóa đơn quyết toán khi trả phòng")
                : null
        });
    }

    private void CreateCancelledDuplicate(Invoice correct)
    {
        var wrongItems = correct.Items.Select(i => i.Clone()).ToList();
        var elecItem = wrongItems.FirstOrDefault(i => i.Kind == InvoiceItemKind.Electricity);
        if (elecItem is not null)
        {
            elecItem.Quantity += 270;
            elecItem.Amount = Money.Round(elecItem.Quantity * elecItem.UnitPrice);
            elecItem.Detail = "Chỉ số nhập nhầm (+270 kWh)";
        }
        var created = correct.CreatedAt.AddHours(-26);
        var wrong = Add(store.Invoices, new Invoice
        {
            Code = store.NextCode("INV", correct.Period), PropertyId = correct.PropertyId, RoomId = correct.RoomId, TenantId = correct.TenantId,
            OccupancyId = correct.OccupancyId, ContractId = correct.ContractId, Period = correct.Period, IssueDate = correct.IssueDate.AddDays(-1),
            DueDate = correct.DueDate.AddDays(-1), Status = InvoiceStatus.Cancelled, Items = wrongItems, CreatedAt = created, IssuedAt = created,
            CreatedBy = _accountant.FullName, CancelledAt = created.AddHours(20), CancelledBy = _accountant.FullName,
            CancelReason = "Nhập nhầm chỉ số điện. Đã lập lại hóa đơn " + correct.Code + "."
        });
        correct.Note = $"Lập lại thay cho {wrong.Code} (đã hủy do sai chỉ số)";
    }

    private void CreatePayments(RentalPlan plan, Invoice invoice, bool isFinal)
    {
        var total = invoice.Total;
        if (total <= 0) return;
        var monthsAgo = invoice.Period.MonthsUntil(_current);
        var issue = invoice.IssueDate;

        switch (plan.Profile)
        {
            case PayProfile.Good:
                Pay(invoice, total, issue.AddDays(Next(0, 4)));
                break;
            case PayProfile.Late:
                Pay(invoice, total, issue.AddDays(Next(12, 20)));
                break;
            case PayProfile.Partial:
                var half = Money.Round(total / 2 / 1000) * 1000;
                Pay(invoice, half, issue.AddDays(Next(1, 3)), "Khách chuyển trước một phần");
                if (monthsAgo >= 2) Pay(invoice, total - half, issue.AddDays(Next(13, 16)), "Thanh toán phần còn lại");
                break;
            case PayProfile.Problem:
                if (monthsAgo >= 2) Pay(invoice, total, issue.AddDays(Next(15, 25)));
                break;
            case PayProfile.ProblemPartial:
                if (monthsAgo >= 3) Pay(invoice, total, issue.AddDays(Next(10, 18)));
                else if (monthsAgo == 2) Pay(invoice, Money.Round(total * 0.6m / 1000) * 1000, issue.AddDays(Next(8, 12)), "Khách hẹn trả phần còn lại cuối tháng");
                break;
            case PayProfile.Settled:
                if (!isFinal) Pay(invoice, total, issue.AddDays(Next(0, 5)));
                else SettleFinalInvoice(plan, invoice);
                break;
        }
    }

    private void SettleFinalInvoice(RentalPlan plan, Invoice invoice)
    {
        var occ = plan.Occupancy;
        var held = store.Deposits.Where(d => d.OccupancyId == occ.Id).Sum(d => d.SignedAmount);
        var checkout = occ.CheckOutDate!.Value;
        if (Room(plan).Code == "L403")
        {
            // Cấn trừ cọc cho hóa đơn quyết toán, hoàn phần còn lại.
            var offset = Math.Min(held, invoice.Total);
            var payment = Pay(invoice, offset, checkout, "Cấn trừ tiền cọc khi trả phòng", PaymentMethod.DepositOffset);
            Add(store.Deposits, new DepositTransaction
            {
                Code = store.NextCode("COC", BillingMonth.FromDate(checkout), 3), TenantId = occ.TenantId, RoomId = occ.RoomId, ContractId = plan.Contract?.Id,
                OccupancyId = occ.Id, Type = DepositTxnType.Deduction, Amount = offset, Date = At(checkout, 16), Note = $"Khấu trừ vào hóa đơn {invoice.Code}",
                RecordedBy = _accountant.FullName, RelatedInvoiceId = invoice.Id, RelatedPaymentId = payment?.Id
            });
            if (held - offset > 0)
                Add(store.Deposits, new DepositTransaction
                {
                    Code = store.NextCode("COC", BillingMonth.FromDate(checkout), 3), TenantId = occ.TenantId, RoomId = occ.RoomId, ContractId = plan.Contract?.Id,
                    OccupancyId = occ.Id, Type = DepositTxnType.Refund, Amount = held - offset, Date = At(checkout.AddDays(1), 10),
                    Method = PaymentMethod.BankTransfer, Note = "Hoàn phần cọc còn lại sau quyết toán", RecordedBy = _accountant.FullName
                });
        }
        else
        {
            Pay(invoice, invoice.Total, checkout, "Thanh toán hóa đơn quyết toán khi trả phòng", PaymentMethod.Cash);
            Add(store.Deposits, new DepositTransaction
            {
                Code = store.NextCode("COC", BillingMonth.FromDate(checkout), 3), TenantId = occ.TenantId, RoomId = occ.RoomId, ContractId = plan.Contract?.Id,
                OccupancyId = occ.Id, Type = DepositTxnType.Refund, Amount = held, Date = At(checkout, 17), Method = PaymentMethod.BankTransfer,
                Note = "Hoàn toàn bộ tiền cọc, phòng bàn giao đúng hiện trạng", RecordedBy = _accountant.FullName
            });
        }

        occ.CheckOutHandover = new HandoverRecord
        {
            Date = checkout, RecordedBy = _manager.FullName, RecordedAt = At(checkout, 15),
            ElectricityReading = store.Readings.Where(r => r.RoomId == occ.RoomId && r.Kind == MeterKind.Electricity).OrderBy(r => r.Period).LastOrDefault()?.CurrentValue ?? 0,
            WaterReading = store.Readings.Where(r => r.RoomId == occ.RoomId && r.Kind == MeterKind.Water).OrderBy(r => r.Period).LastOrDefault()?.CurrentValue ?? 0,
            Charges = plan.FinalInvoiceCharges.Select(c => new ChargeLine { Description = c.Description, Amount = c.Amount }).ToList(),
            Assets = store.Assets.Where(a => a.RoomId == occ.RoomId).Select(a => new AssetCheckItem { AssetId = a.Id, AssetName = a.Name, Condition = a.Condition }).ToList(),
            Note = "Đã kiểm kê, khách ký biên bản trả phòng."
        };
    }

    private Payment? Pay(Invoice invoice, decimal amount, DateOnly date, string? note = null, PaymentMethod? method = null)
    {
        if (amount <= 0) return null;
        var at = RandomTime(date, 7, 21);
        if (at > _now)
        {
            if (date > _today) return null;
            at = _now.AddMinutes(-Next(20, 300));
            if (DateOnly.FromDateTime(at) != date) return null;
        }
        var chosen = method ?? (Chance(0.65) ? PaymentMethod.BankTransfer : PaymentMethod.Cash);
        var payment = Add(store.Payments, new Payment
        {
            Code = store.NextCode("PT", BillingMonth.FromDate(at)), TenantId = invoice.TenantId, RoomId = invoice.RoomId, PropertyId = invoice.PropertyId,
            ReceivedAt = at, Amount = amount, Method = chosen,
            Reference = chosen == PaymentMethod.BankTransfer ? $"FT{at:yyMMdd}{Next(10000000, 99999999)}" : null,
            Note = note, RecordedBy = chosen == PaymentMethod.Cash ? _manager.FullName : _accountant.FullName, RecordedAt = at.AddMinutes(Next(2, 90)),
            Allocations = [new PaymentAllocation { InvoiceId = invoice.Id, Amount = amount }],
            IdempotencyKey = Guid.NewGuid().ToString("N")
        });
        if (payment.RecordedAt > _now) payment.RecordedAt = _now;
        return payment;
    }

    private const string DefaultTerms =
        "1. Bên thuê thanh toán tiền thuê và các chi phí theo hóa đơn hằng tháng trước hạn thanh toán.\n" +
        "2. Tiền cọc được hoàn lại khi kết thúc hợp đồng sau khi trừ các khoản còn nợ và chi phí hư hỏng (nếu có).\n" +
        "3. Bên thuê báo trước tối thiểu 30 ngày nếu chấm dứt hợp đồng trước hạn.\n" +
        "4. Không tự ý sửa chữa, cải tạo phòng khi chưa có sự đồng ý của bên cho thuê.\n" +
        "5. Tuân thủ nội quy phòng cháy chữa cháy, an ninh trật tự và giờ giấc của tòa nhà.\n" +
        "(Điều khoản mẫu cho bản demo — không có giá trị pháp lý.)";
}
