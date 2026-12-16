using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.MockData;

public sealed partial class DemoSeeder
{
    // ───────────────────────── Tài sản ─────────────────────────

    private void SeedAssets()
    {
        var counters = new Dictionary<int, int>();
        Asset A(Property p, Room? room, string name, AssetCategory category, decimal value, string? brand, int maintenanceMonths, AssetCondition condition = AssetCondition.Good, DateOnly? purchased = null)
        {
            counters[p.Id] = counters.GetValueOrDefault(p.Id) + 1;
            var bought = purchased ?? p.OpenedOn!.Value.AddDays(-10);
            var asset = Add(store.Assets, new Asset
            {
                Code = $"TS-{p.Code}-{counters[p.Id]:000}", Name = name, Category = category, PropertyId = p.Id, RoomId = room?.Id, Brand = brand,
                SerialNumber = brand is null ? null : $"SN{Next(100000, 999999)}", PurchaseDate = bought, PurchaseValue = value, Condition = condition,
                WarrantyUntil = category is AssetCategory.Appliance or AssetCategory.Electronics ? bought.AddMonths(24) : null,
                MaintenanceIntervalMonths = maintenanceMonths
            });
            asset.History.Add(new AssetHistoryEntry { At = At(bought, 10), Type = AssetEventType.Purchased, Description = $"Mua mới, giá trị {Money.Format(value)}", Condition = AssetCondition.New, Actor = _owner.FullName, Cost = value });
            if (maintenanceMonths > 0)
            {
                var next = bought.AddMonths(maintenanceMonths);
                while (next < _today.AddDays(-12)) next = next.AddMonths(maintenanceMonths);
                asset.NextMaintenanceDate = next;
                var last = next.AddMonths(-maintenanceMonths);
                if (last > bought)
                    asset.History.Add(new AssetHistoryEntry { At = At(last, 14), Type = AssetEventType.Maintenance, Description = "Bảo trì định kỳ", Condition = AssetCondition.Good, Actor = _staffTech.FullName, Cost = category == AssetCategory.Appliance ? 150_000 : 0 });
            }
            if (condition is not AssetCondition.Good and not AssetCondition.New)
                asset.History.Add(new AssetHistoryEntry { At = _now.AddDays(-Next(2, 20)), Type = AssetEventType.ConditionChanged, Description = $"Cập nhật tình trạng: {StatusMapper.Map(condition).Label}", Condition = condition, Actor = _staffTech.FullName });
            return asset;
        }

        foreach (var room in store.Rooms)
        {
            var p = store.Properties.First(x => x.Id == room.PropertyId);
            if (room.Amenities.Contains("ac"))
                A(p, room, "Máy lạnh 1HP", AssetCategory.Appliance, Next(72, 95) * 100_000, Pick(["Daikin", "Panasonic", "LG"]), 6,
                    room.Code == "L103" ? AssetCondition.NeedsRepair : room.Code == "R103" ? AssetCondition.Fair : AssetCondition.Good);
            if (room.Amenities.Contains("bed")) A(p, room, "Giường 1m6 kèm nệm", AssetCategory.Furniture, Next(25, 40) * 100_000, null, 0);
            if (room.Amenities.Contains("wardrobe")) A(p, room, "Tủ quần áo gỗ", AssetCategory.Furniture, Next(20, 30) * 100_000, null, 0);
            if (room.Amenities.Contains("fridge")) A(p, room, "Tủ lạnh 180L", AssetCategory.Appliance, Next(40, 60) * 100_000, Pick(["Aqua", "Samsung", "Toshiba"]), 12);
            if (room.Amenities.Contains("heater")) A(p, room, "Máy nước nóng 20L", AssetCategory.Appliance, Next(25, 35) * 100_000, Pick(["Ariston", "Ferroli"]), 12);
            if (room.Amenities.Contains("washer")) A(p, room, "Máy giặt 8kg", AssetCategory.Appliance, Next(60, 80) * 100_000, Pick(["LG", "Electrolux"]), 6);
            if (room.Amenities.Contains("desk")) A(p, room, "Bàn làm việc", AssetCategory.Furniture, Next(10, 15) * 100_000, null, 0);
            if (room.Code == "G103") A(p, room, "Sàn gỗ công nghiệp", AssetCategory.Fixture, 8_500_000, null, 0, AssetCondition.Broken);
        }

        foreach (var p in store.Properties)
        {
            A(p, null, "Hệ thống camera 8 mắt", AssetCategory.Security, 12_000_000, "Hikvision", 12);
            A(p, null, "Router Wi-Fi mesh", AssetCategory.Electronics, 3_500_000, "TP-Link", 12);
            A(p, null, "Máy bơm nước", AssetCategory.Fixture, 4_200_000, "Panasonic", 6, p.Id == _garden.Id ? AssetCondition.Fair : AssetCondition.Good);
            for (var i = 1; i <= 2; i++) A(p, null, $"Bình chữa cháy CO2 #{i}", AssetCategory.Security, 450_000, null, 12);
            if (p.Id == _garden.Id) A(p, null, "Máy giặt chung tầng trệt", AssetCategory.Appliance, 7_800_000, "Electrolux", 6, AssetCondition.NeedsRepair);
        }
    }

