namespace SmartRent.WinForms;

public partial class FrmChinh
{
    private static string UtilityLabel(string code) => Ui.Text(code switch
    {
        "missing" => "Thiếu chỉ số", "entered" => "Chờ xác nhận", "confirmed" => "Đã xác nhận", "invoiced" => "Đã lập hóa đơn", _ => code
    });

    // Trang theo tháng tải đủ mọi phòng rồi lọc tại chỗ, nhờ vậy số trên từng nút lọc luôn khớp với bảng.
    private IEnumerable<T> CountAndFilter<T>(IReadOnlyList<T> rows, Func<T, string> state)
    {
        var bar = filters[grid];
        bar.SetCounts([rows.Count, .. bar.Items.Skip(1).Select(i => rows.Count(r => state(r) == i.Key))]);
        return FilterKey == "all" ? rows : rows.Where(r => state(r) == FilterKey);
    }

    private async Task ReloadAsync()
    {
        ResetPageIfChanged();
        lblTrangThai.Text = Ui.Text("Đang tải dữ liệu…");
        keepNotification = (grid.CurrentRow?.Tag as NotificationItem)?.Id;
        grid.Rows.Clear();
        int? id = PropertyId;
        if (grid == dgvTongQuan)
            await LoadDashboardAsync(id);
        else if (grid == dgvCoSo)
            Bind(grid, await Get<IPropertyService>().GetListAsync(new(txtTimKiem.Text)),
                ["Code", "Name", "Status", "Rooms", "Occupied", "Available", "Outstanding", "Address"],
                x => [x.Code, x.Name, x.Status, x.Rooms, x.Occupied, x.Available, x.Outstanding, x.Address]);
        else if (grid == dgvPhong)
            await LoadRoomsAsync(id);
        else if (grid == dgvKhachThue)
            Bind(grid, await PageAsync(i => Get<ITenantService>().GetListAsync(
                new(PropertyId: id, Search: txtTimKiem.Text, PageIndex: i, PageSize: 50, SortBy: orderBy, Descending: descending))),
                ["Code", "FullName", "Phone", "RoomCode", "PropertyName", "Residency", "Verification", "Outstanding"],
                x => [x.Code, x.FullName, x.Phone, x.RoomCode, x.PropertyName, x.Residency, x.Verification, x.Outstanding]);
        else if (grid == dgvHopDong)
            await LoadContractsAsync(id);
        else if (grid == dgvLuuTru)
            Bind(grid, await PageAsync(i => Get<IOccupancyService>().GetListAsync(
                new(PropertyId: id, Search: txtTimKiem.Text, PageIndex: i, PageSize: 50, SortBy: orderBy, Descending: descending))),
                ["RoomCode", "TenantName", "TenantPhone", "Status", "CheckInDate", "CheckOutDate", "ContractCode", "PropertyName"],
                x => [x.RoomCode, x.TenantName, x.TenantPhone, x.Status, x.CheckInDate, x.CheckOutDate, x.ContractCode, x.PropertyName]);
        else if (grid == dgvDienNuoc)
        {
            await ShowLocksAsync();
            Bind(grid, CountAndFilter(await Get<IUtilityService>().GetPeriodAsync(Period, id, txtTimKiem.Text), x => x.Status),
                ["RoomCode", "PropertyName", "TenantName", "Electricity", "Water", "Status", "PeriodLocked"],
                x => [x.RoomCode, x.PropertyName, x.TenantName, x.Electricity?.Current, x.Water?.Current, UtilityLabel(x.Status), x.PeriodLocked]);
        }
        else if (grid == dgvTinhTien)
            Bind(grid, CountAndFilter(await Get<IBillingService>().GetPeriodAsync(Period, id, txtTimKiem.Text), x => x.State),
                ["RoomCode", "PropertyName", "TenantName", "EstimatedTotal", "State", "InvoiceCode", "InvoiceOutstanding"],
                x => [x.RoomCode, x.PropertyName, x.TenantName, x.EstimatedTotal, BillingLabel(x.State), x.InvoiceCode, x.InvoiceOutstanding]);
        else if (grid == dgvHoaDon)
            await LoadInvoicesAsync(id);
        else if (grid == dgvThanhToan)
            Bind(grid, await PageAsync(i => Get<IPaymentService>().GetListAsync(
                new(PropertyId: id, Search: txtTimKiem.Text, PageIndex: i, PageSize: 50, SortBy: orderBy, Descending: descending))),
                ["Code", "ReceivedAt", "TenantName", "RoomCode", "Amount", "Method", "Status", "InvoiceCodes", "RecordedBy"],
                x => [x.Code, x.ReceivedAt, x.TenantName, x.RoomCode, x.Amount, x.Method, x.Status, x.InvoiceCodes, x.RecordedBy]);
        else if (grid == dgvTienCoc)
            Bind(grid, await Get<IDepositService>().GetBalancesAsync(new(Search: txtTimKiem.Text, PropertyId: id, Filter: "all")),
                ["RoomCode", "TenantName", "PropertyName", "CheckIn", "Summary", "Outstanding", "StayStatus"],
                x => [x.RoomCode, x.TenantName, x.PropertyName, x.CheckIn, x.Summary.Held, x.Outstanding, x.StayStatus]);
        else if (grid == dgvThuChi)
        {
            Bind(grid, await PageAsync(i => Get<IFinanceService>().GetEntriesAsync(
                new(PropertyId: id, Direction: DirectionFilter, CategoryId: cboLocDanhMuc.Optional(),
                    IncludeVoided: chkDaHuy.Checked, Search: txtTimKiem.Text, PageIndex: i, PageSize: 50, SortBy: orderBy, Descending: descending))),
                ["Code", "Date", "Direction", "CategoryName", "Amount", "Description", "PropertyName", "RecordedBy"],
                x => [x.Code, x.Date, x.Direction, x.CategoryName, x.Amount, x.Description, x.PropertyName, x.RecordedBy]);
            foreach (DataGridViewRow line in grid.Rows)
            {
                if (line.Tag is CashEntryRow { IsVoided: true })
                {
                    line.DefaultCellStyle.ForeColor = Color.Gray;
                    line.Cells["colThuChiDirection"].Value += " (hủy)";
                    line.Cells[colSuaPhieu.Index] = new DataGridViewTextBoxCell();
                }
                else line.Cells[colSuaPhieu.Index].Value = "Sửa";
            }
        }
        else if (grid == dgvBaoCao)
        {
            var report = await Get<IReportService>().GetAsync(BillingMonth.FromDate(dtpTuKy.Value),
                BillingMonth.FromDate(dtpDenKy.Value), id);
            chartBaoCao.ShowData(report);
            Bind(grid, report.Months,
                ["Period", "Revenue", "RentRevenue", "Collected", "CashIn", "OtherIncome", "Expenses"],
                x => [Ui.Month(x.Period), x.Revenue, x.RentRevenue, x.Collected, x.CashIn, x.OtherIncome, x.Expenses]);
        }
        else if (grid == dgvBaoTri)
            Bind(grid, await PageAsync(i => Get<ITicketService>().GetListAsync(
                new(PropertyId: id, Filter: "all", Search: txtTimKiem.Text, PageIndex: i, PageSize: 50, SortBy: orderBy, Descending: descending))),
                ["Code", "Title", "Status", "Priority", "RoomCode", "PropertyName", "AssigneeName", "SlaText"],
                x => [x.Code, x.Title, x.Status, x.Priority, x.RoomCode, x.PropertyName, x.AssigneeName, x.SlaText]);
        else if (grid == dgvTaiSan)
            Bind(grid, await PageAsync(i => Get<IAssetService>().GetListAsync(
                new(PropertyId: id, Search: txtTimKiem.Text, PageIndex: i, PageSize: 50, SortBy: orderBy, Descending: descending))),
                ["Code", "Name", "RoomCode", "PropertyName", "Condition", "Value", "PurchaseDate", "WarrantyUntil"],
                x => [x.Code, x.Name, x.RoomCode, x.PropertyName, x.Condition, x.Value, x.PurchaseDate, x.WarrantyUntil]);
        else if (grid == dgvThongBao)
        {
            await (scanOnReload ? ScanNotificationsAsync() : ShowUnreadAsync());
            scanOnReload = false;
            await LoadNotificationsAsync();
        }
        else if (grid == dgvNhanVien)
            Bind(grid, await Get<IUserAdminService>().GetUsersAsync(txtTimKiem.Text, null, null),
                ["FullName", "Email", "Phone", "Role", "Title", "Status"],
                x => [x.FullName, x.Email, x.Phone, x.Role, x.Title, x.Status]);
        else if (grid == dgvNhatKy)
            Bind(grid, await PageAsync(i => Get<IAuditService>().QueryAsync(new(Search: txtTimKiem.Text, PageIndex: i, PageSize: 50, SortBy: orderBy, Descending: descending))),
                ["At", "Actor", "Action", "EntityLabel", "Description"],
                x => [x.At, x.Actor, x.Action, x.EntityLabel, x.Description]);
        else if (grid == dgvCaiDat)
            Bind(grid, SettingsRows(), ["Section", "Summary"], x => [x.Title, x.Summary]);
        else if (grid == dgvTroLy)
            Bind(grid, await Get<IAiAssistantService>().GetConversationsAsync(),
                ["Title", "UpdatedAt", "MessageCount", "LastPreview"],
                x => [x.Title, x.UpdatedAt, x.MessageCount, x.LastPreview]);
        Filter();
        if (tools.TryGetValue(grid, out var row)) { row.Fit(); row.Prune(); }
    }
}
