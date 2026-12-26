namespace SmartRent.WinForms;

public partial class FrmChinh
{
    private sealed record SettingsRow(SettingsSection Section, string Title, string Summary);

    private void RefreshAppearance()
    {
        Ui.Set(Get<ISettingsService>().GetCopy().Appearance);
        Ui.Apply(this);
        var user = Get<IUserContext>();
        lblNguoiDung.Text = $"{user.ActorName}    /    {Ui.Text(StatusMapper.MapAny(user.Role).Label)}     •     SQL Server";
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
        if (!Can(Permission.ManageSettings)) yield break;
        yield return new(SettingsSection.General, Ui.Text("Cài đặt chung"),
            $"{s.General.WorkspaceName}   •   {s.General.TimeZone}   •   {s.General.Currency}   •   {s.General.DateFormat}   •   {s.General.SimulatedLatencyMs} ms");
        yield return new(SettingsSection.Organization, Ui.Text("Thông tin đơn vị"),
            $"{s.Organization.LegalName}   {s.Organization.Phone}   {s.Organization.Email}");
        yield return new(SettingsSection.Billing, Ui.Text("Hóa đơn và đơn giá"),
            $"{Ui.Text("Hạn thanh toán")} +{s.Billing.DueDays}   •   {Ui.Text("Điện")} {s.Billing.DefaultElectricityPrice:N0} ₫   •   {Ui.Text("Nước")} {s.Billing.DefaultWaterPrice:N0} ₫");
        yield return new(SettingsSection.Notifications, Ui.Text("Thông báo"), Ui.Text("Chọn thông báo trong ứng dụng"));
        yield return new(SettingsSection.Reminders, Ui.Text("Lịch nhắc"),
            $"{s.Reminders.SendTime}   •   {Ui.Text("Chỉ lưu lịch, chưa gửi email hoặc SMS")}");
    }

    private Form SettingsEditor(SettingsRow row)
    {
        var service = Get<ISettingsService>();
        if (row.Section != SettingsSection.Appearance && !Can(Permission.ManageSettings))
            throw new InvalidOperationException("Không có quyền quản lý cài đặt.");
        if (row.Section == SettingsSection.General) return new FrmCaiDat(service);
        var s = service.GetCopy();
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
                var name = form.Input("Tên đơn vị", o.LegalName);
                var owner = form.Input("Chủ cơ sở", o.OwnerName);
                var address = form.Input("Địa chỉ", o.Address);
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
                    o.Address = address.Text.Trim();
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
                apply = () =>
                {
                    b.DefaultInvoiceDay = (int)day.Value;
                    b.DueDays = (int)due.Value;
                    b.DefaultElectricityPrice = power.Value;
                    b.DefaultWaterPrice = water.Value;
                    b.ContractExpiringWarningDays = (int)warning.Value;
                    b.ProrateFirstAndLastMonth = prorate.Checked;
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
                apply = () =>
                {
                    n.InvoiceOverdue = overdue.Checked;
                    n.ContractExpiring = expiry.Checked;
                    n.PaymentReceived = payment.Checked;
                    n.MeterReadingMissing = missing.Checked;
                    n.NewTicket = ticket.Checked;
                    n.MaintenanceDue = maintenance.Checked;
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
            return service.SaveSectionAsync(row.Section, s);
        };
        return form;
    }
}
