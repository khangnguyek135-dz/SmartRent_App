using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

public sealed class NotificationService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), INotificationService
{
    public int GetUnreadCount() => Visible().Count(n => !n.IsRead && !n.IsHandled);

    public async Task<IReadOnlyList<NotificationItem>> GetAsync(NotificationQuery query, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        if (!User.IsAuthenticated) return [];
        var scope = ScopedPropertyIds();
        var properties = Data.Properties.Find(p => scope.Contains(p.Id)).ToDictionary(p => p.Id, p => p.Name);
        var rows = Data is ISelectionQueries sql ? await sql.NotificationsAsync(query, scope.ToArray(), ct) : Visible()
            .Where(n => TextSearch.Matches(query.Search, n.Title, n.Message));
        return rows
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
        if (Find(id) is not { } n || n.IsRead == read) return;
        Data.Write(() => { n.IsRead = read; }, EntityKind.Notification);
    }

    public async Task MarkAllReadAsync(CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.5);
        var unread = Visible().Where(n => !n.IsRead).ToList();
        if (unread.Count == 0) return;
        Data.Write(() => { foreach (var n in unread) n.IsRead = true; }, EntityKind.Notification);
    }

    public async Task MarkHandledAsync(int id, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.5);
        if (Find(id) is not { IsHandled: false } n) return;
        Data.Write(() =>
        {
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
        if (!User.IsAuthenticated) return 0;
        return NotificationGenerator.Refresh(Data, Clock);
    }

    /// <summary>Thông báo trong phạm vi cơ sở của người dùng; ngoài phạm vi coi như không tồn tại.</summary>
    private Notification? Find(int id) =>
        User.IsAuthenticated && Data.Notifications.GetById(id) is { } n && (n.PropertyId is null || InScope(n.PropertyId)) ? n : null;

    private IEnumerable<Notification> Visible() =>
        Data.Notifications.Find(n => n.PropertyId == null || ScopedPropertyIds(null, true).Contains(n.PropertyId.Value)).Where(n => User.IsAuthenticated);
}
