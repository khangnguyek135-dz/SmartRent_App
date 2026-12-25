using SmartRent.Core.Enums;

namespace SmartRent.Core.Models;

/// <summary>Tài khoản nhân sự (OWNER/ADMIN/MANAGER/ACCOUNTANT/STAFF) — chỉ dùng cho phiên demo.</summary>
public sealed class AppUser : Entity
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public UserRole Role { get; set; }
    public UserStatus Status { get; set; } = UserStatus.Active;
    /// <summary>Cơ sở được phép quản lý; rỗng = toàn bộ workspace (chỉ áp dụng OWNER/ADMIN/ACCOUNTANT).</summary>
    public List<int> AllowedPropertyIds { get; set; } = [];
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
    public string AvatarHex { get; set; } = "#2563EB";
    public string PasswordHash { get; set; } = string.Empty;
    public DateTime? PasswordChangedAt { get; set; }
    public int FailedLoginAttempts { get; set; }
    public DateTime? LockedUntil { get; set; }
    public string? PasswordResetCode { get; set; }
    public DateTime? PasswordResetExpiresAt { get; set; }

    public bool HasFullScope => AllowedPropertyIds.Count == 0;
}
