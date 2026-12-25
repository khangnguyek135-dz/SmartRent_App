using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ═════════════════════════ NHÂN VIÊN & PHÂN QUYỀN ═════════════════════════

public sealed record UserRow(int Id, string FullName, string Email, string Phone, string Title, UserRole Role, UserStatus Status,
    IReadOnlyList<int> AllowedPropertyIds, string ScopeText, DateTime? LastLoginAt, DateTime CreatedAt, string AvatarHex, bool IsCurrentUser);

public sealed record UserInput(string FullName, string Email, string Phone, string Title, UserRole Role, IReadOnlyList<int> AllowedPropertyIds);

public sealed record PermissionCell(UserRole Role, bool Granted, bool Locked);

public sealed record PermissionRow(Permission Permission, string Label, string Group, IReadOnlyList<PermissionCell> Cells);

public sealed record UserCounts(int All, int Active, int Locked, int Invited);

public interface IUserAdminService
{
    Task<IReadOnlyList<UserRow>> GetUsersAsync(string? search, UserRole? role, UserStatus? status, CancellationToken ct = default);
    Task<UserCounts> GetCountsAsync(CancellationToken ct = default);
    /// <summary>Mời nhân viên (mô phỏng — không gửi email thật; tài khoản ở trạng thái “Đã mời”).</summary>
    Task<OperationResult<int>> InviteAsync(UserInput input, CancellationToken ct = default);
    Task<OperationResult> UpdateAsync(int id, UserInput input, CancellationToken ct = default);
    /// <summary>Khóa/mở khóa. Không khóa chính mình; luôn còn ít nhất một Chủ sở hữu hoạt động.</summary>
    Task<OperationResult> SetStatusAsync(int id, UserStatus status, string? reason, CancellationToken ct = default);
    IReadOnlyList<PermissionRow> GetPermissionMatrix();
    /// <summary>Bật/tắt quyền của vai trò. Quyền của Chủ sở hữu khóa cố định.</summary>
    Task<OperationResult> SetPermissionAsync(UserRole role, Permission permission, bool granted, CancellationToken ct = default);
    Task<OperationResult> ResetPermissionsAsync(CancellationToken ct = default);
}
