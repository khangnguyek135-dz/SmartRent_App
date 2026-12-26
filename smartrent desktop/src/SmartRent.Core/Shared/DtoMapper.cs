using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

// DTO mapping. Lookups are by primary key and related rows use repository predicates.
internal sealed class EntityLookup<T>(IRepository<T> source) where T : Entity
{
    public T this[int id] => source.GetById(id) ?? throw new KeyNotFoundException($"{typeof(T).Name} #{id}");
    public bool TryGetValue(int id, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out T? value) =>
        (value = source.GetById(id)) != null;
    public IReadOnlyList<T> Values => source.GetAll();
    public IReadOnlyList<T> Find(System.Linq.Expressions.Expression<Func<T,bool>> predicate) => source.Find(predicate);
}

internal sealed class DtoMapper(IDataContext data, DateOnly today, DateTime now)
{
    private readonly IDataContext _data = data;
    public DateOnly Today { get; } = today;
    public DateTime Now { get; } = now;
    public EntityLookup<Property> Properties { get; } = new(data.Properties);
    public EntityLookup<Room> Rooms { get; } = new(data.Rooms);
    public EntityLookup<Floor> Floors { get; } = new(data.Floors);
    public EntityLookup<Tenant> Tenants { get; } = new(data.Tenants);
    public EntityLookup<Contract> Contracts { get; } = new(data.Contracts);
    public EntityLookup<AppUser> Users { get; } = new(data.Users);
    public IOccupancyRepository Occupancies => _data.Occupancies;
    public IInvoiceRepository Invoices => _data.Invoices;
    public IPaymentRepository Payments => _data.Payments;
    public IDepositRepository Deposits => _data.Deposits;
    private LedgerIndex? ledger;
    public LedgerIndex Ledger => ledger ??= _data is IPageRepository sql ? sql.Ledger() : new LedgerIndex(Payments.GetAll());
    private int[] RoomIds(HashSet<int> scope) => Rooms.Find(r => scope.Contains(r.PropertyId)).Select(r => r.Id).ToArray();
    public IReadOnlyList<Occupancy> Stays(HashSet<int> scope)
    {
        var ids = RoomIds(scope);
        return Occupancies.Find(o => ids.Contains(o.RoomId));
    }
    public IReadOnlyList<DepositTransaction> DepositsFor(HashSet<int> scope)
    {
        var ids = RoomIds(scope);
        return Deposits.Find(d => ids.Contains(d.RoomId));
    }

    public int WarningDays => _data.Settings.Billing.ContractExpiringWarningDays;

    public string PropertyName(int id) => Properties.TryGetValue(id, out var p) ? p.Name : "—";
    public string RoomCode(int id) => Rooms.TryGetValue(id, out var r) ? r.Code : "—";
    public string TenantName(int id) => Tenants.TryGetValue(id, out var t) ? t.FullName : "—";

    public Occupancy? ActiveOccupancyOfRoom(int roomId) => Occupancies.Find(o => o.RoomId == roomId && o.Status == OccupancyStatus.Active).FirstOrDefault();
    public Occupancy? ActiveOccupancyOfTenant(int tenantId) => Occupancies.Find(o => o.TenantId == tenantId && o.Status == OccupancyStatus.Active).FirstOrDefault();

    public decimal OutstandingOfOccupancy(int occupancyId) => _data is IPageRepository sql ?
        sql.Balance(null, null, occupancyId, Today).Outstanding : Invoices.Find(i => i.OccupancyId == occupancyId).Sum(Ledger.Outstanding);
    public (decimal Outstanding, int Overdue) BalanceOf(int? roomId = null, int? tenantId = null)
    {
        if (_data is IPageRepository sql) return sql.Balance(roomId, tenantId, null, Today);
        var invoices = Invoices.Find(i => (roomId == null || i.RoomId == roomId) && (tenantId == null || i.TenantId == tenantId));
        return (invoices.Sum(Ledger.Outstanding), invoices.Count(i => Ledger.IsOverdue(i, Today)));
    }
    public decimal OutstandingOfTenant(int tenantId) => BalanceOf(tenantId: tenantId).Outstanding;
    public decimal OutstandingOfRoom(int roomId) => BalanceOf(roomId: roomId).Outstanding;

