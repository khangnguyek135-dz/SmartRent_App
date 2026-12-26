namespace SmartRent.WinForms;

public partial class FrmChinh
{
    private int pageIndex, pageCount, totalRows;
    private string? orderBy;
    private bool descending;
    private object? previousFilter;
    private readonly System.Windows.Forms.Timer searchDelay = new() { Interval = 300 };

    private bool Paged(DataGridView table) =>
        table == dgvPhong || table == dgvKhachThue || table == dgvHopDong || table == dgvLuuTru ||
        table == dgvHoaDon || table == dgvThanhToan || table == dgvThuChi || table == dgvBaoTri ||
        table == dgvTaiSan || table == dgvNhatKy;

    private void ConfigurePaging()
    {
        foreach (var table in menu.Keys.Where(Paged))
        {
            foreach (DataGridViewColumn col in table.Columns)
                if (col is not DataGridViewButtonColumn) col.SortMode = DataGridViewColumnSortMode.Programmatic;
            table.ColumnHeaderMouseClick += async (_, e) =>
            {
                if (busy || e.ColumnIndex < 0 || table.Columns[e.ColumnIndex] is DataGridViewButtonColumn) return;
                var column = table.Columns[e.ColumnIndex];
                descending = orderBy == column.DataPropertyName && !descending;
                orderBy = column.DataPropertyName;
                pageIndex = 0;
                await RunAsync(ReloadAsync);
            };
        }
        searchDelay.Tick += async (_, _) =>
        {
            if (busy) return;
            searchDelay.Stop();
            await RunAsync(ReloadAsync);
        };
        FormClosed += (_, _) => searchDelay.Dispose();
        txtTimKiem.TextChanged += (_, _) =>
        {
            if (grid == null) return;
            if (!ServerSearch) { if (!busy) Filter(); return; }
            searchDelay.Stop();
            searchDelay.Start();
        };
    }

    private bool ServerSearch => Paged(grid) || grid == dgvCoSo || grid == dgvThongBao || grid == dgvNhanVien ||
        grid == dgvTienCoc || grid == dgvDienNuoc || grid == dgvTinhTien;

    private void ResetPageIfChanged()
    {
        searchDelay.Stop();
        var filter = (grid, PropertyId, txtTimKiem.Text, cboLocLoai.SelectedIndex, cboLocDanhMuc.SelectedIndex, chkDaHuy.Checked, cboLocHopDong.SelectedIndex);
        if (!filter.Equals(previousFilter)) pageIndex = 0;
        previousFilter = filter;
        btnTruoc.Visible = btnSau.Visible = Paged(grid);
        if (Paged(grid))
        {
            btnTruoc.BringToFront();
            btnSau.BringToFront();
        }
    }

    private async Task<IReadOnlyList<T>> PageAsync<T>(Func<int,Task<PagedResult<T>>> query)
    {
        var result = await query(pageIndex);
        pageIndex = result.PageIndex;
        pageCount = result.PageCount;
        totalRows = result.TotalCount;
        btnTruoc.Enabled = pageIndex > 0;
        btnSau.Enabled = pageIndex + 1 < pageCount;
        foreach (DataGridViewColumn c in grid.Columns)
            if (c.SortMode == DataGridViewColumnSortMode.Programmatic)
                c.HeaderCell.SortGlyphDirection = c.DataPropertyName != orderBy ? SortOrder.None :
                    descending ? SortOrder.Descending : SortOrder.Ascending;
        return result.Items;
    }

    private async void btnTruoc_Click(object? sender, EventArgs e) =>
        await RunAsync(() => { pageIndex--; return ReloadAsync(); });

    private async void btnSau_Click(object? sender, EventArgs e) =>
        await RunAsync(() => { pageIndex++; return ReloadAsync(); });
}
