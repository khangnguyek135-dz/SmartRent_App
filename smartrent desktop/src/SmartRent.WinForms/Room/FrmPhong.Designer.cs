namespace SmartRent.WinForms;

partial class FrmPhong
{
    private AntdUI.Button btnGiaPhong;
    private Label lblCoSo;
    private ComboBox cboCoSo;
    private Label lblTang;
    private ComboBox cboTang;
    private Label lblMaPhong;
    private AntdUI.Input txtMaPhong;
    private Label lblTenPhong;
    private AntdUI.Input txtTenPhong;
    private Label lblLoaiPhong;
    private ComboBox cboLoaiPhong;
    private Label lblDienTich;
    private NumericUpDown numDienTich;
    private Label lblSucChua;
    private NumericUpDown numSucChua;
    private Label lblTrangThai;
    private ComboBox cboTrangThai;
    private Label lblGiaThue;
    private NumericUpDown numGiaThue;
    private Label lblTienCoc;
    private NumericUpDown numTienCoc;
    private Label lblLyDo;
    private AntdUI.Input txtLyDo;
    private Label lblGhiChu;
    private AntdUI.Input txtGhiChu;
    private Label lblDien;
    private NumericUpDown numDien;
    private Label lblNuoc;
    private NumericUpDown numNuoc;
    private AntdUI.Button btnHuy;
    private AntdUI.Button btnLuu;

