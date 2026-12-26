namespace SmartRent.WinForms;

// Kiểm tra nút thao tác từng dòng, thao tác nhiều dòng, xem trước hóa đơn, đổi trạng thái và ô địa chỉ,
// bằng đúng các hộp thoại người dùng sẽ thấy.
public partial class FrmChinh
{
    /// <summary>Mỗi dòng phải có việc tiếp theo, danh sách thao tác và đúng một trạng thái đang chọn.</summary>
    private void CheckRowActions(DataGridView table, TextWriter log)
    {
        var used = new HashSet<string>();
        foreach (DataGridViewRow row in table.Rows)
        {
            if (row.Tag is not { } item) continue;
            var list = RowActions(item);
            Check(list.Any(a => a?.Enabled == true), $"No actions: {table.Name} {row.Index}");
            Check(list.OfType<RowAction>().GroupBy(a => a.Text).All(g => g.Count() == 1), $"Repeated action: {table.Name} {row.Index}");
            using (MenuOf(list)) { }
            var states = StatusActions(item).OfType<RowAction>().ToList();
            Check(states.Count(s => s.Current) <= 1, $"Two current states: {table.Name} {row.Index}");
            used.UnionWith(list.Concat(states).OfType<RowAction>().SelectMany(a => new[] { a.Text, a.Hint ?? "" }));
            if (tools.ContainsKey(table) && NextStep(item) is { } next) used.Add(next.Text);
        }
        // Nút thao tác luôn nằm trọn trong bảng, không phải cuộn ngang mới thấy.
        Check(ButtonsShown(table), $"Row buttons hidden: {table.Name} at {Width}");
        if (Ui.English)
        {
            // Tiếng Việt còn sót lại trong giao diện tiếng Anh.
            var left = used.Where(t => t.Length > 0 && Ui.Text(t) == t && t.Any(c => c > 127)).ToList();
            Check(left.Count == 0, $"Not translated on {table.Name}: {string.Join(" | ", left)}");
        }
        log.WriteLine($"{table.Name}: {used.Count} row actions OK");
    }

    private bool ButtonsShown(DataGridView table) => !tools.ContainsKey(table) || table.Rows.Count == 0 || table.Columns["colThaoTac"] is not { } column ||
        table.GetColumnDisplayRectangle(column.Index, true).Width == column.Width;

    /// <summary>Chạy một thao tác có mở hộp thoại: chờ hộp thoại hiện ra, điền rồi bấm nút lưu.</summary>
    private async Task<bool> AnswerAsync(Func<Task<bool>> run, Action<Form> fill, Action<Form, string>? capture = null, string name = "")
    {
        Exception? failure = null;
        using var timer = new System.Windows.Forms.Timer { Interval = 50 };
        timer.Tick += (_, _) =>
        {
            if (Front == this) return;
            timer.Stop();
            var dialog = Front;
            try { capture?.Invoke(dialog, name); fill(dialog); }
            catch (Exception ex) { failure = ex; dialog.Close(); }
        };
        timer.Start();
        bool done = await run();
        return failure == null ? done : throw new Exception("Dialog " + name, failure);
    }

    private static IEnumerable<Control> Inside(Control root) => root.Controls.Cast<Control>().SelectMany(c => Inside(c).Prepend(c));

    // Điền lý do vào ô chữ cuối cùng của hộp thoại rồi bấm nút chính.
    private static void GiveReason(Form dialog)
    {
        Inside(dialog).OfType<AntdUI.Input>().Last().Text = "Kiểm tra thao tác";
        Inside(dialog).OfType<AntdUI.Button>().First(b => b.Type == AntdUI.TTypeMini.Primary).PerformClick();
    }

