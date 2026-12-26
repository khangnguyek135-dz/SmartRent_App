namespace SmartRent.WinForms;

// Đổi mật khẩu, cấu hình email và sao lưu dữ liệu.
public partial class FrmChinh
{
    private const string PasswordRule = "Mật khẩu mới cần ít nhất 8 ký tự, gồm chữ hoa, chữ thường và chữ số.";

    private EntryDialog PasswordEditor(string title)
    {
        var form = new EntryDialog(title);
        var current = form.Secret("Mật khẩu hiện tại");
        var password = form.Secret("Mật khẩu mới");
        var confirm = form.Secret("Nhập lại mật khẩu mới");
        form.Note(PasswordRule);
        form.SaveAsync = () => Get<IAuthService>().ChangePasswordAsync(current.Text, password.Text, confirm.Text);
        return form;
    }

    private EntryDialog StaffPasswordEditor(UserRow staff)
    {
        var form = new EntryDialog($"{Ui.Text("Đặt lại mật khẩu")}: {staff.FullName}");
        var password = form.Secret("Mật khẩu mới");
        var confirm = form.Secret("Nhập lại mật khẩu mới");
        form.Note(PasswordRule);
        form.SaveAsync = () => Get<IUserAdminService>().ResetPasswordAsync(staff.Id, password.Text, confirm.Text);
        return form;
    }

    private EntryDialog MailEditor(string title, SmtpSettings saved)
    {
        var mail = Get<IMailService>();
        string[] modes = ["STARTTLS", "SSL", "NONE"];
        var form = new EntryDialog(title);
        var enabled = form.Flag("Bật gửi email", saved.Enabled);
        var host = form.Input("Máy chủ SMTP", saved.Host.Length == 0 ? "smtp.gmail.com" : saved.Host);
        var mode = form.Options("Mã hóa", ["STARTTLS", "SSL / TLS", Ui.Text("Không mã hóa")], Math.Max(0, Array.IndexOf(modes, saved.Encryption)));
        var port = form.Number("Cổng", saved.Port, 1, 65535);
        port.ThousandsSeparator = false;
        mode.SelectedIndexChanged += (_, _) => port.Value = mode.SelectedIndex switch { 0 => 587, 1 => 465, _ => 25 };
        var login = form.Input("Tên đăng nhập", saved.Username);
        login.PlaceholderText = Ui.Text("Để trống nếu máy chủ không cần đăng nhập");
        var password = form.Secret("Mật khẩu", mail.HasPassword(saved) ? "Để trống để giữ mật khẩu đã lưu" : "");
        var from = form.Input("Email gửi đi", saved.Host.Length == 0 ? "" : saved.FromEmail);
        from.PlaceholderText = Ui.Text("Để trống nếu trùng tên đăng nhập");
        var name = form.Input("Tên người gửi", saved.FromName);
        var recipient = form.Input("Gửi thử tới", Get<IUserContext>().CurrentUser?.Email ?? "");
        form.Note("Gmail: bật xác minh 2 bước rồi tạo “mật khẩu ứng dụng” trong tài khoản Google và dán vào ô Mật khẩu. " +
            "Mật khẩu được Windows mã hóa và chỉ lưu trên máy này. Khi bật, mã “Quên mật khẩu” sẽ gửi qua email.");
        form.Extra("Gửi thử", () => mail.TestAsync(Entered(), password.Text, recipient.Text));
        form.SaveAsync = () => mail.SaveAsync(Entered(), password.Text);
        return form;

        SmtpSettings Entered() => new()
        {
            Enabled = enabled.Checked, Host = host.Text.Trim(), Port = (int)port.Value, Encryption = modes[mode.SelectedIndex],
            Username = login.Text.Trim(), UseAuthentication = login.Text.Trim().Length > 0,
            FromEmail = from.Text.Trim().Length > 0 ? from.Text.Trim() : login.Text.Trim(), FromName = name.Text.Trim()
        };
    }

    private EntryDialog BackupEditor(string title, BackupSettings saved)
    {
        var form = new EntryDialog(title, "Sao lưu ngay");
        var folder = form.Input("Thư mục lưu", saved.Location);
        folder.PlaceholderText = Ui.Text("Để trống để dùng thư mục mặc định");
        form.Note("Tạo tệp .bak chứa toàn bộ dữ liệu. Thư mục phải có sẵn trên máy cài SQL Server và cho phép SQL Server ghi. " +
            "Khôi phục bằng SQL Server Management Studio, mục Restore Database.");
        form.SaveAsync = async () => await Get<IBackupService>().RunAsync(folder.Text);
        return form;
    }
}
