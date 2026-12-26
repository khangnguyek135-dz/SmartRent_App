using SmartRent.Core.Common;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

public interface IMailService
{
    /// <summary>Máy này đã lưu mật khẩu cho đúng máy chủ và tên đăng nhập đó chưa.</summary>
    bool HasPassword(SmtpSettings smtp);
    /// <summary>Lưu cấu hình vào database, mật khẩu lưu riêng trên máy. Mật khẩu trống nghĩa là giữ mật khẩu cũ.</summary>
    Task<OperationResult> SaveAsync(SmtpSettings smtp, string? password, CancellationToken ct = default);
    /// <summary>Gửi một thư thật bằng cấu hình đang nhập, chưa cần lưu.</summary>
    Task<OperationResult> TestAsync(SmtpSettings smtp, string? password, string recipient, CancellationToken ct = default);
    /// <summary>Gửi thư bằng cấu hình đã lưu. Không kiểm tra quyền vì cả màn hình quên mật khẩu cũng dùng.</summary>
    Task<OperationResult> SendAsync(string recipient, string subject, string body, CancellationToken ct = default);
}

/// <summary>Nơi cất mật khẩu gửi email. Không bao giờ ghi vào database.</summary>
public interface IMailSecrets
{
    string? Read(string account);
    void Write(string account, string password);
}

/// <summary>Chỉ giữ trong bộ nhớ, dùng cho kiểm thử và bản chạy không có SQL Server.</summary>
public sealed class MemoryMailSecrets : IMailSecrets
{
    private readonly Dictionary<string, string> passwords = [];
    public string? Read(string account) => passwords.GetValueOrDefault(account);
    public void Write(string account, string password) => passwords[account] = password;
}
