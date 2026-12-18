using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ───────────────────────── Badge của shell ─────────────────────────

public sealed record ShellBadges(int UnreadNotifications, int NewTickets, int OverdueInvoices, int MissingReadings);

public interface IBadgeService
{
    ShellBadges GetBadges();
}