    public ContractDisplayStatus DisplayStatusOf(Contract c) => ContractRules.DisplayStatus(c, Today, WarningDays);

    /// <summary>Hợp đồng đang áp dụng cho đợt lưu trú (không tính nháp/đã kết thúc).</summary>
    public Contract? ContractOf(Occupancy occupancy) =>
        occupancy.ContractId is { } id && Contracts.TryGetValue(id, out var c) && c.Status is ContractStatus.Active or ContractStatus.Expired ? c : null;

    public DepositSummary DepositOf(Occupancy occupancy)
    {
        var txns = Deposits.Find(d => d.OccupancyId == occupancy.Id && !d.IsVoided).ToList();
        var required = occupancy.ContractId is { } cid && Contracts.TryGetValue(cid, out var c)
            ? c.Current.Deposit
            : Rooms.TryGetValue(occupancy.RoomId, out var r) ? r.Deposit : 0;
        decimal Sum(DepositTxnType t) => txns.Where(x => x.Type == t).Sum(x => x.Amount);
        return new DepositSummary(required, Sum(DepositTxnType.Received), Sum(DepositTxnType.Deduction), Sum(DepositTxnType.Refund),
            Sum(DepositTxnType.TransferIn), Sum(DepositTxnType.TransferOut));
    }

    public OccupancyInfo ToInfo(Occupancy o)
    {
        var room = Rooms[o.RoomId];
        var tenant = Tenants[o.TenantId];
        var contract = o.ContractId is { } cid && Contracts.TryGetValue(cid, out var c) ? c : null;
        var date = o.CheckOutDate is { } co && co < Today ? co : Today;
        return new OccupancyInfo(o.Id, room.Id, room.Code, room.DisplayName, room.PropertyId, PropertyName(room.PropertyId),
            tenant.Id, tenant.FullName, tenant.Phone, o.CheckInDate, o.CheckOutDate, o.Status, o.EndReason,
            o.OccupantCountOn(date), o.CoResidents.ToList(), contract?.Id, contract?.Code, contract is null ? null : DisplayStatusOf(contract),
            OccupancyRules.PaidThrough(Invoices.Find(i => i.OccupancyId == o.Id), Ledger), OutstandingOfOccupancy(o.Id), DepositOf(o));
    }

    public ContractSummary ToSummary(Contract c) =>
        new(c.Id, c.Code, c.TenantId, TenantName(c.TenantId), c.RoomId, RoomCode(c.RoomId), c.PropertyId, PropertyName(c.PropertyId),
            c.StartDate, c.EndDate, c.Versions.Count, c.VersionAt(Today < c.StartDate ? c.StartDate : Today).MonthlyRent, c.Current.Deposit,
            DisplayStatusOf(c), ContractRules.DaysRemaining(c, Today), c.CreatedAt);

    public InvoiceRow ToRow(Invoice i) =>
        new(i.Id, i.Code, i.Period, i.RoomId, RoomCode(i.RoomId), i.TenantId, TenantName(i.TenantId), i.PropertyId, PropertyName(i.PropertyId),
            i.IssueDate, i.DueDate, i.Total, Ledger.Collected(i), Ledger.Outstanding(i), Ledger.StatusOf(i, Today), i.CreatedAt);

    public PaymentRow ToRow(Payment p)
    {
        var invoiceCodes = string.Join(", ", p.Allocations.Select(a => Invoices.GetById(a.InvoiceId)?.Code ?? $"#{a.InvoiceId}"));
        return new PaymentRow(p.Id, p.Code, p.ReceivedAt, p.TenantId, TenantName(p.TenantId), p.RoomId is { } r ? RoomCode(r) : null,
            p.PropertyId is { } pid ? PropertyName(pid) : null, p.Amount, p.Method, p.Reference, p.Status, invoiceCodes, p.RecordedBy, p.Note);
    }

    public OccupancyHistoryItem ToHistory(Occupancy o)
    {
        var contract = o.ContractId is { } cid && Contracts.TryGetValue(cid, out var c) ? c : null;
        string? transfer = null;
        if (o.TransferredFromId is { } from && Occupancies.GetById(from) is { } prev)
            transfer = $"Chuyển từ phòng {RoomCode(prev.RoomId)}";
        if (o.TransferredToId is { } to && Occupancies.GetById(to) is { } next)
            transfer = $"Chuyển sang phòng {RoomCode(next.RoomId)}";
        var date = o.CheckOutDate ?? Today;
        return new OccupancyHistoryItem(o.Id, o.TenantId, TenantName(o.TenantId), o.RoomId, RoomCode(o.RoomId), o.CheckInDate, o.CheckOutDate,
            o.Status, o.EndReason, contract?.Code, o.OccupantCountOn(date), transfer);
    }

