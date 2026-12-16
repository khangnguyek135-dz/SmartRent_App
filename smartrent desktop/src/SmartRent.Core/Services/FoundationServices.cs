using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

public sealed class DemoAuthService(IDataContext data, DemoUserContext userContext, IClock clock) : IAuthService
{
    public IReadOnlyList<DemoAccount> GetDemoAccounts() =>
        data.Users.GetAll()
            .Where(u => u.Status == UserStatus.Active)
            .GroupBy(u => u.Role).Select(g => g.First())
            .OrderBy(u => u.Role)
            .Select(u => new DemoAccount(u.Email, u.FullName, u.Role, u.Title,
                u.HasFullScope ? "Toàn bộ cơ sở" : string.Join(", ", u.AllowedPropertyIds.Select(id => data.Properties.GetById(id)?.Name.Replace("SmartRent ", "") ?? "?")),
                u.AvatarHex))
            .ToList();

    public async Task<OperationResult<AppUser>> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        await Task.Delay(650, ct);
        var errors = new ValidationBag()
            .Require(!string.IsNullOrWhiteSpace(email), "Email", "Vui lòng nhập email.")
            .Require(!string.IsNullOrWhiteSpace(password), "Password", "Vui lòng nhập mật khẩu.");
        if (errors.HasErrors) return OperationResult<AppUser>.Fail(errors.Errors);

        var user = data.Users.Find(u => string.Equals(u.Email, email.Trim(), StringComparison.OrdinalIgnoreCase)).FirstOrDefault();
        if (user is null || password != DemoSeeder.DemoPassword)
            return OperationResult<AppUser>.Fail("Email hoặc mật khẩu không đúng.");
        if (user.Status == UserStatus.Locked)
            return OperationResult<AppUser>.Fail("Tài khoản đã bị khóa trong workspace demo.");

        data.Write(() =>
        {
            user.LastLoginAt = clock.Now;
            data.Audit.Add(new AuditEntry
            {
                At = clock.Now, Actor = user.FullName, ActorRole = user.Role, Action = "Đăng nhập (demo)", EntityKind = EntityKind.User,
                EntityId = user.Id, EntityLabel = user.Email, Description = "Phiên đăng nhập mô phỏng trên SmartRent Desktop"
            });
        }, EntityKind.User);
        userContext.SetUser(user);
        return OperationResult<AppUser>.Ok(user);
    }

    public Task LogoutAsync()
    {
        userContext.SetUser(null);
        return Task.CompletedTask;
    }
}

public sealed class DemoLookupService(IDataContext data, IUserContext user) : ILookupService
{
    public IReadOnlyList<LookupItem> GetProperties(bool includeArchived = false) =>
        data.Properties.GetAll()
            .Where(p => user.CanAccessProperty(p.Id) && (includeArchived || p.Status != PropertyStatus.Archived))
            .OrderBy(p => p.Name)
            .Select(p => new LookupItem(p.Id, p.Name, p.FullAddress, p.AccentHex))
            .ToList();

    public IReadOnlyList<LookupItem> GetStaff() =>
        data.Users.GetAll()
            .Where(u => u.Status == UserStatus.Active)
            .OrderBy(u => u.Role).ThenBy(u => u.FullName)
            .Select(u => new LookupItem(u.Id, u.FullName, $"{u.Title} · {StatusMapper.Map(u.Role).Label}", u.AvatarHex))
            .ToList();

    public IReadOnlyList<LookupItem> GetCashCategories(CashDirection? direction = null) =>
        data.CashCategories.GetAll()
            .Where(c => !c.IsArchived && (direction is null || c.Direction == direction))
            .Select(c => new LookupItem(c.Id, c.Name, Labels.Of(c.Direction), c.ColorHex))
            .ToList();
}

public sealed class DemoAuditService(IDataContext data, IUserContext user, IClock clock) : DemoServiceBase(data, user, clock), IAuditService
{
    public async Task<IReadOnlyList<ActivityItem>> GetRecentAsync(int count, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.5);
        return Visible().OrderByDescending(a => a.At).Take(count).Select(ToItem).ToList();
    }

    public async Task<IReadOnlyList<ActivityItem>> GetForEntityAsync(EntityKind kind, int entityId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.5);
        return Visible().Where(a => a.EntityKind == kind && a.EntityId == entityId).OrderByDescending(a => a.At).Select(ToItem).ToList();
    }

    public async Task<PagedResult<ActivityItem>> QueryAsync(AuditQuery q, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        var items = Visible()
            .Where(a => q.Kind is null || a.EntityKind == q.Kind)
            .Where(a => string.IsNullOrWhiteSpace(q.Actor) || a.Actor == q.Actor)
            .Where(a => q.From is null || DateOnly.FromDateTime(a.At) >= q.From)
            .Where(a => q.To is null || DateOnly.FromDateTime(a.At) <= q.To)
            .Where(a => TextSearch.Matches(q.Search, a.Action, a.EntityLabel, a.Description, a.Actor, a.Reason))
            .OrderByDescending(a => a.At)
            .ToList();
        var page = items.Skip(q.PageIndex * q.PageSize).Take(q.PageSize).Select(ToItem).ToList();
        return new PagedResult<ActivityItem>(page, items.Count, q.PageIndex, q.PageSize);
    }

    private IEnumerable<AuditEntry> Visible() => Data.Audit.GetAll().Where(a => a.PropertyId is null ? User.ScopedPropertyIds is null : InScope(a.PropertyId));

    internal static ActivityItem ToItem(AuditEntry a) => new(a.Id, a.At, a.Actor, a.ActorRole, a.Action, a.EntityKind, a.EntityId, a.EntityLabel,
        a.Description, a.Reason, a.Before, a.After, a.EntityId is { } id ? new NavigationTarget(a.EntityKind, id) : null);
}

