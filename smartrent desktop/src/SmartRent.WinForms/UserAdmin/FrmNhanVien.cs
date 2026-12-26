namespace SmartRent.WinForms;

public partial class FrmNhanVien : Form
{
    private readonly IUserAdminService service = null!;
    private readonly UserRow? original;
    public FrmNhanVien()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    internal FrmNhanVien(IUserAdminService users, ILookupService lookup, UserRow? user) : this()
    {
        service = users;
        original = user;
        Text = user == null ? "Mời nhân viên • Mô phỏng" : "Sửa nhân viên";
        txtHoTen.Text = user?.FullName ?? "";
        txtEmail.Text = user?.Email ?? "";
        txtDienThoai.Text = user?.Phone ?? "";
        txtChucVu.Text = user?.Title ?? "";
        cboVaiTro.Options(user?.Role ?? UserRole.Staff, r => StatusMapper.Map(r).Label);
        foreach (var p in lookup.GetProperties(true)) clbCoSo.Items.Add(p, user?.AllowedPropertyIds.Contains(p.Id) == true);
        cboVaiTro.SelectedIndexChanged += (_, _) => UpdateScope();
        UpdateScope();
        btnDuyet.Visible = user?.Status == UserStatus.Invited;
        void UpdateScope() => clbCoSo.Enabled = (UserRole)cboVaiTro.Key() is not (UserRole.Owner or UserRole.Admin);
    }

    private async void btnLuu_Click(object? sender, EventArgs e) => await SaveAsync(false);

    // Lưu vai trò và cơ sở đang chọn trên form trước, rồi mới mở quyền đăng nhập.
    private async void btnDuyet_Click(object? sender, EventArgs e) => await SaveAsync(true);

    private async Task SaveAsync(bool approve)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = btnDuyet.Enabled = false;
        try
        {
            var input = new UserInput(txtHoTen.Text, txtEmail.Text, txtDienThoai.Text, txtChucVu.Text,
                (UserRole)cboVaiTro.Key(), clbCoSo.CheckedItems.Cast<LookupItem>().Select(p => p.Id).ToList());
            OperationResult result = original == null ? await service.InviteAsync(input) : await service.UpdateAsync(original.Id, input);
            if (result.Success && approve)
                result = await service.SetStatusAsync(original!.Id, UserStatus.Active, "Duyệt tài khoản đăng ký");
            if (result.Success) DialogResult = DialogResult.OK;
            else MessageBox.Show(this, result.ErrorSummary, Text);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
        finally { btnLuu.Enabled = btnDuyet.Enabled = true; }
    }

    private void btnHuy_Click(object? sender, EventArgs e)
    {
        DialogResult = DialogResult.Cancel;
    }
}