    private void SeedAssetHistory()
    {
        foreach (var occ in store.Occupancies)
        {
            var room = store.Rooms.First(r => r.Id == occ.RoomId);
            foreach (var asset in store.Assets.Where(a => a.RoomId == room.Id && a.PurchaseDate <= occ.CheckInDate))
            {
                asset.History.Add(new AssetHistoryEntry { At = At(occ.CheckInDate, 10), Type = AssetEventType.CheckIn, Description = $"Bàn giao cho khách khi nhận phòng {room.Code}", Condition = AssetCondition.Good, Actor = _manager.FullName, OccupancyId = occ.Id });
                if (occ.CheckOutDate is { } co)
                    asset.History.Add(new AssetHistoryEntry { At = At(co, 15), Type = AssetEventType.CheckOut, Description = $"Kiểm kê khi khách {(occ.EndReason == OccupancyEndReason.Transfer ? "chuyển phòng" : "trả phòng")}", Condition = asset.Condition, Actor = _manager.FullName, OccupancyId = occ.Id });
            }
        }
        foreach (var asset in store.Assets) asset.History.Sort((a, b) => a.At.CompareTo(b.At));
    }

    // ───────────────────────── Kỳ tính tiền (chốt kỳ) ─────────────────────────

    private void SeedBillingPeriods()
    {
        foreach (var p in store.Properties)
        {
            var first = BillingMonth.FromDate(p.OpenedOn!.Value);
            foreach (var period in BillingMonth.Range(first, _current))
            {
                var lockAt = At(period.Next.FirstDay.AddDays(2), 17);
                var locked = period < _current.Previous || (period == _current.Previous && p.Id != _sunrise.Id);
                locked &= lockAt <= _now;
                Add(store.BillingPeriods, new BillingPeriod
                {
                    PropertyId = p.Id, Period = period, Status = locked ? BillingPeriodStatus.Locked : BillingPeriodStatus.Open,
                    LockedAt = locked ? lockAt : null, LockedBy = locked ? _accountant.FullName : null
                });
            }
        }
    }

    // ───────────────────────── Thu chi ─────────────────────────

    private CashEntry Cash(string category, decimal amount, DateOnly date, Property? p, string description, PaymentMethod method = PaymentMethod.BankTransfer,
        string? counterparty = null, int? roomId = null, int? ticketId = null, AppUser? by = null)
    {
        var dir = store.CashCategories.First(c => c.Id == _categories[category]).Direction;
        return Add(store.CashEntries, new CashEntry
        {
            Code = store.NextCode(dir == CashDirection.Expense ? "PC" : "PTK", BillingMonth.FromDate(date), 3),
            Direction = dir, CategoryId = _categories[category], Amount = amount, Date = date, PropertyId = p?.Id, RoomId = roomId,
            Description = description, Method = method, Counterparty = counterparty, RecordedBy = (by ?? _accountant).FullName,
            CreatedAt = At(date, 16, Next(0, 59)), TicketId = ticketId
        });
    }

