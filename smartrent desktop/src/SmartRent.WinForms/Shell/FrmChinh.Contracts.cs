namespace SmartRent.WinForms;

// Trang Hợp đồng: lọc theo trạng thái, mở chi tiết, lập hợp đồng cho khách chưa có.
public partial class FrmChinh
{
    private static readonly (string Filter, string Label, Func<ContractCounts, int> Count)[] ContractFilters =
    [
        ("all", "Tất cả hợp đồng", c => c.All),
        ("ExpiringSoon", "Sắp hết hạn", c => c.ExpiringSoon),
        ("Expired", "Đã hết hạn", c => c.Expired),
        ("missing", "Khách chưa có hợp đồng", c => c.Missing),
        ("Draft", "Bản nháp", c => c.Draft),
        ("Active", "Đang hiệu lực", c => c.Active),
        ("Terminated", "Đã thanh lý", c => c.Terminated)
    ];

    private string ContractFilter
    {
        get => ContractFilters[Math.Max(0, cboLocHopDong.SelectedIndex)].Filter;
        set => cboLocHopDong.SelectedIndex = Math.Max(0, Array.FindIndex(ContractFilters, f => f.Filter == value));
    }

    private void PrepareContracts()
    {
        cboLocHopDong.Items.AddRange(ContractFilters.Select(f => (object)f.Label).ToArray());
        cboLocHopDong.SelectedIndex = 0;
        cboLocHopDong.SelectionChangeCommitted += async (_, _) => await RunAsync(ReloadAsync);
    }

    private async Task LoadContractsAsync(int? propertyId)
    {
        var service = Get<IContractService>();
        var counts = await service.GetCountsAsync(propertyId);
        for (int i = 0; i < ContractFilters.Length; i++)
            cboLocHopDong.Items[i] = $"{Ui.Text(ContractFilters[i].Label)} ({ContractFilters[i].Count(counts)})";
        lblLocHopDong.Text = counts.ExpiringSoon + counts.Expired + counts.Missing == 0 ? Ui.Text("Không có hợp đồng cần chú ý") :
            Ui.English ? $"Needs attention:  {counts.ExpiringSoon} expiring   •   {counts.Expired} expired   •   {counts.Missing} tenants without contract" :
            $"Cần chú ý:  {counts.ExpiringSoon} sắp hết hạn   •   {counts.Expired} đã hết hạn   •   {counts.Missing} khách chưa có hợp đồng";

        Bind(grid, await PageAsync(i => service.GetListAsync(
            new(PropertyId: propertyId, Search: txtTimKiem.Text, Filter: ContractFilter, PageIndex: i, PageSize: 50, SortBy: orderBy, Descending: descending))),
            ["Code", "TenantName", "RoomCode", "StartDate", "EndDate", "Status", "MonthlyRent", "PropertyName", "Remaining"],
            x => [x.Code ?? "—", x.TenantName, x.RoomCode, x.StartDate, x.EndDate, x.Status is { } s ? s : Ui.Text("Chưa có hợp đồng"),
                x.MonthlyRent, x.PropertyName, x.RemainingText ?? x.StayNote]);
        foreach (DataGridViewRow row in grid.Rows)
        {
            var cell = row.Cells[colHopDongStatus.Index];
            if (row.Tag is ContractListItem { Status: null or ContractDisplayStatus.Expired }) cell.Style.ForeColor = Ui.Bad;
            if (row.Tag is ContractListItem { Status: ContractDisplayStatus.ExpiringSoon }) cell.Style.ForeColor = Ui.Warn;
        }
    }

    private async Task<FrmChiTietHopDong> ContractFormAsync(int id)
    {
        var service = Get<IContractService>();
        var detail = await service.GetDetailAsync(id) ?? throw new InvalidOperationException("Không tìm thấy hợp đồng hoặc thiếu quyền truy cập.");
        return new FrmChiTietHopDong(service, Get<IOccupancyService>(), detail, Can(Permission.ManageContracts)) { Icon = Icon };
    }

    private async Task OpenContractAsync(ContractListItem item)
    {
        bool changed;
        if (item.ContractId is { } id)
        {
            using var form = await ContractFormAsync(id);
            Ui.Apply(form);
            form.ShowDialog(this);
            changed = form.Changed;
        }
        else if (Can(Permission.ManageContracts))
        {
            using var form = new FrmHopDong(Get<IContractService>(), Get<IOccupancyService>(), item.PropertyId, null, item.TenantId, item.RoomId) { Icon = Icon };
            Ui.Apply(form);
            changed = form.ShowDialog(this) == DialogResult.OK;
        }
        else { Detail(); return; }
        if (!changed) return;
        await ScanNotificationsAsync();
        await ReloadAsync();
    }
}
