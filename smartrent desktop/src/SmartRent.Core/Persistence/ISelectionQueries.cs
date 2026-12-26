using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

public interface ISelectionQueries
{
    Task<IReadOnlyList<SearchResult>> SearchAsync(string text, int limit, int[] scope, IUserContext user, CancellationToken ct);
    IReadOnlyList<TenantOption> TenantOptions(int[] scope, bool fullScope);
    Task<List<Property>> PropertiesAsync(PropertyQuery query, int[] scope, CancellationToken ct);
    Task<List<AppUser>> StaffAsync(string? search, UserRole? role, UserStatus? status, CancellationToken ct);
    Task<List<Notification>> NotificationsAsync(NotificationQuery query, int[] scope, CancellationToken ct);
    Task<List<Occupancy>> StaysAsync(int[] scope, string? search, BillingMonth? period, CancellationToken ct);
    Task<IReadOnlyList<RoomPhotoItem>> RoomPhotosAsync(int roomId, CancellationToken ct);
    Task<List<Room>> MeterRoomsAsync(int[] scope, string? search, BillingMonth period, DateOnly end, CancellationToken ct);
}
