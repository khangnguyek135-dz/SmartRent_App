using System.Net.Sockets;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>Gửi email thật qua máy chủ SMTP đã cấu hình trong trang Cài đặt.</summary>
public sealed class MailService(IDataContext data, IUserContext user, IClock clock, ISettingsService settings, IMailSecrets secrets)
    : RentalServiceBase(data, user, clock), IMailService
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(20);

    // Mật khẩu gắn với máy chủ và tên đăng nhập: đổi sang máy chủ khác phải nhập lại, không gửi nhầm mật khẩu cũ đi.
    private static string Account(SmtpSettings m) => $"{m.Username.Trim()}@{m.Host.Trim()}".ToLowerInvariant();

    public bool HasPassword(SmtpSettings smtp) => secrets.Read(Account(smtp)) != null;

    private OperationResult? Missing(SmtpSettings smtp, string? password) =>
        smtp.UseAuthentication && string.IsNullOrEmpty(password) && !HasPassword(smtp)
            ? OperationResult.Fail("Password", "Nhập mật khẩu cho tài khoản gửi email.") : null;

    public async Task<OperationResult> SaveAsync(SmtpSettings smtp, string? password, CancellationToken ct = default)
    {
        if (Require(Permission.ManageSettings) is { } denied) return denied;
        if (smtp.Enabled && Missing(smtp, password) is { } missing) return missing;
        var edited = settings.GetCopy();
        edited.Smtp = smtp;
        var saved = await settings.SaveSectionAsync(SettingsSection.Smtp, edited, ct);
        if (saved.Success && !string.IsNullOrEmpty(password)) secrets.Write(Account(smtp), password);
        return saved;
    }

    public async Task<OperationResult> TestAsync(SmtpSettings smtp, string? password, string recipient, CancellationToken ct = default)
    {
        if (Require(Permission.ManageSettings) is { } denied) return denied;
        var errors = SettingsService.CheckSmtp(smtp, true);
        if (!SettingsService.IsEmail(recipient)) errors.Add("Recipient", "Email nhận thử không hợp lệ.");
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);
        if (Missing(smtp, password) is { } missing) return missing;
        return await DeliverAsync(smtp, password, recipient, "SmartRent: thư gửi thử",
            $"SmartRent đã gửi được email qua máy chủ {smtp.Host.Trim()}.\n\nThời gian: {Now:HH:mm dd/MM/yyyy}", ct);
    }

    public async Task<OperationResult> SendAsync(string recipient, string subject, string body, CancellationToken ct = default)
    {
        var smtp = Data.Settings.Smtp;
        if (!smtp.Enabled) return OperationResult.Fail("Chưa bật gửi email trong Cài đặt.");
        if (Missing(smtp, null) != null)
            return OperationResult.Fail("Máy này chưa lưu mật khẩu gửi email. Chủ sở hữu cần nhập lại trong Cài đặt, mục Email (SMTP).");
        return await DeliverAsync(smtp, null, recipient, subject, body, ct);
    }

    private async Task<OperationResult> DeliverAsync(SmtpSettings smtp, string? password, string recipient, string subject, string body, CancellationToken ct)
    {
        string host = smtp.Host.Trim();
        var message = new MimeMessage { Subject = subject, Body = new TextPart("plain") { Text = body } };
        message.From.Add(new MailboxAddress(smtp.FromName.Trim(), smtp.FromEmail.Trim()));
        message.To.Add(MailboxAddress.Parse(recipient.Trim()));
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(Limit);
        using var client = new SmtpClient { Timeout = (int)Limit.TotalMilliseconds };
        try
        {
            await client.ConnectAsync(host, smtp.Port, smtp.Encryption switch
            {
                "SSL" => SecureSocketOptions.SslOnConnect,
                "NONE" => SecureSocketOptions.None,
                _ => SecureSocketOptions.StartTls
            }, limit.Token);
            if (smtp.UseAuthentication)
                await client.AuthenticateAsync(smtp.Username.Trim(), string.IsNullOrEmpty(password) ? secrets.Read(Account(smtp))! : password, limit.Token);
            await client.SendAsync(new SmtpSendRequest(message), limit.Token);
            await client.DisconnectAsync(true, limit.Token);
            return OperationResult.Ok($"Đã gửi email tới {recipient.Trim()}.");
        }
        catch (AuthenticationException)
        {
            return OperationResult.Fail("Password", "Máy chủ không chấp nhận tên đăng nhập hoặc mật khẩu. Gmail cần “mật khẩu ứng dụng”, không dùng mật khẩu Gmail thường.");
        }
        catch (SslHandshakeException)
        {
            return OperationResult.Fail("Encryption", "Không tạo được kết nối mã hóa. Cổng 587 thường dùng STARTTLS, cổng 465 dùng SSL.");
        }
        catch (NotSupportedException)
        {
            return OperationResult.Fail("Encryption", "Máy chủ không hỗ trợ kiểu mã hóa hoặc cách đăng nhập đã chọn.");
        }
        catch (Exception ex) when (ex is SmtpCommandException or MailKit.ServiceNotAuthenticatedException)
        {
            return OperationResult.Fail($"Máy chủ từ chối thư: {ex.Message}");
        }
        catch (Exception ex) when (ex is TimeoutException or OperationCanceledException && !ct.IsCancellationRequested)
        {
            return OperationResult.Fail($"Máy chủ {host}:{smtp.Port} không trả lời trong {Limit.TotalSeconds:0} giây. Kiểm tra địa chỉ, cổng và mạng.");
        }
        catch (Exception ex) when (ex is SocketException or IOException or SmtpProtocolException)
        {
            return OperationResult.Fail($"Không kết nối được tới {host}:{smtp.Port}. Kiểm tra địa chỉ, cổng, kiểu mã hóa và mạng.");
        }
    }
}