    private void SeedExpenses()
    {
        var start = _current.AddMonths(-12);
        foreach (var period in BillingMonth.Range(start, _current))
        {
            DateOnly D(int day) => new(period.Year, period.Month, Math.Min(day, period.DaysInMonth));
            bool Ok(DateOnly d, Property? p = null) => d <= _today && (p is null || d >= p.OpenedOn!.Value);

            foreach (var (p, power, water, internet, cleaning) in new[]
            {
                (_lotus, (Min: 450, Max: 650), (Min: 140, Max: 220), 880_000m, 1_200_000m),
                (_riverside, (Min: 300, Max: 450), (Min: 110, Max: 180), 660_000m, 900_000m),
                (_garden, (Min: 250, Max: 380), (Min: 90, Max: 150), 550_000m, 700_000m),
                (_sunrise, (Min: 200, Max: 300), (Min: 80, Max: 120), 440_000m, 600_000m),
            })
            {
                if (Ok(D(3), p)) Cash("internet", internet, D(3), p, $"Cước internet doanh nghiệp tháng {period}", counterparty: "Nhà mạng (demo)");
                if (Ok(D(8), p)) Cash("power", Next(power.Min, power.Max) * 1_000, D(8), p, $"Tiền điện khu vực chung tháng {period.Previous}", counterparty: "Điện lực (demo)");
                if (Ok(D(8), p)) Cash("water", Next(water.Min, water.Max) * 1_000, D(8), p, $"Tiền nước khu vực chung tháng {period.Previous}", counterparty: "Cấp nước (demo)");
                if (Ok(D(28), p)) Cash("cleaning", cleaning, D(28), p, $"Dịch vụ vệ sinh tòa nhà tháng {period}", PaymentMethod.Cash, "Tổ vệ sinh (demo)");
            }
            if (Ok(D(30), _lotus)) Cash("security", 3_500_000, D(30), _lotus, $"Bảo vệ ca đêm tháng {period}", PaymentMethod.Cash, "Dịch vụ bảo vệ (demo)");
            if (Ok(D(5))) Cash("salary", 8_500_000, D(5), null, $"Lương nhân viên vận hành tháng {period.Previous}", counterparty: _staffOps.FullName, by: _owner);
            if (Ok(D(5))) Cash("salary", 9_000_000, D(5), null, $"Lương kỹ thuật bảo trì tháng {period.Previous}", counterparty: _staffTech.FullName, by: _owner);
            if (Ok(D(25), _lotus)) Cash("parking", Next(3, 6) * 100_000, D(25), _lotus, $"Thu phí gửi xe khách vãng lai tháng {period}", PaymentMethod.Cash);
        }

        var d9 = MonthDay(9, 12);
        if (d9 <= _today) Cash("equipment", 17_000_000, d9, _lotus, "Mua 2 máy lạnh Daikin cho L301, L302", counterparty: "Cửa hàng điện máy (demo)", by: _owner);
        var d4 = _sunrise.OpenedOn!.Value.AddDays(-12);
        Cash("equipment", 45_000_000, d4, _sunrise, "Trang bị nội thất khai trương cơ sở Sunrise", counterparty: "Nội thất (demo)", by: _owner);
        var d2 = MonthDay(2, 18);
        if (d2 <= _today) Cash("equipment", 3_200_000, d2, _garden, "Máy bơm nước dự phòng", counterparty: "Điện nước (demo)");
        var d6 = MonthDay(6, 9);
        if (d6 <= _today) Cash("liquidation", 1_200_000, d6, _lotus, "Thanh lý tủ lạnh cũ phòng L302", PaymentMethod.Cash, "Người mua (demo)");
        var d1 = MonthDay(1, 22);
        if (d1 <= _today) Cash("other-income", 500_000, d1, _riverside, "Phí giữ chỗ không hoàn (khách hủy giữ chỗ phòng R302)", PaymentMethod.BankTransfer);
        var d3 = MonthDay(3, 14);
        if (d3 <= _today) Cash("other-expense", 1_800_000, d3, _riverside, "Phí kiểm định PCCC định kỳ", counterparty: "Đơn vị PCCC (demo)");
    }

    // ───────────────────────── Ticket ─────────────────────────

