using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

public sealed class UserSession : IUserContext
{
    private readonly Func<Dictionary<UserRole, HashSet<Permission>>> permissions;
    public UserSession(IDataContext data) : this(() => data.RolePermissions) { }
    internal UserSession(Func<Dictionary<UserRole, HashSet<Permission>>> permissions) => this.permissions = permissions;
    public AppUser? CurrentUser { get; private set; }
    public bool IsAuthenticated => CurrentUser is not null;
    public string ActorName => CurrentUser?.FullName ?? "Hệ thống";
    public UserRole? Role => CurrentUser?.Role;

    public IReadOnlySet<int>? ScopedPropertyIds =>
        CurrentUser is null ? new HashSet<int>() : CurrentUser.HasFullScope ? null : CurrentUser.AllowedPropertyIds.ToHashSet();

    public event EventHandler? Changed;

    public bool Can(Permission permission) =>
        CurrentUser is { } user && permissions().TryGetValue(user.Role, out var set) && set.Contains(permission);

    public bool CanAccessProperty(int? propertyId)
    {
        if (CurrentUser is null) return false;
        if (CurrentUser.HasFullScope) return true;
        return propertyId is { } id && CurrentUser.AllowedPropertyIds.Contains(id);
    }

    internal void SetUser(AppUser? user)
    {
        CurrentUser = user;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Phát lại sự kiện khi ma trận quyền thay đổi.</summary>
    internal void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
