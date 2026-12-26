namespace SmartRent.WinForms;

internal static class Smoke
{
    internal static void Run(IServiceProvider services, SqlSmoke? test, bool formsOnly = false)
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "smoke");
        Directory.CreateDirectory(folder);
        using var file = new StreamWriter(Path.Combine(folder, "result.txt")) { AutoFlush = true };
        using var log = TextWriter.Synchronized(file);
        using var watch = new DialogWatch(log.WriteLine);
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        try
        {
            var auth = services.GetRequiredService<IAuthService>();
            if (!auth.LoginAsync(auth.GetDemoAccounts().First(a => a.Role == UserRole.Owner).Email,
                DemoSeeder.DemoPassword).GetAwaiter().GetResult().Success) throw new InvalidOperationException("Login");
            using var main = new FrmChinh(services);
            main.WindowState = FormWindowState.Normal;
            main.StartPosition = FormStartPosition.Manual;
            main.Location = new Point(-5000, -5000);
            main.ShowInTaskbar = false;
            main.Shown += async (_, _) =>
            {
                try { await main.CheckAsync(folder, log, test, formsOnly); }
                catch (Exception ex) { log.WriteLine(ex); Environment.ExitCode = 1; }
                finally { main.Close(); }
            };
            Application.Run(main);
        }
        catch (Exception ex) { log.WriteLine(ex); Environment.ExitCode = 1; }
    }
}

