using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

/// <summary>
/// Phiên làm việc demo: người dùng hiện tại, quyền và phạm vi cơ sở.
/// LƯU Ý: chỉ là mô phỏng phía frontend — backend tương lai phải xác minh quyền thật.
/// </summary>
public interface IUserContext
{
    AppUser? CurrentUser { get; }
    bool IsAuthenticated { get; }
    string ActorName { get; }
    UserRole? Role { get; }

    bool Can(Permission permission);

    /// <summary>Null = được xem mọi cơ sở trong workspace.</summary>
    IReadOnlySet<int>? ScopedPropertyIds { get; }

    /// <summary>Kiểm tra phạm vi. propertyId null (chi phí cấp công ty) chỉ hiển thị với người dùng toàn phạm vi.</summary>
    bool CanAccessProperty(int? propertyId);

    event EventHandler? Changed;
}