    public TicketItem ToItem(MaintenanceTicket t)
    {
        var property = t.PropertyId is { } pid && Properties.TryGetValue(pid, out var p) ? p.Name.Replace("SmartRent ", "") : null;
        var room = t.RoomId is { } rid && Rooms.TryGetValue(rid, out var r) ? r.Code : null;
        var location = room is null ? property ?? "—" : $"{room} · {property}";
        return new TicketItem(t.Id, t.Code, t.Title, location, t.Priority, t.Status, SlaRules.Describe(t, Now), SlaRules.IsBreached(t, Now), t.ReportedAt);
    }

    public AssetRow ToRow(Asset a) =>
        new(a.Id, a.Code, a.Name, a.Category, a.PropertyId, PropertyName(a.PropertyId), a.RoomId, a.RoomId is { } r ? RoomCode(r) : null,
            a.Condition, a.PurchaseValue, a.PurchaseDate, a.WarrantyUntil, a.NextMaintenanceDate, a.Brand);

    public IReadOnlyList<TariffItem> TariffsOf(int propertyId)
    {
        var list = _data.Tariffs.Find(t => t.PropertyId == propertyId).OrderBy(t => t.EffectiveFrom).ThenBy(t => t.Id).ToList();
        var active = TariffResolver.EffectiveTariff(list, Today);
        var valid = list.Where(t => !t.IsCancelled).ToList();
        return list.Select(t =>
        {
            var next = valid.FirstOrDefault(v => v.EffectiveFrom > t.EffectiveFrom);
            var state = t.IsCancelled ? TariffState.Cancelled
                : t.EffectiveFrom > Today ? TariffState.Scheduled
                : ReferenceEquals(t, active) ? TariffState.Active
                : TariffState.Superseded;
            return new TariffItem(t.Id, t.PropertyId, t.EffectiveFrom, t.IsCancelled ? null : next?.EffectiveFrom.AddDays(-1), state, t.Prices.Clone(),
                t.InvoiceDay, t.Note, t.CreatedAt, t.CreatedBy);
        }).OrderByDescending(t => t.EffectiveFrom).ToList();
    }

    /// <summary>
    /// Chỉ số gần nhất của công tơ đang dùng = lớn nhất trong: chỉ số lắp đặt, chỉ số các kỳ, chỉ số bàn giao nhận/trả phòng
    /// (công tơ chỉ tăng). Nhờ vậy chỉ số chốt khi trả phòng giữa kỳ được dùng làm “chỉ số cũ” cho người ở sau — không tính trùng.
    /// </summary>
    public decimal LastMeterValue(int roomId, MeterKind kind)
    {
        var meter = _data.Meters.Find(m => m.RoomId == roomId && m.Kind == kind && m.Status == MeterStatus.Active).FirstOrDefault();
        if (meter is null) return 0;
        var values = new List<decimal> { meter.InitialReading };
        values.AddRange(_data.Readings.Find(r => r.MeterId == meter.Id).Select(r => r.CurrentValue));
        foreach (var o in Occupancies.Find(o => o.RoomId == roomId))
            foreach (var h in new[] { o.CheckInHandover, o.CheckOutHandover })
                if (h is not null && h.Date >= meter.InstalledOn)
                    values.Add(kind == MeterKind.Electricity ? h.ElectricityReading : h.WaterReading);
        return values.Max();
    }

    public ResolvedPrices PricesForRoom(Room room, DateOnly date)
    {
        var tariff = TariffResolver.EffectiveTariff(_data.Tariffs.Find(t => t.PropertyId == room.PropertyId), date);
        var occupancy = ActiveOccupancyOfRoom(room.Id);
        var contract = occupancy is null ? null : ContractOf(occupancy);
        var terms = contract?.VersionAt(date);
        return TariffResolver.Resolve(room, tariff, terms, contract?.Code);
    }
}
