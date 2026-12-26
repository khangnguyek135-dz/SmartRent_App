using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ───────────────────────── Xác thực demo ─────────────────────────

public sealed record DemoAccount(string Email, string FullName, UserRole Role, string Title, string ScopeDescription, string AvatarHex, bool UsesDefaultPassword);

public interface IAuthService
{
    IReadOnlyList<DemoAccount> GetDemoAccounts();
    /// <summary>Tài khoản đã đặt mật khẩu được kiểm tra bằng mã băm PBKDF2. Tài khoản mẫu chưa đặt thì dùng mật khẩu demo. Nhập sai 5 lần bị khóa 15 phút.</summary>
    Task<OperationResult<AppUser>> LoginAsync(string email, string password, CancellationToken ct = default);
    /// <summary>Tài khoản tự đăng ký luôn chờ duyệt, kể cả vai trò Quản trị viên.</summary>
    Task<OperationResult<AppUser>> RegisterAsync(string fullName, string email, string phone, UserRole role, string title, string password, string confirmPassword, CancellationToken ct = default);
    /// <summary>Đã bật email SMTP thì gửi mã qua email và trả chuỗi rỗng. Chưa bật thì trả mã cho màn hình gọi hiển thị.</summary>
    Task<OperationResult<string>> RequestPasswordResetAsync(string email, CancellationToken ct = default);
    Task<OperationResult> ResetPasswordAsync(string email, string code, string password, string confirmPassword, CancellationToken ct = default);
    /// <summary>Người đang đăng nhập tự đổi mật khẩu của mình.</summary>
    Task<OperationResult> ChangePasswordAsync(string current, string password, string confirmPassword, CancellationToken ct = default);
    Task LogoutAsync();
}
