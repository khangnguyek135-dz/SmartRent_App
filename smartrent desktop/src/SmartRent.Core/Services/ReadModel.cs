using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Ảnh chụp dữ liệu cho MỘT lần truy vấn: chỉ mục tra cứu + ánh xạ sang DTO dùng chung.
/// Mọi service dùng lớp này để hiển thị số liệu theo cùng một định nghĩa (công nợ, trạng thái, “đã thanh toán đến”…).
/// </summary>
internal sealed class ReadModel
{
    private readonly IDataContext _data;
    private readonly Lazy<Dictionary<int, Property>> _properties;
    private readonly Lazy<Dictionary<int, Room>> _rooms;
    private readonly Lazy<Dictionary<int, Floor>> _floors;
    private readonly Lazy<Dictionary<int, Tenant>> _tenants;
    private readonly Lazy<Dictionary<int, Contract>> _contracts;
    private readonly Lazy<List<Occupancy>> _occupancies;
    private readonly Lazy<List<Invoice>> _invoices;
    private readonly Lazy<List<Payment>> _payments;
    private readonly Lazy<List<DepositTransaction>> _deposits;
    private readonly Lazy<LedgerIndex> _ledger;
    private readonly Lazy<Dictionary<int, AppUser>> _users;

    public ReadModel(IDataContext data, DateOnly today, DateTime now)
    {
        _data = data;
        Today = today;
        Now = now;
        _properties = new(() => data.Properties.GetAll().ToDictionary(p => p.Id));
        _rooms = new(() => data.Rooms.GetAll().ToDictionary(r => r.Id));
        _floors = new(() => data.Floors.GetAll().ToDictionary(f => f.Id));
        _tenants = new(() => data.Tenants.GetAll().ToDictionary(t => t.Id));
        _contracts = new(() => data.Contracts.GetAll().ToDictionary(c => c.Id));
        _occupancies = new(() => data.Occupancies.GetAll().ToList());
        _invoices = new(() => data.Invoices.GetAll().ToList());
        _payments = new(() => data.Payments.GetAll().ToList());
        _deposits = new(() => data.Deposits.GetAll().ToList());
        _ledger = new(() => new LedgerIndex(_payments.Value));
        _users = new(() => data.Users.GetAll().ToDictionary(u => u.Id));
    }

    public DateOnly Today { get; }
    public DateTime Now { get; }
    public IReadOnlyDictionary<int, Property> Properties => _properties.Value;
    public IReadOnlyDictionary<int, Room> Rooms => _rooms.Value;
    public IReadOnlyDictionary<int, Floor> Floors => _floors.Value;
    public IReadOnlyDictionary<int, Tenant> Tenants => _tenants.Value;
    public IReadOnlyDictionary<int, Contract> Contracts => _contracts.Value;
    public IReadOnlyList<Occupancy> Occupancies => _occupancies.Value;
    public IReadOnlyList<Invoice> Invoices => _invoices.Value;
    public IReadOnlyList<Payment> Payments => _payments.Value;
    public IReadOnlyList<DepositTransaction> Deposits => _deposits.Value;
    public LedgerIndex Ledger => _ledger.Value;
    public IReadOnlyDictionary<int, AppUser> Users => _users.Value;
    public int WarningDays => _data.Settings.Billing.ContractExpiringWarningDays;

    public string PropertyName(int id) => Properties.TryGetValue(id, out var p) ? p.Name : "—";
    public string RoomCode(int id) => Rooms.TryGetValue(id, out var r) ? r.Code : "—";
    public string TenantName(int id) => Tenants.TryGetValue(id, out var t) ? t.FullName : "—";

    public Occupancy? ActiveOccupancyOfRoom(int roomId) => Occupancies.FirstOrDefault(o => o.RoomId == roomId && o.IsActive);
    public Occupancy? ActiveOccupancyOfTenant(int tenantId) => Occupancies.FirstOrDefault(o => o.TenantId == tenantId && o.IsActive);

    public decimal OutstandingOfOccupancy(int occupancyId) => Invoices.Where(i => i.OccupancyId == occupancyId).Sum(Ledger.Outstanding);
    public decimal OutstandingOfTenant(int tenantId) => Invoices.Where(i => i.TenantId == tenantId).Sum(Ledger.Outstanding);
    public decimal OutstandingOfRoom(int roomId) => Invoices.Where(i => i.RoomId == roomId).Sum(Ledger.Outstanding);
    public bool HasOverdue(Func<Invoice, bool> filter) => Invoices.Where(filter).Any(i => Ledger.IsOverdue(i, Today));

    public ContractDisplayStatus DisplayStatusOf(Contract c) => ContractRules.DisplayStatus(c, Today, WarningDays);

    /// <summary>Hợp đồng đang áp dụng cho đợt lưu trú (không tính nháp/đã thanh lý).</summary>
    public Contract? ContractOf(Occupancy occupancy) =>
        occupancy.ContractId is { } id && Contracts.TryGetValue(id, out var c) && c.Status is ContractStatus.Active or ContractStatus.Expired ? c : null;

    public DepositSummary DepositOf(Occupancy occupancy)
    {
        var txns = Deposits.Where(d => d.OccupancyId == occupancy.Id && !d.IsVoided).ToList();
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
            OccupancyRules.PaidThrough(Invoices.Where(i => i.OccupancyId == o.Id), Ledger), OutstandingOfOccupancy(o.Id), DepositOf(o));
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
        var invoiceCodes = string.Join(", ", p.Allocations.Select(a => Invoices.FirstOrDefault(i => i.Id == a.InvoiceId)?.Code ?? $"#{a.InvoiceId}"));
        return new PaymentRow(p.Id, p.Code, p.ReceivedAt, p.TenantId, TenantName(p.TenantId), p.RoomId is { } r ? RoomCode(r) : null,
            p.PropertyId is { } pid ? PropertyName(pid) : null, p.Amount, p.Method, p.Reference, p.Status, invoiceCodes, p.RecordedBy, p.Note);
    }

    public OccupancyHistoryItem ToHistory(Occupancy o)
    {
        var contract = o.ContractId is { } cid && Contracts.TryGetValue(cid, out var c) ? c : null;
        string? transfer = null;
        if (o.TransferredFromId is { } from && Occupancies.FirstOrDefault(x => x.Id == from) is { } prev)
            transfer = $"Chuyển từ phòng {RoomCode(prev.RoomId)}";
        if (o.TransferredToId is { } to && Occupancies.FirstOrDefault(x => x.Id == to) is { } next)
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
        foreach (var o in Occupancies.Where(o => o.RoomId == roomId))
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
