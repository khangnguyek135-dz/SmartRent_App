namespace SmartRent.WinForms;

// Kiểm tra trang Hợp đồng và Thông báo bằng chính các form người dùng thao tác.
public partial class FrmChinh
{
    private static void Check(bool ok, string what)
    {
        if (!ok) throw new Exception(what);
    }

    private T Prepare<T>(T form) where T : Form
    {
        form.StartPosition = FormStartPosition.Manual;
        form.Location = Location;
        form.ShowInTaskbar = false;
        form.Show(this);
        return form;
    }

    private async Task CheckContractsAsync(Action<Form, string> capture, Func<Form, Task> save, TextWriter log)
    {
        var service = Get<IContractService>();
        foreach (var (filter, label, count, _) in ContractFilters)
        {
            ContractFilter = filter;
            await ReloadAsync();
            var counts = await service.GetCountsAsync(null);
            Check(totalRows == count(counts) && filters[dgvHopDong].Count(filter) == totalRows, $"Contract count {label}: {totalRows} / {count(counts)}");
            Check(dgvHopDong.Rows.Cast<DataGridViewRow>().All(r => r.Tag is ContractListItem c &&
                (filter == "all" ? !c.IsMissing : filter == "missing" ? c.IsMissing : c.Status.ToString() == filter)), "Contract filter " + label);
        }
        ContractFilter = "all";
        await ReloadAsync();
        foreach (int width in new[] { 1024, 1366 })
        {
            Size = new Size(width, width == 1024 ? 640 : 768);
            await Task.Delay(100);
            capture(this, "dgvHopDong" + width);
        }
        log.WriteLine("Contract filters and counts OK");

        async Task<int> DraftAsync()
        {
            var before = (await service.GetListAsync(new(Filter: "Draft", PageSize: 200))).Items.Select(c => c.ContractId).ToHashSet();
            using var form = Prepare((FrmHopDong)(await EditorAsync(true))!);
            capture(form, "FrmHopDong");
            await save(form);
            form.Close();
            return (await service.GetListAsync(new(Filter: "Draft", PageSize: 200))).Items.Single(c => !before.Contains(c.ContractId)).ContractId!.Value;
        }
        async Task<ContractDetail> Detail(int id) => await service.GetDetailAsync(id) ?? throw new Exception("Contract missing");
        async Task ActAsync(int id, ContractAction action, Action<FrmThaoTacHopDong>? fill = null)
        {
            using var form = Prepare(new FrmThaoTacHopDong(service, await Detail(id), action));
            form.Input<MemoBox>("txtLyDo").Text = "Kiểm tra thao tác";
            fill?.Invoke(form);
            capture(form, "HopDong" + action);
            await save(form);
            form.Close();
        }

        int draft = await DraftAsync();
        using (var form = Prepare(new FrmHopDong(service, Get<IOccupancyService>(), null, await Detail(draft))))
        {
            form.Input<NumericUpDown>("numGia").Value = 3_333_000;
            form.Input<CheckBox>("chkCoDinh").Checked = true;
            await save(form);
            form.Close();
        }
        var edited = await Detail(draft);
        Check(edited.Contract.Current is { MonthlyRent: 3_333_000, FixUtilityPrices: true, ElectricityPrice: > 0 } && edited.Contract.Versions.Count == 1, "Edit draft");
        await ActAsync(draft, ContractAction.Sign);
        Check((await Detail(draft)).Contract.Status == ContractStatus.Active, "Sign");
        await ActAsync(draft, ContractAction.AdjustPrice, f => f.Input<NumericUpDown>("numGia").Value = 3_500_000);
        await ActAsync(draft, ContractAction.Amend, f => f.Input<NumericUpDown>("numPhi").Value = 99_000);
        await ActAsync(draft, ContractAction.Renew, f => f.Input<NumericUpDown>("numThang").Value = 6);
        var signed = await Detail(draft);
        Check(signed.Contract.Versions.Count == 4 && signed.Contract.Current is { MonthlyRent: 3_500_000, ServiceFee: 99_000, DurationMonths: 6 } &&
            signed.Contract.EndDate == ContractRules.EndDate(edited.Contract.EndDate.AddDays(1), 6), "Contract versions");
        using (var form = Prepare(await ContractFormAsync(draft)))
        {
            Check(form.Shows("btnGiaHan", "btnDoiGia", "btnPhuLuc", "btnKetThuc", "btnXemPdf") && !form.Shows("btnVeNhap") && !form.Shows("btnKy") && !form.Shows("btnSuaNhap"), "Signed contract buttons");
            var tabs = form.Input<TabControl>("tabNoiDung");
            foreach (TabPage page in tabs.TabPages)
            {
                tabs.SelectedTab = page;
                await Task.Delay(50);
                capture(form, "ChiTiet" + page.Name);
            }
            Check(form.Input<DataGridView>("dgvPhienBan").Rows.Count == 4 && form.Input<DataGridView>("dgvLichSu").Rows.Count >= 6, "Contract history");
            form.Close();
        }
        await ActAsync(draft, ContractAction.Terminate);
        using (var form = Prepare(await ContractFormAsync(draft)))
        {
            Check(!form.Shows("btnGiaHan") && !form.Shows("btnKetThuc") && form.Shows("btnMoLai", "btnXemPdf"), "Terminated contract buttons");
            form.Close();
        }
        int mistake = await DraftAsync();
        await ActAsync(mistake, ContractAction.CancelDraft);
        Check(await service.GetDetailAsync(mistake) == null, "Cancel draft");
        log.WriteLine("Contract draft, sign, price, amend, renew, terminate, cancel OK");

        // Kết thúc hợp đồng khi khách còn ở: khách vào mục "chưa có hợp đồng", rồi lập và ký hợp đồng mới từ đó.
        var stay = (await service.GetListAsync(new(Filter: "Active", PageSize: 200))).Items.First(c => c.TenantStaying);
        int missing = (await service.GetCountsAsync(null)).Missing;
        await ActAsync(stay.ContractId!.Value, ContractAction.Terminate);
        ContractFilter = "missing";
        await ReloadAsync();
        var row = dgvHopDong.Rows.Cast<DataGridViewRow>().Select(r => (ContractListItem)r.Tag!).Single(c => c.TenantId == stay.TenantId);
        Check(totalRows == missing + 1, "Missing contract count");
        capture(this, "dgvHopDongThieu");
        using (var form = Prepare(new FrmHopDong(service, Get<IOccupancyService>(), row.PropertyId, null, row.TenantId, row.RoomId)))
        {
            Check(form.Input<ComboBox>("cboKhach").Key() == row.TenantId && form.Input<ComboBox>("cboPhong").Key() == row.RoomId &&
                form.Input<ComboBox>("cboPhong").Items.Count == 1, "Preset tenant and room");
            await save(form);
            form.Close();
        }
        int renewed = (await service.GetListAsync(new(Filter: "Draft", PageSize: 200))).Items.Single(c => c.TenantId == row.TenantId && c.RoomId == row.RoomId).ContractId!.Value;
        await ActAsync(renewed, ContractAction.Sign);
        Check((await service.GetCountsAsync(null)).Missing == missing && (await Detail(renewed)).Occupancy != null, "New contract linked to stay");
        ContractFilter = "all";
        await ReloadAsync();
        log.WriteLine("Contract for a staying tenant OK");
    }