    private void SeedTickets()
    {
        MaintenanceTicket T(string title, string description, TicketCategory category, TicketPriority priority, TicketStatus status,
            Property p, string? roomCode, int? tenantIndex, DateTime reportedAt, AppUser? assignee, decimal? estimated = null, decimal? actual = null)
        {
            var room = roomCode is null ? null : _rooms[roomCode];
            var tenant = tenantIndex is null ? null : _tenants[tenantIndex.Value];
            var ticket = Add(store.Tickets, new MaintenanceTicket
            {
                Code = store.NextCode("MT", BillingMonth.FromDate(reportedAt)), Title = title, Description = description, Category = category,
                Priority = priority, Status = TicketStatus.New, PropertyId = p.Id, RoomId = room?.Id, ReporterTenantId = tenant?.Id,
                ReporterName = tenant?.FullName ?? _staffTech.FullName, ReportedByStaff = tenant is null,
                ReportedAt = reportedAt, SlaDueAt = reportedAt + SlaRules.For(priority), EstimatedCost = estimated
            });
            ticket.Messages.Add(new TicketMessage
            {
                At = reportedAt, SenderName = ticket.ReporterName, SenderRole = tenant is null ? "Nhân viên" : "Khách thuê",
                FromTenant = tenant is not null, Body = description, Images = tenant is not null && Chance(0.5) ? ["demo:ticket-photo"] : []
            });
            ticket.Events.Add(new TicketEvent { At = reportedAt, Actor = ticket.ReporterName, Action = "Tạo ticket", Detail = $"{Labels.Of(category)} · {StatusMapper.Map(priority).Label}" });
            Audit(reportedAt.AddMinutes(1), tenant is null ? _staffTech : _manager, tenant is null ? "Tạo ticket" : "Tiếp nhận yêu cầu từ khách",
                EntityKind.Ticket, ticket.Id, ticket.Code, title, p.Id);

            var t = reportedAt;
            void Step(TicketStatus next, AppUser actor, double hours, string? message = null, bool internalNote = false)
            {
                t = t.AddHours(hours);
                if (t > _now) t = _now.AddMinutes(-5);
                if (message is not null)
                    ticket.Messages.Add(new TicketMessage { At = t, SenderName = actor.FullName, SenderRole = StatusMapper.Map(actor.Role).Label, Body = message, IsInternalNote = internalNote });
                if (next != ticket.Status)
                {
                    ticket.Events.Add(new TicketEvent { At = t, Actor = actor.FullName, Action = "Đổi trạng thái", Detail = $"{StatusMapper.Map(ticket.Status).Label} → {StatusMapper.Map(next).Label}" });
                    ticket.Status = next;
                    if (next == TicketStatus.Acknowledged) ticket.AcknowledgedAt = t;
                    if (next == TicketStatus.Resolved) ticket.ResolvedAt = t;
                    if (next is TicketStatus.Closed or TicketStatus.Cancelled) { ticket.ClosedAt = t; ticket.ResolvedAt ??= t; }
                }
            }

            if (assignee is not null && status != TicketStatus.New)
            {
                Step(TicketStatus.Acknowledged, _manager, 0.4, $"Đã tiếp nhận, phân công {assignee.FullName} kiểm tra.");
                ticket.AssigneeUserId = assignee.Id;
                ticket.Events.Add(new TicketEvent { At = t, Actor = _manager.FullName, Action = "Phân công", Detail = assignee.FullName });
            }
            switch (status)
            {
                case TicketStatus.InProgress:
                    Step(TicketStatus.InProgress, assignee!, 0.6, "Đang kiểm tra tại chỗ, sẽ cập nhật tiến độ.");
                    break;
                case TicketStatus.AwaitingParts:
                    Step(TicketStatus.InProgress, assignee!, 3, "Đã khảo sát, cần thay vật tư.");
                    Step(TicketStatus.AwaitingParts, assignee!, 2, $"Đã đặt vật tư, dự kiến chi phí {Money.Format(estimated ?? 0)}.", internalNote: true);
                    break;
                case TicketStatus.Resolved:
                    Step(TicketStatus.InProgress, assignee!, 0.5);
                    Step(TicketStatus.Resolved, assignee!, 2, "Đã xử lý xong, nhờ anh/chị kiểm tra lại giúp.");
                    break;
                case TicketStatus.Closed:
                    Step(TicketStatus.InProgress, assignee!, 1);
                    Step(TicketStatus.Resolved, assignee!, 20, "Đã sửa xong.");
                    if (tenant is not null) ticket.Messages.Add(new TicketMessage { At = t.AddHours(2), SenderName = tenant.FullName, SenderRole = "Khách thuê", FromTenant = true, Body = "Đã ổn rồi, cảm ơn anh/chị." });
                    Step(TicketStatus.Closed, _manager, 4);
                    break;
                case TicketStatus.Cancelled:
                    Step(TicketStatus.Cancelled, _manager, 5, "Khách báo đã tự xử lý, hủy yêu cầu.");
                    break;
            }

            if (actual is > 0)
            {
                ticket.ActualCost = actual;
                var entry = Cash("repair", actual.Value, DateOnly.FromDateTime(ticket.ResolvedAt ?? t), p, $"Chi phí sửa chữa — {ticket.Code}: {title}",
                    PaymentMethod.Cash, assignee?.FullName, room?.Id, ticket.Id);
                ticket.CashEntryId = entry.Id;
                ticket.Events.Add(new TicketEvent { At = entry.CreatedAt, Actor = _accountant.FullName, Action = "Ghi nhận chi phí", Detail = $"{entry.Code} · {Money.Format(actual.Value)}" });
            }
            return ticket;
        }

        T("Mất nước toàn bộ tầng 3", "Từ sáng nay tầng 3 không có nước, vòi trong phòng chỉ chảy nhỏ giọt rồi mất hẳn.", TicketCategory.Plumbing, TicketPriority.Urgent, TicketStatus.InProgress,
            _lotus, "L301", 6, _now.AddHours(-5), _staffTech);
        T("Máy lạnh không lạnh", "Máy lạnh chạy nhưng không ra hơi lạnh, có tiếng kêu lạ ở cục nóng.", TicketCategory.Appliance, TicketPriority.High, TicketStatus.Acknowledged,
            _lotus, "L103", 2, _now.AddDays(-1).AddHours(-3), _staffTech);
        T("Wi-Fi tầng 2 chập chờn", "Mạng tầng 2 rớt liên tục vào buổi tối, nhiều phòng phản ánh.", TicketCategory.Internet, TicketPriority.Normal, TicketStatus.New,
            _lotus, null, null, _now.AddHours(-6), null);
        T("Bóng đèn hành lang tầng 1 hỏng", "Hai bóng đèn hành lang tầng 1 không sáng.", TicketCategory.Electrical, TicketPriority.Low, TicketStatus.Resolved,
            _riverside, null, null, _now.AddDays(-4), _manager, actual: 120_000);
        T("Thấm trần phòng L303", "Trần phòng bị thấm loang lổ sau mưa lớn, cần chống thấm sân thượng.", TicketCategory.Structure, TicketPriority.High, TicketStatus.AwaitingParts,
            _lotus, "L303", null, _now.AddDays(-10), _staffTech, estimated: 4_500_000);
        T("Vòi sen bị rò rỉ", "Vòi sen trong nhà tắm rò nước liên tục.", TicketCategory.Plumbing, TicketPriority.Normal, TicketStatus.Closed,
            _riverside, "R102", 10, At(MonthDay(1, 6), 19), _manager, actual: 350_000);
        T("Khóa cửa phòng bị kẹt", "Khóa cửa chính khó mở, phải xoay nhiều lần.", TicketCategory.Security, TicketPriority.Normal, TicketStatus.Closed,
            _garden, "G201", 16, At(MonthDay(2, 11), 20), _staffTech, actual: 250_000);
        T("Máy giặt chung báo lỗi E21", "Máy giặt chung tầng trệt báo lỗi E21, không xả nước.", TicketCategory.Appliance, TicketPriority.Normal, TicketStatus.InProgress,
            _garden, null, 15, _now.AddDays(-2).AddHours(-5), _staffOps);
        T("Ổ cắm điện bị chập", "Ổ cắm cạnh bàn làm việc có tia lửa khi cắm sạc.", TicketCategory.Electrical, TicketPriority.Urgent, TicketStatus.Resolved,
            _sunrise, "S101", 18, _now.AddDays(-3).AddHours(-2), _staffOps, actual: 180_000);
        T("Thay sàn gỗ phòng G103", "Sàn gỗ phồng rộp do ẩm, cần thay mới toàn bộ trước khi cho thuê lại.", TicketCategory.Structure, TicketPriority.Normal, TicketStatus.InProgress,
            _garden, "G103", null, _now.AddDays(-12), _staffTech, estimated: 12_000_000);
        T("Cửa sổ không đóng kín", "Cửa sổ bị lệch bản lề, đóng không kín khi mưa.", TicketCategory.Furniture, TicketPriority.Low, TicketStatus.New,
            _riverside, "R201", 11, _now.AddHours(-2), null);
        T("Camera cổng mất tín hiệu", "Camera cổng chính không có hình từ tối qua.", TicketCategory.Security, TicketPriority.High, TicketStatus.Acknowledged,
            _riverside, null, null, _now.AddHours(-14), _manager);
        var reopened = T("Bồn cầu bị tắc", "Bồn cầu thoát nước rất chậm, có mùi.", TicketCategory.Plumbing, TicketPriority.High, TicketStatus.Closed,
            _lotus, "L202", 4, At(MonthDay(3, 9), 7), _staffTech, actual: 200_000);
        reopened.ReopenCount = 1;
        reopened.Events.Insert(Math.Min(4, reopened.Events.Count), new TicketEvent { At = reopened.ReportedAt.AddHours(30), Actor = reopened.ReporterName, Action = "Mở lại ticket", Detail = "Khách báo vẫn còn tắc sau lần xử lý đầu" });
        T("Yêu cầu vệ sinh máy lạnh", "Nhờ vệ sinh máy lạnh định kỳ.", TicketCategory.Appliance, TicketPriority.Low, TicketStatus.Cancelled,
            _sunrise, "S201", 19, _now.AddDays(-8), _staffOps);
    }

