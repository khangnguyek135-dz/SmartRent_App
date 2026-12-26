namespace SmartRent.WinForms;

// Kiểm tra ô chọn ngày, đổi mật khẩu, cấu hình email và sao lưu.
public partial class FrmChinh
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern nint SendMessageW(nint window, int message, nint wParam, nint lParam);

    private static void PressMouse(Control control, Point at) => SendMessageW(control.Handle, 0x201, 1, at.Y << 16 | at.X & 0xFFFF);

    private async Task CheckDateBoxAsync(TextWriter log)
    {
        int year = DateTime.Today.Year;
        foreach (var (text, date) in new (string, DateTime?)[]
        {
            ("5/3", new(year, 3, 5)), ("05032026", new(2026, 3, 5)), ("050326", new(2026, 3, 5)), ("5-3-26", new(2026, 3, 5)),
            ("5.3.2026", new(2026, 3, 5)), ("29/2/2028", new(2028, 2, 29)), ("29/2/2026", null), ("31/4/2026", null),
            ("13/13/2026", null), ("0/1/2026", null), ("5", null), ("", null), ("5/3/20266", null)
        })
            Check(DateBox.Read(text) == date, "Read date " + text);

        var area = Screen.FromControl(this).WorkingArea;
        using var form = new Form { StartPosition = FormStartPosition.Manual, Bounds = new(Left + 60, Top + 60, 480, 200), ShowInTaskbar = false };
        var day = new DateBox { Location = new(20, 20), Width = 200, Value = new(2026, 3, 5) };
        var month = new DateBox { Location = new(20, 80), Width = 200, MonthOnly = true, Value = new(2026, 3, 1) };
        form.Controls.AddRange([day, month]);
        form.Show(this);
        int changes = 0;
        day.ValueChanged += (_, _) => changes++;
        month.ValueChanged += (_, _) => changes++;
        var edit = day.Controls.OfType<TextBox>().Single();

        // Bấm chọn ngày: báo thay đổi đúng một lần và lịch tự đóng.
        day.Open();
        var view = day.Calendar ?? throw new Exception("Calendar not opened");
        view.Press(view.CenterOf(new(2026, 3, 18)));
        Check(day.Value == new DateTime(2026, 3, 18) && changes == 1 && day.Calendar == null, "Pick a day");

        // Tiêu đề: ngày, tháng, năm. Chọn ngược lại từ năm xuống ngày.
        await Task.Delay(220);
        day.Open();
        view = day.Calendar!;
        view.Press(view.TitleCenter);
        view.Press(view.TitleCenter);
        view.Press(view.CenterOf(new(2024, 1, 1)));
        view.Press(view.CenterOf(new(2024, 2, 1)));
        view.Press(view.CenterOf(new(2024, 2, 29)));
        Check(day.Value == new DateTime(2024, 2, 29) && changes == 2, "Pick year, month, day");

        // Gõ số khi lịch đang mở thì lịch đóng và ô nhận số đó.
        await Task.Delay(220);
        day.Open();
        SendMessageW(day.Calendar!.Handle, 0x102, '7', 0);
        Check(day.Calendar == null && edit.Text == "7", "Type while calendar is open");
        bool rejected = false;
        try { _ = day.Value; } catch (InvalidOperationException) { rejected = true; }
        Check(rejected && day.Selected == new DateTime(2024, 2, 29), "Unfinished date accepted");
        edit.Text = "1/12/2026";
        Check(day.Value == new DateTime(2026, 12, 1), "Typed date");
        day.MaxDate = new(2026, 11, 30);
        day.Value = new(2026, 11, 30);
        edit.Text = "1/12/2026";
        rejected = false;
        try { _ = day.Value; } catch (InvalidOperationException) { rejected = true; }
        Check(rejected, "Date after the limit accepted");
        day.Value = new(2026, 11, 2);

        // Bấm › ba lần liền chỉ báo một lần, bấm ‹ lùi một tháng.
        changes = 0;
        for (int i = 0; i < 3; i++) PressMouse(month, new(month.Width - 8, month.Height / 2));
        Check(month.Value == new DateTime(2026, 6, 1), "Next month");
        await Task.Delay(500);
        Check(changes == 1, $"Month changes reported {changes} times");
        PressMouse(month, new(8, month.Height / 2));
        Check(month.Value == new DateTime(2026, 5, 1), "Previous month");
        month.Open();
        view = month.Calendar!;
        view.Press(view.NavCenter(2));
        view.Press(view.CenterOf(new(2027, 1, 1)));
        Check(month.Value == new DateTime(2027, 1, 1), "Pick month of next year");

        // Sát mép dưới và mép phải thì lịch vẫn nằm trọn trong màn hình.
        form.Location = new(area.Right - form.Width, area.Bottom - form.Height);
        await Task.Delay(220);
        day.Left = form.ClientSize.Width - day.Width;
        day.Open();
        var shown = day.Calendar!.RectangleToScreen(day.Calendar.ClientRectangle);
        Check(area.Contains(shown), $"Calendar outside the screen {shown} {area}");
        form.Close();
        log.WriteLine("Date and month picker OK");
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern nint FindWindowW(string kind, string title);

    // Mật khẩu email thật sự nằm trên đĩa ở dạng mã hóa, tách riêng theo database và tài khoản.
    private static void CheckMailSecrets()
    {
        const string account = "app@smtp.example.test", password = "bí mật 123";
        var secrets = new MailSecrets($"Server=.;Database=Smoke_{Guid.NewGuid():N}");
        try
        {
            Check(secrets.Read(account) == null, "Secret exists before saving");
            secrets.Write(account, password);
            Check(secrets.Read(account) == password && secrets.Read("khac@smtp.example.test") == null, "Read mail password");
            Check(new MailSecrets("Server=.;Database=Khac").Read(account) == null, "Mail password shared between databases");
            var raw = File.ReadAllBytes(secrets.FileOf(account));
            Check(raw.AsSpan().IndexOf(System.Text.Encoding.UTF8.GetBytes(password)) < 0, "Mail password readable on disk");
            raw[^1] ^= 1;
            File.WriteAllBytes(secrets.FileOf(account), raw);
            Check(secrets.Read(account) == null, "Damaged mail password accepted");
        }
        finally { File.Delete(secrets.FileOf(account)); }
    }

    // Bấm nút Gửi thử thật: máy chủ không có thì báo lỗi, hộp thoại vẫn mở và nhập tiếp được.
    private async Task CheckSendTestButtonAsync()
    {
        using var form = Prepare(SettingsDialog(SettingsSection.Smtp));
        var boxes = Boxes<AntdUI.Input>(form);
        (boxes[0].Text, boxes[1].Text, boxes[2].Text) = ("127.0.0.1", "", "");
        boxes[3].Text = "nhatro@example.test";
        Boxes<ComboBox>(form)[0].SelectedIndex = 2;
        Boxes<NumberBox>(form)[0].Value = 1; // Không có chương trình nào nghe ở cổng 1.
        bool reported = false;
        var title = form.Text;
        int before = DialogWatch.Closed(title);
        using var timer = new System.Windows.Forms.Timer { Interval = 50 };
        timer.Tick += (_, _) =>
        {
            reported |= DialogWatch.Closed(title) > before;
            var message = FindWindowW("#32770", title);
            if (message == 0) return;
            reported = true;
            SendMessageW(message, 0x10, 0, 0);
        };
        timer.Start();
        var send = form.Controls.OfType<Panel>().SelectMany(p => p.Controls.OfType<AntdUI.Button>()).Single(b => b.Text == "Gửi thử");
        send.PerformClick();
        for (int i = 0; i < 400 && !(reported && send.Parent!.Enabled); i++) await Task.Delay(50);
        Check(reported && send.Parent!.Enabled && form.Visible && form.DialogResult == DialogResult.None, "Send test button");
        form.Close();
    }

    private EntryDialog SettingsDialog(SettingsSection? section) => (EntryDialog)SettingsEditor(SettingsRows().Single(r => r.Section == section && !r.Addresses));

    // Ô nhập theo thứ tự trên hộp thoại.
    private static T[] Boxes<T>(EntryDialog form) where T : Control =>
        form.Controls.OfType<Panel>().SelectMany(p => p.Controls.OfType<TableLayoutPanel>()).SelectMany(t => t.Controls.OfType<T>()).ToArray();

    private async Task CheckSettingsAsync(SqlSmoke? test, TextWriter log)
    {
        await OpenAsync(dgvCaiDat);
        var auth = Get<IAuthService>();
        var owner = Get<IUserContext>().CurrentUser!.Email;
        const string changed = "ChuTro2026";
        async Task ChangeAsync(string from, string to, bool ok)
        {
            using var form = SettingsDialog(null);
            var boxes = Boxes<AntdUI.Input>(form);
            (boxes[0].Text, boxes[1].Text, boxes[2].Text) = (from, to, to);
            var result = await form.SaveAsync!();
            Check(result.Success == ok, $"Change password {ok} {result.ErrorSummary}");
        }
        await ChangeAsync("sai", changed, false);
        await ChangeAsync(DemoSeeder.DemoPassword, changed, true);
        Check(SettingsRows().Single(r => r is { Section: null, Addresses: false }).Summary.Contains("Đổi lần cuối"), "Password row");
        using (var login = new FrmDangNhap(auth))
        {
            var list = (ComboBox)login.Controls.Find("cboTaiKhoan", true).Single();
            Check(login.Controls.Find("txtMatKhau", true).Single().Text == "", "Changed password prefilled");
            list.SelectedIndex = 1;
            Check(login.Controls.Find("txtMatKhau", true).Single().Text == DemoSeeder.DemoPassword, "Demo password not prefilled");
        }
        Check(!(await auth.LoginAsync(owner, DemoSeeder.DemoPassword)).Success && (await auth.LoginAsync(owner, changed)).Success, "New password");
        // Trả tài khoản về mật khẩu mẫu cho các bước kiểm tra sau.
        var service = Get<ISettingsService>();
        using (var scope = services.CreateScope())
        {
            var data = scope.ServiceProvider.GetRequiredService<IDataContext>();
            var user = data.Users.Find(u => u.Email == owner).Single();
            data.Write(() => { user.PasswordHash = ""; }, EntityKind.User);
        }
        Check((await auth.LoginAsync(owner, DemoSeeder.DemoPassword)).Success, "Restore owner password");
        log.WriteLine("Change password OK");

        await OpenAsync(dgvNhanVien);
        Check(btnChiTiet.Visible, "Reset password button");
        await OpenAsync(dgvCaiDat);

        using (var form = SettingsDialog(SettingsSection.Smtp))
        {
            var boxes = Boxes<AntdUI.Input>(form);
            Boxes<CheckBox>(form)[0].Checked = true;
            boxes[1].Text = "nhatro@example.test";
            Check(!(await form.SaveAsync!()).Success, "Mail saved without password");
            boxes[2].Text = "bi-mat-smtp";
            var saved = await form.SaveAsync!();
            Check(saved.Success, "Save mail " + saved.ErrorSummary);
        }
        var smtp = service.GetCopy().Smtp;
        Check(smtp is { Enabled: true, Host: "smtp.gmail.com", Port: 587, Encryption: "STARTTLS", UseAuthentication: true, FromEmail: "nhatro@example.test" } &&
            Get<IMailService>().HasPassword(smtp), "Mail settings");
        using (var form = SettingsDialog(SettingsSection.Smtp))
        {
            Check(Boxes<AntdUI.Input>(form)[2].Text == "", "Saved password shown");
            Boxes<CheckBox>(form)[0].Checked = false;
            Check((await form.SaveAsync!()).Success, "Turn mail off");
        }
        CheckMailSecrets();
        await CheckSendTestButtonAsync();
        log.WriteLine("Mail settings, encrypted password and send test button OK");

        if (test == null) return;
        using (var form = SettingsDialog(SettingsSection.Backup))
        {
            Boxes<AntdUI.Input>(form)[0].Text = "saoluu";
            Check(!(await form.SaveAsync!()).Success, "Relative backup folder accepted");
            Boxes<AntdUI.Input>(form)[0].Text = @"C:\Khong_Co_Thu_Muc_Nay";
            var missing = await form.SaveAsync!();
            Check(!missing.Success && missing.ErrorSummary.Contains("không ghi được"), "Missing backup folder: " + missing.ErrorSummary);
            Check(service.GetCopy().Backup.LastBackupAt == null, "Failed backup recorded");
        }
        var backup = await Get<IBackupService>().RunAsync("");
        Check(backup.Success, "Backup " + backup.ErrorSummary);
        try { test.CheckBackup(backup.Value!); }
        finally { test.DeleteBackup(backup.Value!); }
        Check(service.GetCopy().Backup.LastBackupAt != null, "Backup time not recorded");
        log.WriteLine("Backup created, verified and removed OK");
    }
}
