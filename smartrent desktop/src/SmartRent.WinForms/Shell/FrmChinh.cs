namespace SmartRent.WinForms;

public partial class FrmChinh : Form
{
    private readonly IServiceProvider services = null!;
    public FrmChinh()
    {
        InitializeComponent();
    }
    private T Get<T>() where T : notnull => services.GetRequiredService<T>();
    private bool Can(Permission permission) => Get<IUserContext>().Can(permission);
    private readonly Dictionary<DataGridView, MenuButton> menu = [];
    private DataGridView grid = null!;
    private bool busy, reloadPending, settingPeriod;
    public bool DangXuat { get; private set; }
    private BillingMonth Period => BillingMonth.FromDate(DateOnly.FromDateTime(dtpKy.Value));
    private int? PropertyId => cboCoSo.Visible && cboCoSo.SelectedItem is LookupItem { Id: > 0 } item ? item.Id : null;
    private object? Selected => grid.CurrentRow?.Tag;

    public FrmChinh(IServiceProvider services) : this()
    {
        this.services = services;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        DoubleBuffered = true;
        KeyPreview = true;
        WindowState = FormWindowState.Maximized;
        // Trong Designer mỗi danh sách có một tab riêng. Khi chạy, menu chọn bảng theo quyền.
        tabDanhSach.Visible = false;
        foreach (TabPage page in tabDanhSach.TabPages)
        {
            foreach (var panel in page.Controls.OfType<Panel>().ToArray())
            {
                panel.Visible = false;
                panel.Parent = pnlBang;
            }
        }
        ConfigureSettingsGrid();
        BuildMenu();
        RefreshAppearance();
        StyleGrid(dgvQuaHan);
        PrepareDashboard();
        colThuChiCode.MinimumWidth = LogicalToDeviceUnits(140);
        colBaoCaoPeriod.MinimumWidth = LogicalToDeviceUnits(129);
        dgvQuaHan.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex < 0 || !Can(Permission.ViewInvoices) ||
                dgvQuaHan.Rows[e.RowIndex].Tag is not OverdueInvoiceItem item) return;
            await RunAsync(async () =>
            {
                cboCoSo.SelectedIndex = 0;
                await OpenAsync(dgvHoaDon);
                txtTimKiem.Text = item.Code;
                await ReloadAsync();
            });
        };
        LoadProperties();
        PrepareFilters();
        PrepareRowTools();
        PrepareNotifications();
        Shown += async (_, _) => await RunAsync(async () =>
        {
            await OpenAsync(menu.Keys.First());
            await ScanNotificationsAsync();
        });
        Resize += (_, _) => { if (grid != null) LayoutPage(); };
        ConfigurePaging();
        cboCoSo.SelectionChangeCommitted += async (_, _) => await RunAsync(ReloadAsync);
        dtpKy.ValueChanged += async (_, _) => await ReloadPeriodAsync();
        KeyDown += async (_, e) =>
        {
            if (busy) return;
            if (e.Control && e.KeyCode == Keys.F) { txtTimKiem.Focus(); e.SuppressKeyPress = true; }
            if (e.KeyCode == Keys.F5) await RunAsync(RefreshAsync);
            if (e.KeyCode == Keys.Insert && btnThem.Visible) await RunAsync(() => EditAsync(true));
            if (e.KeyCode == Keys.F2 && btnSua.Visible) await RunAsync(() => EditAsync(false));
        };
    }

    private void LoadProperties()
    {
        var id = PropertyId;
        cboCoSo.Items.Clear();
        cboCoSo.Items.Add(new LookupItem(0, Ui.Text("Tất cả cơ sở")));
        foreach (var p in Get<ILookupService>().GetProperties(true)) cboCoSo.Items.Add(p);
        cboCoSo.SelectedIndex = Math.Max(0, cboCoSo.Items.Cast<LookupItem>().ToList().FindIndex(p => p.Id == id));
    }

    private void BuildMenu()
    {
        void Add(DataGridView table, MenuButton button, Permission permission)
        {
            button.Visible = Can(permission);
            if (!Can(permission)) return;
            menu.Add(table, button);
            StyleGrid(table);
        }

        Add(dgvTongQuan, btnTongQuan, Permission.ViewDashboard);
        Add(dgvCoSo, btnCoSo, Permission.ViewProperties);
        Add(dgvPhong, btnPhong, Permission.ViewRooms);
        Add(dgvKhachThue, btnKhachThue, Permission.ViewTenants);
        Add(dgvHopDong, btnHopDong, Permission.ViewContracts);
        Add(dgvLuuTru, btnLuuTru, Permission.ManageOccupancy);
        Add(dgvDienNuoc, btnDienNuoc, Permission.ViewUtilities);
        Add(dgvTinhTien, btnTinhTien, Permission.ManageBilling);
        Add(dgvHoaDon, btnHoaDon, Permission.ViewInvoices);
        Add(dgvThanhToan, btnThanhToan, Permission.ViewInvoices);
        Add(dgvTienCoc, btnTienCoc, Permission.ManageDeposits);
        Add(dgvThuChi, btnThuChi, Permission.ViewFinance);
        Add(dgvBaoCao, btnBaoCao, Permission.ViewReports);
        Add(dgvBaoTri, btnBaoTri, Permission.ViewTickets);
        Add(dgvTaiSan, btnTaiSan, Permission.ViewAssets);
        Add(dgvThongBao, btnThongBao, Permission.ViewNotifications);
        Add(dgvNhanVien, btnNhanVien, Permission.ManageUsers);
        Add(dgvNhatKy, btnNhatKy, Permission.ViewAuditLog);
        // Mọi tài khoản có thể chỉnh giao diện cá nhân. SettingsRows lọc các nhóm quản trị.
        menu.Add(dgvCaiDat, btnCaiDat);
        StyleGrid(dgvCaiDat);
        Add(dgvTroLy, btnTroLy, Permission.UseAiAssistant);
        lblNhomTongQuan.Visible = menu.ContainsKey(dgvTongQuan) || menu.ContainsKey(dgvCoSo) || menu.ContainsKey(dgvPhong) || menu.ContainsKey(dgvKhachThue) || menu.ContainsKey(dgvHopDong) || menu.ContainsKey(dgvLuuTru);
        lblNhomDienNuoc.Visible = menu.ContainsKey(dgvDienNuoc) || menu.ContainsKey(dgvTinhTien) || menu.ContainsKey(dgvHoaDon) || menu.ContainsKey(dgvThanhToan) || menu.ContainsKey(dgvTienCoc) || menu.ContainsKey(dgvThuChi) || menu.ContainsKey(dgvBaoCao);
        lblNhomBaoTri.Visible = menu.ContainsKey(dgvBaoTri) || menu.ContainsKey(dgvTaiSan) || menu.ContainsKey(dgvThongBao);
        lblNhomNhanVien.Visible = menu.ContainsKey(dgvNhanVien) || menu.ContainsKey(dgvNhatKy) || menu.ContainsKey(dgvCaiDat) || menu.ContainsKey(dgvTroLy);
    }

    private async void dgvDanhSach_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        // Nút trên dòng và ô trạng thái có việc riêng khi bấm, không mở chi tiết.
        if (e.RowIndex < 0 || busy || sender is DataGridView table && e.ColumnIndex >= 0 && table.Columns[e.ColumnIndex] is DataGridViewButtonColumn) return;
        if (OpensDetail) await RunAsync(OpenSelectedAsync);
        else if (btnSua.Visible) await RunAsync(() => EditAsync(false));
        else Detail();
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (busy) return;
        busy = true;
        SetEnabled(false);
        try { await action(); }
        catch (Exception ex) { if (!IsDisposed) MessageBox.Show(this, ex.Message, Text); }
        finally
        {
            busy = false;
            if (!IsDisposed) SetEnabled(true);
        }
        if (!reloadPending || IsDisposed) return;
        reloadPending = false;
        await RunAsync(ReloadAsync);
    }

    // Đổi tháng trong lúc đang tải thì tải lại sau, để số liệu luôn khớp với tháng đang hiện.
    private Task ReloadPeriodAsync()
    {
        if (settingPeriod) return Task.CompletedTask;
        if (!busy) return RunAsync(ReloadAsync);
        reloadPending = true;
        return Task.CompletedTask;
    }

    // Chương trình tự đổi tháng rồi tự tải lại, không cần tải thêm lần nữa.
    private void SetPeriod(Action change)
    {
        settingPeriod = true;
        try { change(); }
        finally { settingPeriod = false; }
    }

    private void SetEnabled(bool enabled)
    {
        // Không khóa pnlMenu để menu không đổi màu; RunAsync đã bỏ qua cú bấm khi đang bận.
        // Không khóa ô chọn tháng để bấm lùi, tiến nhiều tháng liên tục được.
        foreach (var part in new Control[] { pnlLocSo, pnlLocThongBao, btnChuong, flpLenh, btnTaiLai, cboCoSo }.Concat(filters.Values))
            part.Enabled = enabled;
    }

    private async Task OpenAsync(DataGridView target)
    {
        if (!menu.ContainsKey(target)) return;
        if (grid != null)
        {
            grid.Parent!.Visible = false;
            menu[grid].BackColor = pnlMenu.BackColor;
        }
        orderBy = null;
        descending = false;
        pageIndex = 0;
        if (filters.TryGetValue(target, out var bar)) bar.Key = "all";
        if (tools.TryGetValue(target, out var row)) row.SetPicked([]);
        cboLocThongBao.SelectedIndex = cboLoaiThongBao.SelectedIndex = 0;
        grid = target;
        grid.Parent!.Visible = true;
        menu[grid].BackColor = Color.FromArgb(30, 105, 219);
        lblTieuDe.Text = grid == dgvThongBao ? Ui.Text("Thông báo") : menu[grid].Text;
        txtTimKiem.Text = "";
        txtTimKiem.PlaceholderText = grid == dgvTroLy ? "Nhập câu hỏi cho trợ lý" :
            grid == dgvThuChi ? "Tìm mã, nội dung, đối tác" :
            grid == dgvBaoCao ? "Tìm trong bảng theo tháng" : "Tìm kiếm  (Ctrl+F)";
        txtTimKiem.PlaceholderText = Ui.Text(txtTimKiem.PlaceholderText);
        dtpKy.Visible = grid == dgvTongQuan || grid == dgvDienNuoc || grid == dgvTinhTien;
        cboCoSo.Visible = dtpKy.Visible || (grid == dgvPhong || grid == dgvKhachThue || grid == dgvHopDong ||
            grid == dgvLuuTru || grid == dgvHoaDon || grid == dgvThanhToan || grid == dgvTienCoc ||
            grid == dgvThuChi || grid == dgvBaoCao || grid == dgvBaoTri || grid == dgvTaiSan);
        kpiTongQuan.Visible = grid == dgvTongQuan;
        if (grid == dgvTongQuan) pnlTongQuan.AutoScrollPosition = Point.Empty;
        ConfigureActions();
        LayoutPage();
        await RefreshAsync();
    }

    private void LayoutPage()
    {
        int Px(int v) => LogicalToDeviceUnits(v);
        btnChuong.Left = btnDangXuat.Left - btnChuong.Width;
        lblNguoiDung.Width = Math.Min(Px(450), btnChuong.Left - Px(455));
        lblNguoiDung.Left = btnChuong.Left - lblNguoiDung.Width - Px(6);
        lblTieuDe.Width = lblNguoiDung.Left - lblTieuDe.Left;
        FitMenu();
        cboCoSo.Top = dtpKy.Top = Px(70);
        kpiTongQuan.SetBounds(pnlBang.Left, Px(118), pnlBang.Width, Px(124));
        int right = ClientSize.Width - Px(18);
        int start = pnlMenu.Right + Px(17);
        int pagingWidth = Paged(grid) ? Px(184) : 0;
        lblTrangThai.Width = Math.Max(1, right - lblTrangThai.Left - pagingWidth);
        btnTruoc.SetBounds(right - Px(184), lblTrangThai.Top - Px(2), Px(92), Px(36));
        btnSau.SetBounds(right - Px(92), lblTrangThai.Top - Px(2), Px(92), Px(36));
        bool small = ClientSize.Width < Px(1150);
        if (grid == dgvLuuTru)
        {
            btnThem.Width = btnSua.Width = Px(small ? 95 : 140);
            btnThem.Text = Ui.Text(small ? "Nhận" : "Nhận phòng");
            btnSua.Text = Ui.Text(small ? "Trả" : "Trả phòng");
        }
        else foreach (var button in new[] { btnThem, btnSua, btnChiTiet })
        {
            // Cửa sổ nhỏ thì bỏ biểu tượng, nút vừa đúng chữ.
            button.IconSvg = small ? null : button == btnThem ? "PlusOutlined" : button == btnSua ? "EditOutlined" : null;
            button.Width = TextRenderer.MeasureText(button.Text, button.Font).Width + Px(button.IconSvg == null ? 28 : 52);
        }
        btnXuat.Width = btnXoa.Width = Px(small ? 75 : 96);
        btnXuat.IconSvg = small ? null : "DownloadOutlined";
        btnXoa.IconSvg = small ? null : "DeleteOutlined";
        int tools = flpLenh.Controls.Cast<Control>().Where(c => c.Visible).Sum(c => c.Width);
        flpLenh.SetBounds(right - tools, Px(66), tools, Px(44));
        btnTaiLai.Left = Math.Min(start + Px(dtpKy.Visible ? 740 : 560), flpLenh.Left - Px(48));
        // Xếp từ phải sang trái: tháng, cơ sở, phần còn lại cho ô tìm kiếm.
        cboCoSo.Width = Px(small ? 158 : 200);
        dtpKy.Width = Px(small ? 156 : 170);
        int left = btnTaiLai.Left - Px(4);
        foreach (var filter in new Control[] { dtpKy, cboCoSo })
        {
            if (!filter.Visible) continue;
            filter.Left = left - filter.Width;
            left = filter.Left - Px(8);
        }
        txtTimKiem.Width = Math.Min(Px(420), left - start);
        bool dashboard = grid == dgvTongQuan;
        var bottom = lblTrangThai.Top - Px(5);
        int top = dashboard ? kpiTongQuan.Bottom + Px(10) : Px(123);
        pnlBang.Top = top;
        pnlBang.Height = Math.Max(1, bottom - top);
        chartBaoCao.Height = Math.Clamp(pnlBang.Height - Px(161), Px(245), Px(355));
        if (dashboard)
            tlpBieuDo.Height = Math.Clamp(pnlBang.Height / 2, Px(205), Px(285));
    }

    // Chia đều chiều cao cho các mục để menu vừa màn hình, không phải cuộn.
    private void FitMenu()
    {
        int Px(int v) => LogicalToDeviceUnits(v);
        var parts = pnlMenu.Controls.Cast<Control>().Where(c => c.Visible).ToArray();
        int title = Px(28), titles = parts.Count(c => c is Label), items = parts.Length - titles;
        if (items == 0) return;
        int height = Math.Clamp((pnlMenu.Height - titles * title - Px(6)) / items, Px(26), Px(36));
        // Cửa sổ thấp phải cuộn dọc thì thu hẹp nút, chừa chỗ cho thanh cuộn.
        int width = Px(202) - (titles * title + items * height > pnlMenu.Height ? SystemInformation.VerticalScrollBarWidth : 0);
        pnlMenu.SuspendLayout();
        foreach (var part in parts)
        {
            part.Margin = new Padding(Px(8), 0, 0, 0);
            part.Size = new Size(width, part is Label ? title : height);
        }
        pnlMenu.ResumeLayout();
    }

    private void btnDangXuat_Click(object? sender, EventArgs e)
    {
        if (busy) return;
        DangXuat = true;
        Close();
    }

    private async void btnTaiLai_Click(object? sender, EventArgs e)
    {
        await RunAsync(RefreshAsync);
    }

    private Task RefreshAsync()
    {
        scanOnReload = true;
        return ReloadAsync();
    }

    private async void btnThem_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => EditAsync(true));
    }

    private async void btnSua_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => EditAsync(false));
    }

    private async void btnChuyenPhong_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => EditAsync(false, true));
    }

    private async void btnXoa_Click(object? sender, EventArgs e)
    {
        await RunAsync(DeleteAsync);
    }

    private async void btnXuat_Click(object? sender, EventArgs e)
    {
        await RunAsync(ExportAsync);
    }

    private async void btnTongQuan_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvTongQuan));
    }

    private async void btnCoSo_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvCoSo));
    }

    private async void btnPhong_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvPhong));
    }

    private async void btnKhachThue_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvKhachThue));
    }

    private async void btnHopDong_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvHopDong));
    }

    private async void btnLuuTru_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvLuuTru));
    }

    private async void btnDienNuoc_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvDienNuoc));
    }

    private async void btnTinhTien_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvTinhTien));
    }

    private async void btnHoaDon_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvHoaDon));
    }

    private async void btnThanhToan_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvThanhToan));
    }

    private async void btnTienCoc_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvTienCoc));
    }

    private async void btnThuChi_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvThuChi));
    }

    private async void btnBaoCao_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvBaoCao));
    }

    private async void btnBaoTri_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvBaoTri));
    }

    private async void btnTaiSan_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvTaiSan));
    }

    private async void btnThongBao_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvThongBao));
    }

    private async void btnNhanVien_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvNhanVien));
    }

    private async void btnNhatKy_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvNhatKy));
    }

    private async void btnCaiDat_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvCaiDat));
    }

    private async void btnTroLy_Click(object? sender, EventArgs e)
    {
        await RunAsync(() => OpenAsync(dgvTroLy));
    }
}

