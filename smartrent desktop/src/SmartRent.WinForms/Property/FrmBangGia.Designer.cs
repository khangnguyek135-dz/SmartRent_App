namespace SmartRent.WinForms;

partial class FrmBangGia
{
    private Label lblTen;
    private Label lblMoTa;
    private ComboBox cboBangGia;
    private CheckBox chkKeThua;
    private Label lblDien;
    private NumericUpDown numDien;
    private Label lblNuoc;
    private NumericUpDown numNuoc;
    private Label lblDichVu;
    private NumericUpDown numDichVu;
    private Label lblInternet;
    private NumericUpDown numInternet;
    private Label lblRac;
    private NumericUpDown numRac;
    private Label lblQuanLy;
    private NumericUpDown numQuanLy;
    private TextBox txtPhiKhac;
    private Label lblHieuLuc;
    private DateTimePicker dtpHieuLuc;
    private Label lblNgayLap;
    private NumericUpDown numNgayLap;
    private AntdUI.Button btnDong;
    private AntdUI.Button btnLuu;
    private AntdUI.Button btnXoa;
    private void InitializeComponent()
    {
        lblTen = new Label();
        lblMoTa = new Label();
        cboBangGia = new ComboBox();
        chkKeThua = new CheckBox();
        lblDien = new Label();
        numDien = new NumericUpDown();
        lblNuoc = new Label();
        numNuoc = new NumericUpDown();
        lblDichVu = new Label();
        numDichVu = new NumericUpDown();
        lblInternet = new Label();
        numInternet = new NumericUpDown();
        lblRac = new Label();
        numRac = new NumericUpDown();
        lblQuanLy = new Label();
        numQuanLy = new NumericUpDown();
        txtPhiKhac = new TextBox();
        lblHieuLuc = new Label();
        dtpHieuLuc = new DateTimePicker();
        lblNgayLap = new Label();
        btnDong = new AntdUI.Button();
        btnLuu = new AntdUI.Button();
        btnXoa = new AntdUI.Button();
        numNgayLap = new NumericUpDown();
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
        lblTen.Location = new Point(21, 22);
        lblTen.Name = "lblTen";
        lblTen.Size = new Size(620, 50);
        lblTen.TabIndex = 0;
        lblTen.Text = "Bảng giá cơ sở";
        // 
        // lblMoTa
        // 
        lblMoTa.Location = new Point(26, 72);
        lblMoTa.Name = "lblMoTa";
        lblMoTa.Size = new Size(707, 48);
        lblMoTa.TabIndex = 1;
        lblMoTa.Text = "Áp dụng cho các phòng dùng giá theo cơ sở";
        // 
        // cboBangGia
        // 
        cboBangGia.DropDownStyle = ComboBoxStyle.DropDownList;
        cboBangGia.Location = new Point(30, 208);
        cboBangGia.Name = "cboBangGia";
        cboBangGia.Size = new Size(703, 45);
        cboBangGia.TabIndex = 2;
        // 
        // chkKeThua
        // 
        chkKeThua.Location = new Point(31, 140);
        chkKeThua.Name = "chkKeThua";
        chkKeThua.Size = new Size(612, 53);
        chkKeThua.TabIndex = 3;
        chkKeThua.Text = "Tự động dùng bảng giá của cơ sở";
        // 
        // lblDien
        // 
        lblDien.Location = new Point(30, 300);
        lblDien.Name = "lblDien";
        lblDien.Size = new Size(190, 44);
        lblDien.TabIndex = 4;
        lblDien.Text = "Điện / kWh (₫)";
        // 
        // numDien
        // 
        numDien.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
        numDien.Location = new Point(30, 347);
        numDien.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDien.Name = "numDien";
        numDien.Size = new Size(192, 43);
        numDien.TabIndex = 5;
        numDien.ThousandsSeparator = true;
        // 
        // lblNuoc
        // 
        lblNuoc.Location = new Point(290, 300);
        lblNuoc.Name = "lblNuoc";
        lblNuoc.Size = new Size(190, 44);
        lblNuoc.TabIndex = 6;
        lblNuoc.Text = "Nước / m³ (₫)";
        // 
        // numNuoc
        // 
        numNuoc.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
        numNuoc.Location = new Point(291, 347);
        numNuoc.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numNuoc.Name = "numNuoc";
        numNuoc.Size = new Size(190, 43);
        numNuoc.TabIndex = 7;
        numNuoc.ThousandsSeparator = true;
        // 
        // lblDichVu
        // 
        lblDichVu.Location = new Point(543, 300);
        lblDichVu.Name = "lblDichVu";
        lblDichVu.Size = new Size(190, 44);
        lblDichVu.TabIndex = 8;
        lblDichVu.Text = "Dịch vụ (₫)";
        // 
        // numDichVu
        // 
        numDichVu.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
        numDichVu.Location = new Point(544, 347);
        numDichVu.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDichVu.Name = "numDichVu";
        numDichVu.Size = new Size(190, 43);
        numDichVu.TabIndex = 9;
        numDichVu.ThousandsSeparator = true;
        // 
        // lblInternet
        // 
        lblInternet.Location = new Point(32, 435);
        lblInternet.Name = "lblInternet";
        lblInternet.Size = new Size(190, 37);
        lblInternet.TabIndex = 10;
        lblInternet.Text = "Internet (₫)";
        // 
        // numInternet
        // 
        numInternet.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
        numInternet.Location = new Point(32, 481);
        numInternet.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numInternet.Name = "numInternet";
        numInternet.Size = new Size(190, 43);
        numInternet.TabIndex = 11;
        numInternet.ThousandsSeparator = true;
        // 
        // lblRac
        // 
        lblRac.Location = new Point(291, 435);
        lblRac.Name = "lblRac";
        lblRac.Size = new Size(190, 37);
        lblRac.TabIndex = 12;
        lblRac.Text = "Rác (₫)";
        // 
        // numRac
        // 
        numRac.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
        numRac.Location = new Point(291, 481);
        numRac.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numRac.Name = "numRac";
        numRac.Size = new Size(190, 43);
        numRac.TabIndex = 13;
        numRac.ThousandsSeparator = true;
        // 
        // lblQuanLy
        // 
        lblQuanLy.Location = new Point(544, 435);
        lblQuanLy.Name = "lblQuanLy";
        lblQuanLy.Size = new Size(190, 37);
        lblQuanLy.TabIndex = 14;
        lblQuanLy.Text = "Quản lý (₫)";
        // 
        // numQuanLy
        // 
        numQuanLy.Increment = new decimal(new int[] { 1000, 0, 0, 0 });
        numQuanLy.Location = new Point(544, 481);
        numQuanLy.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numQuanLy.Name = "numQuanLy";
        numQuanLy.Size = new Size(190, 43);
        numQuanLy.TabIndex = 15;
        numQuanLy.ThousandsSeparator = true;
        // 
        // txtPhiKhac
        // 
        txtPhiKhac.BackColor = Color.AliceBlue;
        txtPhiKhac.BorderStyle = BorderStyle.None;
        txtPhiKhac.Location = new Point(30, 612);
        txtPhiKhac.Multiline = true;
        txtPhiKhac.Name = "txtPhiKhac";
        txtPhiKhac.ReadOnly = true;
        txtPhiKhac.ScrollBars = ScrollBars.Vertical;
        txtPhiKhac.Size = new Size(705, 99);
        txtPhiKhac.TabIndex = 16;
        // 
        // lblHieuLuc
        // 
        lblHieuLuc.Location = new Point(30, 742);
        lblHieuLuc.Name = "lblHieuLuc";
        lblHieuLuc.Size = new Size(250, 50);
        lblHieuLuc.TabIndex = 17;
        lblHieuLuc.Text = "Giá mới có hiệu lực từ";
        // 
        // dtpHieuLuc
        // 
        dtpHieuLuc.CustomFormat = "dd/MM/yyyy";
        dtpHieuLuc.Format = DateTimePickerFormat.Custom;
        dtpHieuLuc.Location = new Point(29, 792);
        dtpHieuLuc.Name = "dtpHieuLuc";
        dtpHieuLuc.Size = new Size(190, 43);
        dtpHieuLuc.TabIndex = 18;
        // 
        // lblNgayLap
        // 
        lblNgayLap.Location = new Point(435, 742);
        lblNgayLap.Name = "lblNgayLap";
        lblNgayLap.Size = new Size(300, 50);
        lblNgayLap.TabIndex = 19;
        lblNgayLap.Text = "Ngày lập hóa đơn hàng tháng (1–28)";
        // 
        // btnDong
        // 
        btnDong.DialogResult = DialogResult.Cancel;
        btnDong.Location = new Point(111, 896);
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
        btnLuu.Location = new Point(448, 884);
        btnLuu.Margin = new Padding(0);
        btnLuu.Name = "btnLuu";
        btnLuu.Radius = 5;
        btnLuu.Size = new Size(298, 65);
        btnLuu.TabIndex = 22;
        btnLuu.Text = "Thêm bảng giá mới";
        btnLuu.Type = AntdUI.TTypeMini.Primary;
        btnLuu.Click += btnLuu_Click;
        // 
        // btnXoa
        // 
        btnXoa.Location = new Point(229, 884);
        btnXoa.Name = "btnXoa";
        btnXoa.Radius = 5;
        btnXoa.Size = new Size(203, 65);
        btnXoa.TabIndex = 25;
        btnXoa.Text = "Xóa bảng giá";
        btnXoa.Type = AntdUI.TTypeMini.Error;
        btnXoa.Visible = false;
        btnXoa.Click += btnXoa_Click;
        // 
        // numNgayLap
        // 
        numNgayLap.Location = new Point(496, 795);
        numNgayLap.Name = "numNgayLap";
        numNgayLap.Size = new Size(240, 43);
        numNgayLap.TabIndex = 23;
        // 
        // label1
        // 
        label1.AutoSize = true;
        label1.Location = new Point(32, 555);
        label1.Name = "label1";
        label1.Size = new Size(115, 37);
        label1.TabIndex = 24;
        label1.Text = "Phí khác";
        // 
        // FrmBangGia
        // 
        AutoScaleDimensions = new SizeF(192F, 192F);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScroll = true;
        BackColor = Color.White;
        CancelButton = btnDong;
        ClientSize = new Size(770, 976);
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
