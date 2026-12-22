namespace SmartRent.WinForms;

partial class FrmTaiSan
{
    private Label lblCoSo;
    private ComboBox cboCoSo;
    private Label lblPhong;
    private ComboBox cboPhong;
    private Label lblTen;
    private AntdUI.Input txtTen;
    private Label lblLoai;
    private ComboBox cboLoai;
    private Label lblHang;
    private AntdUI.Input txtHang;
    private Label lblSoMay;
    private AntdUI.Input txtSoMay;
    private Label lblGia;
    private NumericUpDown numGia;
    private Label lblNgay;
    private DateTimePicker dtpNgay;
    private Label lblTinhTrang;
    private ComboBox cboTinhTrang;
    private Label lblBaoTri;
    private NumericUpDown numBaoTri;
    private AntdUI.Button btnHuy;
    private AntdUI.Button btnLuu;

    private void InitializeComponent()
    {
        lblCoSo = new Label();
        cboCoSo = new ComboBox();
        lblPhong = new Label();
        cboPhong = new ComboBox();
        lblTen = new Label();
        txtTen = new AntdUI.Input();
        lblLoai = new Label();
        cboLoai = new ComboBox();
        lblHang = new Label();
        txtHang = new AntdUI.Input();
        lblSoMay = new Label();
        txtSoMay = new AntdUI.Input();
        lblGia = new Label();
        numGia = new NumericUpDown();
        lblNgay = new Label();
        dtpNgay = new DateTimePicker();
        lblTinhTrang = new Label();
        cboTinhTrang = new ComboBox();
        lblBaoTri = new Label();
        numBaoTri = new NumericUpDown();
        btnHuy = new AntdUI.Button();
        btnLuu = new AntdUI.Button();
        ((System.ComponentModel.ISupportInitialize)numGia).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numBaoTri).BeginInit();
        SuspendLayout();
        // 
        // lblCoSo
        // 
        lblCoSo.Location = new Point(24, 12);
        lblCoSo.Name = "lblCoSo";
        lblCoSo.Size = new Size(322, 48);
        lblCoSo.TabIndex = 0;
        lblCoSo.Text = "Cơ sở";
        lblCoSo.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboCoSo
        // 
        cboCoSo.DropDownStyle = ComboBoxStyle.DropDownList;
        cboCoSo.Location = new Point(24, 69);
        cboCoSo.Name = "cboCoSo";
        cboCoSo.Size = new Size(317, 45);
        cboCoSo.TabIndex = 1;
        // 
        // lblPhong
        // 
        lblPhong.Location = new Point(361, 12);
        lblPhong.Name = "lblPhong";
        lblPhong.Size = new Size(322, 48);
        lblPhong.TabIndex = 2;
        lblPhong.Text = "Phòng";
        lblPhong.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboPhong
        // 
        cboPhong.DropDownStyle = ComboBoxStyle.DropDownList;
        cboPhong.Location = new Point(361, 69);
        cboPhong.Name = "cboPhong";
        cboPhong.Size = new Size(317, 45);
        cboPhong.TabIndex = 3;
        // 
        // lblTen
        // 
        lblTen.Location = new Point(24, 137);
        lblTen.Name = "lblTen";
        lblTen.Size = new Size(322, 49);
        lblTen.TabIndex = 4;
        lblTen.Text = "Tên tài sản";
        lblTen.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtTen
        // 
        txtTen.Location = new Point(19, 183);
        txtTen.Name = "txtTen";
        txtTen.Radius = 5;
        txtTen.Size = new Size(327, 66);
        txtTen.TabIndex = 5;
        // 
        // lblLoai
        // 
        lblLoai.Location = new Point(361, 137);
        lblLoai.Name = "lblLoai";
        lblLoai.Size = new Size(322, 49);
        lblLoai.TabIndex = 6;
        lblLoai.Text = "Loại tài sản";
        lblLoai.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboLoai
        // 
        cboLoai.DropDownStyle = ComboBoxStyle.DropDownList;
        cboLoai.Location = new Point(361, 194);
        cboLoai.Name = "cboLoai";
        cboLoai.Size = new Size(317, 45);
        cboLoai.TabIndex = 7;
        // 
        // lblHang
        // 
        lblHang.Location = new Point(24, 269);
        lblHang.Name = "lblHang";
        lblHang.Size = new Size(322, 51);
        lblHang.TabIndex = 8;
        lblHang.Text = "Thương hiệu";
        lblHang.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtHang
        // 
        txtHang.Location = new Point(19, 321);
        txtHang.Name = "txtHang";
        txtHang.Radius = 5;
        txtHang.Size = new Size(327, 66);
        txtHang.TabIndex = 9;
        // 
        // lblSoMay
        // 
        lblSoMay.Location = new Point(361, 269);
        lblSoMay.Name = "lblSoMay";
        lblSoMay.Size = new Size(322, 51);
        lblSoMay.TabIndex = 10;
        lblSoMay.Text = "Số sê-ri";
        lblSoMay.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtSoMay
        // 
        txtSoMay.Location = new Point(356, 321);
        txtSoMay.Name = "txtSoMay";
        txtSoMay.Radius = 5;
        txtSoMay.Size = new Size(327, 66);
        txtSoMay.TabIndex = 11;
        // 
        // lblGia
        // 
        lblGia.Location = new Point(24, 404);
        lblGia.Name = "lblGia";
        lblGia.Size = new Size(322, 52);
        lblGia.TabIndex = 12;
        lblGia.Text = "Giá mua (₫)";
        lblGia.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numGia
        // 
        numGia.Location = new Point(24, 466);
        numGia.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numGia.Name = "numGia";
        numGia.Size = new Size(317, 43);
        numGia.TabIndex = 13;
        numGia.ThousandsSeparator = true;
        // 
        // lblNgay
        // 
        lblNgay.Location = new Point(361, 404);
        lblNgay.Name = "lblNgay";
        lblNgay.Size = new Size(322, 52);
        lblNgay.TabIndex = 14;
        lblNgay.Text = "Ngày mua";
        lblNgay.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // dtpNgay
        // 
        dtpNgay.Format = DateTimePickerFormat.Short;
        dtpNgay.Location = new Point(361, 466);
        dtpNgay.Name = "dtpNgay";
        dtpNgay.Size = new Size(317, 43);
        dtpNgay.TabIndex = 15;
        // 
        // lblTinhTrang
        // 
        lblTinhTrang.Location = new Point(24, 536);
        lblTinhTrang.Name = "lblTinhTrang";
        lblTinhTrang.Size = new Size(322, 53);
        lblTinhTrang.TabIndex = 16;
        lblTinhTrang.Text = "Tình trạng";
        lblTinhTrang.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboTinhTrang
        // 
        cboTinhTrang.DropDownStyle = ComboBoxStyle.DropDownList;
        cboTinhTrang.Location = new Point(24, 594);
        cboTinhTrang.Name = "cboTinhTrang";
        cboTinhTrang.Size = new Size(317, 45);
        cboTinhTrang.TabIndex = 17;
        // 
        // lblBaoTri
        // 
        lblBaoTri.Location = new Point(361, 536);
        lblBaoTri.Name = "lblBaoTri";
        lblBaoTri.Size = new Size(322, 53);
        lblBaoTri.TabIndex = 18;
        lblBaoTri.Text = "Chu kỳ bảo trì (tháng)";
        lblBaoTri.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numBaoTri
        // 
        numBaoTri.Location = new Point(361, 594);
        numBaoTri.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numBaoTri.Name = "numBaoTri";
        numBaoTri.Size = new Size(317, 43);
        numBaoTri.TabIndex = 19;
        numBaoTri.ThousandsSeparator = true;
        // 
        // btnHuy
        // 
        btnHuy.Location = new Point(361, 696);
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
        btnLuu.Location = new Point(531, 683);
        btnLuu.Name = "btnLuu";
        btnLuu.Radius = 5;
        btnLuu.Size = new Size(156, 77);
        btnLuu.TabIndex = 21;
        btnLuu.Text = "Lưu";
        btnLuu.Type = AntdUI.TTypeMini.Primary;
        btnLuu.Click += btnLuu_Click;
        // 
        // FrmTaiSan
        // 
        AutoScaleDimensions = new SizeF(192F, 192F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(720, 788);
        Controls.Add(lblCoSo);
        Controls.Add(cboCoSo);
        Controls.Add(lblPhong);
        Controls.Add(cboPhong);
        Controls.Add(lblTen);
        Controls.Add(txtTen);
        Controls.Add(lblLoai);
        Controls.Add(cboLoai);
        Controls.Add(lblHang);
        Controls.Add(txtHang);
        Controls.Add(lblSoMay);
        Controls.Add(txtSoMay);
        Controls.Add(lblGia);
        Controls.Add(numGia);
        Controls.Add(lblNgay);
        Controls.Add(dtpNgay);
        Controls.Add(lblTinhTrang);
        Controls.Add(cboTinhTrang);
        Controls.Add(lblBaoTri);
        Controls.Add(numBaoTri);
        Controls.Add(btnHuy);
        Controls.Add(btnLuu);
        Font = new Font("Segoe UI", 10F);
        ForeColor = Color.FromArgb(30, 50, 78);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Name = "FrmTaiSan";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Tài sản";
        ((System.ComponentModel.ISupportInitialize)numGia).EndInit();
        ((System.ComponentModel.ISupportInitialize)numBaoTri).EndInit();
        ResumeLayout(false);
    }
}

