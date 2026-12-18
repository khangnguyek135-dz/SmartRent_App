using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

public sealed class BadgeService(IDataContext data, IUserContext user, IClock clock, INotificationService notifications)
    : RentalServiceBase(data, user, clock), IBadgeService
{
    public ShellBadges GetBadges() => Data.Read(() =>
    {
        var scope = ScopedPropertyIds();
        var ledger = Mapper().Ledger;
        var period = BillingMonth.FromDate(Today);
        var overdue = Data.Invoices.Find(i => scope.Contains(i.PropertyId)).Count(i => ledger.IsOverdue(i, Today));
        var newTickets = Data.Tickets.CountWhere(t => t.Status == TicketStatus.New && (t.PropertyId == null || scope.Contains(t.PropertyId.Value)));
        var rooms = Data.Rooms.Find(r => scope.Contains(r.PropertyId)).Select(r => r.Id).ToHashSet();
        var confirmed = Data.Readings.Find(r => r.Period == period && r.Status == ReadingStatus.Confirmed).Select(r => r.RoomId).ToHashSet();
        var invoiced = Data.Invoices.Find(i => i.Period == period && i.Status != InvoiceStatus.Cancelled).Select(i => i.RoomId).ToHashSet();
        var missing = Data.Occupancies.Find(o => o.Status == OccupancyStatus.Active && rooms.Contains(o.RoomId)).Count(o => !confirmed.Contains(o.RoomId) && !invoiced.Contains(o.RoomId));
        return new ShellBadges(notifications.GetUnreadCount(), newTickets, overdue, missing);
    });
}