    private async Task CheckPagesAsync(Action<Form, string> capture, TextWriter log)
    {
        var utilities = Get<IUtilityService>();
        var billing = Get<IBillingService>();
        var invoices = Get<IInvoiceService>();
        T[] Shown<T>(DataGridView table) => table.Rows.Cast<DataGridViewRow>().Select(r => r.Tag).OfType<T>().ToArray();
        async Task FilterAsync(DataGridView table, string key) { filters[table].Key = key; await ReloadAsync(); }

        // ----- Điện nước: lọc, đánh dấu nhiều dòng, ghi cả bảng -----
        await OpenAsync(dgvDienNuoc);
        var bar = filters[dgvDienNuoc];
        int all = Shown<UtilityRow>(dgvDienNuoc).Length;
        foreach (var item in bar.Items)
        {
            await FilterAsync(dgvDienNuoc, item.Key);
            Check(Shown<UtilityRow>(dgvDienNuoc).Length == bar.Count(item.Key) && (item.Key == "all" || Shown<UtilityRow>(dgvDienNuoc).All(r => r.Status == item.Key)), "Utility filter " + item.Key);
        }
        await FilterAsync(dgvDienNuoc, "all");
        Check(bar.Items.Skip(1).Sum(i => bar.Count(i.Key)) == all, "Utility filter totals");
        Check(Shown<UtilityRow>(dgvDienNuoc).SelectMany(r => new[] { r.Electricity?.Previous, r.Electricity?.Current, r.Water?.Previous, r.Water?.Current }).All(v => v is null || v == decimal.Truncate(v.Value)), "Whole readings");

        // Tháng chưa tới thì không ghi được.
        SetPeriod(() => dtpKy.Value = dtpKy.Value.AddMonths(1));
        await ReloadAsync();
        Check(!Shown<UtilityRow>(dgvDienNuoc).Any(CanWrite), "Future month is read only");
        SetPeriod(() => dtpKy.Value = dtpKy.Value.AddMonths(-1));
        await ReloadAsync();
        // Ghi cho ba phòng một lượt, ưu tiên phòng còn thiếu.
        var write = Shown<UtilityRow>(dgvDienNuoc).Where(r => CanWrite(r) && r is { Electricity: not null, Water: not null, OccupancyId: not null }).OrderByDescending(Incomplete).Take(3).ToList();
        Check(write.Count == 3, "Rooms to read");
        tools[dgvDienNuoc].SetPicked(write.Select(r => r.RoomId));
        Check(bar.Selecting && bar.Commands[0].Enabled && bar.Commands[0].Text.Contains("(3)") && !bar.Commands[2].Enabled, "Picked rooms commands");
        using (var form = Prepare(new FrmGhiChiSo(utilities, write, Period, Get<ISettingsService>().GetCopy().Billing)))
        {
            var table = form.Input<DataGridView>("dgvChiSo");
            for (int i = 0; i < 3; i++)
            {
                table[3, i].Value = (write[i].Electricity!.Previous + 60).ToString("N0");
                table[6, i].Value = (write[i].Water!.Previous + 5).ToString("N0");
            }
            capture(form, "GhiNhieuPhong");
            Check(await form.SaveAsync(true) && form.Changed, "Bulk readings");
            form.Close();
        }
        await ReloadAsync();
        var read = Shown<UtilityRow>(dgvDienNuoc).Where(r => write.Any(w => w.RoomId == r.RoomId)).ToList();
        Check(read.All(r => r is { Status: "confirmed", Electricity.Consumption: 60, Water.Consumption: 5 }) && read.All(CanBill), "Bulk readings saved");
        Check(tools[dgvDienNuoc].Picked.Count == 3 && bar.Commands[2].Enabled, "Picks kept after reload");
        await FilterAsync(dgvDienNuoc, "missing");
        Check(tools[dgvDienNuoc].Picked.Count == 0 && !bar.Selecting, "Hidden rows unpicked");
        await FilterAsync(dgvDienNuoc, "all");
        Check(FrmGhiChiSo.Read("1.234") == 1234 && FrmGhiChiSo.Read("12,5") == -1 && FrmGhiChiSo.Read(" ") == null, "Reading text");
        log.WriteLine("Utility filters, picks and bulk readings OK");

        // ----- Tính tiền phòng: xem đủ các khoản rồi mới tạo -----
        await OpenAsync(dgvTinhTien);
        var ready = Shown<BillingRow>(dgvTinhTien).Where(r => read.Any(u => u.OccupancyId == r.OccupancyId)).ToList();
        Check(ready.Count == 3 && ready.All(r => r.State == "ready"), "Rooms ready to bill");
        tools[dgvTinhTien].SetPicked(ready.Select(r => r.OccupancyId));
        Check(filters[dgvTinhTien].Commands[0].Text.Contains("(3)"), "Picked bills");
        int before = (await invoices.GetCountsAsync(null, null)).All;
        using (var form = Prepare(await InvoiceEditorAsync(ready)))
        {
            Check(form.Current is { Items.Count: >= 3 } preview && preview.OccupancyId == ready[0].OccupancyId, "Invoice preview");
            Check(form.Input<Label>("lblThuTu").Text == "1 / 3", "Invoice position");
            await form.GoAsync(2);
            Check(form.Current!.OccupancyId == ready[2].OccupancyId, "Next invoice preview");
            Check((await invoices.GetCountsAsync(null, null)).All == before, "Preview must not create an invoice");
            form.Close();
        }
        using (var form = Prepare(await InvoiceEditorAsync([ready[0]])))
        {
            decimal total = form.Current!.Total;
            form.Charge(new(InvoiceItemKind.Surcharge, "Vệ sinh máy lạnh", 150_000));
            await form.GoAsync(0);
            Check(form.Current!.Total == total + 150_000, "Extra charge");
            capture(form, "LapHoaDon");
            form.Input<AntdUI.Button>("btnXacNhan").PerformClick();
            while (form.UseWaitCursor) await Task.Delay(20);
            Check(form.Changed, "Create invoice");
        }
        await ReloadAsync();
        var billed = Shown<BillingRow>(dgvTinhTien).Single(r => r.OccupancyId == ready[0].OccupancyId);
        Check(billed is { State: "issued", InvoiceId: not null } && (await invoices.GetCountsAsync(null, null)).All == before + 1, "Invoice created");
        log.WriteLine("Invoice preview, extra charge and creation OK");

        // ----- Hóa đơn: ba trạng thái, chuyển qua lại ngay trên dòng -----
        await OpenAsync(dgvHoaDon);
        foreach (var item in filters[dgvHoaDon].Items)
        {
            await FilterAsync(dgvHoaDon, item.Key);
            Check(totalRows == filters[dgvHoaDon].Count(item.Key), $"Invoice filter {item.Key}: {totalRows} / {filters[dgvHoaDon].Count(item.Key)}");
        }
        await FilterAsync(dgvHoaDon, "all");
        int id = billed.InvoiceId!.Value;
        async Task<InvoiceRow> InvoiceAsync() => (await invoices.GetDetailAsync(id))!.Row;
        async Task TurnAsync(string state, InvoiceDisplayStatus expected, Action<Form>? answer = null)
        {
            var step = InvoiceStates(await InvoiceAsync()).Single(s => s.Text == state);
            Check(step.Enabled, "State blocked: " + state);
            Check(await AnswerAsync(step.Run, answer ?? GiveReason, capture, "HoaDon-" + expected), "State not changed: " + state);
            Check((await InvoiceAsync()).Status == expected, $"Invoice state {state}: {(await InvoiceAsync()).Status}");
        }
        Check(InvoiceStates(await InvoiceAsync()).Single(s => s.Current).Text == "Chưa thanh toán" && InvoiceStates(await InvoiceAsync()).Count == 3, "Three invoice states");
        await TurnAsync("Đã thanh toán", InvoiceDisplayStatus.Paid, d => ((AntdUI.Button)d.Controls["btnLuu"]!).PerformClick());
        await TurnAsync("Chưa thanh toán", InvoiceDisplayStatus.Pending);
        await TurnAsync("Đã hủy", InvoiceDisplayStatus.Cancelled);
        await TurnAsync("Chưa thanh toán", InvoiceDisplayStatus.Pending);
        using (var form = Prepare(await InvoiceFormAsync(id)))
        {
            Check(Inside(form).OfType<AntdUI.Button>().Any(b => b.Text == "Thu tiền"), "Invoice detail buttons");
            capture(form, "ChiTietHoaDon");
            form.Close();
        }
        log.WriteLine("Invoice states and detail OK");

        // ----- Phòng: ai đang ở, đổi trạng thái, làm trống -----
        await OpenAsync(dgvPhong);
        foreach (var item in filters[dgvPhong].Items)
        {
            await FilterAsync(dgvPhong, item.Key);
            Check(totalRows == filters[dgvPhong].Count(item.Key), $"Room filter {item.Key}: {totalRows} / {filters[dgvPhong].Count(item.Key)}");
        }
        await FilterAsync(dgvPhong, "occupied");
        Check(Shown<RoomListItem>(dgvPhong).All(r => r is { TenantName: not null, TenantId: not null, OccupancyId: not null }) &&
            dgvPhong.Rows[0].Cells[colPhongTenantName.Index].Value!.ToString()!.StartsWith(Shown<RoomListItem>(dgvPhong)[0].TenantName!), "Tenant shown on room");
        var taken = Shown<RoomListItem>(dgvPhong)[0];
        Check(RoomStates(taken).OfType<RowAction>().Where(s => s.Enabled && !s.Current).Select(s => s.Text).SequenceEqual(["Còn trống"]), "Occupied room states");
        await FilterAsync(dgvPhong, "free");
        var free = Shown<RoomListItem>(dgvPhong)[0];
        async Task<RoomListItem> RoomAsync(int room) => (await Get<IRoomService>().GetListAsync(new(PageSize: 200))).Items.Single(r => r.Id == room);
        async Task RoomToAsync(string state, Action<Form>? answer)
        {
            var step = RoomStates(await RoomAsync(free.Id)).OfType<RowAction>().Single(s => s.Text == state);
            Check(step.Enabled && (answer == null ? await step.Run() : await AnswerAsync(step.Run, answer, capture, "Phong-" + state)), "Room state not changed: " + state);
            Check(RoomState(await RoomAsync(free.Id)) == state, $"Room state {state}: {RoomState(await RoomAsync(free.Id))}");
        }
        await RoomToAsync("Bảo trì", GiveReason);
        await RoomToAsync("Còn trống", null);
        await RoomToAsync("Đã đặt cọc", d =>
        {
            var boxes = Inside(d).OfType<AntdUI.Input>().ToList();
            (boxes[0].Text, boxes[1].Text) = ("Người giữ chỗ", "0901234567");
            Inside(d).OfType<AntdUI.Button>().First(b => b.Type == AntdUI.TTypeMini.Primary).PerformClick();
        });
        Check(RoomGuest(await RoomAsync(free.Id))?.Contains("Người giữ chỗ") == true, "Reservation shown on room");
        await RoomToAsync("Còn trống", GiveReason);
        await RoomToAsync("Tạm ẩn", GiveReason);
        await RoomToAsync("Còn trống", null);
        using (var form = Prepare(await RoomFormAsync(taken.Id)))
        {
            Check(Inside(form).OfType<AntdUI.Button>().Any(b => b.Text == "Làm trống phòng"), "Vacate button");
            capture(form, "ChiTietPhong");
            form.Close();
        }
        await FilterAsync(dgvPhong, "all");
        log.WriteLine("Room states, reservation and tenant OK");

        // ----- Khách thuê -----
        using (var form = Prepare(await TenantFormAsync(taken.TenantId!.Value)))
        {
            Check(form.Text.Contains(taken.TenantName!), "Tenant detail");
            capture(form, "ChiTietKhach");
            form.Close();
        }

        await CheckContractStatesAsync(capture, log);
        await CheckStaffAsync(capture, log);
        CheckAddress(log);
    }

