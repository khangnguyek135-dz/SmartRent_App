using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Tests;

/// <summary>Gửi email qua một máy chủ SMTP nhỏ chạy ngay trong bài kiểm tra, không đụng tới Internet.</summary>
public class MailTests
{
    private static readonly DateTime Now = new(2026, 10, 15, 10, 30, 0);
    private const string Login = "app@example.test", Password = "bi-mat-smtp";

    private sealed class FakeSmtp : IDisposable
    {
        private readonly TcpListener listener = new(IPAddress.Loopback, 0);
        public int Port => ((IPEndPoint)listener.LocalEndpoint).Port;
        public List<string> Messages { get; } = [];
        public List<string> Logins { get; } = [];

        public FakeSmtp() { listener.Start(); _ = ServeAsync(); }

        private async Task ServeAsync()
        {
            try { while (true) await TalkAsync(await listener.AcceptTcpClientAsync()); }
            catch (Exception ex) when (ex is SocketException or ObjectDisposedException) { }
        }

        private async Task TalkAsync(TcpClient client)
        {
            using var _ = client;
            using var reader = new StreamReader(client.GetStream(), Encoding.UTF8);
            using var writer = new StreamWriter(client.GetStream(), new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\r\n" };
            await writer.WriteLineAsync("220 fake");
            while (await reader.ReadLineAsync() is { } line)
            {
                if (line.StartsWith("EHLO")) { await writer.WriteLineAsync("250-fake"); await writer.WriteLineAsync("250 AUTH PLAIN"); }
                else if (line.StartsWith("AUTH PLAIN "))
                {
                    var parts = Encoding.UTF8.GetString(Convert.FromBase64String(line[11..])).Split('\0');
                    lock (Logins) Logins.Add($"{parts[1]}:{parts[2]}");
                    await writer.WriteLineAsync(parts[1] == Login && parts[2] == Password ? "235 ok" : "535 sai mat khau");
                }
                else if (line == "DATA")
                {
                    await writer.WriteLineAsync("354 go");
                    var body = new StringBuilder();
                    while (await reader.ReadLineAsync() is { } text && text != ".") body.AppendLine(text);
                    lock (Messages) Messages.Add(body.ToString());
                    await writer.WriteLineAsync("250 queued");
                }
                else if (line == "QUIT") { await writer.WriteLineAsync("221 bye"); return; }
                else await writer.WriteLineAsync("250 ok");
            }
        }

        public void Dispose() => listener.Stop();
    }

    private static async Task<ServiceProvider> SignInAsync(UserRole role = UserRole.Owner)
    {
        var sp = DemoDataConsistencyTests.Build(Now);
        var auth = sp.GetRequiredService<IAuthService>();
        Assert.True((await auth.LoginAsync(auth.GetDemoAccounts().First(a => a.Role == role).Email, DemoSeeder.DemoPassword)).Success);
        return sp;
    }

    private static SmtpSettings Settings(int port) => new()
    {
        Enabled = true, Host = "127.0.0.1", Port = port, Encryption = "NONE", UseAuthentication = true,
        Username = Login, FromEmail = Login, FromName = "Nhà trọ An Bình"
    };

    // Nội dung tiếng Việt được mã hóa khi gửi, nên phải đọc lại bằng MimeKit.
    private static MimeKit.MimeMessage Parse(string raw) => MimeKit.MimeMessage.Load(new MemoryStream(Encoding.UTF8.GetBytes(raw)));

    [Fact]
    public async Task Test_mail_is_really_delivered_with_vietnamese_text()
    {
        using var server = new FakeSmtp();
        using var sp = await SignInAsync();
        var result = await sp.GetRequiredService<IMailService>().TestAsync(Settings(server.Port), Password, "nhan@example.test");
        Assert.True(result.Success, result.ErrorSummary);
        var message = Parse(Assert.Single(server.Messages));
        Assert.Equal("nhan@example.test", message.To.Mailboxes.Single().Address);
        Assert.Equal("Nhà trọ An Bình", message.From.Mailboxes.Single().Name);
        Assert.Contains("10:30 15/10/2026", message.TextBody);
        Assert.False(sp.GetRequiredService<IDataContext>().Settings.Smtp.Enabled); // Gửi thử không tự lưu cấu hình.
    }

