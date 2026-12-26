namespace SmartRent.WinForms;

public partial class FrmKhachThue : Form
{
    private readonly ITenantService service = null!;
    private readonly Tenant? original;
    private readonly AddressPicker address = null!;
    public FrmKhachThue()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    internal FrmKhachThue(ITenantService tenants, AddressDirectory directory, Tenant? tenant) : this()
    {
        service = tenants;
        original = tenant;
        Text = tenant == null ? "Thêm khách thuê" : "Sửa hồ sơ khách thuê";
        txtHoTen.Text = tenant?.FullName ?? "";
        txtDienThoai.Text = tenant?.Phone ?? "";
        txtEmail.Text = tenant?.Email ?? "";
        cboGioiTinh.Options(tenant?.Gender ?? Gender.Unspecified, Labels.Of);
        cboGiayTo.Options(tenant?.IdType ?? IdDocumentType.None, Labels.Of);
        txtSoGiayTo.Text = tenant?.IdNumber ?? "";
        // Để trống ngày sinh thì lịch mở sẵn ở năm 2000 cho đỡ phải lùi nhiều năm.
        dtpNgaySinh.Value = new DateTime(2000, 1, 1);
        dtpNgaySinh.Optional = tenant?.DateOfBirth?.ToDateTime(TimeOnly.MinValue);
        dtpNgayCap.Optional = tenant?.IdIssuedOn?.ToDateTime(TimeOnly.MinValue);
        dtpNgaySinh.MaxDate = dtpNgayCap.MaxDate = DateTime.Today;
        txtNoiCap.Text = tenant?.IdIssuedPlace ?? "";
        address = new AddressPicker(directory, txtDiaChi, txtPhuong, txtTinh);
        address.Set(tenant?.PermanentAddress);
        txtNgheNghiep.Text = tenant?.Occupation ?? "";
        txtLienHe.Text = tenant?.EmergencyContactName ?? "";
        txtSDTLienHe.Text = tenant?.EmergencyContactPhone ?? "";
    }

    private async void btnLuu_Click(object? sender, EventArgs e)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = false;
        try
        {
            var t = original;
            var input = new TenantInput(txtHoTen.Text, txtDienThoai.Text, txtEmail.Text, Day(dtpNgaySinh),
                (Gender)cboGioiTinh.Key(), (IdDocumentType)cboGiayTo.Key(), txtSoGiayTo.Text, Day(dtpNgayCap),
                txtNoiCap.Text, address.Checked().ToString(), t?.ContactAddress, txtNgheNghiep.Text, txtLienHe.Text,
                txtSDTLienHe.Text, t?.IdFrontImage, t?.IdBackImage, t?.Vehicles ?? [], t?.Note);
            OperationResult result = t == null ? await service.CreateAsync(input) : await service.UpdateAsync(t.Id, input);
            if (result.Success) DialogResult = DialogResult.OK;
            else MessageBox.Show(this, result.ErrorSummary, Text);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
        finally { btnLuu.Enabled = true; }
    }

    private static DateOnly? Day(DateBox box) => box.Optional is { } day ? DateOnly.FromDateTime(day) : null;

    private void btnHuy_Click(object? sender, EventArgs e)
    {
        DialogResult = DialogResult.Cancel;
    }
}
