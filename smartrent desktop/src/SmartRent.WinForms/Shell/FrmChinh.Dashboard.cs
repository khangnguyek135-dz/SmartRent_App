namespace SmartRent.WinForms;

// Trang Tổng quan: tải dữ liệu, đổ vào chỉ số, biểu đồ và ba bảng.
public partial class FrmChinh
{
    private void PrepareDashboard()
    {
        StyleGrid(dgvCanXuLy);
        dgvCanXuLy.CellDoubleClick += async (_, e) =>
        {
            if (e.RowIndex < 0 || dgvCanXuLy.Rows[e.RowIndex].Tag is not AlertItem alert) return;
            await RunAsync(() => OpenAlertAsync(alert));
        };
    }

    private async Task LoadDashboardAsync(int? propertyId)
    {
        var d = await Get<IDashboardService>().GetAsync(
            new(propertyId, PeriodMode.Month, Period, Period.Year, Period.FirstDay, Period.LastDay));
        kpiTongQuan.ShowData(d);
        chartDoanhThu.ShowData(d);
        chartThuChi.ShowData(d);
        chartPhong.ShowData(d);

        lblCoSoTongQuan.Text = $"{Ui.Text("Hiệu quả theo cơ sở")}    /    {Period.Month:00}.{Period.Year}";
        Bind(dgvTongQuan, d.TopProperties,
            ["Name", "Rooms", "Occupied", "OccupancyRate", "Revenue"],
            x => [x.Name, x.Rooms, x.Occupied, x.OccupancyRate, x.Revenue]);
        FitHeight(dgvTongQuan, 6);

        // Cảnh báo tính theo hôm nay, không theo tháng đang chọn.
        lblCanXuLy.Text = $"{Ui.Text("Việc cần xử lý")}    /    {(d.Alerts.Count == 0 ? Ui.Text("Không có") : d.Alerts.Count)}" +
            (d.Alerts.Count == 0 || Ui.English ? "" : " mục");
        dgvCanXuLy.Visible = d.Alerts.Count > 0;
        Bind(dgvCanXuLy, d.Alerts.OrderByDescending(a => a.Severity),
            ["Title", "Description", "Count"],
            x => [x.Title, x.Description, x.Count]);
        foreach (DataGridViewRow row in dgvCanXuLy.Rows)
            if (row.Tag is AlertItem { Severity: NotificationSeverity.Critical })
                row.Cells[colCanXuLyTitle.Index].Style.ForeColor = Ui.Bad;
        FitHeight(dgvCanXuLy, 10);

        lblQuaHan.Text = Ui.English ? $"Overdue invoices    /    {d.OverdueInvoices.Count} of {d.OverdueCount}" :
            $"Hóa đơn quá hạn    /    {d.OverdueInvoices.Count} trong {d.OverdueCount} hóa đơn";
        Bind(dgvQuaHan, d.OverdueInvoices,
            ["Code", "TenantName", "RoomCode", "PropertyName", "DaysOverdue", "Outstanding"],
            x => [x.Code, x.TenantName, x.RoomCode, x.PropertyName, x.DaysOverdue, x.Outstanding]);
        FitHeight(dgvQuaHan, 6);
    }

    // Bảng cao vừa đủ số dòng để cả trang dùng chung một thanh cuộn.
    private static void FitHeight(DataGridView table, int max) =>
        table.Height = table.ColumnHeadersHeight + Math.Clamp(table.Rows.Count, 1, max) * table.RowTemplate.Height + 3;

    private DataGridView? AlertTarget(AlertItem alert) => alert.Target.Kind switch
    {
        EntityKind.Invoice => dgvHoaDon,
        EntityKind.Ticket => dgvBaoTri,
        EntityKind.Contract => dgvHopDong,
        EntityKind.Reading => dgvDienNuoc,
        EntityKind.Room => dgvPhong,
        EntityKind.Deposit => dgvTienCoc,
        _ => null
    };

    // Cơ sở đang chọn được giữ nguyên khi sang màn hình khác.
    private async Task OpenAlertAsync(AlertItem alert)
    {
        if (AlertTarget(alert) is not { } target) return;
        if (!menu.ContainsKey(target))
        {
            MessageBox.Show(this, "Tài khoản này không có quyền mở màn hình tương ứng.", Text);
            return;
        }
        if (target == dgvDienNuoc) SetPeriod(() => dtpKy.Value = DateTime.Today);
        await OpenAsync(target);
        if (target != dgvHopDong) return;
        ContractFilter = alert.Target.Filter switch { "expired" => "Expired", "expiring" => "ExpiringSoon", var other => other ?? "all" };
        await ReloadAsync();
    }
}
