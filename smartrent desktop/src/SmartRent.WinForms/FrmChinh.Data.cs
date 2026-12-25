namespace SmartRent.WinForms;

public partial class FrmChinh
{
    private static async Task<List<T>> All<T>(Func<int, Task<PagedResult<T>>> fetch)
    {
        var result = new List<T>();
        for (int i = 0; ; i++)
        {
            var page = await fetch(i);
            result.AddRange(page.Items);
            if (i + 1 >= page.PageCount || page.Items.Count == 0) return result;
        }
    }

    private static string Translate(string code) => Ui.Text(code switch
    {
        "missing" or "missing-readings" => "Thiếu chỉ số",
        "entered" => "Bản nháp",
        "confirmed" => "Đã xác nhận",
        "ready" => "Sẵn sàng",
        "issued" or "invoiced" => "Đã lập hóa đơn",
        "paid" => "Đã thanh toán",
        _ => code
    });

    private async Task ReloadAsync()
    {
        lblTrangThai.Text = Ui.Text("Đang tải dữ liệu…");
        grid.Rows.Clear();
        int? id = PropertyId;
        if (grid == dgvTongQuan)
        {
            var d = await Get<IDashboardService>().GetAsync(new(null, PeriodMode.Month, Period, Period.Year, Period.FirstDay, Period.LastDay));
            chartDoanhThu.ShowData(d);
            chartThuChi.ShowData(d);
            chartPhong.ShowData(d);
            lblCoSoTongQuan.Text = $"{Ui.Text("Hiệu quả theo cơ sở")}    /    {Period.Month:00}.{Period.Year}";
            lblTomTat.Text = $"    {Ui.Text("Đang thuê")}   {d.OccupiedRooms}/{d.RoomCount}      •      {Ui.Text("Trống")}   {d.AvailableRooms}      •      {Ui.Text("Doanh thu")}   {d.Revenue:N0} ₫      •      {Ui.Text("Quá hạn")}   {d.OverdueAmount:N0} ₫";
            Bind(grid, d.TopProperties,
                ["Name", "Rooms", "Occupied", "OccupancyRate", "Revenue"],
                x => [x.Name, x.Rooms, x.Occupied, x.OccupancyRate, x.Revenue]);
            lblQuaHan.Text = Ui.English ? $"Overdue invoices    /    {d.OverdueInvoices.Count} of {d.OverdueCount}" :
                $"Hóa đơn quá hạn    /    {d.OverdueInvoices.Count} trong {d.OverdueCount} hóa đơn";
            dgvTongQuan.Height = dgvTongQuan.ColumnHeadersHeight + (Math.Clamp(d.TopProperties.Count, 1, 6) * dgvTongQuan.RowTemplate.Height) + 3;
            Bind(dgvQuaHan, d.OverdueInvoices,
                ["Code", "TenantName", "RoomCode", "PropertyName", "DaysOverdue", "Outstanding"],
                x => [x.Code, x.TenantName, x.RoomCode, x.PropertyName, x.DaysOverdue, x.Outstanding]);
        }
        else if (grid == dgvCoSo)
            Bind(grid, await Get<IPropertyService>().GetListAsync(new()),
                ["Code", "Name", "Status", "Rooms", "Occupied", "Available", "Outstanding", "Address"],
                x => [x.Code, x.Name, x.Status, x.Rooms, x.Occupied, x.Available, x.Outstanding, x.Address]);
        else if (grid == dgvPhong)
            Bind(grid, await All(i => Get<IRoomService>().GetListAsync(
                new(PropertyId: id, PageIndex: i, PageSize: 200))),
                ["Code", "Status", "TenantName", "MonthlyRent", "PropertyName", "FloorName", "Type", "Outstanding"],
                x => [x.Code, x.Status, x.TenantName, x.MonthlyRent, x.PropertyName, x.FloorName, Labels.Of(x.Type), x.Outstanding]);
        else if (grid == dgvKhachThue)
            Bind(grid, await All(i => Get<ITenantService>().GetListAsync(
                new(PropertyId: id, PageIndex: i, PageSize: 200))),
                ["Code", "FullName", "Phone", "RoomCode", "PropertyName", "Residency", "Verification", "Outstanding"],
                x => [x.Code, x.FullName, x.Phone, x.RoomCode, x.PropertyName, x.Residency, x.Verification, x.Outstanding]);
        else if (grid == dgvHopDong)
            Bind(grid, await All(i => Get<IContractService>().GetListAsync(
                new(PropertyId: id, PageIndex: i, PageSize: 200))),
                ["Code", "TenantName", "RoomCode", "StartDate", "EndDate", "Status", "MonthlyRent", "PropertyName"],
                x => [x.Code, x.TenantName, x.RoomCode, x.StartDate, x.EndDate, x.Status, x.MonthlyRent, x.PropertyName]);
        else if (grid == dgvLuuTru)
            Bind(grid, await All(i => Get<IOccupancyService>().GetListAsync(
                new(PropertyId: id, PageIndex: i, PageSize: 200))),
                ["RoomCode", "TenantName", "TenantPhone", "Status", "CheckInDate", "CheckOutDate", "ContractCode", "PropertyName"],
                x => [x.RoomCode, x.TenantName, x.TenantPhone, x.Status, x.CheckInDate, x.CheckOutDate, x.ContractCode, x.PropertyName]);
        else if (grid == dgvDienNuoc)
            Bind(grid, await Get<IUtilityService>().GetPeriodAsync(Period, null, null),
                ["RoomCode", "PropertyName", "TenantName", "Electricity", "Water", "Status", "PeriodLocked"],
                x => [x.RoomCode, x.PropertyName, x.TenantName, x.Electricity?.Current, x.Water?.Current, Translate(x.Status), x.PeriodLocked]);
        else if (grid == dgvTinhTien)
            Bind(grid, await Get<IBillingService>().GetPeriodAsync(Period, null, null),
                ["RoomCode", "PropertyName", "TenantName", "EstimatedTotal", "State", "InvoiceCode", "InvoiceOutstanding"],
                x => [x.RoomCode, x.PropertyName, x.TenantName, x.EstimatedTotal, Translate(x.State), x.InvoiceCode, x.InvoiceOutstanding]);
        else if (grid == dgvHoaDon)
            Bind(grid, await All(i => Get<IInvoiceService>().GetListAsync(
                new(PropertyId: id, PageIndex: i, PageSize: 200))),
                ["Code", "Period", "RoomCode", "TenantName", "Status", "Total", "Paid", "Outstanding", "DueDate", "PropertyName"],
                x => [x.Code, Ui.Month(x.Period), x.RoomCode, x.TenantName, x.Status, x.Total, x.Paid, x.Outstanding, x.DueDate, x.PropertyName]);
        else if (grid == dgvThanhToan)
            Bind(grid, await All(i => Get<IPaymentService>().GetListAsync(
                new(PropertyId: id, PageIndex: i, PageSize: 200))),
                ["Code", "ReceivedAt", "TenantName", "RoomCode", "Amount", "Method", "Status", "InvoiceCodes", "RecordedBy"],
                x => [x.Code, x.ReceivedAt, x.TenantName, x.RoomCode, x.Amount, x.Method, x.Status, x.InvoiceCodes, x.RecordedBy]);
        else if (grid == dgvTienCoc)
            Bind(grid, await Get<IDepositService>().GetBalancesAsync(new(PropertyId: id, Filter: "all")),
                ["RoomCode", "TenantName", "PropertyName", "CheckIn", "Summary", "Outstanding", "StayStatus"],
                x => [x.RoomCode, x.TenantName, x.PropertyName, x.CheckIn, x.Summary.Held, x.Outstanding, x.StayStatus]);
        else if (grid == dgvThuChi)
        {
            Bind(grid, await All(i => Get<IFinanceService>().GetEntriesAsync(
                new(PropertyId: id, Direction: DirectionFilter, CategoryId: cboLocDanhMuc.Optional(),
                    IncludeVoided: chkDaHuy.Checked, PageIndex: i, PageSize: 200))),
                ["Code", "Date", "Direction", "CategoryName", "Amount", "Description", "PropertyName", "RecordedBy"],
                x => [x.Code, x.Date, x.Direction, x.CategoryName, x.Amount, x.Description, x.PropertyName, x.RecordedBy]);
            foreach (DataGridViewRow row in grid.Rows)
            {
                if (row.Tag is CashEntryRow { IsVoided: true })
                {
                    row.DefaultCellStyle.ForeColor = Color.Gray;
                    row.Cells["colThuChiDirection"].Value += " (hủy)";
                    row.Cells[colSuaPhieu.Index] = new DataGridViewTextBoxCell();
                }
                else row.Cells[colSuaPhieu.Index].Value = "Sửa";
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
            Bind(grid, await All(i => Get<ITicketService>().GetListAsync(
                new(PropertyId: id, Filter: "all", PageIndex: i, PageSize: 200))),
                ["Code", "Title", "Status", "Priority", "RoomCode", "PropertyName", "AssigneeName", "SlaText"],
                x => [x.Code, x.Title, x.Status, x.Priority, x.RoomCode, x.PropertyName, x.AssigneeName, x.SlaText]);
        else if (grid == dgvTaiSan)
            Bind(grid, await All(i => Get<IAssetService>().GetListAsync(
                new(PropertyId: id, PageIndex: i, PageSize: 200))),
                ["Code", "Name", "RoomCode", "PropertyName", "Condition", "Value", "PurchaseDate", "WarrantyUntil"],
                x => [x.Code, x.Name, x.RoomCode, x.PropertyName, x.Condition, x.Value, x.PurchaseDate, x.WarrantyUntil]);
        else if (grid == dgvThongBao)
        {
            var notifications = Get<INotificationService>();
            await notifications.RefreshAsync();
            Bind(grid, await notifications.GetAsync(new()),
                ["CreatedAt", "Title", "Message", "PropertyName", "IsRead", "IsHandled"],
                x => [x.CreatedAt, x.Title, x.Message, x.PropertyName, x.IsRead, x.IsHandled]);
        }
        else if (grid == dgvNhanVien)
            Bind(grid, await Get<IUserAdminService>().GetUsersAsync(null, null, null),
                ["FullName", "Email", "Phone", "Role", "Title", "Status"],
                x => [x.FullName, x.Email, x.Phone, x.Role, x.Title, x.Status]);
        else if (grid == dgvNhatKy)
            Bind(grid, await All(i => Get<IAuditService>().QueryAsync(new(PageIndex: i, PageSize: 200))),
                ["At", "Actor", "Action", "EntityLabel", "Description"],
                x => [x.At, x.Actor, x.Action, x.EntityLabel, x.Description]);
        else if (grid == dgvCaiDat)
            Bind(grid, SettingsRows(), ["Section", "Summary"], x => [x.Title, x.Summary]);
        else if (grid == dgvWebsite)
            Bind(grid, (await Get<IWebsiteIntegrationService>().GetStatusAsync()).Endpoints,
                ["Name", "Method", "Path", "Status", "Description"],
                x => [x.Name, x.Method, x.Path, x.Status, x.Description]);
        else if (grid == dgvTroLy)
            Bind(grid, await Get<IAiAssistantService>().GetConversationsAsync(),
                ["Title", "UpdatedAt", "MessageCount", "LastPreview"],
                x => [x.Title, x.UpdatedAt, x.MessageCount, x.LastPreview]);
        Filter();
    }
}
