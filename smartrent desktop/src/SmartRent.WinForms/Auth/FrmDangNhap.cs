namespace SmartRent.WinForms;

public partial class FrmDangNhap : Form
{
    private readonly IAuthService auth = null!;
    public FrmDangNhap()
    {
        InitializeComponent();
    }
    public FrmDangNhap(IAuthService auth) : this()
    {
        this.auth = auth;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        var accounts = auth.GetDemoAccounts();
        cboTaiKhoan.SelectedIndexChanged += (_, _) =>
        {
            if (cboTaiKhoan.SelectedIndex < 0) return;
            var account = accounts[cboTaiKhoan.SelectedIndex];
            txtEmail.Text = account.Email;
            // Tài khoản đã đổi mật khẩu thì phải tự nhập.
            txtMatKhau.Text = account.UsesDefaultPassword ? DemoSeeder.DemoPassword : "";
        };
        foreach (var a in accounts) cboTaiKhoan.Items.Add($"{a.FullName}  ·  {a.Title}");
        if (accounts.Count > 0) cboTaiKhoan.SelectedIndex = 0;
        KeyPreview = true;
        KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter && !cboTaiKhoan.DroppedDown && ActiveControl != btnDangKy && ActiveControl != btnQuenMatKhau)
            {
                e.SuppressKeyPress = true;
                btnDangNhap_Click(this, e);
            }
        };
    }

    private async void btnDangNhap_Click(object? sender, EventArgs e)
    {
        if (!btnDangNhap.Enabled) return;
        btnDangNhap.Enabled = false;
        try
        {
            var result = await auth.LoginAsync(txtEmail.Text.Trim(), txtMatKhau.Text);
            if (IsDisposed) return;
            if (result.Success) DialogResult = DialogResult.OK;
            else lblLoi.Text = result.ErrorSummary;
        }
        catch (Exception ex) { lblLoi.Text = ex.Message; }
        finally { if (!IsDisposed) btnDangNhap.Enabled = true; }
    }

    private void btnDangKy_Click(object? sender, EventArgs e)
    {
        using var form = new FrmDangKy(auth);
        form.ShowDialog(this);
    }

    private void btnQuenMatKhau_Click(object? sender, EventArgs e)
    {
        using var form = new FrmQuenMatKhau(auth);
        form.ShowDialog(this);
    }
}
