using SmartRent.Core.Interfaces;
using SmartRent.Core.Enums;
namespace SmartRent.WinForms;
public partial class FrmDangKy : Form
{
    private readonly IAuthService? auth;
    public FrmDangKy() => InitializeComponent();
    public FrmDangKy(IAuthService auth) : this() => this.auth = auth;
    private async void btnDangKy_Click(object? sender, EventArgs e)
    {
        if (auth is null) return; btnDangKy.Enabled = false;
        try { var role = cboVaiTro.SelectedIndex switch { 0 => UserRole.Admin, 1 => UserRole.Manager, 2 => UserRole.Accountant, _ => UserRole.Staff }; var title = cboVaiTro.SelectedIndex == 3 ? "Nhân viên bảo trì" : string.Empty; var r = await auth.RegisterAsync(txtHoTen.Text, txtEmail.Text, txtSoDienThoai.Text, role, title, txtMatKhau.Text, txtXacNhan.Text); if (r.Success) { MessageBox.Show(this, r.Message ?? "Đăng ký thành công."); DialogResult = DialogResult.OK; } else lblLoi.Text = r.ErrorSummary; }
        catch (Exception ex) { lblLoi.Text = ex.Message; } finally { btnDangKy.Enabled = true; }
    }
    private void btnQuayLai_Click(object? sender, EventArgs e) => DialogResult = DialogResult.Cancel;
}
