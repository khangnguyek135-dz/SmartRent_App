namespace SmartRent.WinForms;

partial class FrmChuyenPhong
{
    private Label lblPhong;
    private SelectBox cboPhong;
    private Label lblNgay;
    private DateBox dtpNgay;
    private Label lblDienCu;
    private NumberBox numDienCu;
    private Label lblNuocCu;
    private NumberBox numNuocCu;
    private Label lblDienMoi;
    private NumberBox numDienMoi;
    private Label lblNuocMoi;
    private NumberBox numNuocMoi;
    private Label lblGia;
    private NumberBox numGia;
    private Label lblCoc;
    private NumberBox numCoc;
    private Label lblThu;
    private NumberBox numThu;
    private Label lblThang;
    private NumberBox numThang;
    private Label lblPhi;
    private NumberBox numPhi;
    private Label lblNgayThu;
    private NumberBox numNgayThu;
    private AntdUI.Button btnHuy;
    private AntdUI.Button btnLuu;

    private void InitializeComponent()
    {
        lblPhong = new Label();
        cboPhong = new SelectBox();
        lblNgay = new Label();
        dtpNgay = new DateBox();
        lblDienCu = new Label();
        numDienCu = new NumberBox();
        lblNuocCu = new Label();
        numNuocCu = new NumberBox();
        lblDienMoi = new Label();
        numDienMoi = new NumberBox();
        lblNuocMoi = new Label();
        numNuocMoi = new NumberBox();
        lblGia = new Label();
        numGia = new NumberBox();
        lblCoc = new Label();
        numCoc = new NumberBox();
        lblThu = new Label();
        numThu = new NumberBox();
        lblThang = new Label();
        numThang = new NumberBox();
        lblPhi = new Label();
        numPhi = new NumberBox();
        lblNgayThu = new Label();
        numNgayThu = new NumberBox();
        btnHuy = new AntdUI.Button();
        btnLuu = new AntdUI.Button();
        ((System.ComponentModel.ISupportInitialize)numDienCu).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numNuocCu).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numDienMoi).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numNuocMoi).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numGia).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numCoc).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numThu).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numThang).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numPhi).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numNgayThu).BeginInit();
        SuspendLayout();
        // 
        // lblPhong
        // 
        lblPhong.Location = new Point(21, 12);
        lblPhong.Name = "lblPhong";
        lblPhong.Size = new Size(323, 23);
        lblPhong.TabIndex = 0;
        lblPhong.Text = "Phòng mới";
        lblPhong.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboPhong
        // 
        cboPhong.Location = new Point(24, 38);
        cboPhong.Name = "cboPhong";
        cboPhong.Size = new Size(320, 36);
        cboPhong.TabIndex = 1;
        // 
        // lblNgay
        // 
        lblNgay.Location = new Point(365, 12);
        lblNgay.Name = "lblNgay";
        lblNgay.Size = new Size(323, 23);
        lblNgay.TabIndex = 2;
        lblNgay.Text = "Ngày chuyển";
        lblNgay.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // dtpNgay
        // 
        dtpNgay.Location = new Point(368, 38);
        dtpNgay.Name = "dtpNgay";
        dtpNgay.Size = new Size(320, 36);
        dtpNgay.TabIndex = 3;
        // 
        // lblDienCu
        // 
        lblDienCu.Location = new Point(21, 84);
        lblDienCu.Name = "lblDienCu";
        lblDienCu.Size = new Size(323, 23);
        lblDienCu.TabIndex = 4;
        lblDienCu.Text = "Điện phòng cũ";
        lblDienCu.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numDienCu
        // 
        numDienCu.Location = new Point(24, 110);
        numDienCu.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDienCu.Name = "numDienCu";
        numDienCu.Size = new Size(320, 36);
        numDienCu.TabIndex = 5;
        numDienCu.ThousandsSeparator = true;
        // 
        // lblNuocCu
        // 
        lblNuocCu.Location = new Point(365, 84);
        lblNuocCu.Name = "lblNuocCu";
        lblNuocCu.Size = new Size(323, 23);
        lblNuocCu.TabIndex = 6;
        lblNuocCu.Text = "Nước phòng cũ";
        lblNuocCu.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numNuocCu
        // 
        numNuocCu.Location = new Point(368, 110);
        numNuocCu.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numNuocCu.Name = "numNuocCu";
        numNuocCu.Size = new Size(320, 36);
        numNuocCu.TabIndex = 7;
        numNuocCu.ThousandsSeparator = true;
        // 
        // lblDienMoi
        // 
        lblDienMoi.Location = new Point(21, 156);
        lblDienMoi.Name = "lblDienMoi";
        lblDienMoi.Size = new Size(323, 23);
        lblDienMoi.TabIndex = 8;
        lblDienMoi.Text = "Điện phòng mới";
        lblDienMoi.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numDienMoi
        // 
        numDienMoi.Location = new Point(24, 182);
        numDienMoi.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDienMoi.Name = "numDienMoi";
        numDienMoi.Size = new Size(320, 36);
        numDienMoi.TabIndex = 9;
        numDienMoi.ThousandsSeparator = true;
        numDienMoi.ValueChanged += numDienMoi_ValueChanged;
        // 
        // lblNuocMoi
        // 
        lblNuocMoi.Location = new Point(365, 156);
        lblNuocMoi.Name = "lblNuocMoi";
        lblNuocMoi.Size = new Size(323, 23);
        lblNuocMoi.TabIndex = 10;
        lblNuocMoi.Text = "Nước phòng mới";
        lblNuocMoi.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numNuocMoi
        // 
        numNuocMoi.Location = new Point(368, 182);
        numNuocMoi.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numNuocMoi.Name = "numNuocMoi";
        numNuocMoi.Size = new Size(320, 36);
        numNuocMoi.TabIndex = 11;
        numNuocMoi.ThousandsSeparator = true;
        // 
        // lblGia
        // 
        lblGia.Location = new Point(21, 228);
        lblGia.Name = "lblGia";
        lblGia.Size = new Size(323, 23);
        lblGia.TabIndex = 12;
        lblGia.Text = "Giá thuê tháng (₫)";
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
        // lblCoc
        // 
        lblCoc.Location = new Point(365, 228);
        lblCoc.Name = "lblCoc";
        lblCoc.Size = new Size(323, 23);
        lblCoc.TabIndex = 14;
        lblCoc.Text = "Cọc yêu cầu (₫)";
        lblCoc.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numCoc
        // 
        numCoc.Location = new Point(368, 254);
        numCoc.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numCoc.Name = "numCoc";
        numCoc.Size = new Size(320, 36);
        numCoc.TabIndex = 15;
        numCoc.ThousandsSeparator = true;
        // 
        // lblThu
        // 
        lblThu.Location = new Point(21, 300);
        lblThu.Name = "lblThu";
        lblThu.Size = new Size(323, 23);
        lblThu.TabIndex = 16;
        lblThu.Text = "Cọc bổ sung bằng tiền mặt (₫)";
        lblThu.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numThu
        // 
        numThu.Location = new Point(24, 326);
        numThu.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numThu.Name = "numThu";
        numThu.Size = new Size(320, 36);
        numThu.TabIndex = 17;
        numThu.ThousandsSeparator = true;
        // 
        // lblThang
        // 
        lblThang.Location = new Point(365, 300);
        lblThang.Name = "lblThang";
        lblThang.Size = new Size(323, 23);
        lblThang.TabIndex = 18;
        lblThang.Text = "Thời hạn hợp đồng mới (tháng)";
        lblThang.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numThang
        // 
        numThang.Location = new Point(368, 326);
        numThang.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        numThang.Maximum = new decimal(new int[] { 60, 0, 0, 0 });
        numThang.Name = "numThang";
        numThang.Size = new Size(320, 36);
        numThang.TabIndex = 19;
        numThang.ThousandsSeparator = true;
        // 
        // lblPhi
        // 
        lblPhi.Location = new Point(21, 372);
        lblPhi.Name = "lblPhi";
        lblPhi.Size = new Size(323, 23);
        lblPhi.TabIndex = 20;
        lblPhi.Text = "Phí dịch vụ (₫)";
        lblPhi.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numPhi
        // 
        numPhi.Location = new Point(24, 398);
        numPhi.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numPhi.Name = "numPhi";
        numPhi.Size = new Size(320, 36);
        numPhi.TabIndex = 21;
        numPhi.ThousandsSeparator = true;
        // 
        // lblNgayThu
        // 
        lblNgayThu.Location = new Point(365, 372);
        lblNgayThu.Name = "lblNgayThu";
        lblNgayThu.Size = new Size(323, 23);
        lblNgayThu.TabIndex = 22;
        lblNgayThu.Text = "Ngày thanh toán";
        lblNgayThu.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numNgayThu
        // 
        numNgayThu.Location = new Point(368, 398);
        numNgayThu.Minimum = new decimal(new int[] { 1, 0, 0, 0 });
        numNgayThu.Maximum = new decimal(new int[] { 28, 0, 0, 0 });
        numNgayThu.Name = "numNgayThu";
        numNgayThu.Size = new Size(320, 36);
        numNgayThu.TabIndex = 23;
        numNgayThu.ThousandsSeparator = true;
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
        // FrmChuyenPhong
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(712, 520);
        Controls.Add(lblPhong);
        Controls.Add(cboPhong);
        Controls.Add(lblNgay);
        Controls.Add(dtpNgay);
        Controls.Add(lblDienCu);
        Controls.Add(numDienCu);
        Controls.Add(lblNuocCu);
        Controls.Add(numNuocCu);
        Controls.Add(lblDienMoi);
        Controls.Add(numDienMoi);
        Controls.Add(lblNuocMoi);
        Controls.Add(numNuocMoi);
        Controls.Add(lblGia);
        Controls.Add(numGia);
        Controls.Add(lblCoc);
        Controls.Add(numCoc);
        Controls.Add(lblThu);
        Controls.Add(numThu);
        Controls.Add(lblThang);
        Controls.Add(numThang);
        Controls.Add(lblPhi);
        Controls.Add(numPhi);
        Controls.Add(lblNgayThu);
        Controls.Add(numNgayThu);
        Controls.Add(btnHuy);
        Controls.Add(btnLuu);
        Font = new Font("Segoe UI", 10F);
        ForeColor = Color.FromArgb(30, 50, 78);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "FrmChuyenPhong";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Chuyển phòng";
        Load += FrmChuyenPhong_Load;
        ((System.ComponentModel.ISupportInitialize)numDienCu).EndInit();
        ((System.ComponentModel.ISupportInitialize)numNuocCu).EndInit();
        ((System.ComponentModel.ISupportInitialize)numDienMoi).EndInit();
        ((System.ComponentModel.ISupportInitialize)numNuocMoi).EndInit();
        ((System.ComponentModel.ISupportInitialize)numGia).EndInit();
        ((System.ComponentModel.ISupportInitialize)numCoc).EndInit();
        ((System.ComponentModel.ISupportInitialize)numThu).EndInit();
        ((System.ComponentModel.ISupportInitialize)numThang).EndInit();
        ((System.ComponentModel.ISupportInitialize)numPhi).EndInit();
        ((System.ComponentModel.ISupportInitialize)numNgayThu).EndInit();
        ResumeLayout(false);
    }
}

