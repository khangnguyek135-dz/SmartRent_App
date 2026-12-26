namespace SmartRent.WinForms;

partial class FrmKhachThue
{
    private Label lblHoTen;
    private AntdUI.Input txtHoTen;
    private Label lblDienThoai;
    private AntdUI.Input txtDienThoai;
    private Label lblNgaySinh;
    private DateBox dtpNgaySinh;
    private Label lblGioiTinh;
    private SelectBox cboGioiTinh;
    private Label lblGiayTo;
    private SelectBox cboGiayTo;
    private Label lblSoGiayTo;
    private AntdUI.Input txtSoGiayTo;
    private Label lblNgayCap;
    private DateBox dtpNgayCap;
    private Label lblNoiCap;
    private AntdUI.Input txtNoiCap;
    private Label lblTinh;
    private SearchBox txtTinh;
    private Label lblPhuong;
    private SearchBox txtPhuong;
    private Label lblDiaChi;
    private AntdUI.Input txtDiaChi;
    private Label lblEmail;
    private AntdUI.Input txtEmail;
    private Label lblNgheNghiep;
    private AntdUI.Input txtNgheNghiep;
    private Label lblLienHe;
    private AntdUI.Input txtLienHe;
    private Label lblSDTLienHe;
    private AntdUI.Input txtSDTLienHe;
    private AntdUI.Button btnHuy;
    private AntdUI.Button btnLuu;

