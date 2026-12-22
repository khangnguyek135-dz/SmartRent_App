namespace SmartRent.WinForms;

partial class FrmNhanPhong
{
    private Label lblKhach;
    private ComboBox cboKhach;
    private Label lblPhong;
    private ComboBox cboPhong;
    private Label lblNgay;
    private DateTimePicker dtpNgay;
    private Label lblThang;
    private NumericUpDown numThang;
    private Label lblGia;
    private NumericUpDown numGia;
    private Label lblCoc;
    private NumericUpDown numCoc;
    private Label lblPhi;
    private NumericUpDown numPhi;
    private Label lblNgayThanhToan;
    private NumericUpDown numNgay;
    private Label lblDien;
    private NumericUpDown numDien;
    private Label lblNuoc;
    private NumericUpDown numNuoc;
    private Label lblDaNhan;
    private NumericUpDown numDaNhan;
    private Label lblHopDong;
    private ComboBox cboHopDong;
    private AntdUI.Button btnHuy;
    private AntdUI.Button btnLuu;

    private void InitializeComponent()
    {
        lblKhach = new Label();
        cboKhach = new ComboBox();
        lblPhong = new Label();
        cboPhong = new ComboBox();
        lblNgay = new Label();
        dtpNgay = new DateTimePicker();
        lblThang = new Label();
        numThang = new NumericUpDown();
        lblGia = new Label();
        numGia = new NumericUpDown();
        lblCoc = new Label();
        numCoc = new NumericUpDown();
        lblPhi = new Label();
        numPhi = new NumericUpDown();
        lblNgayThanhToan = new Label();
        numNgay = new NumericUpDown();
        lblDien = new Label();
        numDien = new NumericUpDown();
        lblNuoc = new Label();
        numNuoc = new NumericUpDown();
        lblDaNhan = new Label();
        numDaNhan = new NumericUpDown();
        lblHopDong = new Label();
        cboHopDong = new ComboBox();
        btnHuy = new AntdUI.Button();
        btnLuu = new AntdUI.Button();
        ((System.ComponentModel.ISupportInitialize)numThang).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numGia).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numCoc).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numPhi).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numNgay).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numDien).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numNuoc).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numDaNhan).BeginInit();
        SuspendLayout();
        // 
        // lblKhach
        // 
        lblKhach.Location = new Point(24, 12);
        lblKhach.Name = "lblKhach";
        lblKhach.Size = new Size(322, 44);
        lblKhach.TabIndex = 0;
        lblKhach.Text = "Khách thuê";
        lblKhach.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboKhach
        // 
        cboKhach.DropDownStyle = ComboBoxStyle.DropDownList;
        cboKhach.Location = new Point(31, 59);
        cboKhach.Name = "cboKhach";
        cboKhach.Size = new Size(317, 45);
        cboKhach.TabIndex = 1;
        // 
        // lblPhong
        // 
        lblPhong.Location = new Point(417, 12);
        lblPhong.Name = "lblPhong";
        lblPhong.Size = new Size(322, 44);
        lblPhong.TabIndex = 2;
        lblPhong.Text = "Phòng trống";
        lblPhong.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboPhong
        // 
        cboPhong.DropDownStyle = ComboBoxStyle.DropDownList;
        cboPhong.Location = new Point(417, 59);
        cboPhong.Name = "cboPhong";
        cboPhong.Size = new Size(317, 45);
        cboPhong.TabIndex = 3;
        // 
        // lblNgay
        // 
        lblNgay.Location = new Point(26, 119);
        lblNgay.Name = "lblNgay";
        lblNgay.Size = new Size(322, 46);
        lblNgay.TabIndex = 4;
        lblNgay.Text = "Ngày bắt đầu";
        lblNgay.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // dtpNgay
        // 
        dtpNgay.Format = DateTimePickerFormat.Short;
        dtpNgay.Location = new Point(31, 168);
        dtpNgay.Name = "dtpNgay";
        dtpNgay.Size = new Size(317, 43);
        dtpNgay.TabIndex = 5;
        // 
        // lblThang
        // 
        lblThang.Location = new Point(417, 119);
        lblThang.Name = "lblThang";
        lblThang.Size = new Size(322, 46);
        lblThang.TabIndex = 6;
        lblThang.Text = "Thời hạn (tháng)";
        lblThang.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numThang
        // 
        numThang.Location = new Point(417, 168);
        numThang.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numThang.Name = "numThang";
        numThang.Size = new Size(317, 43);
        numThang.TabIndex = 7;
        numThang.ThousandsSeparator = true;
        // 
        // lblGia
        // 
        lblGia.Location = new Point(31, 228);
        lblGia.Name = "lblGia";
        lblGia.Size = new Size(317, 46);
        lblGia.TabIndex = 8;
        lblGia.Text = "Giá thuê tháng (₫)";
        lblGia.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numGia
        // 
        numGia.Location = new Point(31, 277);
        numGia.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numGia.Name = "numGia";
        numGia.Size = new Size(317, 43);
        numGia.TabIndex = 9;
        numGia.ThousandsSeparator = true;
        // 
        // lblCoc
        // 
        lblCoc.Location = new Point(417, 228);
        lblCoc.Name = "lblCoc";
        lblCoc.Size = new Size(317, 46);
        lblCoc.TabIndex = 10;
        lblCoc.Text = "Tiền cọc thỏa thuận (₫)";
        lblCoc.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numCoc
        // 
        numCoc.Location = new Point(417, 277);
        numCoc.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numCoc.Name = "numCoc";
        numCoc.Size = new Size(317, 43);
        numCoc.TabIndex = 11;
        numCoc.ThousandsSeparator = true;
        // 
        // lblPhi
        // 
        lblPhi.Location = new Point(28, 343);
        lblPhi.Name = "lblPhi";
        lblPhi.Size = new Size(320, 41);
        lblPhi.TabIndex = 12;
        lblPhi.Text = "Phí dịch vụ (₫)";
        lblPhi.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numPhi
        // 
        numPhi.Location = new Point(33, 387);
        numPhi.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numPhi.Name = "numPhi";
        numPhi.Size = new Size(317, 43);
        numPhi.TabIndex = 13;
        numPhi.ThousandsSeparator = true;
        // 
        // lblNgayThanhToan
        // 
        lblNgayThanhToan.Location = new Point(417, 343);
        lblNgayThanhToan.Name = "lblNgayThanhToan";
        lblNgayThanhToan.Size = new Size(317, 41);
        lblNgayThanhToan.TabIndex = 14;
        lblNgayThanhToan.Text = "Ngày thanh toán";
        lblNgayThanhToan.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numNgay
        // 
        numNgay.Location = new Point(417, 387);
        numNgay.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numNgay.Name = "numNgay";
        numNgay.Size = new Size(317, 43);
        numNgay.TabIndex = 15;
        numNgay.ThousandsSeparator = true;
        // 
        // lblDien
        // 
        lblDien.Location = new Point(33, 453);
        lblDien.Name = "lblDien";
        lblDien.Size = new Size(316, 43);
        lblDien.TabIndex = 16;
        lblDien.Text = "Điện khi bàn giao";
        lblDien.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numDien
        // 
        numDien.Location = new Point(33, 499);
        numDien.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDien.Name = "numDien";
        numDien.Size = new Size(317, 43);
        numDien.TabIndex = 17;
        numDien.ThousandsSeparator = true;
        // 
        // lblNuoc
        // 
        lblNuoc.Location = new Point(417, 453);
        lblNuoc.Name = "lblNuoc";
        lblNuoc.Size = new Size(317, 43);
        lblNuoc.TabIndex = 18;
        lblNuoc.Text = "Nước khi bàn giao";
        lblNuoc.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numNuoc
        // 
        numNuoc.Location = new Point(417, 499);
        numNuoc.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numNuoc.Name = "numNuoc";
        numNuoc.Size = new Size(317, 43);
        numNuoc.TabIndex = 19;
        numNuoc.ThousandsSeparator = true;
        // 
        // lblDaNhan
        // 
        lblDaNhan.Location = new Point(33, 561);
        lblDaNhan.Name = "lblDaNhan";
        lblDaNhan.Size = new Size(317, 42);
        lblDaNhan.TabIndex = 20;
        lblDaNhan.Text = "Cọc đã nhận bằng tiền mặt (₫)";
        lblDaNhan.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numDaNhan
        // 
        numDaNhan.Location = new Point(33, 608);
        numDaNhan.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDaNhan.Name = "numDaNhan";
        numDaNhan.Size = new Size(317, 43);
        numDaNhan.TabIndex = 21;
        numDaNhan.ThousandsSeparator = true;
        // 
        // lblHopDong
        // 
        lblHopDong.Location = new Point(417, 561);
        lblHopDong.Name = "lblHopDong";
        lblHopDong.Size = new Size(317, 42);
        lblHopDong.TabIndex = 22;
        lblHopDong.Text = "Hợp đồng";
        lblHopDong.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboHopDong
        // 
        cboHopDong.DropDownStyle = ComboBoxStyle.DropDownList;
        cboHopDong.Location = new Point(417, 606);
        cboHopDong.Name = "cboHopDong";
        cboHopDong.Size = new Size(317, 45);
        cboHopDong.TabIndex = 23;
        // 
        // btnHuy
        // 
        btnHuy.Location = new Point(470, 683);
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
        btnLuu.Location = new Point(589, 669);
        btnLuu.Name = "btnLuu";
        btnLuu.Radius = 5;
        btnLuu.Size = new Size(153, 73);
        btnLuu.TabIndex = 25;
        btnLuu.Text = "Lưu";
        btnLuu.Type = AntdUI.TTypeMini.Primary;
        btnLuu.Click += btnLuu_Click;
        // 
        // FrmNhanPhong
        // 
        AutoScaleDimensions = new SizeF(192F, 192F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(769, 759);
        Controls.Add(lblKhach);
        Controls.Add(cboKhach);
        Controls.Add(lblPhong);
        Controls.Add(cboPhong);
        Controls.Add(lblNgay);
        Controls.Add(dtpNgay);
        Controls.Add(lblThang);
        Controls.Add(numThang);
        Controls.Add(lblGia);
        Controls.Add(numGia);
        Controls.Add(lblCoc);
        Controls.Add(numCoc);
        Controls.Add(lblPhi);
        Controls.Add(numPhi);
        Controls.Add(lblNgayThanhToan);
        Controls.Add(numNgay);
        Controls.Add(lblDien);
        Controls.Add(numDien);
        Controls.Add(lblNuoc);
        Controls.Add(numNuoc);
        Controls.Add(lblDaNhan);
        Controls.Add(numDaNhan);
        Controls.Add(lblHopDong);
        Controls.Add(cboHopDong);
        Controls.Add(btnHuy);
        Controls.Add(btnLuu);
        Font = new Font("Segoe UI", 10F);
        ForeColor = Color.FromArgb(30, 50, 78);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        Name = "FrmNhanPhong";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Nhận phòng";
        Load += FrmNhanPhong_Load;
        ((System.ComponentModel.ISupportInitialize)numThang).EndInit();
        ((System.ComponentModel.ISupportInitialize)numGia).EndInit();
        ((System.ComponentModel.ISupportInitialize)numCoc).EndInit();
        ((System.ComponentModel.ISupportInitialize)numPhi).EndInit();
        ((System.ComponentModel.ISupportInitialize)numNgay).EndInit();
        ((System.ComponentModel.ISupportInitialize)numDien).EndInit();
        ((System.ComponentModel.ISupportInitialize)numNuoc).EndInit();
        ((System.ComponentModel.ISupportInitialize)numDaNhan).EndInit();
        ResumeLayout(false);
    }
}

