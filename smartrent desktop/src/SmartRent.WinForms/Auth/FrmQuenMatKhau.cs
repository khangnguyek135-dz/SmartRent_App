using SmartRent.Core.Interfaces;
namespace SmartRent.WinForms;
public partial class FrmQuenMatKhau : Form
{
    private readonly IAuthService? auth;
    public FrmQuenMatKhau() => InitializeComponent();
    public FrmQuenMatKhau(IAuthService auth) : this() => this.auth = auth;
    private async void btnLayMa_Click(object? sender, EventArgs e)
    {
        if (auth is null) return;
        btnLayMa.Enabled = false;
        lblLoi.Text = "";
        UseWaitCursor = true;
        try
        {
            var r = await auth.RequestPasswordResetAsync(txtEmail.Text);
            if (IsDisposed) return;
            if (!r.Success) lblLoi.Text = r.ErrorSummary;
            // Có mã trả về nghĩa là chưa bật gửi email, nên hiện mã ngay trên màn hình.
            else MessageBox.Show(this, string.IsNullOrEmpty(r.Value) ? r.Message : $"Mã xác nhận của bạn là: {r.Value}", Text);
        }
        catch (Exception ex) { lblLoi.Text = ex.Message; }
        finally { UseWaitCursor = false; btnLayMa.Enabled = true; }
    }
    private async void btnDatLai_Click(object? sender, EventArgs e)
    {
        if (auth is null) return; btnDatLai.Enabled = false;
        try { var r = await auth.ResetPasswordAsync(txtEmail.Text, txtMaXacNhan.Text, txtMatKhauMoi.Text, txtXacNhan.Text); if (r.Success) { MessageBox.Show(this, r.Message ?? "Đặt lại mật khẩu thành công."); DialogResult = DialogResult.OK; } else lblLoi.Text = r.ErrorSummary; }
        catch (Exception ex) { lblLoi.Text = ex.Message; } finally { btnDatLai.Enabled = true; }
    }
    private void btnQuayLai_Click(object? sender, EventArgs e) => DialogResult = DialogResult.Cancel;
}
