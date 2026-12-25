namespace SmartRent.WinForms;

partial class FrmDangNhap
{
    private Label lblBrand;
    private Label lblTitle;
    private Label lblAccount;
    private ComboBox cboTaiKhoan;
    private Label lblEmail;
    private AntdUI.Input txtEmail;
    private Label lblPass;
    private AntdUI.Input txtMatKhau;
    private Label lblLoi;
    private AntdUI.Button btnDangNhap;
    private Label lblDemo;
    private AntdUI.Button btnDangKy;
    private AntdUI.Button btnQuenMatKhau;

    private void InitializeComponent()
    {
        lblBrand = new Label();
        lblTitle = new Label();
        lblAccount = new Label();
        cboTaiKhoan = new ComboBox();
        lblEmail = new Label();
        txtEmail = new AntdUI.Input();
        lblPass = new Label();
        txtMatKhau = new AntdUI.Input();
        lblLoi = new Label();
        btnDangNhap = new AntdUI.Button();
        lblDemo = new Label();
        btnDangKy = new AntdUI.Button();
        btnQuenMatKhau = new AntdUI.Button();
        SuspendLayout();
        // 
        // lblBrand
        // 
        lblBrand.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
        lblBrand.ForeColor = Color.RoyalBlue;
        lblBrand.Location = new Point(30, 20);
        lblBrand.Name = "lblBrand";
        lblBrand.Size = new Size(380, 50);
        lblBrand.TabIndex = 0;
        lblBrand.Text = "SmartRent";
        lblBrand.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // lblTitle
        // 
        lblTitle.Location = new Point(32, 68);
        lblTitle.Name = "lblTitle";
        lblTitle.Size = new Size(380, 26);
        lblTitle.TabIndex = 1;
        lblTitle.Text = "Hệ thống quản lý cho thuê phòng";
        lblTitle.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // lblAccount
        // 
        lblAccount.Location = new Point(32, 118);
        lblAccount.Name = "lblAccount";
        lblAccount.Size = new Size(380, 24);
        lblAccount.TabIndex = 2;
        lblAccount.Text = "Tài khoản";
        lblAccount.TextAlign = ContentAlignment.MiddleLeft;
        lblAccount.Click += lblAccount_Click;
        // 
        // cboTaiKhoan
        // 
        cboTaiKhoan.DropDownStyle = ComboBoxStyle.DropDownList;
        cboTaiKhoan.Location = new Point(34, 145);
        cboTaiKhoan.Name = "cboTaiKhoan";
        cboTaiKhoan.Size = new Size(374, 31);
        cboTaiKhoan.TabIndex = 3;
        // 
        // lblEmail
        // 
        lblEmail.Location = new Point(32, 190);
        lblEmail.Name = "lblEmail";
        lblEmail.Size = new Size(380, 22);
        lblEmail.TabIndex = 4;
        lblEmail.Text = "Email";
        lblEmail.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtEmail
        // 
        txtEmail.Location = new Point(29, 212);
        txtEmail.Name = "txtEmail";
        txtEmail.Radius = 5;
        txtEmail.Size = new Size(384, 44);
        txtEmail.TabIndex = 5;
        // 
        // lblPass
        // 
        lblPass.Location = new Point(32, 265);
        lblPass.Name = "lblPass";
        lblPass.Size = new Size(380, 22);
        lblPass.TabIndex = 6;
        lblPass.Text = "Mật khẩu";
        lblPass.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtMatKhau
        // 
        txtMatKhau.Location = new Point(29, 287);
        txtMatKhau.Name = "txtMatKhau";
        txtMatKhau.PasswordChar = '●';
        txtMatKhau.Radius = 5;
        txtMatKhau.Size = new Size(384, 44);
        txtMatKhau.TabIndex = 7;
        // 
        // lblLoi
        // 
        lblLoi.ForeColor = Color.Firebrick;
        lblLoi.Location = new Point(32, 332);
        lblLoi.Name = "lblLoi";
        lblLoi.Size = new Size(380, 32);
        lblLoi.TabIndex = 8;
        lblLoi.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // btnDangNhap
        // 
        btnDangNhap.Location = new Point(29, 366);
        btnDangNhap.Name = "btnDangNhap";
        btnDangNhap.Radius = 5;
        btnDangNhap.Size = new Size(384, 48);
        btnDangNhap.TabIndex = 9;
        btnDangNhap.Text = "Đăng nhập";
        btnDangNhap.Type = AntdUI.TTypeMini.Primary;
        btnDangNhap.Click += btnDangNhap_Click;
        // 
        // lblDemo
        // 
        lblDemo.ForeColor = Color.SlateGray;
        lblDemo.Location = new Point(32, 462);
        lblDemo.Name = "lblDemo";
        lblDemo.Size = new Size(380, 34);
        lblDemo.TabIndex = 10;
        lblDemo.Text = "Tài khoản  •  Dữ liệu lưu trên SQL Server";
        lblDemo.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // btnDangKy
        // 
        btnDangKy.Location = new Point(29, 422);
        btnDangKy.Name = "btnDangKy";
        btnDangKy.Radius = 5;
        btnDangKy.Size = new Size(180, 34);
        btnDangKy.TabIndex = 11;
        btnDangKy.Text = "Đăng ký";
        btnDangKy.Click += btnDangKy_Click;
        // 
        // btnQuenMatKhau
        // 
        btnQuenMatKhau.Location = new Point(233, 422);
        btnQuenMatKhau.Name = "btnQuenMatKhau";
        btnQuenMatKhau.Radius = 5;
        btnQuenMatKhau.Size = new Size(180, 34);
        btnQuenMatKhau.TabIndex = 12;
        btnQuenMatKhau.Text = "Quên mật khẩu";
        btnQuenMatKhau.Click += btnQuenMatKhau_Click;
        // 
        // FrmDangNhap
        // 
        AutoScaleDimensions = new SizeF(120F, 120F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(442, 520);
        Controls.Add(lblBrand);
        Controls.Add(lblTitle);
        Controls.Add(lblAccount);
        Controls.Add(cboTaiKhoan);
        Controls.Add(lblEmail);
        Controls.Add(txtEmail);
        Controls.Add(lblPass);
        Controls.Add(txtMatKhau);
        Controls.Add(lblLoi);
        Controls.Add(btnDangNhap);
        Controls.Add(lblDemo);
        Controls.Add(btnDangKy);
        Controls.Add(btnQuenMatKhau);
        Font = new Font("Segoe UI", 10F);
        ForeColor = Color.FromArgb(30, 50, 78);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Name = "FrmDangNhap";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "SmartRent  •  Đăng nhập";
        ResumeLayout(false);
    }
}