public sealed class DemoNotificationService(IDataContext data, IUserContext user, IClock clock) : DemoServiceBase(data, user, clock), INotificationService
{
    public int GetUnreadCount() => Visible().Count(n => !n.IsRead && !n.IsHandled);

    public async Task<IReadOnlyList<NotificationItem>> GetAsync(NotificationQuery query, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        var properties = Data.Properties.GetAll().ToDictionary(p => p.Id, p => p.Name);
        return Visible()
            .Where(n => query.Type is null || n.Type == query.Type)
            .Where(n => !query.UnreadOnly || !n.IsRead)
            .Where(n => query.IncludeHandled || !n.IsHandled)
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new NotificationItem(n.Id, n.Type, n.Severity, n.Title, n.Message, n.CreatedAt, n.IsRead, n.IsHandled, n.HandledAt, n.HandledBy,
                n.TargetKind is { } kind ? new NavigationTarget(kind, n.TargetId) : null,
                n.PropertyId is { } pid ? properties.GetValueOrDefault(pid) : null))
            .ToList();
    }

    public async Task MarkReadAsync(int id, bool read = true, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.3);
        Data.Write(() => { if (Data.Notifications.GetById(id) is { } n) n.IsRead = read; }, EntityKind.Notification);
    }

    public async Task MarkAllReadAsync(CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.5);
        Data.Write(() => { foreach (var n in Visible()) n.IsRead = true; }, EntityKind.Notification);
    }

    public async Task MarkHandledAsync(int id, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.5);
        Data.Write(() =>
        {
            if (Data.Notifications.GetById(id) is not { } n) return;
            n.IsHandled = true;
            n.IsRead = true;
            n.HandledAt = Now;
            n.HandledBy = User.ActorName;
            Audit("Đánh dấu đã xử lý", EntityKind.Notification, n.Id, n.Title, "Thông báo được đánh dấu đã xử lý", n.PropertyId);
        }, EntityKind.Notification);
    }

    public async Task<int> RefreshAsync(CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.3);
        return NotificationGenerator.Refresh(Data, Clock);
    }

    private IEnumerable<Notification> Visible() =>
        Data.Notifications.GetAll().Where(n => n.PropertyId is null ? User.IsAuthenticated : InScope(n.PropertyId));
}

public sealed class DemoBadgeService(IDataContext data, IUserContext user, IClock clock, INotificationService notifications)
    : DemoServiceBase(data, user, clock), IBadgeService
{
    public ShellBadges GetBadges() => Data.Read(() =>
    {
        var scope = ScopedPropertyIds();
        var ledger = new LedgerIndex(Data.Payments.GetAll());
        var period = BillingMonth.FromDate(Today);
        var overdue = Data.Invoices.Find(i => scope.Contains(i.PropertyId)).Count(i => ledger.IsOverdue(i, Today));
        var newTickets = Data.Tickets.Find(t => t.Status == TicketStatus.New && (t.PropertyId is null || scope.Contains(t.PropertyId.Value))).Count;
        var rooms = Data.Rooms.Find(r => scope.Contains(r.PropertyId)).Select(r => r.Id).ToHashSet();
        var confirmed = Data.Readings.Find(r => r.Period == period && r.Status == ReadingStatus.Confirmed).Select(r => r.RoomId).ToHashSet();
        var invoiced = Data.Invoices.Find(i => i.Period == period && i.Status != InvoiceStatus.Cancelled).Select(i => i.RoomId).ToHashSet();
        var missing = Data.Occupancies.Find(o => o.IsActive && rooms.Contains(o.RoomId)).Count(o => !confirmed.Contains(o.RoomId) && !invoiced.Contains(o.RoomId));
        return new ShellBadges(notifications.GetUnreadCount(), newTickets, overdue, missing);
    });
}

public sealed class DemoSearchService(IDataContext data, IUserContext user, IClock clock) : DemoServiceBase(data, user, clock), ISearchService
{
    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string text, int limit = 12, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Trim().Length < 2) return [];
        await SimulateLatencyAsync(ct, 0.4);
        var scope = ScopedPropertyIds();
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