    private void InitializeComponent()
    {
        lblHoTen = new Label();
        txtHoTen = new AntdUI.Input();
        lblDienThoai = new Label();
        txtDienThoai = new AntdUI.Input();
        lblNgaySinh = new Label();
        dtpNgaySinh = new DateBox();
        lblGioiTinh = new Label();
        cboGioiTinh = new SelectBox();
        lblGiayTo = new Label();
        cboGiayTo = new SelectBox();
        lblSoGiayTo = new Label();
        txtSoGiayTo = new AntdUI.Input();
        lblNgayCap = new Label();
        dtpNgayCap = new DateBox();
        lblNoiCap = new Label();
        txtNoiCap = new AntdUI.Input();
        lblTinh = new Label();
        txtTinh = new SearchBox();
        lblPhuong = new Label();
        txtPhuong = new SearchBox();
        lblDiaChi = new Label();
        txtDiaChi = new AntdUI.Input();
        lblEmail = new Label();
        txtEmail = new AntdUI.Input();
        lblNgheNghiep = new Label();
        txtNgheNghiep = new AntdUI.Input();
        lblLienHe = new Label();
        txtLienHe = new AntdUI.Input();
        lblSDTLienHe = new Label();
        txtSDTLienHe = new AntdUI.Input();
        btnHuy = new AntdUI.Button();
        btnLuu = new AntdUI.Button();
        SuspendLayout();
        // 
        // lblHoTen
        // 
        lblHoTen.Location = new Point(21, 12);
        lblHoTen.Name = "lblHoTen";
        lblHoTen.Size = new Size(323, 23);
        lblHoTen.TabIndex = 0;
        lblHoTen.Text = "Họ và tên";
        lblHoTen.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtHoTen
        // 
        txtHoTen.Location = new Point(20, 34);
        txtHoTen.Name = "txtHoTen";
        txtHoTen.Radius = 5;
        txtHoTen.Size = new Size(328, 44);
        txtHoTen.TabIndex = 1;
        // 
        // lblDienThoai
        // 
        lblDienThoai.Location = new Point(365, 12);
        lblDienThoai.Name = "lblDienThoai";
        lblDienThoai.Size = new Size(323, 23);
        lblDienThoai.TabIndex = 2;
        lblDienThoai.Text = "Số điện thoại";
        lblDienThoai.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtDienThoai
        // 
        txtDienThoai.Location = new Point(364, 34);
        txtDienThoai.Name = "txtDienThoai";
        txtDienThoai.Radius = 5;
        txtDienThoai.Size = new Size(328, 44);
        txtDienThoai.TabIndex = 3;
        // 
        // lblNgaySinh
        // 
        lblNgaySinh.Location = new Point(21, 84);
        lblNgaySinh.Name = "lblNgaySinh";
        lblNgaySinh.Size = new Size(323, 23);
        lblNgaySinh.TabIndex = 4;
        lblNgaySinh.Text = "Ngày sinh";
        lblNgaySinh.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // dtpNgaySinh
        // 
        dtpNgaySinh.AllowEmpty = true;
        dtpNgaySinh.Location = new Point(24, 110);
        dtpNgaySinh.Name = "dtpNgaySinh";
        dtpNgaySinh.Size = new Size(320, 36);
        dtpNgaySinh.TabIndex = 5;
        // 
        // lblGioiTinh
        // 
        lblGioiTinh.Location = new Point(365, 84);
        lblGioiTinh.Name = "lblGioiTinh";
        lblGioiTinh.Size = new Size(323, 23);
        lblGioiTinh.TabIndex = 6;
        lblGioiTinh.Text = "Giới tính";
        lblGioiTinh.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboGioiTinh
        // 
        cboGioiTinh.Location = new Point(368, 110);
        cboGioiTinh.Name = "cboGioiTinh";
        cboGioiTinh.Size = new Size(320, 36);
        cboGioiTinh.TabIndex = 7;
        // 
        // lblGiayTo
        // 
        lblGiayTo.Location = new Point(21, 156);
        lblGiayTo.Name = "lblGiayTo";
        lblGiayTo.Size = new Size(323, 23);
        lblGiayTo.TabIndex = 8;
        lblGiayTo.Text = "Loại giấy tờ";
        lblGiayTo.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboGiayTo
        // 
        cboGiayTo.Location = new Point(24, 182);
        cboGiayTo.Name = "cboGiayTo";
        cboGiayTo.Size = new Size(320, 36);
        cboGiayTo.TabIndex = 9;
        // 
        // lblSoGiayTo
        // 
        lblSoGiayTo.Location = new Point(365, 156);
        lblSoGiayTo.Name = "lblSoGiayTo";
        lblSoGiayTo.Size = new Size(323, 23);
        lblSoGiayTo.TabIndex = 10;
        lblSoGiayTo.Text = "Số giấy tờ";
        lblSoGiayTo.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtSoGiayTo
        // 
        txtSoGiayTo.Location = new Point(364, 178);
        txtSoGiayTo.Name = "txtSoGiayTo";
        txtSoGiayTo.Radius = 5;
        txtSoGiayTo.Size = new Size(328, 44);
        txtSoGiayTo.TabIndex = 11;
        // 
        // lblNgayCap
        // 
        lblNgayCap.Location = new Point(21, 228);
        lblNgayCap.Name = "lblNgayCap";
        lblNgayCap.Size = new Size(323, 23);
        lblNgayCap.TabIndex = 12;
        lblNgayCap.Text = "Ngày cấp";
        lblNgayCap.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // dtpNgayCap
        // 
        dtpNgayCap.AllowEmpty = true;
        dtpNgayCap.Location = new Point(24, 254);
        dtpNgayCap.Name = "dtpNgayCap";
        dtpNgayCap.Size = new Size(320, 36);
        dtpNgayCap.TabIndex = 13;
        // 
        // lblNoiCap
        // 
        lblNoiCap.Location = new Point(365, 228);
        lblNoiCap.Name = "lblNoiCap";
        lblNoiCap.Size = new Size(323, 23);
        lblNoiCap.TabIndex = 14;
        lblNoiCap.Text = "Nơi cấp";
        lblNoiCap.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtNoiCap
        // 
        txtNoiCap.Location = new Point(364, 250);
        txtNoiCap.Name = "txtNoiCap";
        txtNoiCap.Radius = 5;
        txtNoiCap.Size = new Size(328, 44);
        txtNoiCap.TabIndex = 15;
        // 
        // lblTinh
        // 
        lblTinh.Location = new Point(21, 300);
        lblTinh.Name = "lblTinh";
        lblTinh.Size = new Size(323, 23);
        lblTinh.TabIndex = 16;
        lblTinh.Text = "Tỉnh / thành phố (thường trú)";
        lblTinh.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtTinh
        // 
        txtTinh.Location = new Point(24, 326);
        txtTinh.Name = "txtTinh";
        txtTinh.Size = new Size(320, 36);
        txtTinh.TabIndex = 17;
        // 
        // lblPhuong
        // 
        lblPhuong.Location = new Point(365, 300);
        lblPhuong.Name = "lblPhuong";
        lblPhuong.Size = new Size(323, 23);
        lblPhuong.TabIndex = 18;
        lblPhuong.Text = "Phường / xã (thường trú)";
        lblPhuong.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtPhuong
        // 
        txtPhuong.Location = new Point(368, 326);
        txtPhuong.Name = "txtPhuong";
        txtPhuong.Size = new Size(320, 36);
        txtPhuong.TabIndex = 19;
        // 
        // lblDiaChi
        // 
        lblDiaChi.Location = new Point(21, 372);
        lblDiaChi.Name = "lblDiaChi";
        lblDiaChi.Size = new Size(323, 23);
        lblDiaChi.TabIndex = 20;
        lblDiaChi.Text = "Số nhà, tên đường (thường trú)";
        lblDiaChi.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtDiaChi
        // 
        txtDiaChi.Location = new Point(20, 394);
        txtDiaChi.Name = "txtDiaChi";
        txtDiaChi.Radius = 5;
        txtDiaChi.Size = new Size(328, 44);
        txtDiaChi.TabIndex = 21;
        // 
        // lblEmail
        // 
        lblEmail.Location = new Point(365, 372);
        lblEmail.Name = "lblEmail";
        lblEmail.Size = new Size(323, 23);
        lblEmail.TabIndex = 22;
        lblEmail.Text = "Email";
        lblEmail.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtEmail
        // 
        txtEmail.Location = new Point(364, 394);
        txtEmail.Name = "txtEmail";
        txtEmail.Radius = 5;
        txtEmail.Size = new Size(328, 44);
        txtEmail.TabIndex = 23;
        // 
        // lblNgheNghiep
        // 
        lblNgheNghiep.Location = new Point(21, 444);
        lblNgheNghiep.Name = "lblNgheNghiep";
        lblNgheNghiep.Size = new Size(323, 23);
        lblNgheNghiep.TabIndex = 24;
        lblNgheNghiep.Text = "Nghề nghiệp";
        lblNgheNghiep.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtNgheNghiep
        // 
        txtNgheNghiep.Location = new Point(20, 466);
        txtNgheNghiep.Name = "txtNgheNghiep";
        txtNgheNghiep.Radius = 5;
        txtNgheNghiep.Size = new Size(328, 44);
        txtNgheNghiep.TabIndex = 25;
        // 
        // lblLienHe
        // 
        lblLienHe.Location = new Point(365, 444);
        lblLienHe.Name = "lblLienHe";
        lblLienHe.Size = new Size(323, 23);
        lblLienHe.TabIndex = 26;
        lblLienHe.Text = "Người liên hệ khẩn cấp";
        lblLienHe.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtLienHe
        // 
        txtLienHe.Location = new Point(364, 466);
        txtLienHe.Name = "txtLienHe";
        txtLienHe.Radius = 5;
        txtLienHe.Size = new Size(328, 44);
        txtLienHe.TabIndex = 27;
        // 
        // lblSDTLienHe
        // 
        lblSDTLienHe.Location = new Point(21, 516);
        lblSDTLienHe.Name = "lblSDTLienHe";
        lblSDTLienHe.Size = new Size(323, 23);
        lblSDTLienHe.TabIndex = 28;
        lblSDTLienHe.Text = "Điện thoại liên hệ";
        lblSDTLienHe.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtSDTLienHe
        // 
        txtSDTLienHe.Location = new Point(20, 538);
        txtSDTLienHe.Name = "txtSDTLienHe";
        txtSDTLienHe.Radius = 5;
        txtSDTLienHe.Size = new Size(328, 44);
        txtSDTLienHe.TabIndex = 29;
        // 
        // btnHuy
        // 
        btnHuy.Location = new Point(465, 599);
        btnHuy.Name = "btnHuy";
        btnHuy.Radius = 5;
        btnHuy.Size = new Size(110, 44);
        btnHuy.TabIndex = 30;
        btnHuy.Text = "Hủy";
        btnHuy.Click += btnHuy_Click;
        // 
        // btnLuu
        // 
        btnLuu.IconSvg = "SaveOutlined";
        btnLuu.Location = new Point(575, 599);
        btnLuu.Name = "btnLuu";
        btnLuu.Radius = 5;
        btnLuu.Size = new Size(117, 44);
        btnLuu.TabIndex = 31;
        btnLuu.Text = "Lưu";
        btnLuu.Type = AntdUI.TTypeMini.Primary;
        btnLuu.Click += btnLuu_Click;
        // 
        // FrmKhachThue
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(712, 664);
        Controls.Add(lblHoTen);
        Controls.Add(txtHoTen);
        Controls.Add(lblDienThoai);
        Controls.Add(txtDienThoai);
        Controls.Add(lblNgaySinh);
        Controls.Add(dtpNgaySinh);
        Controls.Add(lblGioiTinh);
        Controls.Add(cboGioiTinh);
        Controls.Add(lblGiayTo);
        Controls.Add(cboGiayTo);
        Controls.Add(lblSoGiayTo);
        Controls.Add(txtSoGiayTo);
        Controls.Add(lblNgayCap);
        Controls.Add(dtpNgayCap);
        Controls.Add(lblNoiCap);
        Controls.Add(txtNoiCap);
        Controls.Add(lblTinh);
        Controls.Add(txtTinh);
        Controls.Add(lblPhuong);
        Controls.Add(txtPhuong);
        Controls.Add(lblDiaChi);
        Controls.Add(txtDiaChi);
        Controls.Add(lblEmail);
        Controls.Add(txtEmail);
        Controls.Add(lblNgheNghiep);
        Controls.Add(txtNgheNghiep);
        Controls.Add(lblLienHe);
        Controls.Add(txtLienHe);
        Controls.Add(lblSDTLienHe);
        Controls.Add(txtSDTLienHe);
        Controls.Add(btnHuy);
        Controls.Add(btnLuu);
        Font = new Font("Segoe UI", 10F);
        ForeColor = Color.FromArgb(30, 50, 78);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "FrmKhachThue";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Khách thuê";
        ResumeLayout(false);
    }
}
