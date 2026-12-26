namespace SmartRent.WinForms;

// Mở mọi form, chụp ảnh và bắt các lỗi giao diện hay gặp: chữ bị cắt, ô đè lên nhau, ô nằm ngoài khung.
internal static class LayoutCheck
{
    internal static IEnumerable<string> Problems(Control root)
    {
        int Px(int v) => root.LogicalToDeviceUnits(v);
        var shown = root.Controls.Cast<Control>().Where(c => c.Visible && c.Width > 0 && c.Height > 0).ToArray();
        // Ô nhập và nút của AntdUI chừa lề trong suốt quanh khung.
        Rectangle Seen(Control c) => c is AntdUI.Input or AntdUI.Button ? Rectangle.Inflate(c.Bounds, -Px(4), -Px(4)) : c.Bounds;

        foreach (var c in shown)
        {
            if (root is not (ScrollableControl { AutoScroll: true } or TabControl) && !root.ClientRectangle.Contains(Seen(c)))
                yield return $"{c.Name} nằm ngoài {root.Name}: {c.Bounds} / {root.ClientRectangle}";
            if (Cut(c) is { } cut) yield return $"{c.Name} bị cắt chữ: {cut}";
            if (c is Panel or TabControl or Form or GroupBox)
                foreach (var inner in Problems(c)) yield return inner;
        }
        if (root is TabControl) yield break;
        for (int i = 0; i < shown.Length; i++)
            for (int j = i + 1; j < shown.Length; j++)
            {
                var both = Rectangle.Intersect(Seen(shown[i]), Seen(shown[j]));
                if (both.Width > 1 && both.Height > 1) yield return $"{shown[i].Name} đè {shown[j].Name}: {both.Size}";
            }
    }

    private static string? Cut(Control c)
    {
        int Px(int v) => c.LogicalToDeviceUnits(v);
        if (c is DateBox { Fits: false }) return $"tên tháng không vừa {c.Width}";
        if (string.IsNullOrEmpty(c.Text)) return null;
        var line = TextRenderer.MeasureText(c.Text, c.Font);
        switch (c)
        {
            case Label { AutoSize: false, AutoEllipsis: false }:
                var wrapped = TextRenderer.MeasureText(c.Text, c.Font, new Size(c.Width - c.Padding.Horizontal, 0), TextFormatFlags.WordBreak);
                return wrapped.Height > c.Height + 1 || wrapped.Width > c.Width + 1 ? $"\"{c.Text}\" cần {wrapped}, có {c.Size}" : null;
            case AntdUI.Button b:
                int icon = b.IconSvg == null ? 0 : c.Font.Height + Px(4);
                return line.Width + icon > c.Width - Px(8) || line.Height > c.Height - Px(6) ? $"\"{c.Text}\" cần {line.Width + icon}, có {c.Width}" : null;
            case CheckBox { AutoSize: false }:
                return line.Width + Px(18) > c.Width || line.Height > c.Height + 2 ? $"\"{c.Text}\" cần {line.Width + Px(18)}, có {c.Width}" : null;
            case AntdUI.Input:
                return line.Height > c.Height - Px(6) ? $"cao {c.Height}, chữ cao {line.Height}" : null;
            default: return null;
        }
    }
}