    [Fact]
    public async Task Failures_are_explained_instead_of_reported_as_sent()
    {
        using var server = new FakeSmtp();
        using var sp = await SignInAsync();
        var mail = sp.GetRequiredService<IMailService>();
        var wrong = await mail.TestAsync(Settings(server.Port), "sai", "nhan@example.test");
        Assert.False(wrong.Success);
        Assert.Contains("mật khẩu", wrong.ErrorSummary);

        var starttls = Settings(server.Port);
        starttls.Encryption = "STARTTLS";
        Assert.Contains("mã hóa", (await mail.TestAsync(starttls, Password, "nhan@example.test")).ErrorSummary);

        var closed = new FakeSmtp();
        var port = closed.Port;
        closed.Dispose();
        Assert.Contains($"127.0.0.1:{port}", (await mail.TestAsync(Settings(port), Password, "nhan@example.test")).ErrorSummary);
        Assert.False((await mail.TestAsync(Settings(server.Port), Password, "khong-phai-email")).Success);
        Assert.Empty(server.Messages);
    }

    [Fact]
    public async Task Password_is_kept_out_of_the_database_and_never_sent_to_another_server()
    {
        using var server = new FakeSmtp();
        using var other = new FakeSmtp();
        using var sp = await SignInAsync();
        var mail = sp.GetRequiredService<IMailService>();
        Assert.False((await mail.SaveAsync(Settings(server.Port), "")).Success); // Chưa từng nhập mật khẩu.
        Assert.True((await mail.SaveAsync(Settings(server.Port), Password)).Success);
        Assert.DoesNotContain(Password, JsonSerializer.Serialize(sp.GetRequiredService<IDataContext>().Settings));
        Assert.True((await mail.SaveAsync(Settings(server.Port), "")).Success); // Để trống là giữ mật khẩu cũ.
        Assert.True((await mail.SendAsync("nhan@example.test", "Chào", "Nội dung")).Success);

        var moved = Settings(other.Port);
        moved.Host = "localhost";
        Assert.False((await mail.TestAsync(moved, "", "nhan@example.test")).Success);
        Assert.False((await mail.SaveAsync(moved, "")).Success);
        Assert.Empty(other.Logins);
    }

    [Theory]
    [InlineData("NONE", "smtp.example.test")]
    [InlineData("STARTTLS", "")]
    [InlineData("STARTTLS", "khong hop le")]
    [InlineData("KHAC", "smtp.example.test")]
    public async Task Unsafe_or_incomplete_settings_are_rejected(string encryption, string host)
    {
        using var sp = await SignInAsync();
        var smtp = Settings(587);
        smtp.Encryption = encryption;
        smtp.Host = host;
        Assert.False((await sp.GetRequiredService<IMailService>().SaveAsync(smtp, Password)).Success);
        Assert.False(sp.GetRequiredService<IDataContext>().Settings.Smtp.Enabled);
    }

    [Fact]
    public async Task Only_people_with_settings_permission_configure_mail()
    {
        using var server = new FakeSmtp();
        using var sp = await SignInAsync(UserRole.Staff);
        var mail = sp.GetRequiredService<IMailService>();
        Assert.False((await mail.SaveAsync(Settings(server.Port), Password)).Success);
        Assert.False((await mail.TestAsync(Settings(server.Port), Password, "nhan@example.test")).Success);
        Assert.Empty(server.Logins);
    }

    [Fact]
    public async Task Forgotten_password_code_goes_by_mail_once_mail_is_on()
    {
        using var server = new FakeSmtp();
        using var sp = await SignInAsync();
        var auth = sp.GetRequiredService<IAuthService>();
        var user = sp.GetRequiredService<IDataContext>().Users.GetAll().First(u => u.Role == UserRole.Accountant);
        Assert.Matches(@"^\d{6}$", (await auth.RequestPasswordResetAsync(user.Email)).Value!);

        Assert.True((await sp.GetRequiredService<IMailService>().SaveAsync(Settings(server.Port), Password)).Success);
        await auth.LogoutAsync();
        var sent = await auth.RequestPasswordResetAsync(user.Email);
        Assert.True(sent.Success, sent.ErrorSummary);
        Assert.Equal("", sent.Value);
        var message = Parse(Assert.Single(server.Messages));
        Assert.Equal(user.Email, message.To.Mailboxes.Single().Address);
        Assert.Contains(user.PasswordResetCode!, message.TextBody);
        Assert.True((await auth.ResetPasswordAsync(user.Email, user.PasswordResetCode!, "MatKhau2026", "MatKhau2026")).Success);

        // Máy chủ hỏng thì báo lỗi, không quay lại hiện mã trên màn hình.
        server.Dispose();
        var failed = await auth.RequestPasswordResetAsync(user.Email);
        Assert.False(failed.Success);
        Assert.True(string.IsNullOrEmpty(failed.Value));
        Assert.DoesNotContain(user.PasswordResetCode!, failed.ErrorSummary);
    }
}