    private async Task CheckContractStatesAsync(Action<Form, string> capture, TextWriter log)
    {
        var service = Get<IContractService>();
        ContractFilter = "Active";
        await OpenAsync(dgvHopDong);
        ContractFilter = "Active";
        await ReloadAsync();
        var item = dgvHopDong.Rows.Cast<DataGridViewRow>().Select(r => (ContractListItem)r.Tag!).First(c => c.TenantStaying);
        int id = item.ContractId!.Value;
        async Task<ContractListItem> Now() => (await service.GetListAsync(new(PageSize: 200))).Items.Single(c => c.ContractId == id);
        Task<bool> Turn(ContractListItem from, string state, Action<Form> answer) =>
            AnswerAsync(ContractStates(from).OfType<RowAction>().Single(s => s.Text.StartsWith(state) && s.Enabled).Run, answer);
        static void End(Form form)
        {
            form.Input<MemoBox>("txtLyDo").Text = "Kiểm tra kết thúc";
            ((AntdUI.Button)form.Controls["btnLuu"]!).PerformClick();
        }
        Check(await Turn(item, "Đã kết thúc", End) && (await Now()).Status == ContractDisplayStatus.Terminated, "End contract");
        Check(await Turn(await Now(), "Đang hiệu lực", GiveReason) && (await Now()).Status == ContractDisplayStatus.Active, "Reopen contract");
        Check((await service.GetDetailAsync(id))!.Occupancy != null, "Reopened contract linked to stay");

        // Bản in: đúng định dạng, đủ trang, lưu được ra tệp.
        var document = await service.GetDocumentAsync(id) ?? throw new Exception("Contract document");
        var bytes = ContractPdf.Create(document);
        Check(bytes.Length > 20_000 && bytes.AsSpan(0, 5).SequenceEqual("%PDF-"u8), "Contract PDF");
        var pages = ContractPdf.Pages(document, 96);
        Check(pages.Count >= 4, "Contract PDF pages: " + pages.Count);
        for (int i = 0; i < pages.Count; i++) File.WriteAllBytes(Path.Combine(AppContext.BaseDirectory, "smoke", $"HopDong-trang{i + 1}.png"), pages[i]);
        using (var form = Prepare(ContractPdfForm(() => service.GetDocumentAsync(id), item.TenantId)))
        {
            while (form.PageCount == 0) await Task.Delay(20);
            Check(form.PageCount == pages.Count && form.Shows("btnTai", "btnDong"), $"PDF viewer: {form.PageCount} / {pages.Count}");
            var file = Path.Combine(AppContext.BaseDirectory, "smoke", ContractPdf.FileName(document));
            form.SaveTo(file);
            Check(new FileInfo(file).Length > 20_000, "Save PDF");
            capture(form, "XemHopDong");
            form.Close();
        }
        ContractFilter = "all";
        await ReloadAsync();
        log.WriteLine($"Contract states and PDF OK ({pages.Count} pages, {bytes.Length / 1024} KB)");
    }

