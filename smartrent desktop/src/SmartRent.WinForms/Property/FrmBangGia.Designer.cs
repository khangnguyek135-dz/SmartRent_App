namespace SmartRent.WinForms;

partial class FrmBangGia
{
    private Label lblTen;
    private Label lblMoTa;
    private SelectBox cboBangGia;
    private CheckBox chkKeThua;
    private Label lblDien;
    private NumberBox numDien;
    private Label lblNuoc;
    private NumberBox numNuoc;
    private Label lblDichVu;
    private NumberBox numDichVu;
    private Label lblInternet;
    private NumberBox numInternet;
    private Label lblRac;
    private NumberBox numRac;
    private Label lblQuanLy;
    private NumberBox numQuanLy;
    private TextBox txtPhiKhac;
    private Label lblHieuLuc;
    private DateBox dtpHieuLuc;
    private Label lblNgayLap;
    private NumberBox numNgayLap;
    private AntdUI.Button btnDong;
    private AntdUI.Button btnLuu;
    private AntdUI.Button btnXoa;
    private void InitializeComponent()
    {
        lblTen = new Label();
        lblMoTa = new Label();
        cboBangGia = new SelectBox();
        chkKeThua = new CheckBox();
        lblDien = new Label();
        numDien = new NumberBox();
        lblNuoc = new Label();
        numNuoc = new NumberBox();
        lblDichVu = new Label();
        numDichVu = new NumberBox();
        lblInternet = new Label();
        numInternet = new NumberBox();
        lblRac = new Label();
        numRac = new NumberBox();
        lblQuanLy = new Label();
        numQuanLy = new NumberBox();
        txtPhiKhac = new TextBox();
        lblHieuLuc = new Label();
        dtpHieuLuc = new DateBox();
        lblNgayLap = new Label();
        btnDong = new AntdUI.Button();
        btnLuu = new AntdUI.Button();
        btnXoa = new AntdUI.Button();
        numNgayLap = new NumberBox();
        label1 = new Label();
        ((System.ComponentModel.ISupportInitialize)numDien).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numNuoc).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numDichVu).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numInternet).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numRac).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numQuanLy).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numNgayLap).BeginInit();
        SuspendLayout();
        // 
        // lblTen
        // 
        lblTen.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
        lblTen.ForeColor = Color.FromArgb(31, 65, 111);
        lblTen.Location = new Point(21, 14);
        lblTen.Name = "lblTen";
        lblTen.Size = new Size(667, 32);
        lblTen.TabIndex = 0;
        lblTen.Text = "Bảng giá cơ sở";
        // 
        // lblMoTa
        // 
        lblMoTa.Location = new Point(21, 48);
        lblMoTa.Name = "lblMoTa";
        lblMoTa.Size = new Size(667, 42);
        lblMoTa.TabIndex = 1;
        lblMoTa.Text = "Áp dụng cho các phòng dùng giá theo cơ sở";
        // 
        // cboBangGia
        // 
        cboBangGia.Location = new Point(24, 100);
        cboBangGia.Name = "cboBangGia";
        cboBangGia.Size = new Size(664, 36);
        cboBangGia.TabIndex = 2;
        // 
        // chkKeThua
        // 
        chkKeThua.Location = new Point(24, 104);
        chkKeThua.Name = "chkKeThua";
        chkKeThua.Size = new Size(400, 28);
        chkKeThua.TabIndex = 3;
        chkKeThua.Text = "Tự động dùng bảng giá của cơ sở";
        // 
        // lblDien
        // 
        lblDien.Location = new Point(21, 146);
        lblDien.Name = "lblDien";
        lblDien.Size = new Size(211, 23);
        lblDien.TabIndex = 4;
        lblDien.Text = "Điện / kWh (₫)";
        // 
        // numDien
        // 
        numDien.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
        numDien.Location = new Point(24, 172);
        numDien.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDien.Name = "numDien";
        numDien.Size = new Size(208, 36);
        numDien.TabIndex = 5;
        numDien.ThousandsSeparator = true;
        // 
        // lblNuoc
        // 
        lblNuoc.Location = new Point(249, 146);
        lblNuoc.Name = "lblNuoc";
        lblNuoc.Size = new Size(211, 23);
        lblNuoc.TabIndex = 6;
        lblNuoc.Text = "Nước / m³ (₫)";
        // 
        // numNuoc
        // 
        numNuoc.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
        numNuoc.Location = new Point(252, 172);
        numNuoc.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numNuoc.Name = "numNuoc";
        numNuoc.Size = new Size(208, 36);
        numNuoc.TabIndex = 7;
        numNuoc.ThousandsSeparator = true;
        // 
        // lblDichVu
        // 
        lblDichVu.Location = new Point(477, 146);
        lblDichVu.Name = "lblDichVu";
        lblDichVu.Size = new Size(211, 23);
        lblDichVu.TabIndex = 8;
        lblDichVu.Text = "Dịch vụ (₫)";
        // 
        // numDichVu
        // 
        numDichVu.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
        numDichVu.Location = new Point(480, 172);
        numDichVu.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDichVu.Name = "numDichVu";
        numDichVu.Size = new Size(208, 36);
        numDichVu.TabIndex = 9;
        numDichVu.ThousandsSeparator = true;
        // 
        // lblInternet
        // 
        lblInternet.Location = new Point(21, 218);
        lblInternet.Name = "lblInternet";
        lblInternet.Size = new Size(211, 23);
        lblInternet.TabIndex = 10;
        lblInternet.Text = "Internet (₫)";
        // 
        // numInternet
        // 
        numInternet.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
        numInternet.Location = new Point(24, 244);
        numInternet.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numInternet.Name = "numInternet";
        numInternet.Size = new Size(208, 36);
        numInternet.TabIndex = 11;
        numInternet.ThousandsSeparator = true;
        // 
        // lblRac
        // 
        lblRac.Location = new Point(249, 218);
        lblRac.Name = "lblRac";
        lblRac.Size = new Size(211, 23);
        lblRac.TabIndex = 12;
        lblRac.Text = "Rác (₫)";
        // 
        // numRac
        // 
        numRac.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
        numRac.Location = new Point(252, 244);
        numRac.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numRac.Name = "numRac";
        numRac.Size = new Size(208, 36);
        numRac.TabIndex = 13;
        numRac.ThousandsSeparator = true;
        // 
        // lblQuanLy
        // 
        lblQuanLy.Location = new Point(477, 218);
        lblQuanLy.Name = "lblQuanLy";
        lblQuanLy.Size = new Size(211, 23);
        lblQuanLy.TabIndex = 14;
        lblQuanLy.Text = "Quản lý (₫)";
        // 
        // numQuanLy
        // 
        numQuanLy.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
        numQuanLy.Location = new Point(480, 244);
        numQuanLy.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numQuanLy.Name = "numQuanLy";
        numQuanLy.Size = new Size(208, 36);
        numQuanLy.TabIndex = 15;
        numQuanLy.ThousandsSeparator = true;
        // 
        // txtPhiKhac
        // 
        txtPhiKhac.BackColor = Color.AliceBlue;
        txtPhiKhac.BorderStyle = BorderStyle.None;
        txtPhiKhac.Location = new Point(24, 316);
        txtPhiKhac.Multiline = true;
        txtPhiKhac.Name = "txtPhiKhac";
        txtPhiKhac.ReadOnly = true;
        txtPhiKhac.ScrollBars = ScrollBars.Vertical;
        txtPhiKhac.Size = new Size(664, 64);
        txtPhiKhac.TabIndex = 16;
        // 
        // lblHieuLuc
        // 
        lblHieuLuc.Location = new Point(21, 392);
        lblHieuLuc.Name = "lblHieuLuc";
        lblHieuLuc.Size = new Size(323, 23);
        lblHieuLuc.TabIndex = 17;
        lblHieuLuc.Text = "Giá mới có hiệu lực từ";
        // 
        // dtpHieuLuc
        // 
        dtpHieuLuc.Location = new Point(24, 418);
        dtpHieuLuc.Name = "dtpHieuLuc";
        dtpHieuLuc.Size = new Size(320, 36);
        dtpHieuLuc.TabIndex = 18;
        // 
        // lblNgayLap
        // 
        lblNgayLap.Location = new Point(365, 392);
        lblNgayLap.Name = "lblNgayLap";
        lblNgayLap.Size = new Size(323, 23);
        lblNgayLap.TabIndex = 19;
        lblNgayLap.Text = "Ngày lập hóa đơn hàng tháng (1–28)";
        // 
        // btnDong
        // 
        btnDong.DialogResult = DialogResult.Cancel;
        btnDong.Location = new Point(405, 475);
        btnDong.Margin = new Padding(0);
        btnDong.Name = "btnDong";
        btnDong.Radius = 5;
        btnDong.Size = new Size(97, 44);
        btnDong.TabIndex = 21;
        btnDong.Text = "Đóng";
        btnDong.Click += btnDong_Click;
        // 
        // btnLuu
        // 
        btnLuu.Location = new Point(502, 475);
        btnLuu.Margin = new Padding(0);
        btnLuu.Name = "btnLuu";
        btnLuu.Radius = 5;
        btnLuu.Size = new Size(190, 44);
        btnLuu.TabIndex = 22;
        btnLuu.Text = "Thêm bảng giá mới";
        btnLuu.Type = AntdUI.TTypeMini.Primary;
        btnLuu.Click += btnLuu_Click;
        // 
        // btnXoa
        // 
        btnXoa.Location = new Point(20, 475);
        btnXoa.Name = "btnXoa";
        btnXoa.Radius = 5;
        btnXoa.Size = new Size(140, 44);
        btnXoa.TabIndex = 25;
        btnXoa.Text = "Xóa bảng giá";
        btnXoa.Type = AntdUI.TTypeMini.Error;
        btnXoa.Visible = false;
        btnXoa.Click += btnXoa_Click;
        // 
        // numNgayLap
        // 
        numNgayLap.Location = new Point(368, 418);
        numNgayLap.Name = "numNgayLap";
        numNgayLap.Size = new Size(320, 36);
        numNgayLap.TabIndex = 23;
        // 
        // label1
        // 
        label1.Location = new Point(21, 290);
        label1.Name = "label1";
        label1.Size = new Size(300, 23);
        label1.TabIndex = 24;
        label1.Text = "Phí khác";
        // 
        // FrmBangGia
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScroll = true;
        BackColor = Color.White;
        CancelButton = btnDong;
        ClientSize = new Size(712, 540);
        Controls.Add(label1);
        Controls.Add(numNgayLap);
        Controls.Add(lblTen);
        Controls.Add(lblMoTa);
        Controls.Add(cboBangGia);
        Controls.Add(chkKeThua);
        Controls.Add(lblDien);
        Controls.Add(numDien);
        Controls.Add(lblNuoc);
        Controls.Add(numNuoc);
        Controls.Add(lblDichVu);
        Controls.Add(numDichVu);
        Controls.Add(lblInternet);
        Controls.Add(numInternet);
        Controls.Add(lblRac);
        Controls.Add(numRac);
        Controls.Add(lblQuanLy);
        Controls.Add(numQuanLy);
        Controls.Add(txtPhiKhac);
        Controls.Add(lblHieuLuc);
        Controls.Add(dtpHieuLuc);
        Controls.Add(lblNgayLap);
        Controls.Add(btnDong);
        Controls.Add(btnLuu);
        Controls.Add(btnXoa);
        Font = new Font("Segoe UI", 10F);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "FrmBangGia";
        StartPosition = FormStartPosition.CenterParent;
        Text = "Chi tiết bảng giá";
        ((System.ComponentModel.ISupportInitialize)numDien).EndInit();
        ((System.ComponentModel.ISupportInitialize)numNuoc).EndInit();
        ((System.ComponentModel.ISupportInitialize)numDichVu).EndInit();
        ((System.ComponentModel.ISupportInitialize)numInternet).EndInit();
        ((System.ComponentModel.ISupportInitialize)numRac).EndInit();
        ((System.ComponentModel.ISupportInitialize)numQuanLy).EndInit();
        ((System.ComponentModel.ISupportInitialize)numNgayLap).EndInit();
        ResumeLayout(false);
        PerformLayout();
    }

    private Label label1;
}
