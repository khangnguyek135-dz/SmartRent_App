namespace SmartRent.WinForms;

partial class FrmKhachThue
{
    private Label lblHoTen;
    private AntdUI.Input txtHoTen;
    private Label lblDienThoai;
    private AntdUI.Input txtDienThoai;
    private Label lblEmail;
    private AntdUI.Input txtEmail;
    private Label lblGioiTinh;
    private ComboBox cboGioiTinh;
    private Label lblGiayTo;
    private ComboBox cboGiayTo;
    private Label lblSoGiayTo;
    private AntdUI.Input txtSoGiayTo;
    private Label lblDiaChi;
    private AntdUI.Input txtDiaChi;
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
        lblEmail = new Label();
        txtEmail = new AntdUI.Input();
        lblGioiTinh = new Label();
        cboGioiTinh = new ComboBox();
        lblGiayTo = new Label();
        cboGiayTo = new ComboBox();
        lblSoGiayTo = new Label();
        txtSoGiayTo = new AntdUI.Input();
        lblDiaChi = new Label();
        txtDiaChi = new AntdUI.Input();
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
        lblHoTen.Location = new Point(24, 12);
        lblHoTen.Name = "lblHoTen";
        lblHoTen.Size = new Size(322, 23);
        lblHoTen.TabIndex = 0;
        lblHoTen.Text = "Họ và tên";
        lblHoTen.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtHoTen
        // 
        txtHoTen.Location = new Point(20, 34);
        txtHoTen.Name = "txtHoTen";
        txtHoTen.Radius = 5;
        txtHoTen.Size = new Size(327, 44);
        txtHoTen.TabIndex = 1;
        // 
        // lblDienThoai
        // 
        lblDienThoai.Location = new Point(361, 12);
        lblDienThoai.Name = "lblDienThoai";
        lblDienThoai.Size = new Size(322, 23);
        lblDienThoai.TabIndex = 2;
        lblDienThoai.Text = "Số điện thoại";
        lblDienThoai.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtDienThoai
        // 
        txtDienThoai.Location = new Point(357, 34);
        txtDienThoai.Name = "txtDienThoai";
        txtDienThoai.Radius = 5;
        txtDienThoai.Size = new Size(327, 44);
        txtDienThoai.TabIndex = 3;
        // 
        // lblEmail
        // 
        lblEmail.Location = new Point(24, 84);
        lblEmail.Name = "lblEmail";
        lblEmail.Size = new Size(322, 23);
        lblEmail.TabIndex = 4;
        lblEmail.Text = "Email";
        lblEmail.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtEmail
        // 
        txtEmail.Location = new Point(20, 106);
        txtEmail.Name = "txtEmail";
        txtEmail.Radius = 5;
        txtEmail.Size = new Size(327, 44);
        txtEmail.TabIndex = 5;
        // 
        // lblGioiTinh
        // 
        lblGioiTinh.Location = new Point(361, 84);
        lblGioiTinh.Name = "lblGioiTinh";
        lblGioiTinh.Size = new Size(322, 23);
        lblGioiTinh.TabIndex = 6;
        lblGioiTinh.Text = "Giới tính";
        lblGioiTinh.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboGioiTinh
        // 
        cboGioiTinh.DropDownStyle = ComboBoxStyle.DropDownList;
        cboGioiTinh.Location = new Point(362, 114);
        cboGioiTinh.Name = "cboGioiTinh";
        cboGioiTinh.Size = new Size(317, 45);
        cboGioiTinh.TabIndex = 7;
        // 
        // lblGiayTo
        // 
        lblGiayTo.Location = new Point(24, 156);
        lblGiayTo.Name = "lblGiayTo";
        lblGiayTo.Size = new Size(322, 23);
        lblGiayTo.TabIndex = 8;
        lblGiayTo.Text = "Loại giấy tờ";
        lblGiayTo.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboGiayTo
        // 
        cboGiayTo.DropDownStyle = ComboBoxStyle.DropDownList;
        cboGiayTo.Location = new Point(25, 186);
        cboGiayTo.Name = "cboGiayTo";
        cboGiayTo.Size = new Size(317, 45);
        cboGiayTo.TabIndex = 9;
        // 
        // lblSoGiayTo
        // 
        lblSoGiayTo.Location = new Point(361, 156);
        lblSoGiayTo.Name = "lblSoGiayTo";
        lblSoGiayTo.Size = new Size(322, 23);
        lblSoGiayTo.TabIndex = 10;
        lblSoGiayTo.Text = "Số giấy tờ";
        lblSoGiayTo.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtSoGiayTo
        // 
        txtSoGiayTo.Location = new Point(357, 178);
        txtSoGiayTo.Name = "txtSoGiayTo";
        txtSoGiayTo.Radius = 5;
        txtSoGiayTo.Size = new Size(327, 44);
        txtSoGiayTo.TabIndex = 11;
        // 
        // lblDiaChi
        // 
        lblDiaChi.Location = new Point(24, 228);
        lblDiaChi.Name = "lblDiaChi";
        lblDiaChi.Size = new Size(322, 23);
        lblDiaChi.TabIndex = 12;
        lblDiaChi.Text = "Địa chỉ thường trú";
        lblDiaChi.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtDiaChi
        // 
        txtDiaChi.Location = new Point(20, 250);
        txtDiaChi.Name = "txtDiaChi";
        txtDiaChi.Radius = 5;
        txtDiaChi.Size = new Size(327, 44);
        txtDiaChi.TabIndex = 13;
        // 
        // lblNgheNghiep
        // 
        lblNgheNghiep.Location = new Point(361, 228);
        lblNgheNghiep.Name = "lblNgheNghiep";
        lblNgheNghiep.Size = new Size(322, 23);
        lblNgheNghiep.TabIndex = 14;
        lblNgheNghiep.Text = "Nghề nghiệp";
        lblNgheNghiep.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtNgheNghiep
        // 
        txtNgheNghiep.Location = new Point(357, 250);
        txtNgheNghiep.Name = "txtNgheNghiep";
        txtNgheNghiep.Radius = 5;
        txtNgheNghiep.Size = new Size(327, 44);
        txtNgheNghiep.TabIndex = 15;
        // 
        // lblLienHe
        // 
        lblLienHe.Location = new Point(24, 300);
        lblLienHe.Name = "lblLienHe";
        lblLienHe.Size = new Size(322, 23);
        lblLienHe.TabIndex = 16;
        lblLienHe.Text = "Người liên hệ khẩn cấp";
        lblLienHe.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtLienHe
        // 
        txtLienHe.Location = new Point(20, 322);
        txtLienHe.Name = "txtLienHe";
        txtLienHe.Radius = 5;
        txtLienHe.Size = new Size(327, 44);
        txtLienHe.TabIndex = 17;
        // 
        // lblSDTLienHe
        // 
        lblSDTLienHe.Location = new Point(361, 300);
        lblSDTLienHe.Name = "lblSDTLienHe";
        lblSDTLienHe.Size = new Size(322, 23);
        lblSDTLienHe.TabIndex = 18;
        lblSDTLienHe.Text = "Điện thoại liên hệ";
        lblSDTLienHe.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtSDTLienHe
        // 
        txtSDTLienHe.Location = new Point(357, 322);
        txtSDTLienHe.Name = "txtSDTLienHe";
        txtSDTLienHe.Radius = 5;
        txtSDTLienHe.Size = new Size(327, 44);
        txtSDTLienHe.TabIndex = 19;
        // 
        // btnHuy
        // 
        btnHuy.Location = new Point(456, 395);
        btnHuy.Name = "btnHuy";
        btnHuy.Radius = 5;
        btnHuy.Size = new Size(110, 44);
        btnHuy.TabIndex = 20;
        btnHuy.Text = "Hủy";
        btnHuy.Click += btnHuy_Click;
        // 
        // btnLuu
        // 
        btnLuu.IconSvg = "SaveOutlined";
        btnLuu.Location = new Point(569, 395);
        btnLuu.Name = "btnLuu";
        btnLuu.Radius = 5;
        btnLuu.Size = new Size(117, 44);
        btnLuu.TabIndex = 21;
        btnLuu.Text = "Lưu";
        btnLuu.Type = AntdUI.TTypeMini.Primary;
        btnLuu.Click += btnLuu_Click;
        // 
        // FrmKhachThue
        // 
        AutoScaleDimensions = new SizeF(192F, 192F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(706, 460);
        Controls.Add(lblHoTen);
        Controls.Add(txtHoTen);
        Controls.Add(lblDienThoai);
        Controls.Add(txtDienThoai);
        Controls.Add(lblEmail);
        Controls.Add(txtEmail);
        Controls.Add(lblGioiTinh);
        Controls.Add(cboGioiTinh);
        Controls.Add(lblGiayTo);
        Controls.Add(cboGiayTo);
        Controls.Add(lblSoGiayTo);
        Controls.Add(txtSoGiayTo);
        Controls.Add(lblDiaChi);
        Controls.Add(txtDiaChi);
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
        Name = "FrmKhachThue";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Khách thuê";
        ResumeLayout(false);
    }
}