    // ───────────────────────── Giữ chỗ ─────────────────────────

    private void SeedReservations()
    {
        var l402 = _rooms["L402"];
        Add(store.Reservations, new Reservation
        {
            RoomId = l402.Id, ContactName = "Hồ Thanh Vy", Phone = "0900 000 950", ExpectedMoveIn = _today.AddDays(10), HoldUntil = _today.AddDays(5),
            HoldAmount = 1_000_000, CreatedAt = _now.AddDays(-2).AddHours(-4), Note = "Đã chuyển khoản giữ chỗ, hẹn ký hợp đồng khi nhận phòng."
        });
        var s103 = _rooms["S103"];
        Add(store.Reservations, new Reservation
        {
            RoomId = s103.Id, ContactName = "Nguyễn Hải Đăng", Phone = "0900 000 951", ExpectedMoveIn = _today.AddDays(20), HoldUntil = _today.AddDays(7),
            HoldAmount = 500_000, CreatedAt = _now.AddDays(-1).AddHours(-6), Note = "Khách công tác dài hạn, cần xuất hóa đơn công ty."
        });
        Audit(_now.AddDays(-2).AddHours(-4), _manager, "Tạo giữ chỗ", EntityKind.Room, l402.Id, $"Phòng {l402.Code}", "Giữ chỗ cho Hồ Thanh Vy, 1.000.000 ₫", l402.PropertyId);
        Audit(_now.AddDays(-1).AddHours(-6), _staffOps, "Tạo giữ chỗ", EntityKind.Room, s103.Id, $"Phòng {s103.Code}", "Giữ chỗ cho Nguyễn Hải Đăng, 500.000 ₫", s103.PropertyId);
    }

