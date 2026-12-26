namespace SmartRent.WinForms;

public partial class FrmCoSo : Form
{
    private readonly IPropertyService service = null!;
    private readonly Property? original;
    private readonly AddressPicker address = null!;
    public FrmCoSo()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    internal FrmCoSo(IPropertyService properties, AddressDirectory directory, PropertyDetail? detail, BillingDefaults? defaults = null) : this()
    {
        service = properties;
        original = detail?.Property;
        Text = original == null ? "Thêm cơ sở và bảng giá ban đầu" : "Sửa cơ sở • Giữ nguyên tầng và bảng giá";
        txtMaCoSo.Enabled = numTang.Enabled = numNgay.Enabled = numDien.Enabled =
            numNuoc.Enabled = numDichVu.Enabled = numInternet.Enabled = original == null;
        txtMaCoSo.Text = original?.Code ?? "";
        txtTenCoSo.Text = original?.Name ?? "";
        address = new AddressPicker(directory, txtDiaChi, txtPhuong, txtTinh);
        address.Set(original?.AddressLine, original?.Ward, original?.Province);
        txtDienThoai.Text = original?.HotlinePhone ?? "";
        numTang.Value = detail?.Floors.Count ?? 1;
        var tariff = detail?.CurrentTariff;
        numNgay.Value = tariff?.InvoiceDay ?? defaults?.DefaultInvoiceDay ?? 5;
        numDien.Value = tariff?.Prices.ElectricityPrice ?? defaults?.DefaultElectricityPrice ?? 0;
        numNuoc.Value = tariff?.Prices.WaterPrice ?? defaults?.DefaultWaterPrice ?? 0;
        numDichVu.Value = tariff?.Prices.ServiceFee ?? 0;
        numInternet.Value = tariff?.Prices.InternetFee ?? 0;
    }

    private async void btnLuu_Click(object? sender, EventArgs e)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = false;
        try
        {
            var p = original;
            var today = DateOnly.FromDateTime(DateTime.Today);
            var place = address.Checked();
            var input = new PropertyInput(txtMaCoSo.Text, txtTenCoSo.Text, place.Street, place.Ward,
                place.Province, p?.Description, txtDienThoai.Text, p?.ManagerUserId, p == null ? today : p.OpenedOn, p?.AccentHex ?? "#2563EB");
            OperationResult result = p == null ? await service.CreateAsync(input,
                new(today, numDien.Value, numNuoc.Value, numDichVu.Value, numInternet.Value, 0, 0, (int)numNgay.Value, [], null),
                (int)numTang.Value) : await service.UpdateAsync(p.Id, input);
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
