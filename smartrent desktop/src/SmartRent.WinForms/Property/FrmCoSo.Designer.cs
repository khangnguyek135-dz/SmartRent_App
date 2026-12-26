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
    private SearchBox txtPhuong;
    private Label lblTinh;
    private SearchBox txtTinh;
    private Label lblDienThoai;
    private AntdUI.Input txtDienThoai;
    private Label lblTang;
    private NumberBox numTang;
    private Label lblNgay;
    private NumberBox numNgay;
    private Label lblDien;
    private NumberBox numDien;
    private Label lblNuoc;
    private NumberBox numNuoc;
    private Label lblDichVu;
    private NumberBox numDichVu;
    private Label lblInternet;
    private NumberBox numInternet;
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
        txtPhuong = new SearchBox();
        lblTinh = new Label();
        txtTinh = new SearchBox();
        lblDienThoai = new Label();
        txtDienThoai = new AntdUI.Input();
        lblTang = new Label();
        numTang = new NumberBox();
        lblNgay = new Label();
        numNgay = new NumberBox();
        lblDien = new Label();
        numDien = new NumberBox();
        lblNuoc = new Label();
        numNuoc = new NumberBox();
        lblDichVu = new Label();
        numDichVu = new NumberBox();
        lblInternet = new Label();
        numInternet = new NumberBox();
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
        lblMaCoSo.Location = new Point(21, 12);
        lblMaCoSo.Name = "lblMaCoSo";
        lblMaCoSo.Size = new Size(323, 23);
        lblMaCoSo.TabIndex = 0;
        lblMaCoSo.Text = "Mã cơ sở";
        lblMaCoSo.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtMaCoSo
        // 
        txtMaCoSo.Location = new Point(20, 34);
        txtMaCoSo.Name = "txtMaCoSo";
        txtMaCoSo.Radius = 5;
        txtMaCoSo.Size = new Size(328, 44);
        txtMaCoSo.TabIndex = 1;
        // 
        // lblTenCoSo
        // 
        lblTenCoSo.Location = new Point(365, 12);
        lblTenCoSo.Name = "lblTenCoSo";
        lblTenCoSo.Size = new Size(323, 23);
        lblTenCoSo.TabIndex = 2;
        lblTenCoSo.Text = "Tên cơ sở";
        lblTenCoSo.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtTenCoSo
        // 
        txtTenCoSo.Location = new Point(364, 34);
        txtTenCoSo.Name = "txtTenCoSo";
        txtTenCoSo.Radius = 5;
        txtTenCoSo.Size = new Size(328, 44);
        txtTenCoSo.TabIndex = 3;
        // 
        // lblDiaChi
        // 
        lblDiaChi.Location = new Point(21, 156);
        lblDiaChi.Name = "lblDiaChi";
        lblDiaChi.Size = new Size(323, 23);
        lblDiaChi.TabIndex = 8;
        lblDiaChi.Text = "Số nhà, tên đường";
        lblDiaChi.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtDiaChi
        // 
        txtDiaChi.Location = new Point(20, 178);
        txtDiaChi.Name = "txtDiaChi";
        txtDiaChi.Radius = 5;
        txtDiaChi.Size = new Size(328, 44);
        txtDiaChi.TabIndex = 9;
        // 
        // lblPhuong
        // 
        lblPhuong.Location = new Point(365, 84);
        lblPhuong.Name = "lblPhuong";
        lblPhuong.Size = new Size(323, 23);
        lblPhuong.TabIndex = 6;
        lblPhuong.Text = "Phường / xã";
        lblPhuong.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtPhuong
        // 
        txtPhuong.Location = new Point(368, 110);
        txtPhuong.Name = "txtPhuong";
        txtPhuong.Size = new Size(320, 36);
        txtPhuong.TabIndex = 7;
        // 
        // lblTinh
        // 
        lblTinh.Location = new Point(21, 84);
        lblTinh.Name = "lblTinh";
        lblTinh.Size = new Size(323, 23);
        lblTinh.TabIndex = 4;
        lblTinh.Text = "Tỉnh / thành phố";
        lblTinh.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtTinh
        // 
        txtTinh.Location = new Point(24, 110);
        txtTinh.Name = "txtTinh";
        txtTinh.Size = new Size(320, 36);
        txtTinh.TabIndex = 5;
        // 
        // lblDienThoai
        // 
        lblDienThoai.Location = new Point(365, 156);
        lblDienThoai.Name = "lblDienThoai";
        lblDienThoai.Size = new Size(323, 23);
        lblDienThoai.TabIndex = 10;
        lblDienThoai.Text = "Điện thoại";
        lblDienThoai.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtDienThoai
        // 
        txtDienThoai.Location = new Point(364, 178);
        txtDienThoai.Name = "txtDienThoai";
        txtDienThoai.Radius = 5;
        txtDienThoai.Size = new Size(328, 44);
        txtDienThoai.TabIndex = 11;
        // 
        // lblTang
        // 
        lblTang.Location = new Point(21, 228);
        lblTang.Name = "lblTang";
        lblTang.Size = new Size(323, 23);
        lblTang.TabIndex = 12;
        lblTang.Text = "Số tầng ban đầu";
        lblTang.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numTang
        // 
        numTang.Location = new Point(24, 254);
        numTang.Maximum = new decimal(new int[] { 200, 0, 0, 0 });
        numTang.Name = "numTang";
        numTang.Size = new Size(320, 36);
        numTang.TabIndex = 13;
        numTang.ThousandsSeparator = true;
        // 
        // lblNgay
        // 
        lblNgay.Location = new Point(365, 228);
        lblNgay.Name = "lblNgay";
        lblNgay.Size = new Size(323, 23);
        lblNgay.TabIndex = 14;
        lblNgay.Text = "Ngày lập hóa đơn";
        lblNgay.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numNgay
        // 
        numNgay.Location = new Point(368, 254);
        numNgay.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        numNgay.Maximum = new decimal(new int[] { 28, 0, 0, 0 });
        numNgay.Name = "numNgay";
        numNgay.Size = new Size(320, 36);
        numNgay.TabIndex = 15;
        numNgay.ThousandsSeparator = true;
        // 
        // lblDien
        // 
        lblDien.Location = new Point(21, 300);
        lblDien.Name = "lblDien";
        lblDien.Size = new Size(323, 23);
        lblDien.TabIndex = 16;
        lblDien.Text = "Giá điện (₫/kWh)";
        lblDien.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numDien
        // 
        numDien.Location = new Point(24, 326);
        numDien.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDien.Name = "numDien";
        numDien.Size = new Size(320, 36);
        numDien.TabIndex = 17;
        numDien.ThousandsSeparator = true;
        // 
        // lblNuoc
        // 
        lblNuoc.Location = new Point(365, 300);
        lblNuoc.Name = "lblNuoc";
        lblNuoc.Size = new Size(323, 23);
        lblNuoc.TabIndex = 18;
        lblNuoc.Text = "Giá nước (₫/m³)";
        lblNuoc.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numNuoc
        // 
        numNuoc.Location = new Point(368, 326);
        numNuoc.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numNuoc.Name = "numNuoc";
        numNuoc.Size = new Size(320, 36);
        numNuoc.TabIndex = 19;
        numNuoc.ThousandsSeparator = true;
        // 
        // lblDichVu
        // 
        lblDichVu.Location = new Point(21, 372);
        lblDichVu.Name = "lblDichVu";
        lblDichVu.Size = new Size(323, 23);
        lblDichVu.TabIndex = 20;
        lblDichVu.Text = "Phí dịch vụ (₫)";
        lblDichVu.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numDichVu
        // 
        numDichVu.Location = new Point(24, 398);
        numDichVu.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDichVu.Name = "numDichVu";
        numDichVu.Size = new Size(320, 36);
        numDichVu.TabIndex = 21;
        numDichVu.ThousandsSeparator = true;
        // 
        // lblInternet
        // 
        lblInternet.Location = new Point(365, 372);
        lblInternet.Name = "lblInternet";
        lblInternet.Size = new Size(323, 23);
        lblInternet.TabIndex = 22;
        lblInternet.Text = "Phí Internet (₫)";
        lblInternet.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numInternet
        // 
        numInternet.Location = new Point(368, 398);
        numInternet.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numInternet.Name = "numInternet";
        numInternet.Size = new Size(320, 36);
        numInternet.TabIndex = 23;
        numInternet.ThousandsSeparator = true;
        // 
        // btnHuy
        // 
        btnHuy.Location = new Point(465, 455);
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
        btnLuu.Location = new Point(575, 455);
        btnLuu.Name = "btnLuu";
        btnLuu.Radius = 5;
        btnLuu.Size = new Size(117, 44);
        btnLuu.TabIndex = 25;
        btnLuu.Text = "Lưu";
        btnLuu.Type = AntdUI.TTypeMini.Primary;
        btnLuu.Click += btnLuu_Click;
        // 
        // FrmCoSo
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(712, 520);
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
        MinimizeBox = false;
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

