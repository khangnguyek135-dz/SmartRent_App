using SmartRent.Core.Domain;

namespace SmartRent.SqlServer;

internal sealed partial class SqlUnit
{
    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string text, int limit, int[] scope, IUserContext user, CancellationToken ct)
    {
        var results = new List<SearchResult>();
        void Add(EntityKind kind, int id, string title, string description) =>
            results.Add(new SearchResult(kind, id, title, description, new NavigationTarget(kind, id)));
        int Remaining() => Math.Max(0,limit-results.Count);
        var rooms = Rows<Room>().Where(r => scope.Contains(r.PropertyId));
        var company = user.ScopedPropertyIds == null;
        if (Remaining() > 0 && user.Can(Permission.ViewProperties))
        {
            var properties = Rows<Property>().Where(p => scope.Contains(p.Id));
            foreach (var p in await Search(properties,text,p => p.Name + " " + p.Code + " " + p.AddressLine + " " + p.Ward + " " + p.Province)
                         .OrderBy(p => p.Id).Take(Remaining()).ToListAsync(ct))
                Add(EntityKind.Property,p.Id,p.Name,p.FullAddress);
        }
        if (Remaining() > 0 && user.Can(Permission.ViewRooms))
        {
            foreach (var r in await Search(rooms,text,r => r.Code + " " + r.Name).OrderBy(r => r.Id).Take(Remaining()).ToListAsync(ct))
                Add(EntityKind.Room,r.Id,$"{r.Code} · {r.DisplayName}",$"{Properties.GetById(r.PropertyId)?.Name} · {StatusMapper.Map(r.Status).Label}");
        }
        if (Remaining() > 0 && user.Can(Permission.ViewTenants))
        {
            var tenants = Rows<Tenant>();
            if (!company) tenants = tenants.Where(t => Database.Set<Occupancy>().Any(o =>
                o.TenantId == t.Id && o.Status == OccupancyStatus.Active && rooms.Any(r => r.Id == o.RoomId)));
            foreach (var t in await Search(tenants,text,t => t.FullName + " " + t.Phone + " " + t.Code + " " + t.Email)
                         .OrderBy(t => t.Id).Take(Remaining()).ToListAsync(ct))
            {
                var code = await (from o in Rows<Occupancy>() join r in rooms on o.RoomId equals r.Id
                    where o.TenantId == t.Id && o.Status == OccupancyStatus.Active select r.Code).FirstOrDefaultAsync(ct);
                Add(EntityKind.Tenant,t.Id,t.FullName,$"{t.Code} · {(code == null ? "Chưa có phòng" : "Phòng " + code)}");
            }
        }
        if (Remaining() > 0 && user.Can(Permission.ViewInvoices))
        {
            foreach (var i in await Search(Rows<Invoice>().Where(i => scope.Contains(i.PropertyId)),text,i => i.Code)
                         .OrderBy(i => i.Id).Take(Remaining()).ToListAsync(ct))
                Add(EntityKind.Invoice,i.Id,i.Code,$"{i.Period.Label} · {Tenants.GetById(i.TenantId)?.FullName} · {Money.Format(i.Total)}");
            foreach (var p in await Search(Rows<Payment>().Where(p => p.PropertyId.HasValue ? scope.Contains(p.PropertyId.Value) : company),
                         text,p => p.Code + " " + p.Reference).OrderBy(p => p.Id).Take(Remaining()).ToListAsync(ct))
                Add(EntityKind.Payment,p.Id,p.Code,$"{Tenants.GetById(p.TenantId)?.FullName} · {Money.Format(p.Amount)} · {DateFormats.Date(p.ReceivedAt)}");
        }
        if (Remaining() > 0 && user.Can(Permission.ViewContracts))
            foreach (var c in await Search(Rows<Contract>().Where(c => scope.Contains(c.PropertyId)),text,c => c.Code)
                         .OrderBy(c => c.Id).Take(Remaining()).ToListAsync(ct))
                Add(EntityKind.Contract,c.Id,c.Code,$"{Tenants.GetById(c.TenantId)?.FullName} · {DateFormats.Date(c.StartDate)} – {DateFormats.Date(c.EndDate)}");
        if (Remaining() > 0 && user.Can(Permission.ViewTickets))
            foreach (var t in await Search(Rows<MaintenanceTicket>().Where(t => t.PropertyId.HasValue ? scope.Contains(t.PropertyId.Value) : company),
                         text,t => t.Code + " " + t.Title).OrderBy(t => t.Id).Take(Remaining()).ToListAsync(ct))
                Add(EntityKind.Ticket,t.Id,$"{t.Code} · {t.Title}",StatusMapper.Map(t.Status).Label);
        if (Remaining() > 0 && user.Can(Permission.ViewAssets))
            foreach (var a in await Search(Rows<Asset>().Where(a => scope.Contains(a.PropertyId)),text,a => a.Code + " " + a.Name + " " + a.SerialNumber)
                         .OrderBy(a => a.Id).Take(Remaining()).ToListAsync(ct))
                Add(EntityKind.Asset,a.Id,$"{a.Code} · {a.Name}",$"{(a.RoomId is int rid ? "Phòng " + Rooms.GetById(rid)?.Code : "Khu vực chung")} · {StatusMapper.Map(a.Condition).Label}");
        return results;
    }
}
