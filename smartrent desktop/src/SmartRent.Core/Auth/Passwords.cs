using System.Security.Cryptography;
using SmartRent.Core.Common;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>Băm và kiểm tra mật khẩu, dùng chung cho đăng ký, đăng nhập, đổi và đặt lại mật khẩu.</summary>
internal static class Passwords
{
    internal static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
        return $"100000.{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
    }

    private static bool Verify(string password, string encoded)
    {
        try
        {
            var parts = encoded.Split('.');
            if (parts.Length != 3) return false;
            var salt = Convert.FromBase64String(parts[1]);
            var expected = Convert.FromBase64String(parts[2]);
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, int.Parse(parts[0]), HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch { return false; }
    }

    /// <summary>Tài khoản mẫu chưa đặt mật khẩu riêng thì dùng mật khẩu demo.</summary>
    internal static bool IsDefault(AppUser user) => string.IsNullOrWhiteSpace(user.PasswordHash);

    internal static bool Matches(AppUser user, string password) =>
        IsDefault(user) ? password == DemoSeeder.DemoPassword : Verify(password, user.PasswordHash);

    /// <summary>Mật khẩu mới phải đủ mạnh và hai ô nhập phải giống nhau.</summary>
    internal static ValidationBag NewPassword(this ValidationBag errors, string password, string confirm) => errors
        .Require(password.Length >= 8 && password.Any(char.IsUpper) && password.Any(char.IsLower) && password.Any(char.IsDigit),
            "Password", "Mật khẩu cần ít nhất 8 ký tự, gồm chữ hoa, chữ thường và chữ số.")
        .Require(password == confirm, "ConfirmPassword", "Mật khẩu xác nhận không khớp.");

    /// <summary>Đặt mật khẩu mới, hủy mã đang chờ và mở khóa do nhập sai.</summary>
    internal static void Set(AppUser user, string password, DateTime now)
    {
        user.PasswordHash = Hash(password);
        user.PasswordChangedAt = now;
        user.PasswordResetCode = null;
        user.PasswordResetExpiresAt = null;
        user.FailedLoginAttempts = 0;
        user.LockedUntil = null;
    }
}
