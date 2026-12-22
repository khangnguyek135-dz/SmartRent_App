namespace SmartRent.WinForms;

partial class FrmCoSo
{
    private Label lblMaCoSo;
    private AntdUI.Input txtMaCoSo;
    private Label lblTenCoSo;
    private AntdUI.Input txtTenCoSo;
    private Label lblDiaChi;
    private AntdUI.Input txtDiaChi;
    private Label lblPhuong;
    private AntdUI.Input txtPhuong;
    private Label lblTinh;
    private AntdUI.Input txtTinh;
    private Label lblDienThoai;
    private AntdUI.Input txtDienThoai;
    private Label lblTang;
    private NumericUpDown numTang;
    private Label lblNgay;
    private NumericUpDown numNgay;
    private Label lblDien;
    private NumericUpDown numDien;
    private Label lblNuoc;
    private NumericUpDown numNuoc;
    private Label lblDichVu;
    private NumericUpDown numDichVu;
    private Label lblInternet;
    private NumericUpDown numInternet;
    private AntdUI.Button btnHuy;
    private AntdUI.Button btnLuu;

    private void InitializeComponent()
    {
        lblMaCoSo = new Label();
        txtMaCoSo = new AntdUI.Input();
        lblTenCoSo = new Label();
        txtTenCoSo = new AntdUI.Input();
        lblDiaChi = new Label();
        txtDiaChi = new AntdUI.Input();
        lblPhuong = new Label();
        txtPhuong = new AntdUI.Input();
        lblTinh = new Label();
        txtTinh = new AntdUI.Input();
        lblDienThoai = new Label();
        txtDienThoai = new AntdUI.Input();
        lblTang = new Label();
        numTang = new NumericUpDown();
        lblNgay = new Label();
        numNgay = new NumericUpDown();
        lblDien = new Label();
        numDien = new NumericUpDown();
        lblNuoc = new Label();
        numNuoc = new NumericUpDown();
        lblDichVu = new Label();
        numDichVu = new NumericUpDown();
        lblInternet = new Label();
        numInternet = new NumericUpDown();
        btnHuy = new AntdUI.Button();
        btnLuu = new AntdUI.Button();
        ((System.ComponentModel.ISupportInitialize)numTang).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numNgay).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numDien).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numNuoc).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numDichVu).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numInternet).BeginInit();
        SuspendLayout();
        // 
        // lblMaCoSo
        // 
        lblMaCoSo.Location = new Point(38, 31);
        lblMaCoSo.Name = "lblMaCoSo";
        lblMaCoSo.Size = new Size(322, 50);
        lblMaCoSo.TabIndex = 0;
        lblMaCoSo.Text = "Mã cơ sở";
        lblMaCoSo.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtMaCoSo
        // 
        txtMaCoSo.Location = new Point(32, 84);
        txtMaCoSo.Name = "txtMaCoSo";
        txtMaCoSo.Radius = 5;
        txtMaCoSo.Size = new Size(345, 71);
        txtMaCoSo.TabIndex = 1;
        // 
        // lblTenCoSo
        // 
        lblTenCoSo.Location = new Point(499, 31);
        lblTenCoSo.Name = "lblTenCoSo";
        lblTenCoSo.Size = new Size(322, 50);
        lblTenCoSo.TabIndex = 2;
        lblTenCoSo.Text = "Tên cơ sở";
        lblTenCoSo.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtTenCoSo
        // 
        txtTenCoSo.Location = new Point(494, 84);
        txtTenCoSo.Name = "txtTenCoSo";
        txtTenCoSo.Radius = 5;
        txtTenCoSo.Size = new Size(338, 71);
        txtTenCoSo.TabIndex = 3;
        // 
        // lblDiaChi
        // 
        lblDiaChi.Location = new Point(38, 169);
        lblDiaChi.Name = "lblDiaChi";
        lblDiaChi.Size = new Size(322, 39);
        lblDiaChi.TabIndex = 4;
        lblDiaChi.Text = "Số nhà, đường";
        lblDiaChi.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtDiaChi
        // 
        txtDiaChi.Location = new Point(38, 222);
        txtDiaChi.Name = "txtDiaChi";
        txtDiaChi.Radius = 5;
        txtDiaChi.Size = new Size(339, 72);
        txtDiaChi.TabIndex = 5;
        // 
        // lblPhuong
        // 
        lblPhuong.Location = new Point(499, 169);
        lblPhuong.Name = "lblPhuong";
        lblPhuong.Size = new Size(322, 39);
        lblPhuong.TabIndex = 6;
        lblPhuong.Text = "Phường / xã";
        lblPhuong.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtPhuong
        // 
        txtPhuong.Location = new Point(499, 222);
        txtPhuong.Name = "txtPhuong";
        txtPhuong.Radius = 5;
        txtPhuong.Size = new Size(338, 72);
        txtPhuong.TabIndex = 7;
        // 
        // lblTinh
        // 
        lblTinh.Location = new Point(42, 310);
        lblTinh.Name = "lblTinh";
        lblTinh.Size = new Size(322, 47);
        lblTinh.TabIndex = 8;
        lblTinh.Text = "Tỉnh / thành phố";
        lblTinh.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtTinh
        // 
        txtTinh.Location = new Point(38, 369);
        txtTinh.Name = "txtTinh";
        txtTinh.Radius = 5;
        txtTinh.Size = new Size(338, 67);
        txtTinh.TabIndex = 9;
        // 
        // lblDienThoai
        // 
        lblDienThoai.Location = new Point(498, 310);
        lblDienThoai.Name = "lblDienThoai";
        lblDienThoai.Size = new Size(322, 47);
        lblDienThoai.TabIndex = 10;
        lblDienThoai.Text = "Điện thoại";
        lblDienThoai.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtDienThoai
        // 
        txtDienThoai.Location = new Point(499, 369);
        txtDienThoai.Name = "txtDienThoai";
        txtDienThoai.Radius = 5;
        txtDienThoai.Size = new Size(337, 67);
        txtDienThoai.TabIndex = 11;
        // 
        // lblTang
        // 
        lblTang.Location = new Point(43, 452);
        lblTang.Name = "lblTang";
        lblTang.Size = new Size(322, 43);
        lblTang.TabIndex = 12;
        lblTang.Text = "Số tầng ban đầu";
        lblTang.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numTang
        // 
        numTang.Location = new Point(49, 510);
        numTang.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numTang.Name = "numTang";
        numTang.Size = new Size(317, 43);
        numTang.TabIndex = 13;
        numTang.ThousandsSeparator = true;
        // 
        // lblNgay
        // 
        lblNgay.Location = new Point(498, 452);
        lblNgay.Name = "lblNgay";
        lblNgay.Size = new Size(322, 43);
        lblNgay.TabIndex = 14;
        lblNgay.Text = "Ngày lập hóa đơn";
        lblNgay.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numNgay
        // 
        numNgay.Location = new Point(509, 510);
        numNgay.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numNgay.Name = "numNgay";
        numNgay.Size = new Size(317, 43);
        numNgay.TabIndex = 15;
        numNgay.ThousandsSeparator = true;
        // 
        // lblDien
        // 
        lblDien.Location = new Point(49, 583);
        lblDien.Name = "lblDien";
        lblDien.Size = new Size(322, 40);
        lblDien.TabIndex = 16;
        lblDien.Text = "Giá điện (₫/kWh)";
        lblDien.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numDien
        // 
        numDien.Location = new Point(49, 635);
        numDien.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDien.Name = "numDien";
        numDien.Size = new Size(317, 43);
        numDien.TabIndex = 17;
        numDien.ThousandsSeparator = true;
        // 
        // lblNuoc
        // 
        lblNuoc.Location = new Point(504, 583);
        lblNuoc.Name = "lblNuoc";
        lblNuoc.Size = new Size(322, 40);
        lblNuoc.TabIndex = 18;
        lblNuoc.Text = "Giá nước (₫/m³)";
        lblNuoc.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numNuoc
        // 
        numNuoc.Location = new Point(509, 635);
        numNuoc.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numNuoc.Name = "numNuoc";
        numNuoc.Size = new Size(317, 43);
        numNuoc.TabIndex = 19;
        numNuoc.ThousandsSeparator = true;
        // 
        // lblDichVu
        // 
        lblDichVu.Location = new Point(49, 711);
        lblDichVu.Name = "lblDichVu";
        lblDichVu.Size = new Size(322, 37);
        lblDichVu.TabIndex = 20;
        lblDichVu.Text = "Phí dịch vụ (₫)";
        lblDichVu.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numDichVu
        // 
        numDichVu.Location = new Point(54, 762);
        numDichVu.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDichVu.Name = "numDichVu";
        numDichVu.Size = new Size(317, 43);
        numDichVu.TabIndex = 21;
        numDichVu.ThousandsSeparator = true;
        // 
        // lblInternet
        // 
        lblInternet.Location = new Point(509, 711);
        lblInternet.Name = "lblInternet";
        lblInternet.Size = new Size(322, 37);
        lblInternet.TabIndex = 22;
        lblInternet.Text = "Phí Internet (₫)";
        lblInternet.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numInternet
        // 
        numInternet.Location = new Point(514, 762);
        numInternet.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numInternet.Name = "numInternet";
        numInternet.Size = new Size(317, 43);
        numInternet.TabIndex = 23;
        numInternet.ThousandsSeparator = true;
        // 
        // btnHuy
        // 
        btnHuy.Location = new Point(574, 840);
        btnHuy.Name = "btnHuy";
        btnHuy.Radius = 5;
        btnHuy.Size = new Size(110, 44);
        btnHuy.TabIndex = 24;
        btnHuy.Text = "Hủy";
        btnHuy.Click += btnHuy_Click;
        // 
        // btnLuu
        // 
        btnLuu.IconSvg = "SaveOutlined";
        btnLuu.Location = new Point(693, 829);
        btnLuu.Name = "btnLuu";
        btnLuu.Radius = 5;
        btnLuu.Size = new Size(144, 67);
        btnLuu.TabIndex = 25;
        btnLuu.Text = "Lưu";
        btnLuu.Type = AntdUI.TTypeMini.Primary;
        btnLuu.Click += btnLuu_Click;
        // 
        // FrmCoSo
        // 
        AutoScaleDimensions = new SizeF(192F, 192F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(871, 924);
        Controls.Add(lblMaCoSo);
        Controls.Add(txtMaCoSo);
        Controls.Add(lblTenCoSo);
        Controls.Add(txtTenCoSo);
        Controls.Add(lblDiaChi);
        Controls.Add(txtDiaChi);
        Controls.Add(lblPhuong);
        Controls.Add(txtPhuong);
        Controls.Add(lblTinh);
        Controls.Add(txtTinh);
        Controls.Add(lblDienThoai);
        Controls.Add(txtDienThoai);
        Controls.Add(lblTang);
        Controls.Add(numTang);
        Controls.Add(lblNgay);
        Controls.Add(numNgay);
        Controls.Add(lblDien);
        Controls.Add(numDien);
        Controls.Add(lblNuoc);
        Controls.Add(numNuoc);
        Controls.Add(lblDichVu);
        Controls.Add(numDichVu);
        Controls.Add(lblInternet);
        Controls.Add(numInternet);
        Controls.Add(btnHuy);
        Controls.Add(btnLuu);
        Font = new Font("Segoe UI", 10F);
        ForeColor = Color.FromArgb(30, 50, 78);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Name = "FrmCoSo";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Cơ sở";
        ((System.ComponentModel.ISupportInitialize)numTang).EndInit();
        ((System.ComponentModel.ISupportInitialize)numNgay).EndInit();
        ((System.ComponentModel.ISupportInitialize)numDien).EndInit();
        ((System.ComponentModel.ISupportInitialize)numNuoc).EndInit();
        ((System.ComponentModel.ISupportInitialize)numDichVu).EndInit();
        ((System.ComponentModel.ISupportInitialize)numInternet).EndInit();
        ResumeLayout(false);
    }
}