public partial class FrmChinh
{
    internal async Task CheckAsync(string folder, TextWriter log, SqlSmoke? test, bool formsOnly)
    {
        while (busy) await Task.Delay(20);
        void Capture(Form form, string name)
        {
            using var image = new Bitmap(form.Width, form.Height);
            form.DrawToBitmap(image, new Rectangle(Point.Empty, form.Size));
            image.Save(Path.Combine(folder, name + ".png"));
        }
        if (formsOnly)
        {
            await CheckFormsAsync(Capture, log);
            await CheckDateBoxAsync(log);
            return;
        }
        // --pages chỉ chạy phần thao tác trên trang, --skip-pages chạy mọi phần còn lại; nhờ vậy hai phần chạy song song được.
        var args = Environment.GetCommandLineArgs();
        if (args.Contains("--pages"))
        {
            await CheckPagesAsync(Capture, log);
            log.WriteLine("OK");
            return;
        }
        static async Task SaveAsync(Form form)
        {
            var save = (AntdUI.Button)form.Controls["btnLuu"]!;
            save.PerformClick();
            while (!save.Enabled) await Task.Delay(20);
            if (form.DialogResult != DialogResult.OK) throw new Exception("Save " + form.Name);
        }
        using (var login = new FrmDangNhap(Get<IAuthService>()) { StartPosition = FormStartPosition.Manual, Location = Location, ShowInTaskbar = false })
        {
            login.Show(this);
            Capture(login, "Login");
            login.Close();
        }
        if (test != null)
        {
            await test.CheckQueriesAsync(services);
            log.WriteLine("SQL external update, search, dashboard/report and settings OK");
            var assets = Get<IAssetService>();
            var first = await assets.GetListAsync(new(PageSize: 3, SortBy: "Code"));
            var second = await assets.GetListAsync(new(PageSize: 3, PageIndex: 1, SortBy: "Code"));
            var match = await assets.GetListAsync(new(Search: first.Items[0].Code, PageSize: 1));
            if (first.Items.Count != 3 || second.Items.Count != 3 || first.Items.Intersect(second.Items).Any() ||
                match.Items.Single().Id != first.Items[0].Id) throw new Exception("Asset SQL query");
            log.WriteLine("SQL asset search, sort, paging OK");
        }
        foreach (var table in menu.Keys)
        {
            log.WriteLine(table.Name);
            await OpenAsync(table);
            log.WriteLine($"{table.Rows.Count} rows");
            if (test != null && Paged(table) && table.Rows.Count > 0)
            {
                if (table.Rows.Count > 50) throw new Exception("Unbounded grid");
                var column = table.Columns.Cast<DataGridViewColumn>().First(c => c is not DataGridViewButtonColumn);
                var text = table.Rows[0].Cells[column.Index].Value?.ToString();
                if (table != dgvNhatKy && !string.IsNullOrEmpty(text))
                {
                    txtTimKiem.Text = text;
                    await ReloadAsync();
                    if (table.Rows.Count == 0) throw new Exception("SQL grid search " + table.Name);
                    txtTimKiem.Text = "";
                    await ReloadAsync();
                }
            }
            if (!table.Visible || table.Columns.Count == 0) throw new Exception("Grid not visible");
            if (tools.ContainsKey(table) || table == dgvThanhToan || table == dgvTienCoc)
            {
                CheckRowActions(table, log);
                if (table == dgvTinhTien)
                {
                    txtTimKiem.Text = "no-batch-matches-57321";
                    await ReloadAsync();
                    if (ReadyRows().Length != 0) throw new Exception("Hidden rows included in bulk billing");
                    txtTimKiem.Text = "";
                    await ReloadAsync();
                }
            }
            if (table == dgvCaiDat)
            {
                var sections = SettingsRows().ToArray();
                if (sections.Length != (test != null ? 10 : 9)) throw new Exception("Missing settings");
                foreach (var row in sections)
                {
                    using var editor = SettingsEditor(row);
                    editor.ShowInTaskbar = false;
                    editor.Shown += (_, _) => editor.Location = Location;
                    editor.Show(this);
                    Capture(editor, "Settings-" + (row.Addresses ? "Addresses" : row.Section?.ToString() ?? "Password"));
                    if (LayoutCheck.Problems(editor).FirstOrDefault() is { } problem) throw new Exception($"{row.Title}: {problem}");
                    editor.Close();
                }
                var service = Get<ISettingsService>();
                var preferences = service.GetCopy();
                preferences.Appearance.Theme = "Dark";
                preferences.Appearance.Language = "en-US";
                if (!(await service.SaveSectionAsync(SettingsSection.Appearance, preferences)).Success)
                    throw new Exception("Save appearance");
                RefreshAppearance();
                await OpenAsync(dgvCaiDat);
                if (!Ui.Dark || btnCaiDat.Text != "Settings" || dgvCaiDat.Columns[0].HeaderText != "Settings group")
                    throw new Exception("Dark or English settings");
                Capture(this, "Settings-Dark");
                await OpenAsync(dgvHoaDon);
                if (btnChiTiet.Text != "Details" || filters[dgvHoaDon].Items.Any(i => Ui.Text(i.Text) == i.Text)) throw new Exception("English toolbar");
                Capture(this, "Invoices-Dark");
                foreach (var page in new[] { dgvTongQuan, dgvPhong, dgvDienNuoc, dgvTinhTien, dgvNhanVien, dgvKhachThue, dgvHopDong, dgvThongBao })
                {
                    await OpenAsync(page);
                    if (tools.ContainsKey(page)) CheckRowActions(page, log);
                    Capture(this, page.Name + "-Dark");
                    if (page != dgvHopDong || Selected is not ContractListItem { ContractId: { } id }) continue;
                    using var contract = Prepare(await ContractFormAsync(id));
                    Ui.Apply(contract);
                    Capture(contract, "Contract-Dark");
                    contract.Close();
                }
                await OpenAsync(dgvCaiDat);
                log.WriteLine("Settings and dark English controls OK");
            }
            if (table == dgvPhong && table.Rows[0].Cells["colPhongCode"].Value?.ToString() != ((RoomListItem)table.Rows[0].Tag!).Code)
                throw new Exception("Room columns");
            if (table == dgvTongQuan || table == dgvPhong || table == dgvBaoCao || table == dgvThuChi || table == dgvCoSo)
            {
                foreach (int width in new[] { 1024, 1366 })
                {
                    Size = new Size(width, width == 1024 ? 640 : 768);
                    await Task.Delay(100);
                    Capture(this, table.Name + width);
                }
            }
            if (table == dgvTongQuan)
            {
                var d = chartDoanhThu.DisplayedData ?? throw new Exception("Dashboard data missing");
                if (!chartDoanhThu.Visible || !chartThuChi.Visible || !chartPhong.Visible ||
                    chartThuChi.DisplayedData != d || chartPhong.DisplayedData != d ||
                    d.RevenueTrend.Count != 12 || d.CashFlowTrend.Count != 6 ||
                    d.RevenueTrend[^1].Primary != d.Revenue ||
                    d.OccupiedRooms + d.AvailableRooms + d.MaintenanceRooms + d.HiddenRooms != d.RoomCount)
                    throw new Exception("Dashboard chart mismatch");
                var initial = dtpKy.Value;
                dtpKy.Value = initial.AddMonths(-1);
                while (busy) await Task.Delay(20);
                if (chartDoanhThu.DisplayedData?.RevenueTrend[^1].Period != Period ||
                    chartThuChi.DisplayedData?.CashFlowTrend[^1].Period != Period)
                    throw new Exception("Dashboard month filter");
                dtpKy.Value = initial;
                while (busy) await Task.Delay(20);
                log.WriteLine("Dashboard charts and period filter OK");
                cboCoSo.SelectedIndex = 1;
                await ReloadAsync();
                var one = chartDoanhThu.DisplayedData!;
                if (one.TopProperties.Single().PropertyId != PropertyId || one.RoomCount >= d.RoomCount)
                    throw new Exception("Dashboard property filter");
                cboCoSo.SelectedIndex = 0;
                await ReloadAsync();
                if (kpiTongQuan.Items.Count != 8 || kpiTongQuan.Items[0].Value != Money.Format(d.Revenue) ||
                    dgvCanXuLy.Rows.Count != d.Alerts.Count || dgvCanXuLy.Bottom > lblQuaHan.Top)
                    throw new Exception("Dashboard summary");
                foreach (var alert in d.Alerts)
                {
                    await OpenAlertAsync(alert);
                    if (grid != AlertTarget(alert)) throw new Exception("Dashboard alert " + alert.Title);
                }
                await OpenAsync(dgvTongQuan);
                pnlTongQuan.AutoScrollPosition = new Point(0, 100000);
                Capture(this, "dgvTongQuanCuoi");
                pnlTongQuan.AutoScrollPosition = Point.Empty;
                log.WriteLine("Dashboard summary, property filter and alerts OK");
            }
            if (table == dgvHopDong) await CheckContractsAsync(Capture, SaveAsync, log);
            if (table == dgvThongBao) await CheckNotificationsAsync(Capture, log);
            if (table == dgvCoSo && Selected is PropertyListItem item)
            {
                var service = Get<IPropertyService>();
                using var prices = new FrmBangGia(service, (await service.GetDetailAsync(item.Id))!, true)
                    { StartPosition = FormStartPosition.Manual, Location = Location, ShowInTaskbar = false };
                prices.Show(this);
                Capture(prices, prices.Name);
                if (test != null)
                {
                    var effective = DateOnly.FromDateTime(((DateBox)prices.Controls["dtpHieuLuc"]!).Value);
                    ((NumericUpDown)prices.Controls["numDien"]!).Value = 4321;
                    await SaveAsync(prices);
                    var current = service.GetEffectiveTariff(item.Id, effective);
                    if (current?.Prices.ElectricityPrice != 4321) throw new Exception("Property tariff");
                    test.TariffId = current.Id;
                    log.WriteLine("Property tariff OK");
                }
                prices.Close();
            }
            if (table == dgvBaoCao)
            {
                cboCoSo.SelectedIndex = 1;
                foreach (int months in new[] { 3, 6, 12, 0 })
                {
                    await QuickRangeAsync(months);
                    var data = chartBaoCao.Data!;
                    if (data.Months.Count != (months == 0 ? 12 : months) || table.Rows.Count != data.Months.Count ||
                        data.Properties.Any(p => p.PropertyId != PropertyId) || data.Revenue != data.Months.Sum(m => m.Revenue))
                        throw new Exception("Report filters");
                }
                cboCoSo.SelectedIndex = 0;
                log.WriteLine("Report filters OK");
            }
            if (table == dgvThuChi)
            {
                if (btnTruoc.Bounds.IntersectsWith(lblTrangThai.Bounds) || !ClientRectangle.Contains(btnSau.Bounds)
                    || !btnSau.Visible || !btnSau.Enabled) throw new Exception("Paging buttons");
                var first = (CashEntryRow)Selected!;
                btnSau.PerformClick();
                while (busy) await Task.Delay(20);
                if (pageIndex != 1 || ((CashEntryRow)Selected!).Id == first.Id) throw new Exception("Next page");
                btnTruoc.PerformClick();
                while (busy) await Task.Delay(20);
                if (pageIndex != 0 || ((CashEntryRow)Selected!).Id != first.Id) throw new Exception("Previous page");
                log.WriteLine("WinForms next/previous buttons OK");
                foreach (int direction in new[] { 1, 2 })
                {
                    cboLocLoai.SelectedIndex = direction;
                    LoadCategories();
                    await ReloadAsync();
                    var row = (CashEntryRow)Selected!;
                    cboLocDanhMuc.SelectedIndex = cboLocDanhMuc.Items.Cast<LookupItem>().ToList().FindIndex(c => c.Id == row.CategoryId);
                    await ReloadAsync();
                    if (table.Rows.Count == 0 || table.Rows.Cast<DataGridViewRow>().Any(r =>
                        r.Tag is not CashEntryRow c || c.CategoryId != row.CategoryId || c.Direction != DirectionFilter))
                        throw new Exception("Cash filters");
                }
                cboLocLoai.SelectedIndex = 0;
                LoadCategories();
                await ReloadAsync();
                log.WriteLine("Cash filters OK");
                if (test != null)
                {
                    var before = (CashEntryRow)Selected!;
                    using var editor = (await EditorAsync(false))!;
                    editor.StartPosition = FormStartPosition.Manual;
                    editor.Location = Location;
                    editor.ShowInTaskbar = false;
                    editor.Show(this);
                    Capture(editor, "SuaPhieu");
                    ((NumericUpDown)editor.Controls["numSoTien"]!).Value += 500;
                    await SaveAsync(editor);
                    editor.Close();
                    await ReloadAsync();
                    var after = table.Rows.Cast<DataGridViewRow>().Select(r => (CashEntryRow)r.Tag!).Single(c => c.Id == before.Id);
                    if (after != (before with { Amount = before.Amount + 500 })) throw new Exception("Cash edit changed other fields");
                    test.UpdatedEntry = after;
                    log.WriteLine("Cash edit OK");
                }
            }
            if (table == dgvLuuTru)
            {
                using var transfer = await EditorAsync(false, true);
                log.WriteLine(transfer?.Name);
            }
            if (table == dgvPhong)
            {
                txtTimKiem.Text = "khong-ton-tai-987654321";
                await ReloadAsync();
                if (Selected != null) throw new Exception("Filter failed");
                txtTimKiem.Text = "";
                await ReloadAsync();
            }
            foreach (bool add in new[] { true, false })
            {
                if (!(add ? btnThem.Visible : btnSua.Visible)) continue;
                using var editor = await EditorAsync(add);
                if (editor == null) continue;
                log.WriteLine(editor.Name);
                editor.StartPosition = FormStartPosition.Manual;
                editor.Location = Location;
                editor.ShowInTaskbar = false;
                editor.Show(this);
                if (editor is FrmPhong) Capture(editor, editor.Name);
                editor.Close();
            }
        }
        Ui.Set(new AppearanceSettings());
        Ui.Apply(this);
        TranslateNotifications();
        if (btnCaiDat.Text != "Cài đặt" || dgvCaiDat.Columns[0].HeaderText != "Nhóm cài đặt")
            throw new Exception("Vietnamese captions not restored");
        await OpenAsync(dgvPhong);
        var count = dgvPhong.Rows.Count;
        using (var form = await EditorAsync(true) ?? throw new Exception("Room editor"))
        {
            form.StartPosition = FormStartPosition.Manual;
            form.Location = Location;
            form.ShowInTaskbar = false;
            form.Show(this);
            ((AntdUI.Input)form.Controls["txtMaPhong"]!).Text = "SMOKE-01";
            ((NumericUpDown)form.Controls["numGiaThue"]!).Value = 4000000;
            if (test != null)
            {
                // Open the modal room tariff dialog, switch to manual prices and apply.
                BeginInvoke(() =>
                {
                    var roomPrices = form.OwnedForms.OfType<FrmBangGia>().Single();
                    ((CheckBox)roomPrices.Controls["chkKeThua"]!).Checked = false;
                    ((NumericUpDown)roomPrices.Controls["numNuoc"]!).Value = 23456;
                    Capture(roomPrices, "GiaPhong");
                    ((AntdUI.Button)roomPrices.Controls["btnLuu"]!).PerformClick();
                });
                ((AntdUI.Button)form.Controls["btnGiaPhong"]!).PerformClick();
            }
            var linked = (CheckBox)form.Controls["chkCocTheoGiaThue"]!;
            var deposit = (NumericUpDown)form.Controls["numTienCoc"]!;
            deposit.Value = 1500000;
            linked.Checked = true;
            if (deposit.Enabled || deposit.Value != 4000000) throw new Exception("Link deposit");
            ((NumericUpDown)form.Controls["numGiaThue"]!).Value = 4300000;
            if (deposit.Value != 4300000) throw new Exception("Update deposit");
            linked.Checked = false;
            if (!deposit.Enabled || deposit.Value != 1500000) throw new Exception("Restore deposit");
            ((NumericUpDown)form.Controls["numGiaThue"]!).Value = 4000000;
            log.WriteLine("Deposit checkbox OK");
            var save = (AntdUI.Button)form.Controls["btnLuu"]!;
            save.PerformClick();
            while (!save.Enabled) await Task.Delay(20);
            if (form.DialogResult != DialogResult.OK) throw new Exception("Save room");
            form.Close();
        }
        await ReloadAsync();
        if (dgvPhong.Rows.Count != count + 1) throw new Exception("New room missing");
        txtTimKiem.Text = "SMOKE-01";
        await ReloadAsync();
        if (Selected is not RoomListItem { MonthlyRent: 4000000 } room) throw new Exception("Wrong room");
        if (test != null)
        {
            var before = test.ReadRoom(room.Id) ?? throw new Exception("SQL insert missing");
            using var form = await EditorAsync(false) ?? throw new Exception("Edit room");
            form.StartPosition = FormStartPosition.Manual;
            form.Location = Location;
            form.ShowInTaskbar = false;
            form.Show(this);
            ((NumericUpDown)form.Controls["numGiaThue"]!).Value = 4200000;
            ((AntdUI.Input)form.Controls["txtLyDo"]!).Text = "SQL test";
            var save = (AntdUI.Button)form.Controls["btnLuu"]!;
            save.PerformClick();
            while (!save.Enabled) await Task.Delay(20);
            form.Close();
            var after = test.ReadRoom(room.Id) ?? throw new Exception("SQL update missing");
            if (before.Rent != 4000000 || after.Rent != 4200000 || before.Created != after.Created || after.Updated <= before.Updated)
                throw new Exception("SQL values or timestamps incorrect");
            test.CheckReopen(room.Id, Get<IUserContext>().CurrentUser!.Id);
            log.WriteLine("SQL property tariff, manual room rates and edited cash entry persisted OK");
            log.WriteLine("SQL insert, update, timestamps, reopen, rollback OK");
        }
        if (!(await Get<IRoomService>().DeleteAsync(room.Id)).Success) throw new Exception("Delete new room");
        if (test?.ReadRoom(room.Id) != null) throw new Exception("SQL delete failed");
        log.WriteLine("Room save, reload, filter and delete OK");
        if (test != null)
        {
            await test.CheckPaymentAsync(services);
            log.WriteLine("SQL payment and allocation OK");
        }
        await CheckAccountsAsync(Capture, log);
        await CheckDateBoxAsync(log);
        await CheckSettingsAsync(test, log);
        if (!args.Contains("--skip-pages")) await CheckPagesAsync(Capture, log);
        test?.CheckPhotoUpgrade();
        await CheckPhotosAsync(Capture, test, log);
        if (test != null)
        {
            test.CheckAuthUpgrade();
            log.WriteLine("Existing database upgraded with account columns OK");
        }
        var auth = Get<IAuthService>();
        foreach (var account in auth.GetDemoAccounts().Where(a => a.Role != UserRole.Owner))
        {
            await auth.LogoutAsync();
            if (!(await auth.LoginAsync(account.Email, DemoSeeder.DemoPassword)).Success) throw new Exception("Login");
            using var other = new FrmChinh(services) { ShowInTaskbar = false, StartPosition = FormStartPosition.Manual,
                WindowState = FormWindowState.Normal, Location = Location };
            other.Show(this);
            while (other.grid == null || other.busy) await Task.Delay(20);
            if (!other.menu.ContainsKey(other.dgvTongQuan)) throw new Exception("Dashboard");
            if (other.menu.ContainsKey(other.dgvNhanVien) != Can(Permission.ManageUsers)) throw new Exception("Menu permissions");
            await other.OpenAsync(other.dgvCaiDat);
            if (other.dgvCaiDat.Rows.Count != (!Can(Permission.ManageSettings) ? 2 : test != null ? 10 : 9))
                throw new Exception($"Settings permissions: {account.Role}");
            await other.OpenAsync(other.dgvPhong);
            if (other.btnThem.Visible != Can(Permission.ManageRooms)) throw new Exception($"Room permissions {account.Role} {other.grid.Name} {other.btnThem.Visible} {Can(Permission.ManageRooms)}");
            if (other.dgvPhong.Rows.Cast<DataGridViewRow>().Any(r => !Get<IUserContext>().CanAccessProperty(((RoomListItem)r.Tag!).PropertyId)))
                throw new Exception("Room scope");
            foreach (var page in other.tools.Keys) { await other.OpenAsync(page); other.CheckRowActions(page, log); }
            log.WriteLine($"{account.Role} - {other.dgvPhong.Rows.Count} rooms OK");
            other.Close();
        }
        log.WriteLine("OK");
    }
}
