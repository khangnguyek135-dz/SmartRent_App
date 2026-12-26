namespace SmartRent.WinForms;

partial class FrmPhong
{
    private AntdUI.Button btnGiaPhong;
    private AntdUI.Button btnAnhPhong;
    private Label lblCoSo;
    private SelectBox cboCoSo;
    private Label lblTang;
    private SelectBox cboTang;
    private Label lblMaPhong;
    private AntdUI.Input txtMaPhong;
    private Label lblTenPhong;
    private AntdUI.Input txtTenPhong;
    private Label lblLoaiPhong;
    private SelectBox cboLoaiPhong;
    private Label lblDienTich;
    private NumberBox numDienTich;
    private Label lblSucChua;
    private NumberBox numSucChua;
    private Label lblTrangThai;
    private SelectBox cboTrangThai;
    private Label lblGiaThue;
    private NumberBox numGiaThue;
    private Label lblTienCoc;
    private NumberBox numTienCoc;
    private Label lblLyDo;
    private AntdUI.Input txtLyDo;
    private Label lblGhiChu;
    private AntdUI.Input txtGhiChu;
    private Label lblDien;
    private NumberBox numDien;
    private Label lblNuoc;
    private NumberBox numNuoc;
    private AntdUI.Button btnHuy;
    private AntdUI.Button btnLuu;