public partial class FrmChinh
{
    private async Task CheckFormsAsync(Action<Form, string> capture, TextWriter log)
    {
        int bad = 0;
        // Thêm --english để kiểm tra giao diện tối bằng tiếng Anh, chữ dài hơn tiếng Việt ở nhiều nút.
        if (Environment.GetCommandLineArgs().Contains("--english"))
        {
            var service = Get<ISettingsService>();
            var preferences = service.GetCopy();
            (preferences.Appearance.Theme, preferences.Appearance.Language) = ("Dark", "en-US");
            await service.SaveSectionAsync(SettingsSection.Appearance, preferences);
            RefreshAppearance();
        }
        var normal = Size;
        void Check(Form form, string name)
        {
            capture(form, "Form-" + name);
            foreach (var problem in LayoutCheck.Problems(form)) { log.WriteLine($"LỖI {name}: {problem}"); bad++; }
        }
        void Show(Form form, string name)
        {
            form.StartPosition = FormStartPosition.Manual;
            form.Location = Location;
            form.ShowInTaskbar = false;
            if (form is not EntryDialog) Ui.Apply(form);
            form.Show(this);
            form.Update();
            Check(form, name);
            form.Close();
            form.Dispose();
        }
        // Hộp thoại mở bằng ShowDialog: chờ nó hiện ra, chụp rồi đóng.
        async Task Modal(Func<Task> open, string name)
        {
            bool found = false;
            using var timer = new System.Windows.Forms.Timer { Interval = 60 };
            timer.Tick += (_, _) =>
            {
                if (OwnedForms.FirstOrDefault(f => f.Visible) is not { } dialog) return;
                timer.Stop();
                found = true;
                Check(dialog, name);
                dialog.Close();
            };
            timer.Start();
            await open();
            if (!found) log.WriteLine("Không mở được " + name);
        }

        // Đánh dấu vài dòng: thanh lọc đổi thành các nút thao tác chung.
        async Task PicksAsync(DataGridView table, string name)
        {
            tools[table].ToggleAll();
            foreach (var size in new[] { normal, new Size(1024, 640) })
            {
                Size = size;
                Application.DoEvents();
                capture(this, $"Chon-{name}-{size.Width}");
                foreach (var problem in LayoutCheck.Problems(this).Concat(ButtonsShown(table) ? [] : ["nút thao tác nằm ngoài bảng"])) { log.WriteLine($"LỖI chọn dòng {name} rộng {Width}: {problem}"); bad++; }
            }
            Size = normal;
            tools[table].SetPicked([]);
            await Task.CompletedTask;
        }

        var auth = Get<IAuthService>();
        Show(new FrmDangNhap(auth), "DangNhap");
        Show(new FrmDangKy(auth), "DangKy");
        Show(new FrmQuenMatKhau(auth), "QuenMatKhau");
        foreach (var table in menu.Keys)
        {
            await OpenAsync(table);
            capture(this, "Trang-" + table.Name[3..]);
            foreach (var size in new[] { normal, new Size(1024, 640), new Size(1366, 768) })
            {
                Size = size;
                Application.DoEvents();
                if (size != normal) capture(this, $"Trang-{table.Name[3..]}-{size.Width}");
                foreach (var problem in LayoutCheck.Problems(this).Concat(ButtonsShown(table) ? [] : ["nút thao tác nằm ngoài bảng"])) { log.WriteLine($"LỖI trang {table.Name} rộng {Width}: {problem}"); bad++; }
            }
            Size = normal;
            if (table == dgvCaiDat)
            {
                foreach (DataGridViewRow row in table.Rows)
                {
                    table.CurrentCell = row.Cells[0];
                    if (await EditorAsync(false) is { } editor) Show(editor, "CaiDat-" + (((SettingsRow)row.Tag!).Addresses ? "DiaChi" : ((SettingsRow)row.Tag!).Section?.ToString() ?? "MatKhau"));
                }
                continue;
            }
            if (btnThem.Visible && table != dgvTroLy && await EditorAsync(true) is { } add) Show(add, "Them-" + table.Name[3..]);
            foreach (DataGridViewRow row in table.Rows)
            {
                if (!btnSua.Visible) break;
                table.CurrentCell = row.Cells[0];
                if (await EditorAsync(false) is not { } edit) continue;
                Show(edit, "Sua-" + table.Name[3..]);
                break;
            }
            if (table == dgvLuuTru && await EditorAsync(false, true) is { } move) Show(move, "ChuyenPhong");
            if (table == dgvCoSo && Selected is PropertyListItem property)
            {
                var service = Get<IPropertyService>();
                var detail = (await service.GetDetailAsync(property.Id))!;
                Show(new FrmBangGia(service, detail, true), "BangGia");
                Show(new FrmBangGia(detail.CurrentTariff, null), "GiaPhong");
            }
            if (table == dgvNhanVien && Selected is UserRow staff)
            {
                Show(StaffPasswordEditor(staff), "DatLaiMatKhau");
                Show(await RoleEditorAsync(null, null), "GanChucVu");
            }
            if (table == dgvPhong)
            {
                var rooms = table.Rows.Cast<DataGridViewRow>().Select(r => (RoomListItem)r.Tag!).ToList();
                Show(PhotoForm(rooms[0].Id, rooms[0].Code), "AnhPhong");
                foreach (var room in rooms.GroupBy(r => RoomState(r)).Select(g => g.First())) Show(await RoomFormAsync(room.Id), "ChiTietPhong-" + room.Status + (room.HasReservation ? "Coc" : ""));
                await Modal(() => ReserveAsync(rooms.First(r => r is { Status: RoomStatus.Available, HasReservation: false })), "DatCoc");
                Show(new FrmNhanPhong(Get<IOccupancyService>(), null, rooms.First(r => r.Status == RoomStatus.Available).Id), "NhanKhach");
            }
            if (table == dgvKhachThue) Show(await TenantFormAsync(table.Rows.Cast<DataGridViewRow>().Select(r => (TenantListItem)r.Tag!).First(t => t.RoomCode != null).Id), "ChiTietKhach");
            if (table == dgvDienNuoc)
            {
                var rows = table.Rows.Cast<DataGridViewRow>().Select(r => (UtilityRow)r.Tag!).Where(CanWrite).ToList();
                Show(new FrmDienNuoc(Get<IUtilityService>(), rows[0], Period), "GhiMotPhong");
                Show(new FrmGhiChiSo(Get<IUtilityService>(), rows, Period, Get<ISettingsService>().GetCopy().Billing), "GhiNhieuPhong");
                await PicksAsync(table, "DienNuoc");
            }
            if (table == dgvTinhTien)
            {
                var rows = table.Rows.Cast<DataGridViewRow>().Select(r => (BillingRow)r.Tag!).ToList();
                Show(await InvoiceEditorAsync(rows.Where(r => r.State == "ready").DefaultIfEmpty(rows[0]).ToList()), "LapHoaDon");
                await PicksAsync(table, "TinhTien");
            }
            if (table == dgvHopDong)
            {
                var item = table.Rows.Cast<DataGridViewRow>().Select(r => (ContractListItem)r.Tag!).First(c => c.ContractId != null && c.Status == ContractDisplayStatus.Active);
                Show(await ContractFormAsync(item.ContractId!.Value), "ChiTietHopDong");
                var service = Get<IContractService>();
                var contract = (await service.GetDetailAsync(item.ContractId.Value))!;
                var pdf = ContractPdfForm(() => service.GetDocumentAsync(item.ContractId.Value), item.TenantId);
                await pdf.LoadAsync();
                Show(pdf, "HopDongPdf");
                foreach (var action in Enum.GetValues<ContractAction>()) Show(new FrmThaoTacHopDong(service, contract, action), "HopDong-" + action);
            }
            if (btnChiTiet.Visible && (table == dgvHoaDon || table == dgvThanhToan || table == dgvTienCoc))
            {
                if (table != dgvHoaDon) await Modal(() => { Detail(); return Task.CompletedTask; }, "ChiTiet-" + table.Name[3..]);
                if (Selected is InvoiceRow invoice)
                {
                    await Modal(() => AdjustInvoiceAsync(invoice), "DieuChinhHoaDon");
                    foreach (var row in table.Rows.Cast<DataGridViewRow>().Select(r => (InvoiceRow)r.Tag!).GroupBy(r => r.Status).Select(g => g.First()))
                        Show(await InvoiceFormAsync(row.Id), "HoaDon-" + row.Status);
                    var paid = table.Rows.Cast<DataGridViewRow>().Select(r => (InvoiceRow)r.Tag!).First(r => r.Status == InvoiceDisplayStatus.Paid);
                    await Modal(() => UnpayInvoiceAsync(paid), "VeChuaThanhToan");
                    await Modal(() => CancelInvoiceAsync(paid), "HuyHoaDon");
                }
                if (Selected is DepositBalance deposit) await Modal(() => DepositHistoryAsync(deposit), "LichSuCoc");
                if (Selected is PaymentRow payment)
                    await Modal(() => WithReasonAsync("Hủy phiếu thu", payment.Code, _ => Task.FromResult(OperationResult.Ok())), "HuyPhieu");
            }
        }
        log.WriteLine($"Form layout: {bad} problems");
        if (bad > 0) throw new Exception("Form layout");
    }
}
