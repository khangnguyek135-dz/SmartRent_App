using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ───────────────────────── Xác thực demo ─────────────────────────

public sealed record DemoAccount(string Email, string FullName, UserRole Role, string Title, string ScopeDescription, string AvatarHex);

public interface IAuthService
{
    IReadOnlyList<DemoAccount> GetDemoAccounts();
    /// <summary>Đăng nhập MÔ PHỎNG — không phải cơ chế bảo mật thật, không lưu mật khẩu.</summary>
    Task<OperationResult<AppUser>> LoginAsync(string email, string password, CancellationToken ct = default);
    Task<OperationResult<AppUser>> RegisterAsync(string fullName, string email, string phone, UserRole role, string title, string password, string confirmPassword, CancellationToken ct = default);
    Task<OperationResult<string>> RequestPasswordResetAsync(string email, CancellationToken ct = default);
    Task<OperationResult> ResetPasswordAsync(string email, string code, string password, string confirmPassword, CancellationToken ct = default);
    Task LogoutAsync();
}