    private async Task CheckStaffAsync(Action<Form, string> capture, TextWriter log)
    {
        var service = Get<IUserAdminService>();
        await OpenAsync(dgvNhanVien);
        var places = Get<ILookupService>().GetProperties(true);
        bool created = await AnswerAsync(() => { using var form = AccountEditor(); return Task.FromResult(ShowEditor(form)); }, d =>
        {
            var boxes = Inside(d).OfType<AntdUI.Input>().ToList();
            (boxes[0].Text, boxes[1].Text, boxes[2].Text, boxes[3].Text, boxes[4].Text) = ("Nhân viên thử", "thu.nhanvien@example.com", "0907654321", "Thu@12345", "Thu@12345");
            Inside(d).OfType<CheckedListBox>().Single().SetItemChecked(0, true);
            Inside(d).OfType<AntdUI.Button>().First(b => b.Type == AntdUI.TTypeMini.Primary).PerformClick();
        }, capture, "TaoTaiKhoan");
        async Task<UserRow> UserAsync() => (await service.GetUsersAsync(null, null, null)).Single(u => u.Email == "thu.nhanvien@example.com");
        Check(created && await UserAsync() is { Role: UserRole.Staff, Status: UserStatus.Active, AllowedPropertyIds.Count: 1 }, "Create account with role");
        var user = await UserAsync();
        Check(await AnswerAsync(() => AssignRoleAsync(user, UserRole.Manager), d =>
        {
            var list = Inside(d).OfType<CheckedListBox>().Single();
            for (int i = 0; i < list.Items.Count; i++) list.SetItemChecked(i, true);
            Inside(d).OfType<AntdUI.Button>().First(b => b.Type == AntdUI.TTypeMini.Primary).PerformClick();
        }, capture, "GanChucVu") && await UserAsync() is { Role: UserRole.Manager } now && now.AllowedPropertyIds.Count == places.Count, "Assign role");
        await ReloadAsync();
        CheckRowActions(dgvNhanVien, log);
        log.WriteLine("Create account and assign role OK");
    }

