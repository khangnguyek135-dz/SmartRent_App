namespace SmartRent.WinForms;

partial class FrmTaiSan
{
    private Label lblCoSo;
    private SelectBox cboCoSo;
    private Label lblPhong;
    private SelectBox cboPhong;
    private Label lblTen;
    private AntdUI.Input txtTen;
    private Label lblLoai;
    private SelectBox cboLoai;
    private Label lblHang;
    private AntdUI.Input txtHang;
    private Label lblSoMay;
    private AntdUI.Input txtSoMay;
    private Label lblGia;
    private NumberBox numGia;
    private Label lblNgay;
    private DateBox dtpNgay;
    private Label lblTinhTrang;
    private SelectBox cboTinhTrang;
    private Label lblBaoTri;
    private NumberBox numBaoTri;
    private AntdUI.Button btnHuy;
    private AntdUI.Button btnLuu;

    private void InitializeComponent()
    {
        lblCoSo = new Label();
        cboCoSo = new SelectBox();
        lblPhong = new Label();
        cboPhong = new SelectBox();
        lblTen = new Label();
        txtTen = new AntdUI.Input();
        lblLoai = new Label();
        cboLoai = new SelectBox();
        lblHang = new Label();
        txtHang = new AntdUI.Input();
        lblSoMay = new Label();
        txtSoMay = new AntdUI.Input();
        lblGia = new Label();
        numGia = new NumberBox();
        lblNgay = new Label();
        dtpNgay = new DateBox();
        lblTinhTrang = new Label();
        cboTinhTrang = new SelectBox();
        lblBaoTri = new Label();
        numBaoTri = new NumberBox();
        btnHuy = new AntdUI.Button();
        btnLuu = new AntdUI.Button();
        ((System.ComponentModel.ISupportInitialize)numGia).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numBaoTri).BeginInit();
        SuspendLayout();
        // 
        // lblCoSo
        // 
        lblCoSo.Location = new Point(21, 12);
        lblCoSo.Name = "lblCoSo";
        lblCoSo.Size = new Size(323, 23);
        lblCoSo.TabIndex = 0;
        lblCoSo.Text = "Cơ sở";
        lblCoSo.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboCoSo
        // 
        cboCoSo.Location = new Point(24, 38);
        cboCoSo.Name = "cboCoSo";
        cboCoSo.Size = new Size(320, 36);
        cboCoSo.TabIndex = 1;
        // 
        // lblPhong
        // 
        lblPhong.Location = new Point(365, 12);
        lblPhong.Name = "lblPhong";
        lblPhong.Size = new Size(323, 23);
        lblPhong.TabIndex = 2;
        lblPhong.Text = "Phòng";
        lblPhong.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboPhong
        // 
        cboPhong.Location = new Point(368, 38);
        cboPhong.Name = "cboPhong";
        cboPhong.Size = new Size(320, 36);
        cboPhong.TabIndex = 3;
        // 
        // lblTen
        // 
        lblTen.Location = new Point(21, 84);
        lblTen.Name = "lblTen";
        lblTen.Size = new Size(323, 23);
        lblTen.TabIndex = 4;
        lblTen.Text = "Tên tài sản";
        lblTen.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtTen
        // 
        txtTen.Location = new Point(20, 106);
        txtTen.Name = "txtTen";
        txtTen.Radius = 5;
        txtTen.Size = new Size(328, 44);
        txtTen.TabIndex = 5;
        // 
        // lblLoai
        // 
        lblLoai.Location = new Point(365, 84);
        lblLoai.Name = "lblLoai";
        lblLoai.Size = new Size(323, 23);
        lblLoai.TabIndex = 6;
        lblLoai.Text = "Loại tài sản";
        lblLoai.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboLoai
        // 
        cboLoai.Location = new Point(368, 110);
        cboLoai.Name = "cboLoai";
        cboLoai.Size = new Size(320, 36);
        cboLoai.TabIndex = 7;
        // 
        // lblHang
        // 
        lblHang.Location = new Point(21, 156);
        lblHang.Name = "lblHang";
        lblHang.Size = new Size(323, 23);
        lblHang.TabIndex = 8;
        lblHang.Text = "Thương hiệu";
        lblHang.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtHang
        // 
        txtHang.Location = new Point(20, 178);
        txtHang.Name = "txtHang";
        txtHang.Radius = 5;
        txtHang.Size = new Size(328, 44);
        txtHang.TabIndex = 9;
        // 
        // lblSoMay
        // 
        lblSoMay.Location = new Point(365, 156);
        lblSoMay.Name = "lblSoMay";
        lblSoMay.Size = new Size(323, 23);
        lblSoMay.TabIndex = 10;
        lblSoMay.Text = "Số sê-ri";
        lblSoMay.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtSoMay
        // 
        txtSoMay.Location = new Point(364, 178);
        txtSoMay.Name = "txtSoMay";
        txtSoMay.Radius = 5;
        txtSoMay.Size = new Size(328, 44);
        txtSoMay.TabIndex = 11;
        // 
        // lblGia
        // 
        lblGia.Location = new Point(21, 228);
        lblGia.Name = "lblGia";
        lblGia.Size = new Size(323, 23);
        lblGia.TabIndex = 12;
        lblGia.Text = "Giá mua (₫)";
        lblGia.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numGia
        // 
        numGia.Location = new Point(24, 254);
        numGia.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numGia.Name = "numGia";
        numGia.Size = new Size(320, 36);
        numGia.TabIndex = 13;
        numGia.ThousandsSeparator = true;
        // 
        // lblNgay
        // 
        lblNgay.Location = new Point(365, 228);
        lblNgay.Name = "lblNgay";
        lblNgay.Size = new Size(323, 23);
        lblNgay.TabIndex = 14;
        lblNgay.Text = "Ngày mua";
        lblNgay.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // dtpNgay
        // 
        dtpNgay.Location = new Point(368, 254);
        dtpNgay.Name = "dtpNgay";
        dtpNgay.Size = new Size(320, 36);
        dtpNgay.TabIndex = 15;
        // 
        // lblTinhTrang
        // 
        lblTinhTrang.Location = new Point(21, 300);
        lblTinhTrang.Name = "lblTinhTrang";
        lblTinhTrang.Size = new Size(323, 23);
        lblTinhTrang.TabIndex = 16;
        lblTinhTrang.Text = "Tình trạng";
        lblTinhTrang.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboTinhTrang
        // 
        cboTinhTrang.Location = new Point(24, 326);
        cboTinhTrang.Name = "cboTinhTrang";
        cboTinhTrang.Size = new Size(320, 36);
        cboTinhTrang.TabIndex = 17;
        // 
        // lblBaoTri
        // 
        lblBaoTri.Location = new Point(365, 300);
        lblBaoTri.Name = "lblBaoTri";
        lblBaoTri.Size = new Size(323, 23);
        lblBaoTri.TabIndex = 18;
        lblBaoTri.Text = "Chu kỳ bảo trì (tháng)";
        lblBaoTri.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numBaoTri
        // 
        numBaoTri.Location = new Point(368, 326);
        numBaoTri.Maximum = new decimal(new int[] { 60, 0, 0, 0 });
        numBaoTri.Name = "numBaoTri";
        numBaoTri.Size = new Size(320, 36);
        numBaoTri.TabIndex = 19;
        numBaoTri.ThousandsSeparator = true;
        // 
        // btnHuy
        // 
        btnHuy.Location = new Point(465, 383);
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
        btnLuu.Location = new Point(575, 383);
        btnLuu.Name = "btnLuu";
        btnLuu.Radius = 5;
        btnLuu.Size = new Size(117, 44);
        btnLuu.TabIndex = 21;
        btnLuu.Text = "Lưu";
        btnLuu.Type = AntdUI.TTypeMini.Primary;
        btnLuu.Click += btnLuu_Click;
        // 
        // FrmTaiSan
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(712, 448);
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
        MinimizeBox = false;
        Name = "FrmTaiSan";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Tài sản";
        ((System.ComponentModel.ISupportInitialize)numGia).EndInit();
        ((System.ComponentModel.ISupportInitialize)numBaoTri).EndInit();
        ResumeLayout(false);
    }
}