    private void InitializeComponent()
    {
        lblCoSo = new Label();
        cboCoSo = new ComboBox();
        lblTang = new Label();
        cboTang = new ComboBox();
        lblMaPhong = new Label();
        txtMaPhong = new AntdUI.Input();
        lblTenPhong = new Label();
        txtTenPhong = new AntdUI.Input();
        lblLoaiPhong = new Label();
        cboLoaiPhong = new ComboBox();
        lblDienTich = new Label();
        numDienTich = new NumericUpDown();
        lblSucChua = new Label();
        numSucChua = new NumericUpDown();
        lblTrangThai = new Label();
        cboTrangThai = new ComboBox();
        lblGiaThue = new Label();
        numGiaThue = new NumericUpDown();
        lblTienCoc = new Label();
        numTienCoc = new NumericUpDown();
        lblLyDo = new Label();
        txtLyDo = new AntdUI.Input();
        lblGhiChu = new Label();
        txtGhiChu = new AntdUI.Input();
        lblDien = new Label();
        numDien = new NumericUpDown();
        lblNuoc = new Label();
        numNuoc = new NumericUpDown();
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
        lblCoSo.Location = new Point(66, 12);
        lblCoSo.Name = "lblCoSo";
        lblCoSo.Size = new Size(322, 48);
        lblCoSo.TabIndex = 0;
        lblCoSo.Text = "Cơ sở";
        lblCoSo.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboCoSo
        // 
        cboCoSo.DropDownStyle = ComboBoxStyle.DropDownList;
        cboCoSo.IntegralHeight = false;
        cboCoSo.Location = new Point(67, 63);
        cboCoSo.Name = "cboCoSo";
        cboCoSo.Size = new Size(317, 45);
        cboCoSo.TabIndex = 1;
        // 
        // lblTang
        // 
        lblTang.Location = new Point(488, 12);
        lblTang.Name = "lblTang";
        lblTang.Size = new Size(322, 48);
        lblTang.TabIndex = 2;
        lblTang.Text = "Tầng";
        lblTang.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboTang
        // 
        cboTang.DropDownStyle = ComboBoxStyle.DropDownList;
        cboTang.Location = new Point(489, 63);
        cboTang.Name = "cboTang";
        cboTang.Size = new Size(317, 45);
        cboTang.TabIndex = 3;
        // 
        // lblMaPhong
        // 
        lblMaPhong.Location = new Point(66, 125);
        lblMaPhong.Name = "lblMaPhong";
        lblMaPhong.Size = new Size(322, 43);
        lblMaPhong.TabIndex = 4;
        lblMaPhong.Text = "Mã phòng";
        lblMaPhong.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtMaPhong
        // 
        txtMaPhong.Location = new Point(62, 171);
        txtMaPhong.Name = "txtMaPhong";
        txtMaPhong.Radius = 5;
        txtMaPhong.Size = new Size(330, 62);
        txtMaPhong.TabIndex = 5;
        // 
        // lblTenPhong
        // 
        lblTenPhong.Location = new Point(488, 125);
        lblTenPhong.Name = "lblTenPhong";
        lblTenPhong.Size = new Size(322, 43);
        lblTenPhong.TabIndex = 6;
        lblTenPhong.Text = "Tên phòng";
        lblTenPhong.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtTenPhong
        // 
        txtTenPhong.Location = new Point(487, 171);
        txtTenPhong.Name = "txtTenPhong";
        txtTenPhong.Radius = 5;
        txtTenPhong.Size = new Size(327, 62);
        txtTenPhong.TabIndex = 7;
        // 
        // lblLoaiPhong
        // 
        lblLoaiPhong.Location = new Point(70, 227);
        lblLoaiPhong.Name = "lblLoaiPhong";
        lblLoaiPhong.Size = new Size(322, 42);
        lblLoaiPhong.TabIndex = 8;
        lblLoaiPhong.Text = "Loại phòng";
        lblLoaiPhong.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboLoaiPhong
        // 
        cboLoaiPhong.DropDownStyle = ComboBoxStyle.DropDownList;
        cboLoaiPhong.Location = new Point(67, 277);
        cboLoaiPhong.Name = "cboLoaiPhong";
        cboLoaiPhong.Size = new Size(317, 45);
        cboLoaiPhong.TabIndex = 9;
        // 
        // lblDienTich
        // 
        lblDienTich.Location = new Point(492, 227);
        lblDienTich.Name = "lblDienTich";
        lblDienTich.Size = new Size(322, 42);
        lblDienTich.TabIndex = 10;
        lblDienTich.Text = "Diện tích (m²)";
        lblDienTich.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numDienTich
        // 
        numDienTich.Location = new Point(489, 277);
        numDienTich.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDienTich.Name = "numDienTich";
        numDienTich.Size = new Size(317, 43);
        numDienTich.TabIndex = 11;
        numDienTich.ThousandsSeparator = true;
        // 
        // lblSucChua
        // 
        lblSucChua.Location = new Point(66, 335);
        lblSucChua.Name = "lblSucChua";
        lblSucChua.Size = new Size(318, 49);
        lblSucChua.TabIndex = 12;
        lblSucChua.Text = "Sức chứa";
        lblSucChua.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numSucChua
        // 
        numSucChua.Location = new Point(67, 388);
        numSucChua.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numSucChua.Name = "numSucChua";
        numSucChua.Size = new Size(317, 43);
        numSucChua.TabIndex = 13;
        numSucChua.ThousandsSeparator = true;
        // 
        // lblTrangThai
        // 
        lblTrangThai.Location = new Point(489, 335);
        lblTrangThai.Name = "lblTrangThai";
        lblTrangThai.Size = new Size(317, 49);
        lblTrangThai.TabIndex = 14;
        lblTrangThai.Text = "Trạng thái";
        lblTrangThai.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboTrangThai
        // 
        cboTrangThai.DropDownStyle = ComboBoxStyle.DropDownList;
        cboTrangThai.Location = new Point(489, 388);
        cboTrangThai.Name = "cboTrangThai";
        cboTrangThai.Size = new Size(317, 45);
        cboTrangThai.TabIndex = 15;
        cboTrangThai.SelectedIndexChanged += cboTrangThai_SelectedIndexChanged;
        // 
        // lblGiaThue
        // 
        lblGiaThue.Location = new Point(67, 457);
        lblGiaThue.Name = "lblGiaThue";
        lblGiaThue.Size = new Size(317, 43);
        lblGiaThue.TabIndex = 16;
        lblGiaThue.Text = "Giá thuê tháng (₫)";
        lblGiaThue.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numGiaThue
        // 
        numGiaThue.Location = new Point(67, 503);
        numGiaThue.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numGiaThue.Name = "numGiaThue";
        numGiaThue.Size = new Size(317, 43);
        numGiaThue.TabIndex = 17;
        numGiaThue.ThousandsSeparator = true;
        numGiaThue.ValueChanged += numGiaThue_ValueChanged;
        // 
        // lblTienCoc
        // 
        lblTienCoc.Location = new Point(488, 457);
        lblTienCoc.Name = "lblTienCoc";
        lblTienCoc.Size = new Size(318, 43);
        lblTienCoc.TabIndex = 18;
        lblTienCoc.Text = "Tiền cọc (₫)";
        lblTienCoc.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numTienCoc
        // 
        numTienCoc.Location = new Point(489, 503);
        numTienCoc.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numTienCoc.Name = "numTienCoc";
        numTienCoc.Size = new Size(317, 43);
        numTienCoc.TabIndex = 19;
        numTienCoc.ThousandsSeparator = true;
        // 
        // lblLyDo
        // 
        lblLyDo.Location = new Point(65, 566);
        lblLyDo.Name = "lblLyDo";
        lblLyDo.Size = new Size(322, 40);
        lblLyDo.TabIndex = 20;
        lblLyDo.Text = "Lý do đổi giá";
        lblLyDo.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtLyDo
        // 
        txtLyDo.Location = new Point(62, 609);
        txtLyDo.Name = "txtLyDo";
        txtLyDo.Radius = 5;
        txtLyDo.Size = new Size(330, 65);
        txtLyDo.TabIndex = 21;
        // 
        // lblGhiChu
        // 
        lblGhiChu.Location = new Point(487, 566);
        lblGhiChu.Name = "lblGhiChu";
        lblGhiChu.Size = new Size(322, 40);
        lblGhiChu.TabIndex = 22;
        lblGhiChu.Text = "Lý do bảo trì hoặc tạm ẩn";
        lblGhiChu.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // txtGhiChu
        // 
        txtGhiChu.Location = new Point(489, 609);
        txtGhiChu.Name = "txtGhiChu";
        txtGhiChu.Radius = 5;
        txtGhiChu.Size = new Size(325, 65);
        txtGhiChu.TabIndex = 23;
        // 
        // lblDien
        // 
        lblDien.Location = new Point(67, 689);
        lblDien.Name = "lblDien";
        lblDien.Size = new Size(322, 39);
        lblDien.TabIndex = 24;
        lblDien.Text = "Chỉ số điện ban đầu";
        lblDien.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numDien
        // 
        numDien.Location = new Point(71, 735);
        numDien.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDien.Name = "numDien";
        numDien.Size = new Size(317, 43);
        numDien.TabIndex = 25;
        numDien.ThousandsSeparator = true;
        // 
        // lblNuoc
        // 
        lblNuoc.Location = new Point(489, 689);
        lblNuoc.Name = "lblNuoc";
        lblNuoc.Size = new Size(322, 39);
        lblNuoc.TabIndex = 26;
        lblNuoc.Text = "Chỉ số nước ban đầu";
        lblNuoc.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numNuoc
        // 
        numNuoc.Location = new Point(493, 735);
        numNuoc.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numNuoc.Name = "numNuoc";
        numNuoc.Size = new Size(317, 43);
        numNuoc.TabIndex = 27;
        numNuoc.ThousandsSeparator = true;
        // 
        // btnHuy
        // 
        btnHuy.Location = new Point(521, 878);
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
        btnLuu.Location = new Point(659, 859);
        btnLuu.Name = "btnLuu";
        btnLuu.Radius = 5;
        btnLuu.Size = new Size(155, 74);
        btnLuu.TabIndex = 29;
        btnLuu.Text = "Lưu";
        btnLuu.Type = AntdUI.TTypeMini.Primary;
        btnLuu.Click += btnLuu_Click;
        // 
        // chkCocTheoGiaThue
        // 
        chkCocTheoGiaThue.AutoSize = true;
        chkCocTheoGiaThue.Location = new Point(66, 815);
        chkCocTheoGiaThue.Name = "chkCocTheoGiaThue";
        chkCocTheoGiaThue.Size = new Size(457, 41);
        chkCocTheoGiaThue.TabIndex = 30;
        chkCocTheoGiaThue.Text = "Tiền cọc bằng một tháng tiền thuê";
        chkCocTheoGiaThue.UseVisualStyleBackColor = true;
        chkCocTheoGiaThue.CheckedChanged += chkCocTheoGiaThue_CheckedChanged;
        // 
        // btnGiaPhong
        // 
        btnGiaPhong.Location = new Point(305, 878);
        btnGiaPhong.Margin = new Padding(0);
        btnGiaPhong.Name = "btnGiaPhong";
        btnGiaPhong.Radius = 5;
        btnGiaPhong.Size = new Size(170, 44);
        btnGiaPhong.TabIndex = 0;
        btnGiaPhong.Text = "Giá theo cơ sở";
        btnGiaPhong.Click += btnGiaPhong_Click;
        // 
        // FrmPhong
        // 
        AutoScaleDimensions = new SizeF(192F, 192F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(879, 945);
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