    // ───────────────────────── Nhật ký hoạt động ─────────────────────────

    private void SeedAudit()
    {
        var since = _now.AddDays(-21);

        foreach (var payment in store.Payments.Where(p => p.RecordedAt >= since))
        {
            var invoice = store.Invoices.First(i => i.Id == payment.Allocations[0].InvoiceId);
            var actor = payment.RecordedBy == _manager.FullName ? _manager : _accountant;
            Audit(payment.RecordedAt, actor, "Ghi nhận thanh toán", EntityKind.Payment, payment.Id, payment.Code,
                $"{Money.Format(payment.Amount)} ({Labels.Of(payment.Method)}) cho hóa đơn {invoice.Code}", payment.PropertyId);
        }

        foreach (var group in store.Invoices.Where(i => i.IssuedAt >= since && i.Status != InvoiceStatus.Draft)
                     .GroupBy(i => (i.PropertyId, Date: DateOnly.FromDateTime(i.IssuedAt!.Value))))
        {
            var property = store.Properties.First(p => p.Id == group.Key.PropertyId);
            var first = group.OrderBy(i => i.IssuedAt).First();
            Audit(first.IssuedAt!.Value.AddMinutes(5), _accountant, "Phát hành hóa đơn", EntityKind.Invoice, group.Count() == 1 ? first.Id : null,
                group.Count() == 1 ? first.Code : property.Name,
                group.Count() == 1 ? $"Hóa đơn {first.Code} kỳ {first.Period} — {Money.Format(first.Total)}" : $"Phát hành {group.Count()} hóa đơn kỳ {first.Period} tại {property.Name}",
                property.Id);
        }

        var linh = _tenants[22];
        Audit(linh.CreatedAt, _staffOps, "Tạo khách thuê", EntityKind.Tenant, linh.Id, linh.FullName, $"Hồ sơ {linh.Code}, chưa nhận phòng", _sunrise.Id);
        var draft = store.Contracts.First(c => c.Status == ContractStatus.Draft);
        Audit(draft.CreatedAt, _staffOps, "Tạo hợp đồng nháp", EntityKind.Contract, draft.Id, draft.Code, $"Phòng S102 cho {linh.FullName}, chờ khách xác nhận", _sunrise.Id);
        var son = _tenants[23];
        Audit(son.CreatedAt, _manager, "Tạo khách thuê", EntityKind.Tenant, son.Id, son.FullName, $"Hồ sơ {son.Code}, đang tìm phòng", _lotus.Id);

        var l303 = _rooms["L303"];
        Audit(_now.AddDays(-10).AddHours(2), _manager, "Đổi trạng thái phòng", EntityKind.Room, l303.Id, $"Phòng {l303.Code}", "Chuyển sang Bảo trì: thấm trần",
            _lotus.Id, "Thấm trần sau mưa lớn", "Còn trống", "Bảo trì");

        var scheduled = store.Tariffs.First(t => t.PropertyId == _riverside.Id && t.EffectiveFrom > _today);
        Audit(scheduled.CreatedAt, _owner, "Lên lịch bảng giá", EntityKind.Property, _riverside.Id, _riverside.Name,
            $"Bảng giá mới hiệu lực từ {DateFormats.Date(scheduled.EffectiveFrom)}: nước 20.000 → 22.000 ₫/m³", _riverside.Id,
            "Đơn vị cấp nước tăng giá", "Nước 20.000 ₫/m³", "Nước 22.000 ₫/m³");

        var drafts = store.Readings.Where(r => r.Status == ReadingStatus.Draft).ToList();
        if (drafts.Count > 0)
            Audit(drafts.Max(r => r.UpdatedAt), _staffOps, "Lưu nháp chỉ số", EntityKind.Reading, null, _garden.Name,
                $"Lưu nháp {drafts.Count / 2} phòng kỳ {_current}", _garden.Id);

        foreach (var occ in store.Occupancies.Where(o => o.CheckOutDate is not null && o.EndReason == OccupancyEndReason.CheckOut))
        {
            var room = store.Rooms.First(r => r.Id == occ.RoomId);
            var tenant = store.Tenants.First(t => t.Id == occ.TenantId);
            Audit(At(occ.CheckOutDate!.Value, 17), _manager, "Hoàn tất trả phòng", EntityKind.Occupancy, occ.Id, $"Phòng {room.Code}",
                $"{tenant.FullName} trả phòng, đã quyết toán cọc", room.PropertyId);
        }
    }

