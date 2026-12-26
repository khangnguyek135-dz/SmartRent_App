namespace SmartRent.WinForms;

public partial class FrmChinh
{
    private CashDirection? DirectionFilter => cboLocLoai.SelectedIndex switch
    {
        1 => CashDirection.Income,
        2 => CashDirection.Expense,
        _ => null
    };

    private void LoadCategories()
    {
        var categories = Get<IFinanceService>().GetCategories(DirectionFilter, true);
        cboLocDanhMuc.Choices([new(0, "Tất cả danh mục"), .. categories.Select(c =>
            new LookupItem(c.Id, DirectionFilter == null ? $"{Labels.Of(c.Direction)} · {c.Name}" : c.Name))]);
    }

    private void PrepareFilters()
    {
        if (menu.ContainsKey(dgvThuChi))
        {
            cboLocLoai.Items.AddRange(["Tất cả thu chi", "Thu", "Chi"]);
            cboLocLoai.SelectedIndex = 0;
            LoadCategories();
            cboLocLoai.SelectionChangeCommitted += async (_, _) =>
            {
                LoadCategories();
                await RunAsync(ReloadAsync);
            };
            cboLocDanhMuc.SelectionChangeCommitted += async (_, _) => await RunAsync(ReloadAsync);
            chkDaHuy.CheckedChanged += async (_, _) => await RunAsync(ReloadAsync);
            dgvThuChi.CellContentClick += async (_, e) =>
            {
                if (e.RowIndex < 0 || e.ColumnIndex != colSuaPhieu.Index || !Can(Permission.ManageFinance)
                    || dgvThuChi.Rows[e.RowIndex].Tag is not CashEntryRow { IsVoided: false }) return;
                dgvThuChi.CurrentCell = dgvThuChi.Rows[e.RowIndex].Cells[colThuChiCode.Index];
                await RunAsync(() => EditAsync(false));
            };
        }

        foreach (var picker in new[] { dtpTuKy, dtpDenKy })
        {
            picker.MinDate = new DateTime(2000, 1, 1);
            picker.MaxDate = new DateTime(2099, 12, 31);
        }
        SetRange(12);
        dtpTuKy.ValueChanged += async (_, _) => await RunAsync(async () =>
        {
            if (BillingMonth.FromDate(dtpTuKy.Value) > BillingMonth.FromDate(dtpDenKy.Value))
                dtpDenKy.Value = dtpTuKy.Value;
            await ReloadAsync();
        });
        dtpDenKy.ValueChanged += async (_, _) => await RunAsync(async () =>
        {
            if (BillingMonth.FromDate(dtpDenKy.Value) < BillingMonth.FromDate(dtpTuKy.Value))
                dtpTuKy.Value = dtpDenKy.Value;
            await ReloadAsync();
        });
        btnKy3.Click += async (_, _) => await QuickRangeAsync(3);
        btnKy6.Click += async (_, _) => await QuickRangeAsync(6);
        btnKy12.Click += async (_, _) => await QuickRangeAsync(12);
        btnKyNam.Click += async (_, _) => await QuickRangeAsync(0);
    }

    private Task QuickRangeAsync(int months) => RunAsync(() =>
    {
        SetRange(months);
        return ReloadAsync();
    });

    private void SetRange(int months)
    {
        var now = DateTime.Today;
        var end = new DateTime(now.Year, months == 0 ? 12 : now.Month, 1);
        dtpTuKy.Value = end.AddMonths(1 - (months == 0 ? 12 : months));
        dtpDenKy.Value = end;
    }

    private async void btnChiTiet_Click(object? sender, EventArgs e)
    {
        if (grid == dgvHopDong || grid == dgvThongBao)
        {
            await RunAsync(OpenSelectedAsync);
            return;
        }
        if (grid != dgvCoSo)
        {
            ShowFinanceActions();
            return;
        }
        if (Selected is not PropertyListItem item) return;
        await RunAsync(async () =>
        {
            var service = Get<IPropertyService>();
            var detail = await service.GetDetailAsync(item.Id) ?? throw new InvalidOperationException("Không tìm thấy cơ sở.");
            using var form = new FrmBangGia(service, detail, Can(Permission.ManageProperties)) { Icon = Icon };
            if (form.ShowDialog(this) == DialogResult.OK) await ReloadAsync();
        });
    }
}
