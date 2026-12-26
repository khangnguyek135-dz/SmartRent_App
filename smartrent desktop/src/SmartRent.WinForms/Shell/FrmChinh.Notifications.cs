namespace SmartRent.WinForms;

// Trang Thông báo: quét dữ liệu để tạo nhắc việc, số chưa đọc trên menu, đánh dấu và mở hồ sơ liên quan.
public partial class FrmChinh
{
    private const int ScanMinutes = 5;
    private readonly System.Windows.Forms.Timer scanTimer = new() { Interval = ScanMinutes * 60_000 };
    private int unreadCount;
    private bool scanOnReload; // Quét khi mở trang hoặc tải lại; đổi bộ lọc thì chỉ đọc danh sách.
    private Font? unreadFont;
    private int? keepNotification; // Giữ dòng đang chọn sau khi tải lại.

    private static readonly string[] NotificationStates = ["Chưa xử lý", "Chưa đọc", "Tất cả"];
    private static readonly string[] NotificationTypes = ["Tất cả loại", .. Enum.GetValues<NotificationType>().Select(t => Labels.Of(t))];

    // Gọi lại khi đổi ngôn ngữ.
    private void TranslateNotifications()
    {
        if (cboLocThongBao.Items.Count > 0)
        {
            for (int i = 0; i < NotificationStates.Length; i++) cboLocThongBao.Items[i] = Ui.Text(NotificationStates[i]);
            for (int i = 0; i < NotificationTypes.Length; i++) cboLoaiThongBao.Items[i] = Ui.Text(NotificationTypes[i]);
        }
        ShowUnreadText();
    }

    private void PrepareNotifications()
    {
        cboLocThongBao.Items.AddRange(NotificationStates);
        cboLocThongBao.SelectedIndex = 0;
        cboLoaiThongBao.Items.AddRange(NotificationTypes);
        cboLoaiThongBao.SelectedIndex = 0;
        TranslateNotifications();
        cboLocThongBao.SelectionChangeCommitted += async (_, _) => await RunAsync(ReloadAsync);
        cboLoaiThongBao.SelectionChangeCommitted += async (_, _) => await RunAsync(ReloadAsync);
        btnDaXuLy.Click += async (_, _) => await RunAsync(HandleNotificationAsync);
        btnDocTatCa.Click += async (_, _) => await RunAsync(async () =>
        {
            await Get<INotificationService>().MarkAllReadAsync();
            await ReloadAsync();
        });
        dgvThongBao.SelectionChanged += (_, _) => btnDaXuLy.Enabled = dgvThongBao.CurrentRow?.Tag is NotificationItem { IsHandled: false };
        btnChuong.Visible = menu.ContainsKey(dgvThongBao);
        if (!btnChuong.Visible) return;
        scanTimer.Tick += async (_, _) => await RunAsync(BackgroundScanAsync);
        scanTimer.Start();
        FormClosed += (_, _) => scanTimer.Dispose();
    }

    // Tạo nhắc việc mới và tự đóng nhắc việc đã giải quyết, rồi cập nhật số chưa đọc trên menu.
    private async Task ScanNotificationsAsync()
    {
        if (!menu.ContainsKey(dgvThongBao)) return;
        var service = Get<INotificationService>();
        try { await service.RefreshAsync(); }
        catch (InvalidOperationException) { } // Máy khác vừa ghi dữ liệu; lần quét sau sẽ bù.
        await ShowUnreadAsync();
    }

    private async Task ShowUnreadAsync()
    {
        var service = Get<INotificationService>();
        unreadCount = await Task.Run(service.GetUnreadCount);
        if (!IsDisposed) ShowUnreadText();
    }

    private void ShowUnreadText()
    {
        var count = unreadCount > 99 ? "99+" : unreadCount.ToString();
        btnThongBao.Text = Ui.Text("Thông báo") + (unreadCount == 0 ? "" : $" ({count})");
        btnChuong.Text = unreadCount == 0 ? "" : count;
        btnDocTatCa.Enabled = unreadCount > 0;
    }

    private async Task BackgroundScanAsync()
    {
        int before = unreadCount;
        try { await ScanNotificationsAsync(); }
        catch (Exception) { return; } // Mất kết nối thì chờ lần quét sau, không chặn người dùng.
        if (IsDisposed || unreadCount <= before) return;
        if (grid == dgvThongBao)
        {
            keepNotification = (Selected as NotificationItem)?.Id;
            await LoadNotificationsAsync();
        }
        if (!Get<ISettingsService>().GetCopy().Notifications.ShowToastForNew) return;
        AntdUI.Notification.info(this, Ui.Text("Có thông báo mới"), Ui.English ? $"{unreadCount - before} new, {unreadCount} unread." :
            $"{unreadCount - before} việc vừa phát sinh, {unreadCount} thông báo chưa đọc.", AntdUI.TAlignFrom.BR);
    }