    private void SeedAiConversation()
    {
        // Một hội thoại hướng dẫn (không chứa số liệu để không lệch với dữ liệu thay đổi trong phiên).
        var at = _now.AddDays(-2).AddHours(-3);
        Add(store.AiConversations, new AiConversation
        {
            UserId = _owner.Id, Title = "SmartRent AI làm được gì?", CreatedAt = at, UpdatedAt = at.AddSeconds(4),
            Messages =
            [
                new AiMessage { Role = AiRole.User, Text = "SmartRent AI làm được gì?", At = at },
                new AiMessage
                {
                    Role = AiRole.Assistant, At = at.AddSeconds(4),
                    Text = "Mình là SmartRent AI (bản demo, chưa kết nối mô hình thật). Mình trả lời từ dữ liệu mẫu trong phạm vi quyền của bạn: tổng quan, doanh thu, phòng trống, công nợ, ticket, hợp đồng, khách thuê cần xử lý và soạn bản nháp email nhắc nợ.\n\nMình KHÔNG gửi email, thanh toán, xóa hay sửa dữ liệu; đề xuất hành động luôn cần bạn xác nhận.",
                    FollowUps = ["Tổng quan hôm nay", "Doanh thu tháng này", "Hóa đơn chưa thanh toán"]
                }
            ]
        });
    }
}
