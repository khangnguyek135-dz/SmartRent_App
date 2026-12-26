namespace SmartRent.WinForms;

public partial class FrmChinh
{
    // Section trống là dòng đổi mật khẩu của tài khoản đang đăng nhập, hoặc danh mục địa chỉ.
    private sealed record SettingsRow(SettingsSection? Section, string Title, string Summary, bool Addresses = false);

    // Chạy không có SQL Server thì không có tệp nào để sao lưu.
    private bool SqlMode => services.GetService<IBackupService>() != null;

    private void RefreshAppearance()
    {
        var settings = Get<ISettingsService>().GetCopy();
        Ui.Set(settings.Appearance);
        Ui.Apply(this);
        Text = $"{settings.General.WorkspaceName}   •   {Ui.Text("Quản lý cho thuê")}";
        var user = Get<IUserContext>();
        lblNguoiDung.Text = $"{user.ActorName}    /    {Ui.Text(StatusMapper.MapAny(user.Role).Label)}";
        // Tên chương trình cùng nền với menu ở cả giao diện sáng và tối.
        lblBrand.BackColor = pnlMenu.BackColor;
        lblBrand.ForeColor = Color.White;
        TranslateNotifications();
        if (cboCoSo.Items.Count > 0) LoadProperties();
    }

    private void ConfigureSettingsGrid()
    {
        dgvCaiDat.Columns.Clear();
        dgvCaiDat.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colSection", DataPropertyName = "Section", HeaderText = "Nhóm cài đặt", FillWeight = 30
        });
        dgvCaiDat.Columns.Add(new DataGridViewTextBoxColumn
        {
            Name = "colSummary", DataPropertyName = "Summary", HeaderText = "Giá trị hiện tại", FillWeight = 70
        });
    }

    private IEnumerable<SettingsRow> SettingsRows()
    {
        var s = Get<ISettingsService>().GetCopy();
        yield return new(SettingsSection.Appearance, Ui.Text("Giao diện cá nhân"),
            $"{Ui.ThemeName(s.Appearance.Theme)}   •   {(s.Appearance.Language == "en-US" ? "English" : "Tiếng Việt")}");
        var account = Get<IUserContext>().CurrentUser;
        yield return new(null, Ui.Text("Đổi mật khẩu"), $"{account?.Email}   •   " + (string.IsNullOrEmpty(account?.PasswordHash)
            ? Ui.Text("Đang dùng mật khẩu mặc định, nên đổi") : $"{Ui.Text("Đổi lần cuối")} {account.PasswordChangedAt:dd/MM/yyyy}"));
        if (!Can(Permission.ManageSettings)) yield break;
        yield return new(SettingsSection.General, Ui.Text("Cài đặt chung"),
            $"{s.General.WorkspaceName}   •   {s.General.Currency}   •   {s.General.DateFormat}");
        yield return new(SettingsSection.Organization, Ui.Text("Thông tin chủ trọ, đơn vị"),
            string.Join("   •   ", new[] { s.Organization.OwnerName, s.Organization.LegalName, s.Organization.Phone, s.Organization.Email }.Where(v => !string.IsNullOrWhiteSpace(v)).Distinct()));
        yield return new(SettingsSection.Billing, Ui.Text("Hóa đơn và đơn giá"),
            $"{Ui.Text("Hạn thanh toán")} {s.Billing.DueDays} {Ui.Text("ngày")}   •   {Ui.Text("Điện")} {s.Billing.DefaultElectricityPrice:N0} ₫   •   {Ui.Text("Nước")} {s.Billing.DefaultWaterPrice:N0} ₫");
        var places = Get<AddressDirectory>();
        yield return new(null, Ui.Text("Danh mục địa chỉ"),
            $"{places.Provinces.Count} {Ui.Text("tỉnh, thành phố")}   •   {places.WardCount:N0} {Ui.Text("phường, xã")}   •   {Ui.Text("Cập nhật")} {places.Updated:dd/MM/yyyy}", true);
        yield return new(SettingsSection.Smtp, Ui.Text("Email (SMTP)"), s.Smtp.Enabled
            ? $"{s.Smtp.FromEmail}   •   {s.Smtp.Host}:{s.Smtp.Port}" : Ui.Text("Chưa bật gửi email"));
        yield return new(SettingsSection.Notifications, Ui.Text("Thông báo"), Ui.Text("Chọn thông báo trong ứng dụng"));
        yield return new(SettingsSection.Reminders, Ui.Text("Lịch nhắc"),
            $"{s.Reminders.SendTime}   •   {Ui.Text("Chỉ lưu lịch, chưa gửi email hoặc SMS")}");
        if (SqlMode) yield return new(SettingsSection.Backup, Ui.Text("Sao lưu dữ liệu"), s.Backup.LastBackupAt is { } last
            ? $"{Ui.Text("Lần gần nhất")} {last:HH:mm dd/MM/yyyy}" : Ui.Text("Chưa sao lưu lần nào"));
    }

    private EntryDialog AddressEditor(SettingsRow row)
    {
        var dialog = new EntryDialog(row.Title, "Cập nhật ngay");
        dialog.Note(row.Summary);
        dialog.Note("Danh mục hai cấp áp dụng từ 01/07/2025, tự tải lại mỗi 7 ngày khi mở chương trình. Chỉ tải danh mục về, không gửi địa chỉ nào đi.");
        dialog.SaveAsync = () => Get<AddressDirectory>().RefreshAsync();
        return dialog;
    }

    private Form SettingsEditor(SettingsRow row)
    {
        if (row.Addresses) return AddressEditor(row);
        if (row.Section == null) return PasswordEditor(row.Title);
        var service = Get<ISettingsService>();
        if (row.Section != SettingsSection.Appearance && !Can(Permission.ManageSettings))
            throw new InvalidOperationException("Không có quyền quản lý cài đặt.");
        if (row.Section == SettingsSection.General) return new FrmCaiDat(service, !SqlMode);
        var s = service.GetCopy();
        if (row.Section == SettingsSection.Smtp) return MailEditor(row.Title, s.Smtp);
        if (row.Section == SettingsSection.Backup) return BackupEditor(row.Title, s.Backup);
        var form = new EntryDialog(row.Title);
        Action apply;
        switch (row.Section)
        {
            case SettingsSection.Appearance:
                string[] themes = ["Light", "Dark", "System"];
                var theme = form.Options("Chủ đề", themes.Select(Ui.ThemeName).ToArray(),
                    Math.Max(0, Array.IndexOf(themes, s.Appearance.Theme)));
                var language = form.Options("Ngôn ngữ", ["Tiếng Việt", "English"], s.Appearance.Language == "en-US" ? 1 : 0);
                apply = () =>
                {
                    s.Appearance.Theme = themes[theme.SelectedIndex];
                    s.Appearance.Language = language.SelectedIndex == 1 ? "en-US" : "vi-VN";
                };
                break;
            case SettingsSection.Organization:
                var o = s.Organization;
                form.Note("Thông tin này được in lên hợp đồng, hóa đơn và phiếu thu.");
                var owner = form.Input("Họ tên chủ trọ", o.OwnerName);
                var born = form.OptionalDate("Ngày sinh", o.OwnerBirthDate, new DateTime(1980, 1, 1));
                var number = form.Input("Số CCCD", o.OwnerIdNumber ?? "");
                var issued = form.OptionalDate("Ngày cấp", o.OwnerIdIssuedOn, DateTime.Today);
                var place = form.Input("Nơi cấp", o.OwnerIdIssuedPlace ?? "");
                born.MaxDate = issued.MaxDate = DateTime.Today;
                var address = form.Address(Get<AddressDirectory>(), "Số nhà, tên đường", o.Address);
                var name = form.Input("Tên đơn vị", o.LegalName);
                var phone = form.Input("Điện thoại", o.Phone);
                var email = form.Input("Email", o.Email);
                var tax = form.Input("Mã số thuế", o.TaxCode);
                var bank = form.Input("Ngân hàng", o.BankName);
                var account = form.Input("Số tài khoản", o.BankAccount);
                var holder = form.Input("Chủ tài khoản", o.BankAccountName);
                apply = () =>
                {
                    o.LegalName = name.Text.Trim();
                    o.OwnerName = owner.Text.Trim();
                    o.Address = address.Checked().ToString();
                    o.OwnerBirthDate = born.Optional is { } birth ? DateOnly.FromDateTime(birth) : null;
                    o.OwnerIdNumber = number.Text.Trim();
                    o.OwnerIdIssuedOn = issued.Optional is { } day ? DateOnly.FromDateTime(day) : null;
                    o.OwnerIdIssuedPlace = place.Text.Trim();
                    o.Phone = phone.Text.Trim();
                    o.Email = email.Text.Trim();
                    o.TaxCode = tax.Text.Trim();
                    o.BankName = bank.Text.Trim();
                    o.BankAccount = account.Text.Trim();
                    o.BankAccountName = holder.Text.Trim();
                };
                break;
            case SettingsSection.Billing:
                var b = s.Billing;
                var day = form.Number("Ngày lập mặc định", b.DefaultInvoiceDay, 1, 28);
                var due = form.Number("Hạn trả (ngày)", b.DueDays, 0, 60);
                var power = form.Number("Điện cơ sở mới (₫/kWh)", b.DefaultElectricityPrice, 1);
                var water = form.Number("Nước cơ sở mới (₫/m³)", b.DefaultWaterPrice, 1);
                var warning = form.Number("Báo hết hạn HĐ (ngày)", b.ContractExpiringWarningDays, 7, 120);
                var prorate = form.Flag("Tính theo ngày ở thực tế", b.ProrateFirstAndLastMonth);
                var factor = form.Number("Báo dùng nhiều khi gấp (lần)", b.AnomalyFactor, 1.1m, 5, 1);
                factor.Increment = 0.1m;
                var minPower = form.Number("Bỏ qua điện dưới (kWh)", b.AnomalyMinElectricity, 0, 1000);
                var minWater = form.Number("Bỏ qua nước dưới (m³)", b.AnomalyMinWater, 0, 1000);
                form.Note("Chỉ số điện nước bị đánh dấu bất thường khi tăng quá số lần này so với trung bình 3 kỳ trước.");
                apply = () =>
                {
                    b.DefaultInvoiceDay = (int)day.Value;
                    b.DueDays = (int)due.Value;
                    b.DefaultElectricityPrice = power.Value;
                    b.DefaultWaterPrice = water.Value;
                    b.ContractExpiringWarningDays = (int)warning.Value;
                    b.ProrateFirstAndLastMonth = prorate.Checked;
                    b.AnomalyFactor = factor.Value;
                    b.AnomalyMinElectricity = minPower.Value;
                    b.AnomalyMinWater = minWater.Value;
                };
                break;
            case SettingsSection.Notifications:
                var n = s.Notifications;
                var overdue = form.Flag("Hóa đơn quá hạn", n.InvoiceOverdue);
                var expiry = form.Flag("Hợp đồng sắp hết hạn", n.ContractExpiring);
                var payment = form.Flag("Đã thu tiền", n.PaymentReceived);
                var missing = form.Flag("Thiếu chỉ số", n.MeterReadingMissing);
                var ticket = form.Flag("Yêu cầu bảo trì mới", n.NewTicket);
                var maintenance = form.Flag("Đến hạn bảo trì", n.MaintenanceDue);
                var toast = form.Flag("Hiện khung báo ở góc màn hình", n.ShowToastForNew);
                apply = () =>
                {
                    n.InvoiceOverdue = overdue.Checked;
                    n.ContractExpiring = expiry.Checked;
                    n.PaymentReceived = payment.Checked;
                    n.MeterReadingMissing = missing.Checked;
                    n.NewTicket = ticket.Checked;
                    n.MaintenanceDue = maintenance.Checked;
                    n.ShowToastForNew = toast.Checked;
                };
                break;
            case SettingsSection.Reminders:
                var r = s.Reminders;
                form.Text += " · " + Ui.Text("Chỉ lưu lịch, chưa gửi email hoặc SMS");
                var invoices = form.Flag("Nhắc thanh toán", r.SendPaymentReminder);
                var before = form.Input("Ngày trước hạn (7,3,1)", r.BeforeDueDays);
                var after = form.Input("Ngày sau hạn (1,3,7)", r.AfterDueDays);
                var contracts = form.Flag("Nhắc hết hạn hợp đồng", r.SendContractReminder);
                var days = form.Number("Số ngày trước hết hạn", r.ContractReminderDays, 7, 120);
                var time = form.Input("Giờ nhắc (HH:mm)", r.SendTime);
                apply = () =>
                {
                    r.SendPaymentReminder = invoices.Checked;
                    r.BeforeDueDays = before.Text.Trim();
                    r.AfterDueDays = after.Text.Trim();
                    r.SendContractReminder = contracts.Checked;
                    r.ContractReminderDays = (int)days.Value;
                    r.SendTime = time.Text.Trim();
                };
                break;
            default: throw new ArgumentOutOfRangeException(nameof(row));
        }
        form.SaveAsync = () =>
        {
            apply();
            return service.SaveSectionAsync(row.Section.Value, s);
        };
        return form;
    }
}
