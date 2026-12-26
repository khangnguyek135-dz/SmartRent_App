namespace SmartRent.WinForms;

partial class FrmNhanPhong
{
    private Label lblKhach;
    private SelectBox cboKhach;
    private Label lblPhong;
    private SelectBox cboPhong;
    private Label lblNgay;
    private DateBox dtpNgay;
    private Label lblThang;
    private NumberBox numThang;
    private Label lblGia;
    private NumberBox numGia;
    private Label lblCoc;
    private NumberBox numCoc;
    private Label lblPhi;
    private NumberBox numPhi;
    private Label lblNgayThanhToan;
    private NumberBox numNgay;
    private Label lblDien;
    private NumberBox numDien;
    private Label lblNuoc;
    private NumberBox numNuoc;
    private Label lblDaNhan;
    private NumberBox numDaNhan;
    private Label lblHopDong;
    private SelectBox cboHopDong;
    private AntdUI.Button btnHuy;
    private AntdUI.Button btnLuu;

    private void InitializeComponent()
    {
        lblKhach = new Label();
        cboKhach = new SelectBox();
        lblPhong = new Label();
        cboPhong = new SelectBox();
        lblNgay = new Label();
        dtpNgay = new DateBox();
        lblThang = new Label();
        numThang = new NumberBox();
        lblGia = new Label();
        numGia = new NumberBox();
        lblCoc = new Label();
        numCoc = new NumberBox();
        lblPhi = new Label();
        numPhi = new NumberBox();
        lblNgayThanhToan = new Label();
        numNgay = new NumberBox();
        lblDien = new Label();
        numDien = new NumberBox();
        lblNuoc = new Label();
        numNuoc = new NumberBox();
        lblDaNhan = new Label();
        numDaNhan = new NumberBox();
        lblHopDong = new Label();
        cboHopDong = new SelectBox();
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
        lblKhach.Location = new Point(21, 12);
        lblKhach.Name = "lblKhach";
        lblKhach.Size = new Size(323, 23);
        lblKhach.TabIndex = 0;
        lblKhach.Text = "Khách thuê";
        lblKhach.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboKhach
        // 
        cboKhach.Location = new Point(24, 38);
        cboKhach.Name = "cboKhach";
        cboKhach.Size = new Size(320, 36);
        cboKhach.TabIndex = 1;
        // 
        // lblPhong
        // 
        lblPhong.Location = new Point(365, 12);
        lblPhong.Name = "lblPhong";
        lblPhong.Size = new Size(323, 23);
        lblPhong.TabIndex = 2;
        lblPhong.Text = "Phòng trống";
        lblPhong.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboPhong
        // 
        cboPhong.Location = new Point(368, 38);
        cboPhong.Name = "cboPhong";
        cboPhong.Size = new Size(320, 36);
        cboPhong.TabIndex = 3;
        // 
        // lblNgay
        // 
        lblNgay.Location = new Point(21, 84);
        lblNgay.Name = "lblNgay";
        lblNgay.Size = new Size(323, 23);
        lblNgay.TabIndex = 4;
        lblNgay.Text = "Ngày bắt đầu";
        lblNgay.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // dtpNgay
        // 
        dtpNgay.Location = new Point(24, 110);
        dtpNgay.Name = "dtpNgay";
        dtpNgay.Size = new Size(320, 36);
        dtpNgay.TabIndex = 5;
        // 
        // lblThang
        // 
        lblThang.Location = new Point(365, 84);
        lblThang.Name = "lblThang";
        lblThang.Size = new Size(323, 23);
        lblThang.TabIndex = 6;
        lblThang.Text = "Thời hạn (tháng)";
        lblThang.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numThang
        // 
        numThang.Location = new Point(368, 110);
        numThang.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        numThang.Maximum = new decimal(new int[] { 60, 0, 0, 0 });
        numThang.Name = "numThang";
        numThang.Size = new Size(320, 36);
        numThang.TabIndex = 7;
        numThang.ThousandsSeparator = true;
        // 
        // lblGia
        // 
        lblGia.Location = new Point(21, 156);
        lblGia.Name = "lblGia";
        lblGia.Size = new Size(323, 23);
        lblGia.TabIndex = 8;
        lblGia.Text = "Giá thuê tháng (₫)";
        lblGia.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numGia
        // 
        numGia.Location = new Point(24, 182);
        numGia.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numGia.Name = "numGia";
        numGia.Size = new Size(320, 36);
        numGia.TabIndex = 9;
        numGia.ThousandsSeparator = true;
        // 
        // lblCoc
        // 
        lblCoc.Location = new Point(365, 156);
        lblCoc.Name = "lblCoc";
        lblCoc.Size = new Size(323, 23);
        lblCoc.TabIndex = 10;
        lblCoc.Text = "Tiền cọc thỏa thuận (₫)";
        lblCoc.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numCoc
        // 
        numCoc.Location = new Point(368, 182);
        numCoc.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numCoc.Name = "numCoc";
        numCoc.Size = new Size(320, 36);
        numCoc.TabIndex = 11;
        numCoc.ThousandsSeparator = true;
        // 
        // lblPhi
        // 
        lblPhi.Location = new Point(21, 228);
        lblPhi.Name = "lblPhi";
        lblPhi.Size = new Size(323, 23);
        lblPhi.TabIndex = 12;
        lblPhi.Text = "Phí dịch vụ (₫)";
        lblPhi.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numPhi
        // 
        numPhi.Location = new Point(24, 254);
        numPhi.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numPhi.Name = "numPhi";
        numPhi.Size = new Size(320, 36);
        numPhi.TabIndex = 13;
        numPhi.ThousandsSeparator = true;
        // 
        // lblNgayThanhToan
        // 
        lblNgayThanhToan.Location = new Point(365, 228);
        lblNgayThanhToan.Name = "lblNgayThanhToan";
        lblNgayThanhToan.Size = new Size(323, 23);
        lblNgayThanhToan.TabIndex = 14;
        lblNgayThanhToan.Text = "Ngày thanh toán";
        lblNgayThanhToan.TextAlign = ContentAlignment.MiddleLeft;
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
        lblDien.Text = "Điện khi bàn giao";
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
        lblNuoc.Text = "Nước khi bàn giao";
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
        // lblDaNhan
        // 
        lblDaNhan.Location = new Point(21, 372);
        lblDaNhan.Name = "lblDaNhan";
        lblDaNhan.Size = new Size(323, 23);
        lblDaNhan.TabIndex = 20;
        lblDaNhan.Text = "Cọc đã nhận bằng tiền mặt (₫)";
        lblDaNhan.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numDaNhan
        // 
        numDaNhan.Location = new Point(24, 398);
        numDaNhan.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDaNhan.Name = "numDaNhan";
        numDaNhan.Size = new Size(320, 36);
        numDaNhan.TabIndex = 21;
        numDaNhan.ThousandsSeparator = true;
        // 
        // lblHopDong
        // 
        lblHopDong.Location = new Point(365, 372);
        lblHopDong.Name = "lblHopDong";
        lblHopDong.Size = new Size(323, 23);
        lblHopDong.TabIndex = 22;
        lblHopDong.Text = "Hợp đồng";
        lblHopDong.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboHopDong
        // 
        cboHopDong.Location = new Point(368, 398);
        cboHopDong.Name = "cboHopDong";
        cboHopDong.Size = new Size(320, 36);
        cboHopDong.TabIndex = 23;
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
        // FrmNhanPhong
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(712, 520);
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
        MinimizeBox = false;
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

