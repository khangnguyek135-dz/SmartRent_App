namespace SmartRent.WinForms;

partial class FrmChuyenPhong
{
    private Label lblPhong;
    private ComboBox cboPhong;
    private Label lblNgay;
    private DateTimePicker dtpNgay;
    private Label lblDienCu;
    private NumericUpDown numDienCu;
    private Label lblNuocCu;
    private NumericUpDown numNuocCu;
    private Label lblDienMoi;
    private NumericUpDown numDienMoi;
    private Label lblNuocMoi;
    private NumericUpDown numNuocMoi;
    private Label lblGia;
    private NumericUpDown numGia;
    private Label lblCoc;
    private NumericUpDown numCoc;
    private Label lblThu;
    private NumericUpDown numThu;
    private Label lblThang;
    private NumericUpDown numThang;
    private Label lblPhi;
    private NumericUpDown numPhi;
    private Label lblNgayThu;
    private NumericUpDown numNgayThu;
    private AntdUI.Button btnHuy;
    private AntdUI.Button btnLuu;

    private void InitializeComponent()
    {
        lblPhong = new Label();
        cboPhong = new ComboBox();
        lblNgay = new Label();
        dtpNgay = new DateTimePicker();
        lblDienCu = new Label();
        numDienCu = new NumericUpDown();
        lblNuocCu = new Label();
        numNuocCu = new NumericUpDown();
        lblDienMoi = new Label();
        numDienMoi = new NumericUpDown();
        lblNuocMoi = new Label();
        numNuocMoi = new NumericUpDown();
        lblGia = new Label();
        numGia = new NumericUpDown();
        lblCoc = new Label();
        numCoc = new NumericUpDown();
        lblThu = new Label();
        numThu = new NumericUpDown();
        lblThang = new Label();
        numThang = new NumericUpDown();
        lblPhi = new Label();
        numPhi = new NumericUpDown();
        lblNgayThu = new Label();
        numNgayThu = new NumericUpDown();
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
        lblPhong.Location = new Point(44, 35);
        lblPhong.Name = "lblPhong";
        lblPhong.Size = new Size(322, 49);
        lblPhong.TabIndex = 0;
        lblPhong.Text = "Phòng mới";
        lblPhong.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboPhong
        // 
        cboPhong.DropDownStyle = ComboBoxStyle.DropDownList;
        cboPhong.Location = new Point(49, 92);
        cboPhong.Name = "cboPhong";
        cboPhong.Size = new Size(317, 45);
        cboPhong.TabIndex = 1;
        // 
        // lblNgay
        // 
        lblNgay.Location = new Point(454, 31);
        lblNgay.Name = "lblNgay";
        lblNgay.Size = new Size(322, 49);
        lblNgay.TabIndex = 2;
        lblNgay.Text = "Ngày chuyển";
        lblNgay.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // dtpNgay
        // 
        dtpNgay.Format = DateTimePickerFormat.Short;
        dtpNgay.Location = new Point(459, 90);
        dtpNgay.Name = "dtpNgay";
        dtpNgay.Size = new Size(317, 43);
        dtpNgay.TabIndex = 3;
        // 
        // lblDienCu
        // 
        lblDienCu.Location = new Point(44, 144);
        lblDienCu.Name = "lblDienCu";
        lblDienCu.Size = new Size(322, 52);
        lblDienCu.TabIndex = 4;
        lblDienCu.Text = "Điện phòng cũ";
        lblDienCu.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numDienCu
        // 
        numDienCu.Location = new Point(49, 195);
        numDienCu.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDienCu.Name = "numDienCu";
        numDienCu.Size = new Size(317, 43);
        numDienCu.TabIndex = 5;
        numDienCu.ThousandsSeparator = true;
        // 
        // lblNuocCu
        // 
        lblNuocCu.Location = new Point(459, 146);
        lblNuocCu.Name = "lblNuocCu";
        lblNuocCu.Size = new Size(322, 46);
        lblNuocCu.TabIndex = 6;
        lblNuocCu.Text = "Nước phòng cũ";
        lblNuocCu.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numNuocCu
        // 
        numNuocCu.Location = new Point(459, 195);
        numNuocCu.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numNuocCu.Name = "numNuocCu";
        numNuocCu.Size = new Size(317, 43);
        numNuocCu.TabIndex = 7;
        numNuocCu.ThousandsSeparator = true;
        // 
        // lblDienMoi
        // 
        lblDienMoi.Location = new Point(39, 245);
        lblDienMoi.Name = "lblDienMoi";
        lblDienMoi.Size = new Size(322, 44);
        lblDienMoi.TabIndex = 8;
        lblDienMoi.Text = "Điện phòng mới";
        lblDienMoi.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numDienMoi
        // 
        numDienMoi.Location = new Point(49, 295);
        numDienMoi.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDienMoi.Name = "numDienMoi";
        numDienMoi.Size = new Size(317, 43);
        numDienMoi.TabIndex = 9;
        numDienMoi.ThousandsSeparator = true;
        numDienMoi.ValueChanged += numDienMoi_ValueChanged;
        // 
        // lblNuocMoi
        // 
        lblNuocMoi.Location = new Point(459, 241);
        lblNuocMoi.Name = "lblNuocMoi";
        lblNuocMoi.Size = new Size(322, 51);
        lblNuocMoi.TabIndex = 10;
        lblNuocMoi.Text = "Nước phòng mới";
        lblNuocMoi.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numNuocMoi
        // 
        numNuocMoi.Location = new Point(459, 295);
        numNuocMoi.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numNuocMoi.Name = "numNuocMoi";
        numNuocMoi.Size = new Size(317, 43);
        numNuocMoi.TabIndex = 11;
        numNuocMoi.ThousandsSeparator = true;
        // 
        // lblGia
        // 
        lblGia.Location = new Point(44, 338);
        lblGia.Name = "lblGia";
        lblGia.Size = new Size(322, 42);
        lblGia.TabIndex = 12;
        lblGia.Text = "Giá thuê tháng (₫)";
        lblGia.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numGia
        // 
        numGia.Location = new Point(49, 387);
        numGia.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numGia.Name = "numGia";
        numGia.Size = new Size(317, 43);
        numGia.TabIndex = 13;
        numGia.ThousandsSeparator = true;
        // 
        // lblCoc
        // 
        lblCoc.Location = new Point(459, 341);
        lblCoc.Name = "lblCoc";
        lblCoc.Size = new Size(317, 43);
        lblCoc.TabIndex = 14;
        lblCoc.Text = "Cọc yêu cầu (₫)";
        lblCoc.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numCoc
        // 
        numCoc.Location = new Point(459, 387);
        numCoc.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numCoc.Name = "numCoc";
        numCoc.Size = new Size(317, 43);
        numCoc.TabIndex = 15;
        numCoc.ThousandsSeparator = true;
        // 
        // lblThu
        // 
        lblThu.Location = new Point(43, 429);
        lblThu.Name = "lblThu";
        lblThu.Size = new Size(317, 39);
        lblThu.TabIndex = 16;
        lblThu.Text = "Cọc bổ sung bằng tiền mặt (₫)";
        lblThu.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numThu
        // 
        numThu.Location = new Point(49, 480);
        numThu.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numThu.Name = "numThu";
        numThu.Size = new Size(317, 43);
        numThu.TabIndex = 17;
        numThu.ThousandsSeparator = true;
        // 
        // lblThang
        // 
        lblThang.Location = new Point(459, 433);
        lblThang.Name = "lblThang";
        lblThang.Size = new Size(317, 46);
        lblThang.TabIndex = 18;
        lblThang.Text = "Thời hạn hợp đồng mới (tháng)";
        lblThang.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numThang
        // 
        numThang.Location = new Point(459, 480);
        numThang.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numThang.Name = "numThang";
        numThang.Size = new Size(317, 43);
        numThang.TabIndex = 19;
        numThang.ThousandsSeparator = true;
        // 
        // lblPhi
        // 
        lblPhi.Location = new Point(39, 533);
        lblPhi.Name = "lblPhi";
        lblPhi.Size = new Size(322, 43);
        lblPhi.TabIndex = 20;
        lblPhi.Text = "Phí dịch vụ (₫)";
        lblPhi.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numPhi
        // 
        numPhi.Location = new Point(49, 579);
        numPhi.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numPhi.Name = "numPhi";
        numPhi.Size = new Size(317, 43);
        numPhi.TabIndex = 21;
        numPhi.ThousandsSeparator = true;
        // 
        // lblNgayThu
        // 
        lblNgayThu.Location = new Point(454, 526);
        lblNgayThu.Name = "lblNgayThu";
        lblNgayThu.Size = new Size(322, 44);
        lblNgayThu.TabIndex = 22;
        lblNgayThu.Text = "Ngày thanh toán";
        lblNgayThu.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numNgayThu
        // 
        numNgayThu.Location = new Point(459, 579);
        numNgayThu.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numNgayThu.Name = "numNgayThu";
        numNgayThu.Size = new Size(317, 43);
        numNgayThu.TabIndex = 23;
        numNgayThu.ThousandsSeparator = true;
        // 
        // btnHuy
        // 
        btnHuy.Location = new Point(498, 667);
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
        btnLuu.Location = new Point(622, 654);
        btnLuu.Name = "btnLuu";
        btnLuu.Radius = 5;
        btnLuu.Size = new Size(162, 75);
        btnLuu.TabIndex = 25;
        btnLuu.Text = "Lưu";
        btnLuu.Type = AntdUI.TTypeMini.Primary;
        btnLuu.Click += btnLuu_Click;
        // 
        // FrmChuyenPhong
        // 
        AutoScaleDimensions = new SizeF(192F, 192F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(821, 739);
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

