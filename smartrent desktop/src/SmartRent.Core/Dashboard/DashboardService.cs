using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Tổng hợp số liệu dashboard theo phạm vi tài khoản. Mọi KPI dùng định nghĩa trong
/// <see cref="FinanceMetrics"/> — cùng định nghĩa với danh sách hóa đơn/báo cáo.
/// </summary>
public sealed class DashboardService(IDataContext data, IUserContext user, IClock clock)
    : RentalServiceBase(data, user, clock), IDashboardService
{
    public async Task<DashboardData> GetAsync(DashboardFilter filter, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 1.6);
        return Data.Read(() => Build(filter));
    }

    private DashboardData Build(DashboardFilter f)
    {
        var today = Today;
        var (fromPeriod, toPeriod, fromDate, toDate, label) = ResolveRange(f);
        var span = fromPeriod.MonthsUntil(toPeriod) + 1;
        var (prevFrom, prevTo) = (fromPeriod.AddMonths(-span), toPeriod.AddMonths(-span));
        var prevFromDate = prevFrom.FirstDay;
        var prevToDate = prevTo.LastDay;
        var comparison = f.Mode switch
        {
            PeriodMode.Month => $"so với {prevFrom}",
            PeriodMode.Year => $"so với năm {prevFrom.Year}",
            _ => $"so với {span} tháng liền trước"
        };

        var propertyIds = ScopedPropertyIds(f.PropertyId, includeArchived: false);
        var properties = Data.Properties.Find(p => propertyIds.Contains(p.Id));
        var rooms = Data.Rooms.Find(r => propertyIds.Contains(r.PropertyId));
        var roomIds = rooms.Select(r => r.Id).ToHashSet();
        var roomById = rooms.ToDictionary(r => r.Id);
        var propertyById = properties.ToDictionary(p => p.Id);
        var occupancies = Data.Occupancies.Find(o => o.Status == OccupancyStatus.Active && roomIds.Contains(o.RoomId));
        var financial = Data as IFinancialQueries;
        var earliest = toPeriod.AddMonths(-11) < prevFrom ? toPeriod.AddMonths(-11) : prevFrom;
        var totals = financial?.Totals(propertyIds.ToArray(), earliest, toPeriod, today);
        var invoices = financial?.OpenInvoices(propertyIds.ToArray(), BillingMonth.FromDate(today))
            ?? Data.Invoices.Find(i => propertyIds.Contains(i.PropertyId));
        decimal Revenue(BillingMonth start, BillingMonth end, int? property = null) =>
            totals?.Where(t => t.Period >= start.FirstDay && t.Period <= end.FirstDay &&
                (property == null || t.PropertyId == property)).Sum(t => t.Revenue)
            ?? FinanceMetrics.Revenue(invoices.Where(i => property == null || i.PropertyId == property), start, end);
        var cashFrom = toPeriod.AddMonths(-5).FirstDay < prevFromDate ? toPeriod.AddMonths(-5).FirstDay : prevFromDate;
        var payments = Data.Payments.Find(p => p.PropertyId.HasValue && propertyIds.Contains(p.PropertyId.Value)
            && p.Status == PaymentStatus.Completed && DateOnly.FromDateTime(p.ReceivedAt) >= cashFrom &&
            DateOnly.FromDateTime(p.ReceivedAt) <= toPeriod.LastDay);
        var ledger = Mapper().Ledger;
        decimal Collected(BillingMonth start, BillingMonth end) =>
            totals?.Where(t => t.Period >= start.FirstDay && t.Period <= end.FirstDay).Sum(t => t.Collected)
            ?? FinanceMetrics.CollectedForPeriods(invoices, ledger, start, end);
        var includeCompanyLevel = f.PropertyId is null && User.ScopedPropertyIds is null;
        var cashEntries = Data.CashEntries.Find(e => !e.IsVoided && e.Date >= cashFrom && e.Date <= toPeriod.LastDay && (e.PropertyId.HasValue ? propertyIds.Contains(e.PropertyId.Value) : includeCompanyLevel));
        var deposits = Data.Deposits.Find(d => roomIds.Contains(d.RoomId));
        var contracts = Data.Contracts.Find(c => propertyIds.Contains(c.PropertyId) && c.Status == ContractStatus.Active || occupancies.Select(o => o.ContractId).ToArray().Contains(c.Id));
        var tickets = Data.Tickets.Find(t => t.PropertyId.HasValue && propertyIds.Contains(t.PropertyId.Value) && t.Status != TicketStatus.Closed && t.Status != TicketStatus.Cancelled && t.Status != TicketStatus.Resolved);
        var tenantIds = invoices.Select(i => i.TenantId).Concat(contracts.Select(c => c.TenantId)).Distinct().ToArray();
        var tenants = Data.Tenants.Find(t => tenantIds.Contains(t.Id)).ToDictionary(t => t.Id);
        var warningDays = Data.Settings.Billing.ContractExpiringWarningDays;

        // Phòng
        var occupied = rooms.Count(r => r.Status == RoomStatus.Occupied);
        var hidden = rooms.Count(r => r.Status == RoomStatus.Hidden);
        var rentable = rooms.Count - hidden;

        // Tài chính
        var revenue = Revenue(fromPeriod, toPeriod);
        var collected = Collected(fromPeriod, toPeriod);
        var cashIn = FinanceMetrics.CashInflow(payments, fromDate, toDate);
        var otherIncome = FinanceMetrics.OtherIncome(cashEntries, fromDate, toDate);
        var expenses = FinanceMetrics.Expenses(cashEntries, fromDate, toDate);
        var overdueInvoices = invoices.Where(i => ledger.IsOverdue(i, today)).ToList();

        // Hợp đồng
        var contractStatuses = contracts.Where(c => c.Status == ContractStatus.Active)
            .Select(c => (Contract: c, Status: ContractRules.DisplayStatus(c, today, warningDays))).ToList();
        var activeContractIds = contractStatuses.Where(x => x.Status != ContractDisplayStatus.Expired).Select(x => x.Contract.Id).ToHashSet();
        var expiredStillStaying = contractStatuses.Where(x => x.Status == ContractDisplayStatus.Expired && occupancies.Any(o => o.ContractId == x.Contract.Id)).ToList();
        var withoutContract = occupancies.Count(o => o.ContractId is null || !contracts.Any(c => c.Id == o.ContractId && c.Status == ContractStatus.Active));

        // Ticket
        var openTickets = tickets.Where(t => SlaRules.IsOpen(t.Status)).ToList();

        var revenueTrend = BillingMonth.Range(toPeriod.AddMonths(-11), toPeriod)
            .Select(p => new TrendPoint(p, Revenue(p, p), Collected(p, p)))
            .ToList();
        var cashTrend = BillingMonth.Range(toPeriod.AddMonths(-5), toPeriod)
            .Select(p =>
            {
                var inflow = FinanceMetrics.CashInflow(payments, p.FirstDay, p.LastDay) + FinanceMetrics.OtherIncome(cashEntries, p.FirstDay, p.LastDay);
                var outflow = FinanceMetrics.Expenses(cashEntries, p.FirstDay, p.LastDay);
                return new TrendPoint(p, inflow, outflow, inflow - outflow);
            })
            .ToList();

        var top = properties
            .Select(p =>
            {
                var pRooms = rooms.Where(r => r.PropertyId == p.Id).ToList();
                var pRentable = pRooms.Count(r => r.Status != RoomStatus.Hidden);
                var pOccupied = pRooms.Count(r => r.Status == RoomStatus.Occupied);
                return new PropertyPerformance(p.Id, p.Name, p.AccentHex, Revenue(fromPeriod, toPeriod, p.Id),
                    pRooms.Count, pOccupied, pRentable == 0 ? 0 : (decimal)pOccupied / pRentable);
            })
            .OrderByDescending(x => x.Revenue)
            .ToList();

        var overdueList = overdueInvoices
            .Select(i => new OverdueInvoiceItem(i.Id, i.Code, tenants.GetValueOrDefault(i.TenantId)?.FullName ?? "—", roomById.GetValueOrDefault(i.RoomId)?.Code ?? "—",
                propertyById.GetValueOrDefault(i.PropertyId)?.Name ?? "—", ledger.Outstanding(i), today.DayNumber - i.DueDate.DayNumber))
            .OrderByDescending(x => x.DaysOverdue).ThenByDescending(x => x.Outstanding)
            .Take(6).ToList();

        var contractList = contractStatuses
            .Where(x => x.Status == ContractDisplayStatus.ExpiringSoon || expiredStillStaying.Any(e => e.Contract.Id == x.Contract.Id))
            .OrderBy(x => x.Contract.EndDate)
            .Select(x => new ExpiringContractItem(x.Contract.Id, x.Contract.Code, tenants.GetValueOrDefault(x.Contract.TenantId)?.FullName ?? "—",
                roomById.GetValueOrDefault(x.Contract.RoomId)?.Code ?? "—", x.Contract.EndDate, ContractRules.DaysRemaining(x.Contract, today), x.Status))
            .Take(6).ToList();

        var ticketList = openTickets
            .OrderByDescending(t => t.Priority).ThenBy(t => t.SlaDueAt)
            .Select(t => new TicketItem(t.Id, t.Code, t.Title, Location(t, roomById, propertyById), t.Priority, t.Status, SlaRules.Describe(t, Now), SlaRules.IsBreached(t, Now), t.ReportedAt))
            .Take(6).ToList();

        var activities = (Data is IPageRepository pages ? pages.Recent(propertyIds.ToArray(), includeCompanyLevel, 8) : Data.Audit.GetAll())
            .Where(a => a.PropertyId is { } pid ? propertyIds.Contains(pid) : includeCompanyLevel)
            .OrderByDescending(a => a.At).Take(8)
            .Select(AuditService.ToItem).ToList();

        return new DashboardData
        {
            PeriodLabel = label,
            ComparisonLabel = comparison,
            From = fromDate,
            To = toDate,
            FirstPeriod = fromPeriod,
            LastPeriod = toPeriod,
            PropertyCount = properties.Count,
            RoomCount = rooms.Count,
            RentableRooms = rentable,
            OccupiedRooms = occupied,
            AvailableRooms = rooms.Count(r => r.Status == RoomStatus.Available),
            MaintenanceRooms = rooms.Count(r => r.Status == RoomStatus.Maintenance),
            HiddenRooms = hidden,
            ReservedRooms = Data.Reservations.CountWhere(r => r.Status == ReservationStatus.Active && roomIds.Contains(r.RoomId)),
            OccupancyRate = rentable == 0 ? 0 : (decimal)occupied / rentable,
            Revenue = revenue,
            RevenuePrevious = Revenue(prevFrom, prevTo),
            InvoiceCount = totals?.Where(t => t.Period >= fromPeriod.FirstDay && t.Period <= toPeriod.FirstDay).Sum(t => t.Invoices) ?? FinanceMetrics.ReceivableInPeriods(invoices, fromPeriod, toPeriod).Count(),
            CollectedForPeriod = collected,
            CollectionRate = revenue == 0 ? 0 : collected / revenue,
            CashInflow = cashIn,
            OtherIncome = otherIncome,
            Expenses = expenses,
            ExpensesPrevious = FinanceMetrics.Expenses(cashEntries, prevFromDate, prevToDate),
            NetCashFlow = cashIn + otherIncome - expenses,
            OperatingResult = revenue - expenses,
            Outstanding = FinanceMetrics.Outstanding(invoices, ledger),
            OverdueAmount = overdueInvoices.Sum(ledger.Outstanding),
            OverdueCount = overdueInvoices.Count,
            DepositsHeld = FinanceMetrics.DepositsHeld(deposits),
            ExpiringContracts = contractStatuses.Count(x => x.Status == ContractDisplayStatus.ExpiringSoon),
            ExpiredContracts = expiredStillStaying.Count,
            OccupanciesWithoutContract = withoutContract,
            OpenTickets = openTickets.Count,
            UrgentTickets = openTickets.Count(t => t.Priority == TicketPriority.Urgent),
            NewTickets = openTickets.Count(t => t.Status == TicketStatus.New),
            RevenueTrend = revenueTrend,
            CashFlowTrend = cashTrend,
            TopProperties = top,
            OverdueInvoices = overdueList,
            ContractsToReview = contractList,
            TicketsToHandle = ticketList,
            RecentActivities = activities,
            Alerts = BuildAlerts(invoices, ledger, overdueInvoices, openTickets, contractStatuses.Count(x => x.Status == ContractDisplayStatus.ExpiringSoon),
                expiredStillStaying.Count, withoutContract, rooms, occupancies, deposits, contracts, today)
        };
    }

    private (BillingMonth From, BillingMonth To, DateOnly FromDate, DateOnly ToDate, string Label) ResolveRange(DashboardFilter f) => f.Mode switch
    {
        PeriodMode.Year => (new BillingMonth(f.Year, 1), new BillingMonth(f.Year, 12), new DateOnly(f.Year, 1, 1), new DateOnly(f.Year, 12, 31), $"Năm {f.Year}"),
        PeriodMode.DateRange when f.To >= f.From => (BillingMonth.FromDate(f.From), BillingMonth.FromDate(f.To), f.From, f.To, $"{DateFormats.Date(f.From)} – {DateFormats.Date(f.To)}"),
        PeriodMode.DateRange => (BillingMonth.FromDate(f.To), BillingMonth.FromDate(f.From), f.To, f.From, $"{DateFormats.Date(f.To)} – {DateFormats.Date(f.From)}"),
        _ => (f.Month, f.Month, f.Month.FirstDay, f.Month.LastDay, f.Month.Label)
    };

    private static string Location(MaintenanceTicket t, IReadOnlyDictionary<int, Room> rooms, IReadOnlyDictionary<int, Property> properties)
    {
        var property = t.PropertyId is { } pid ? properties.GetValueOrDefault(pid)?.Name.Replace("SmartRent ", "") : null;
        var room = t.RoomId is { } rid ? rooms.GetValueOrDefault(rid)?.Code : null;
        return room is null ? property ?? "—" : $"{room} · {property}";
    }

    private List<AlertItem> BuildAlerts(IReadOnlyList<Invoice> invoices, LedgerIndex ledger, List<Invoice> overdue, List<MaintenanceTicket> openTickets,
        int expiring, int expired, int withoutContract, IReadOnlyList<Room> rooms, IReadOnlyList<Occupancy> occupancies,
        IReadOnlyList<DepositTransaction> deposits, IReadOnlyList<Contract> contracts, DateOnly today)
    {
        var alerts = new List<AlertItem>();
        if (overdue.Count > 0)
            alerts.Add(new AlertItem($"{overdue.Count} hóa đơn quá hạn", $"Còn nợ {Money.Format(overdue.Sum(ledger.Outstanding))}", NotificationSeverity.Critical, overdue.Count,
                new NavigationTarget(EntityKind.Invoice, Filter: "overdue"), "ReceiptMoney"));

        var pending = invoices.Where(i => ledger.StatusOf(i, today) is InvoiceDisplayStatus.Pending or InvoiceDisplayStatus.PartiallyPaid).ToList();
        if (pending.Count > 0)
            alerts.Add(new AlertItem($"{pending.Count} hóa đơn chờ thanh toán", $"Chưa đến hạn · {Money.Format(pending.Sum(ledger.Outstanding))}", NotificationSeverity.Info, pending.Count,
                new NavigationTarget(EntityKind.Invoice, Filter: "pending"), "Receipt"));

        var urgent = openTickets.Count(t => t.Priority == TicketPriority.Urgent);
        var newTickets = openTickets.Count(t => t.Status == TicketStatus.New);
        if (urgent > 0)
            alerts.Add(new AlertItem($"{urgent} sự cố khẩn cấp", "Ưu tiên xử lý trong 4 giờ", NotificationSeverity.Critical, urgent, new NavigationTarget(EntityKind.Ticket, Filter: "urgent"), "Warning"));
        if (newTickets > 0)
            alerts.Add(new AlertItem($"{newTickets} ticket mới chưa tiếp nhận", "Cần phân công người xử lý", NotificationSeverity.Warning, newTickets, new NavigationTarget(EntityKind.Ticket, Filter: "new"), "WrenchScrewdriver"));

        if (expired > 0)
            alerts.Add(new AlertItem($"{expired} hợp đồng đã hết hạn", "Khách vẫn đang ở — cần gia hạn hoặc trả phòng", NotificationSeverity.Critical, expired, new NavigationTarget(EntityKind.Contract, Filter: "expired"), "DocumentError"));
        if (expiring > 0)
            alerts.Add(new AlertItem($"{expiring} hợp đồng sắp hết hạn", $"Trong {Data.Settings.Billing.ContractExpiringWarningDays} ngày tới", NotificationSeverity.Warning, expiring, new NavigationTarget(EntityKind.Contract, Filter: "expiring"), "CalendarClock"));
        if (withoutContract > 0)
            alerts.Add(new AlertItem($"{withoutContract} đợt thuê chưa có hợp đồng", "Đã nhận phòng nhưng chưa ký hợp đồng", NotificationSeverity.Warning, withoutContract, new NavigationTarget(EntityKind.Contract, Filter: "missing"), "DocumentAdd"));

        var period = BillingMonth.FromDate(today);
        var confirmed = Data.Readings.Find(r => r.Period == period && r.Status == ReadingStatus.Confirmed).Select(r => r.RoomId).ToHashSet();
        var invoiced = invoices.Where(i => i.Period == period && i.Status != InvoiceStatus.Cancelled).Select(i => i.RoomId).ToHashSet();
        var missingReadings = occupancies.Count(o => !confirmed.Contains(o.RoomId) && !invoiced.Contains(o.RoomId));
        if (missingReadings > 0)
            alerts.Add(new AlertItem($"{missingReadings} phòng chưa chốt chỉ số", $"Kỳ {period}", NotificationSeverity.Warning, missingReadings, new NavigationTarget(EntityKind.Reading, Filter: "missing"), "Gauge"));

        var maintenance = rooms.Count(r => r.Status == RoomStatus.Maintenance);
        if (maintenance > 0)
            alerts.Add(new AlertItem($"{maintenance} phòng đang bảo trì", "Chưa thể cho thuê", NotificationSeverity.Info, maintenance, new NavigationTarget(EntityKind.Room, Filter: "maintenance"), "Toolbox"));

        var shortfall = occupancies.Count(o =>
        {
            var required = contracts.FirstOrDefault(c => c.Id == o.ContractId)?.Current.Deposit ?? 0;
            return required > 0 && deposits.Where(d => d.OccupancyId == o.Id).Sum(d => d.SignedAmount) < required;
        });
        if (shortfall > 0)
            alerts.Add(new AlertItem($"{shortfall} đợt thuê chưa đủ tiền cọc", "Cọc đã nhận thấp hơn thỏa thuận", NotificationSeverity.Warning, shortfall, new NavigationTarget(EntityKind.Deposit, Filter: "shortfall"), "Wallet"));

        return alerts;
    }
}
