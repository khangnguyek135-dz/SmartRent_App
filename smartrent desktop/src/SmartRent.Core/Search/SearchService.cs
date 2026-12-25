using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

public sealed class SearchService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), ISearchService
{
    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string text, int limit = 12, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Trim().Length < 2) return [];
        await SimulateLatencyAsync(ct, 0.4);
        var scope = ScopedPropertyIds();
        if (Data is ISelectionQueries sql) return await sql.SearchAsync(text,limit,scope.ToArray(),User,ct);
        var rooms = Data.Rooms.GetAll().Where(r => scope.Contains(r.PropertyId)).ToDictionary(r => r.Id);
        var properties = Data.Properties.GetAll().ToDictionary(p => p.Id);
        var tenants = Data.Tenants.GetAll().ToDictionary(t => t.Id);
        var activeOccupancy = Data.Occupancies.GetAll().Where(o => o.IsActive).GroupBy(o => o.TenantId).ToDictionary(g => g.Key, g => g.First());
        var results = new List<SearchResult>();

        if (User.Can(Permission.ViewProperties))
            results.AddRange(properties.Values.Where(p => scope.Contains(p.Id) && TextSearch.Matches(text, p.Name, p.Code, p.FullAddress))
                .Select(p => new SearchResult(EntityKind.Property, p.Id, p.Name, p.FullAddress, new NavigationTarget(EntityKind.Property, p.Id))));
        if (User.Can(Permission.ViewRooms))
            results.AddRange(rooms.Values.Where(r => TextSearch.Matches(text, r.Code, r.Name))
                .Select(r => new SearchResult(EntityKind.Room, r.Id, $"{r.Code} · {r.DisplayName}", $"{properties[r.PropertyId].Name} · {StatusMapper.Map(r.Status).Label}", new NavigationTarget(EntityKind.Room, r.Id))));
        if (User.Can(Permission.ViewTenants))
            results.AddRange(tenants.Values.Where(t => (activeOccupancy.TryGetValue(t.Id, out var o) ? rooms.ContainsKey(o.RoomId) : User.ScopedPropertyIds is null)
                                                       && TextSearch.Matches(text, t.FullName, t.Phone, t.Code, t.Email))
                .Select(t => new SearchResult(EntityKind.Tenant, t.Id, t.FullName,
                    $"{t.Code} · {(activeOccupancy.TryGetValue(t.Id, out var o) && rooms.TryGetValue(o.RoomId, out var r) ? $"Phòng {r.Code}" : "Chưa có phòng")}",
                    new NavigationTarget(EntityKind.Tenant, t.Id))));
        if (User.Can(Permission.ViewInvoices))
        {
            results.AddRange(Data.Invoices.GetAll().Where(i => scope.Contains(i.PropertyId) && TextSearch.Matches(text, i.Code))
                .Select(i => new SearchResult(EntityKind.Invoice, i.Id, i.Code, $"{i.Period.Label} · {tenants.GetValueOrDefault(i.TenantId)?.FullName} · {Money.Format(i.Total)}", new NavigationTarget(EntityKind.Invoice, i.Id))));
            results.AddRange(Data.Payments.GetAll().Where(p => (p.PropertyId is null || scope.Contains(p.PropertyId.Value)) && TextSearch.Matches(text, p.Code, p.Reference))
                .Select(p => new SearchResult(EntityKind.Payment, p.Id, p.Code, $"{tenants.GetValueOrDefault(p.TenantId)?.FullName} · {Money.Format(p.Amount)} · {DateFormats.Date(p.ReceivedAt)}", new NavigationTarget(EntityKind.Payment, p.Id))));
        }
        if (User.Can(Permission.ViewContracts))
            results.AddRange(Data.Contracts.GetAll().Where(c => scope.Contains(c.PropertyId) && TextSearch.Matches(text, c.Code))
                .Select(c => new SearchResult(EntityKind.Contract, c.Id, c.Code, $"{tenants.GetValueOrDefault(c.TenantId)?.FullName} · {DateFormats.Date(c.StartDate)} – {DateFormats.Date(c.EndDate)}", new NavigationTarget(EntityKind.Contract, c.Id))));
        if (User.Can(Permission.ViewTickets))
            results.AddRange(Data.Tickets.GetAll().Where(t => (t.PropertyId is null || scope.Contains(t.PropertyId.Value)) && TextSearch.Matches(text, t.Code, t.Title))
                .Select(t => new SearchResult(EntityKind.Ticket, t.Id, $"{t.Code} · {t.Title}", StatusMapper.Map(t.Status).Label, new NavigationTarget(EntityKind.Ticket, t.Id))));
        if (User.Can(Permission.ViewAssets))
            results.AddRange(Data.Assets.GetAll().Where(a => scope.Contains(a.PropertyId) && TextSearch.Matches(text, a.Code, a.Name, a.SerialNumber))
                .Select(a => new SearchResult(EntityKind.Asset, a.Id, $"{a.Code} · {a.Name}",
                    $"{(a.RoomId is { } rid && rooms.TryGetValue(rid, out var room) ? $"Phòng {room.Code}" : "Khu vực chung")} · {StatusMapper.Map(a.Condition).Label}", new NavigationTarget(EntityKind.Asset, a.Id))));

        return results.Take(limit).ToList();
    }
}
