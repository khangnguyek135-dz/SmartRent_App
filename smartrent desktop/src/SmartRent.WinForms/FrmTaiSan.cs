namespace SmartRent.WinForms;

public partial class FrmTaiSan : Form
{
    private readonly IAssetService service = null!;
    private readonly Asset? original;
    public FrmTaiSan()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    internal FrmTaiSan(IAssetService assets, ILookupService lookup, IReadOnlyList<RoomListItem> rooms, Asset? asset, int? propertyId) : this()
    {
        service = assets;
        original = asset;
        cboCoSo.SelectedIndexChanged += (_, _) => cboPhong.Choices([new(0, "Khu vực chung"),
            .. rooms.Where(r => r.PropertyId == cboCoSo.Key()).Select(r => new LookupItem(r.Id, r.Code))], asset?.RoomId);
        cboCoSo.Choices(lookup.GetProperties(), asset?.PropertyId ?? propertyId);
        cboLoai.Options(asset?.Category ?? AssetCategory.Other, Labels.Of);
        cboTinhTrang.Options(asset?.Condition ?? AssetCondition.New, s => StatusMapper.Map(s).Label);
        txtTen.Text = asset?.Name ?? "";
        txtHang.Text = asset?.Brand ?? "";
        txtSoMay.Text = asset?.SerialNumber ?? "";
        numGia.Value = asset?.PurchaseValue ?? 0;
        numBaoTri.Value = asset?.MaintenanceIntervalMonths ?? 0;
        dtpNgay.Value = asset?.PurchaseDate.ToDateTime(TimeOnly.MinValue) ?? DateTime.Today;
    }

    private async void btnLuu_Click(object? sender, EventArgs e)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = false;
        try
        {
            var input = new AssetInput(txtTen.Text, (AssetCategory)cboLoai.Key(), cboCoSo.Key(), cboPhong.Optional(),
                txtHang.Text, txtSoMay.Text, DateOnly.FromDateTime(dtpNgay.Value), numGia.Value, (AssetCondition)cboTinhTrang.Key(),
                original?.WarrantyUntil, (int)numBaoTri.Value, original?.Note);
            OperationResult result = original == null ? await service.CreateAsync(input) : await service.UpdateAsync(original.Id, input);
            if (result.Success) DialogResult = DialogResult.OK;
            else MessageBox.Show(this, result.ErrorSummary, Text);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
        finally { btnLuu.Enabled = true; }
    }

    private void btnHuy_Click(object? sender, EventArgs e)
    {
        DialogResult = DialogResult.Cancel;
    }
}