    private async Task CheckNotificationsAsync(Action<Form, string> capture, TextWriter log)
    {
        var service = Get<INotificationService>();
        List<NotificationItem> Shown() => dgvThongBao.Rows.Cast<DataGridViewRow>().Select(r => (NotificationItem)r.Tag!).ToList();
        async Task FilterAsync(int state, int type = 0)
        {
            cboLocThongBao.SelectedIndex = state;
            cboLoaiThongBao.SelectedIndex = type;
            await ReloadAsync();
        }
        string Badge() => btnThongBao.Text ?? "";
        Check(Badge() == (unreadCount == 0 ? "Thông báo" : $"Thông báo ({unreadCount})") && unreadCount == service.GetUnreadCount(), "Unread badge");
        Check(btnChuong.Text == (unreadCount == 0 ? "" : unreadCount.ToString()), "Bell");
        Check(await service.RefreshAsync() == 0, "Second scan created duplicates");
        foreach (int width in new[] { 1024, 1366 })
        {
            Size = new Size(width, width == 1024 ? 640 : 768);
            await Task.Delay(100);
            Check(ActiveControl != btnDangXuat, "Focus on logout");
            capture(this, "dgvThongBao" + width);
        }

        await FilterAsync(0);
        Check(Shown().Count > 0 && Shown().All(n => !n.IsHandled), "Open filter");
        await FilterAsync(2);
        var all = Shown();
        foreach (var type in Enum.GetValues<NotificationType>())
        {
            await FilterAsync(2, (int)type + 1);
            Check(Shown().Count == all.Count(n => n.Type == type) && Shown().All(n => n.Type == type), "Type filter " + type);
        }
        log.WriteLine($"Notification filters OK ({all.Count} items, {unreadCount} unread)");

        await FilterAsync(0);
        dgvThongBao.CurrentCell = dgvThongBao.Rows[^1].Cells[0];
        var item = (NotificationItem)Selected!;
        int unread = unreadCount;
        await EditAsync(false);
        Check(Selected is NotificationItem s && s.Id == item.Id && s.IsRead != item.IsRead, "Toggle read keeps the row");
        Check(unreadCount == unread + (item.IsRead ? 1 : -1), "Badge after toggle");
        await HandleNotificationAsync();
        Check(Shown().All(n => n.Id != item.Id), "Handled item hidden");
        await FilterAsync(2);
        Check(Shown().Single(n => n.Id == item.Id) is { IsHandled: true, IsRead: true, HandledBy: not null }, "Handled state");

        // Mỗi loại thông báo phải dẫn tới đúng hồ sơ.
        foreach (var sample in all.GroupBy(n => n.Target?.Kind).Select(g => g.First()))
        {
            await OpenAsync(dgvThongBao);
            await OpenNotificationAsync(sample);
            Check(grid != dgvThongBao && grid.Rows.Count > 0, $"Open {sample.Target?.Kind}: {grid.Name} {txtTimKiem.Text}");
            int? found = Selected switch
            {
                InvoiceRow x => x.Id, TenantListItem x => x.Id, ContractListItem x => x.ContractId, TicketRow x => x.Id, PaymentRow x => x.Id, _ => null
            };
            Check(found == null || found == sample.Target!.Id, "Wrong record for " + sample.Title);
            log.WriteLine($"{sample.Target?.Kind} -> {grid.Name}");
        }

        // Gia hạn hợp đồng thì nhắc "sắp hết hạn" tự đóng.
        var contracts = Get<IContractService>();
        var expiring = (await contracts.GetListAsync(new(Filter: "ExpiringSoon", PageSize: 200))).Items.First(c => c.TenantStaying);
        bool Open(NotificationItem n) => n.Target == new NavigationTarget(EntityKind.Contract, expiring.ContractId) && !n.IsHandled;
        await OpenAsync(dgvThongBao);
        Check(Shown().Any(Open), "Expiring contract alert");
        Check((await contracts.RenewAsync(expiring.ContractId!.Value, new(12, expiring.MonthlyRent, null))).Success, "Renew");
        await RefreshAsync();
        Check(!Shown().Any(Open), "Alert closes after renewal");
        await service.MarkAllReadAsync();
        await ReloadAsync();
        Check(unreadCount == 0 && Badge() == "Thông báo" && !btnDocTatCa.Enabled, "Read all");
        log.WriteLine("Notification read, handled, navigation and auto-close OK");
    }
}

internal static class SmokeForms
{
    internal static T Input<T>(this Form form, string name) where T : Control => (T)form.Controls.Find(name, true).Single();
    internal static bool Shows(this Form form, params string[] names) => names.All(n => form.Controls.Find(n, true).Single().Visible);
}
