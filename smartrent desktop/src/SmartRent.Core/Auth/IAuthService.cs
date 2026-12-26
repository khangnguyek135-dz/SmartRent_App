using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ───────────────────────── Xác thực demo ─────────────────────────

public sealed record DemoAccount(string Email, string FullName, UserRole Role, string Title, string ScopeDescription, string AvatarHex);

public interface IAuthService
{
    IReadOnlyList<DemoAccount> GetDemoAccounts();
    /// <summary>Tài khoản đã đặt mật khẩu được kiểm tra bằng mã băm PBKDF2. Tài khoản mẫu chưa đặt thì dùng mật khẩu demo. Nhập sai 5 lần bị khóa 15 phút.</summary>
    Task<OperationResult<AppUser>> LoginAsync(string email, string password, CancellationToken ct = default);
    /// <summary>Tài khoản tự đăng ký luôn chờ duyệt, kể cả vai trò Quản trị viên.</summary>
    Task<OperationResult<AppUser>> RegisterAsync(string fullName, string email, string phone, UserRole role, string title, string password, string confirmPassword, CancellationToken ct = default);
    /// <summary>Trả mã ngay cho màn hình gọi vì ứng dụng chưa có dịch vụ gửi email.</summary>
    Task<OperationResult<string>> RequestPasswordResetAsync(string email, CancellationToken ct = default);
    Task<OperationResult> ResetPasswordAsync(string email, string code, string password, string confirmPassword, CancellationToken ct = default);
    Task LogoutAsync();
}