    private void InitializeComponent()
    {
        btnAnhPhong = new AntdUI.Button();
        lblCoSo = new Label();
        cboCoSo = new SelectBox();
        lblTang = new Label();
        cboTang = new SelectBox();
        lblMaPhong = new Label();
        txtMaPhong = new AntdUI.Input();
        lblTenPhong = new Label();
        txtTenPhong = new AntdUI.Input();
        lblLoaiPhong = new Label();
        cboLoaiPhong = new SelectBox();
        lblDienTich = new Label();
        numDienTich = new NumberBox();
        lblSucChua = new Label();
        numSucChua = new NumberBox();
        lblTrangThai = new Label();
        cboTrangThai = new SelectBox();
        lblGiaThue = new Label();
        numGiaThue = new NumberBox();
        lblTienCoc = new Label();
        numTienCoc = new NumberBox();
        lblLyDo = new Label();
        txtLyDo = new AntdUI.Input();
        lblGhiChu = new Label();
        txtGhiChu = new AntdUI.Input();
        lblDien = new Label();
        numDien = new NumberBox();
        lblNuoc = new Label();
        numNuoc = new NumberBox();
        btnHuy = new AntdUI.Button();
        btnLuu = new AntdUI.Button();
        chkCocTheoGiaThue = new CheckBox();
        btnGiaPhong = new AntdUI.Button();
        ((System.ComponentModel.ISupportInitialize)numDienTich).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numSucChua).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numGiaThue).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numTienCoc).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numDien).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numNuoc).BeginInit();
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
        cboCoSo.IntegralHeight = false;
        cboCoSo.Location = new Point(24, 38);
        cboCoSo.Name = "cboCoSo";
        cboCoSo.Size = new Size(320, 36);
        cboCoSo.TabIndex = 1;
        // 
        // lblTang
        // 
        lblTang.Location = new Point(365, 12);
        lblTang.Name = "lblTang";
        lblTang.Size = new Size(323, 23);
        lblTang.TabIndex = 2;
        lblTang.Text = "Tầng";
        lblTang.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboTang
        // 
        cboTang.Location = new Point(368, 38);
        cboTang.Name = "cboTang";
        cboTang.Size = new Size(320, 36);
        cboTang.TabIndex = 3;
        // 
        // lblMaPhong
        // 
        lblMaPhong.Location = new Point(21, 84);
        lblMaPhong.Name = "lblMaPhong";
        lblMaPhong.Size = new Size(323, 23);
        lblMaPhong.TabIndex = 4;
        lblMaPhong.Text = "Mã phòng";
        lblMaPhong.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtMaPhong
        // 
        txtMaPhong.Location = new Point(20, 106);
        txtMaPhong.Name = "txtMaPhong";
        txtMaPhong.Radius = 5;
        txtMaPhong.Size = new Size(328, 44);
        txtMaPhong.TabIndex = 5;
        // 
        // lblTenPhong
        // 
        lblTenPhong.Location = new Point(365, 84);
        lblTenPhong.Name = "lblTenPhong";
        lblTenPhong.Size = new Size(323, 23);
        lblTenPhong.TabIndex = 6;
        lblTenPhong.Text = "Tên phòng";
        lblTenPhong.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtTenPhong
        // 
        txtTenPhong.Location = new Point(364, 106);
        txtTenPhong.Name = "txtTenPhong";
        txtTenPhong.Radius = 5;
        txtTenPhong.Size = new Size(328, 44);
        txtTenPhong.TabIndex = 7;
        // 
        // lblLoaiPhong
        // 
        lblLoaiPhong.Location = new Point(21, 156);
        lblLoaiPhong.Name = "lblLoaiPhong";
        lblLoaiPhong.Size = new Size(323, 23);
        lblLoaiPhong.TabIndex = 8;
        lblLoaiPhong.Text = "Loại phòng";
        lblLoaiPhong.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboLoaiPhong
        // 
        cboLoaiPhong.Location = new Point(24, 182);
        cboLoaiPhong.Name = "cboLoaiPhong";
        cboLoaiPhong.Size = new Size(320, 36);
        cboLoaiPhong.TabIndex = 9;
        // 
        // lblDienTich
        // 
        lblDienTich.Location = new Point(365, 156);
        lblDienTich.Name = "lblDienTich";
        lblDienTich.Size = new Size(323, 23);
        lblDienTich.TabIndex = 10;
        lblDienTich.Text = "Diện tích (m²)";
        lblDienTich.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numDienTich
        // 
        numDienTich.Location = new Point(368, 182);
        numDienTich.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDienTich.Name = "numDienTich";
        numDienTich.Size = new Size(320, 36);
        numDienTich.TabIndex = 11;
        numDienTich.ThousandsSeparator = true;
        // 
        // lblSucChua
        // 
        lblSucChua.Location = new Point(21, 228);
        lblSucChua.Name = "lblSucChua";
        lblSucChua.Size = new Size(323, 23);
        lblSucChua.TabIndex = 12;
        lblSucChua.Text = "Sức chứa";
        lblSucChua.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numSucChua
        // 
        numSucChua.Location = new Point(24, 254);
        numSucChua.Maximum = new decimal(new int[] { 100, 0, 0, 0 });
        numSucChua.Name = "numSucChua";
        numSucChua.Size = new Size(320, 36);
        numSucChua.TabIndex = 13;
        numSucChua.ThousandsSeparator = true;
        // 
        // lblTrangThai
        // 
        lblTrangThai.Location = new Point(365, 228);
        lblTrangThai.Name = "lblTrangThai";
        lblTrangThai.Size = new Size(323, 23);
        lblTrangThai.TabIndex = 14;
        lblTrangThai.Text = "Trạng thái";
        lblTrangThai.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboTrangThai
        // 
        cboTrangThai.Location = new Point(368, 254);
        cboTrangThai.Name = "cboTrangThai";
        cboTrangThai.Size = new Size(320, 36);
        cboTrangThai.TabIndex = 15;
        cboTrangThai.SelectedIndexChanged += cboTrangThai_SelectedIndexChanged;
        // 
        // lblGiaThue
        // 
        lblGiaThue.Location = new Point(21, 300);
        lblGiaThue.Name = "lblGiaThue";
        lblGiaThue.Size = new Size(323, 23);
        lblGiaThue.TabIndex = 16;
        lblGiaThue.Text = "Giá thuê tháng (₫)";
        lblGiaThue.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numGiaThue
        // 
        numGiaThue.Location = new Point(24, 326);
        numGiaThue.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numGiaThue.Name = "numGiaThue";
        numGiaThue.Size = new Size(320, 36);
        numGiaThue.TabIndex = 17;
        numGiaThue.ThousandsSeparator = true;
        numGiaThue.ValueChanged += numGiaThue_ValueChanged;
        // 
        // lblTienCoc
        // 
        lblTienCoc.Location = new Point(365, 300);
        lblTienCoc.Name = "lblTienCoc";
        lblTienCoc.Size = new Size(323, 23);
        lblTienCoc.TabIndex = 18;
        lblTienCoc.Text = "Tiền cọc (₫)";
        lblTienCoc.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numTienCoc
        // 
        numTienCoc.Location = new Point(368, 326);
        numTienCoc.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numTienCoc.Name = "numTienCoc";
        numTienCoc.Size = new Size(320, 36);
        numTienCoc.TabIndex = 19;
        numTienCoc.ThousandsSeparator = true;
        // 
        // lblLyDo
        // 
        lblLyDo.Location = new Point(21, 372);
        lblLyDo.Name = "lblLyDo";
        lblLyDo.Size = new Size(323, 23);
        lblLyDo.TabIndex = 20;
        lblLyDo.Text = "Lý do đổi giá";
        lblLyDo.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtLyDo
        // 
        txtLyDo.Location = new Point(20, 394);
        txtLyDo.Name = "txtLyDo";
        txtLyDo.Radius = 5;
        txtLyDo.Size = new Size(328, 44);
        txtLyDo.TabIndex = 21;
        // 
        // lblGhiChu
        // 
        lblGhiChu.Location = new Point(365, 372);
        lblGhiChu.Name = "lblGhiChu";
        lblGhiChu.Size = new Size(323, 23);
        lblGhiChu.TabIndex = 22;
        lblGhiChu.Text = "Lý do bảo trì hoặc tạm ẩn";
        lblGhiChu.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtGhiChu
        // 
        txtGhiChu.Location = new Point(364, 394);
        txtGhiChu.Name = "txtGhiChu";
        txtGhiChu.Radius = 5;
        txtGhiChu.Size = new Size(328, 44);
        txtGhiChu.TabIndex = 23;
        // 
        // lblDien
        // 
        lblDien.Location = new Point(21, 444);
        lblDien.Name = "lblDien";
        lblDien.Size = new Size(323, 23);
        lblDien.TabIndex = 24;
        lblDien.Text = "Chỉ số điện ban đầu";
        lblDien.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numDien
        // 
        numDien.Location = new Point(24, 470);
        numDien.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDien.Name = "numDien";
        numDien.Size = new Size(320, 36);
        numDien.TabIndex = 25;
        numDien.ThousandsSeparator = true;
        // 
        // lblNuoc
        // 
        lblNuoc.Location = new Point(365, 444);
        lblNuoc.Name = "lblNuoc";
        lblNuoc.Size = new Size(323, 23);
        lblNuoc.TabIndex = 26;
        lblNuoc.Text = "Chỉ số nước ban đầu";
        lblNuoc.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numNuoc
        // 
        numNuoc.Location = new Point(368, 470);
        numNuoc.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numNuoc.Name = "numNuoc";
        numNuoc.Size = new Size(320, 36);
        numNuoc.TabIndex = 27;
        numNuoc.ThousandsSeparator = true;
        // 
        // btnHuy
        // 
        btnHuy.Location = new Point(465, 563);
        btnHuy.Name = "btnHuy";
        btnHuy.Radius = 5;
        btnHuy.Size = new Size(110, 44);
        btnHuy.TabIndex = 28;
        btnHuy.Text = "Hủy";
        btnHuy.Click += btnHuy_Click;
        // 
        // btnLuu
        // 
        btnLuu.IconSvg = "SaveOutlined";
        btnLuu.Location = new Point(575, 563);
        btnLuu.Name = "btnLuu";
        btnLuu.Radius = 5;
        btnLuu.Size = new Size(117, 44);
        btnLuu.TabIndex = 29;
        btnLuu.Text = "Lưu";
        btnLuu.Type = AntdUI.TTypeMini.Primary;
        btnLuu.Click += btnLuu_Click;
        // 
        // chkCocTheoGiaThue
        // 
        chkCocTheoGiaThue.Location = new Point(24, 520);
        chkCocTheoGiaThue.Name = "chkCocTheoGiaThue";
        chkCocTheoGiaThue.Size = new Size(340, 28);
        chkCocTheoGiaThue.TabIndex = 30;
        chkCocTheoGiaThue.Text = "Tiền cọc bằng một tháng tiền thuê";
        chkCocTheoGiaThue.UseVisualStyleBackColor = true;
        chkCocTheoGiaThue.CheckedChanged += chkCocTheoGiaThue_CheckedChanged;
        // 
        // btnGiaPhong
        // 
        btnGiaPhong.Location = new Point(155, 563);
        btnGiaPhong.Margin = new Padding(0);
        btnGiaPhong.Name = "btnGiaPhong";
        btnGiaPhong.Radius = 5;
        btnGiaPhong.Size = new Size(168, 44);
        btnGiaPhong.TabIndex = 0;
        btnGiaPhong.Text = "Giá theo cơ sở";
        btnGiaPhong.Click += btnGiaPhong_Click;
        //
        // btnAnhPhong
        //
        btnAnhPhong.IconSvg = "PictureOutlined";
        btnAnhPhong.Location = new Point(20, 563);
        btnAnhPhong.Name = "btnAnhPhong";
        btnAnhPhong.Radius = 5;
        btnAnhPhong.Size = new Size(130, 44);
        btnAnhPhong.TabIndex = 34;
        btnAnhPhong.Text = "Ảnh phòng";
        btnAnhPhong.Click += btnAnhPhong_Click;
        // 
        // FrmPhong
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(712, 628);
        Controls.Add(btnAnhPhong);
        Controls.Add(btnGiaPhong);
        Controls.Add(chkCocTheoGiaThue);
        Controls.Add(lblCoSo);
        Controls.Add(cboCoSo);
        Controls.Add(lblTang);
        Controls.Add(cboTang);
        Controls.Add(lblMaPhong);
        Controls.Add(txtMaPhong);
        Controls.Add(lblTenPhong);
        Controls.Add(txtTenPhong);
        Controls.Add(lblLoaiPhong);
        Controls.Add(cboLoaiPhong);
        Controls.Add(lblDienTich);
        Controls.Add(numDienTich);
        Controls.Add(lblSucChua);
        Controls.Add(numSucChua);
        Controls.Add(lblTrangThai);
        Controls.Add(cboTrangThai);
        Controls.Add(lblGiaThue);
        Controls.Add(numGiaThue);
        Controls.Add(lblTienCoc);
        Controls.Add(numTienCoc);
        Controls.Add(lblLyDo);
        Controls.Add(txtLyDo);
        Controls.Add(lblGhiChu);
        Controls.Add(txtGhiChu);
        Controls.Add(lblDien);
        Controls.Add(numDien);
        Controls.Add(lblNuoc);
        Controls.Add(numNuoc);
        Controls.Add(btnHuy);
        Controls.Add(btnLuu);
        Font = new Font("Segoe UI", 10F);
        ForeColor = Color.FromArgb(30, 50, 78);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "FrmPhong";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Phòng cho thuê";
        ((System.ComponentModel.ISupportInitialize)numDienTich).EndInit();
        ((System.ComponentModel.ISupportInitialize)numSucChua).EndInit();
        ((System.ComponentModel.ISupportInitialize)numGiaThue).EndInit();
        ((System.ComponentModel.ISupportInitialize)numTienCoc).EndInit();
        ((System.ComponentModel.ISupportInitialize)numDien).EndInit();
        ((System.ComponentModel.ISupportInitialize)numNuoc).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    private CheckBox chkCocTheoGiaThue;
}