    // Ô địa chỉ: gõ không dấu vẫn ra, phường đi theo tỉnh, địa chỉ cũ không bị mất.
    private void CheckAddress(TextWriter log)
    {
        var directory = Get<AddressDirectory>();
        Check(directory.Provinces.Count == 34 && directory.Provinces.Sum(p => p.Wards.Count) > 3000, "Address directory");
        using var form = Prepare(new Form { Size = new Size(500, 300) });
        AntdUI.Input street = new() { Size = new Size(200, 44) };
        SearchBox province = new() { Top = 60 }, ward = new() { Top = 110 };
        form.Controls.AddRange([street, province, ward]);
        var picker = new AddressPicker(directory, street, ward, province);
        Check(!ward.Enabled && picker.Problem == null, "Empty address");
        province.Text = "ho chi minh";
        Check(province.Selected == "Thành phố Hồ Chí Minh" && ward.Enabled && ward.Items.Count > 100, "Find province: " + province.Selected);
        Check(picker.Problem != null, "Ward required");
        province.Open("can");
        Check(province.Opened && province.Shown.Contains("Thành phố Cần Thơ"), "Province suggestions");
        ward.Text = ward.Items[3];
        street.Text = "12 Nguyễn Trãi";
        Check(picker.Problem == null && picker.Checked().ToString() == $"12 Nguyễn Trãi, {ward.Items[3]}, Thành phố Hồ Chí Minh", "Full address: " + picker.Value);
        ward.Text = "Phường không có thật";
        Check(ward.Unknown && picker.Problem != null, "Unknown ward");
        province.Selected = "Thành phố Hà Nội";
        Check(ward.Selected == null, "Ward follows province");
        picker.Set("45 Lê Lợi, Phường Cũ, Quận Cũ");
        Check(picker.Problem == null && picker.Checked().ToString() == "45 Lê Lợi, Phường Cũ, Quận Cũ", "Old address kept: " + picker.Value);
        form.Close();
        log.WriteLine("Address picker OK");
    }
}