    private async Task LoadNotificationsAsync()
    {
        int? selected = keepNotification ?? (dgvThongBao.CurrentRow?.Tag as NotificationItem)?.Id;
        var query = new NotificationQuery(
            cboLoaiThongBao.SelectedIndex <= 0 ? null : (NotificationType)(cboLoaiThongBao.SelectedIndex - 1),
            UnreadOnly: cboLocThongBao.SelectedIndex == 1, IncludeHandled: cboLocThongBao.SelectedIndex == 2, txtTimKiem.Text);
        Bind(dgvThongBao, await Get<INotificationService>().GetAsync(query),
            ["CreatedAt", "Severity", "Title", "Message", "PropertyName", "IsRead", "IsHandled"],
            x => [x.CreatedAt, x.Severity, x.Title, x.Message, x.PropertyName, x.IsRead, x.IsHandled]);
        unreadFont ??= new Font(dgvThongBao.Font, FontStyle.Bold);
        foreach (DataGridViewRow row in dgvThongBao.Rows)
        {
            var item = (NotificationItem)row.Tag!;
            if (item.IsHandled) row.DefaultCellStyle.ForeColor = Color.Gray;
            else if (!item.IsRead) row.DefaultCellStyle.Font = unreadFont;
            if (!item.IsHandled && item.Severity is NotificationSeverity.Critical or NotificationSeverity.Warning)
                row.Cells[colThongBaoSeverity.Index].Style.ForeColor = item.Severity == NotificationSeverity.Critical ? Ui.Bad : Ui.Warn;
            if (item.Id == selected) dgvThongBao.CurrentCell = row.Cells[0];
        }
        btnDaXuLy.Enabled = dgvThongBao.CurrentRow?.Tag is NotificationItem { IsHandled: false };
    }

    private async Task HandleNotificationAsync()
    {
        if (Selected is not NotificationItem { IsHandled: false } item) return;
        await Get<INotificationService>().MarkHandledAsync(item.Id);
        await ReloadAsync();
    }

    // Mở danh sách liên quan, lọc đúng hồ sơ mà thông báo nhắc tới.
    private async Task OpenNotificationAsync(NotificationItem item)
    {
        if (!item.IsRead) await Get<INotificationService>().MarkReadAsync(item.Id);
        await ShowUnreadAsync();
        var target = item.Target?.Kind switch
        {
            EntityKind.Invoice => dgvHoaDon,
            EntityKind.Tenant => dgvKhachThue,
            EntityKind.Contract => dgvHopDong,
            EntityKind.Ticket => dgvBaoTri,
            EntityKind.BillingPeriod => dgvDienNuoc,
            EntityKind.Asset => dgvTaiSan,
            EntityKind.Payment => dgvThanhToan,
            _ => null
        };
        if (target == null || !menu.ContainsKey(target))
        {
            MessageBox.Show(this, $"{item.Title}\n{item.Message}" +
                (target == null ? "" : "\n\nTài khoản này không có quyền mở màn hình tương ứng."), lblTieuDe.Text);
            await ReloadAsync();
            return;
        }
        var search = await NotificationSearchAsync(item);
        if (target == dgvDienNuoc) SetPeriod(() => dtpKy.Value = item.CreatedAt);
        cboCoSo.SelectedIndex = 0;
        await OpenAsync(target);
        txtTimKiem.Text = search;
        await ReloadAsync();
    }

    private async Task<string> NotificationSearchAsync(NotificationItem item)
    {
        var code = item.Target switch
        {
            { Kind: EntityKind.Invoice, Id: { } id } => (await Get<IInvoiceService>().GetDetailAsync(id))?.Row.Code,
            { Kind: EntityKind.Tenant, Id: { } id } => (await Get<ITenantService>().GetDetailAsync(id))?.Tenant.Code,
            { Kind: EntityKind.Contract, Id: { } id } => (await Get<IContractService>().GetDetailAsync(id))?.Contract.Code,
            { Kind: EntityKind.Ticket, Id: { } id } => (await Get<ITicketService>().GetDetailAsync(id))?.Row.Code,
            { Kind: EntityKind.Payment, Id: { } id } => (await Get<IPaymentService>().GetDetailAsync(id))?.Row.Code,
            _ => item.PropertyName ?? ""
        };
        return code ?? throw new InvalidOperationException("Hồ sơ này không còn trong hệ thống.");
    }
}
