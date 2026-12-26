namespace SmartRent.WinForms;

partial class FrmTraPhong
{
    private Label lblNgay;
    private DateBox dtpNgay;
    private Label lblDien;
    private NumberBox numDien;
    private Label lblNuoc;
    private NumberBox numNuoc;
    private Label lblTruCoc;
    private SelectBox cboTruCoc;
    private Label lblHoanCoc;
    private SelectBox cboHoanCoc;
    private Label lblGhiChu;
    private AntdUI.Input txtGhiChu;
    private AntdUI.Button btnHuy;
    private AntdUI.Button btnLuu;

    private void InitializeComponent()
    {
        lblNgay = new Label();
        dtpNgay = new DateBox();
        lblDien = new Label();
        numDien = new NumberBox();
        lblNuoc = new Label();
        numNuoc = new NumberBox();
        lblTruCoc = new Label();
        cboTruCoc = new SelectBox();
        lblHoanCoc = new Label();
        cboHoanCoc = new SelectBox();
        lblGhiChu = new Label();
        txtGhiChu = new AntdUI.Input();
        btnHuy = new AntdUI.Button();
        btnLuu = new AntdUI.Button();
        ((System.ComponentModel.ISupportInitialize)numDien).BeginInit();
        ((System.ComponentModel.ISupportInitialize)numNuoc).BeginInit();
        SuspendLayout();
        // 
        // lblNgay
        // 
        lblNgay.Location = new Point(21, 12);
        lblNgay.Name = "lblNgay";
        lblNgay.Size = new Size(323, 23);
        lblNgay.TabIndex = 0;
        lblNgay.Text = "Ngày trả phòng";
        lblNgay.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // dtpNgay
        // 
        dtpNgay.Location = new Point(24, 38);
        dtpNgay.Name = "dtpNgay";
        dtpNgay.Size = new Size(320, 36);
        dtpNgay.TabIndex = 1;
        // 
        // lblDien
        // 
        lblDien.Location = new Point(365, 12);
        lblDien.Name = "lblDien";
        lblDien.Size = new Size(153, 23);
        lblDien.TabIndex = 2;
        lblDien.Text = "Chỉ số điện cuối";
        lblDien.TextAlign = ContentAlignment.MiddleLeft;
        lblDien.Click += lblDien_Click;
        // 
        // numDien
        // 
        numDien.Location = new Point(368, 38);
        numDien.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDien.Name = "numDien";
        numDien.Size = new Size(150, 36);
        numDien.TabIndex = 3;
        numDien.ThousandsSeparator = true;
        // 
        // lblNuoc
        // 
        lblNuoc.Location = new Point(535, 12);
        lblNuoc.Name = "lblNuoc";
        lblNuoc.Size = new Size(153, 23);
        lblNuoc.TabIndex = 4;
        lblNuoc.Text = "Chỉ số nước cuối";
        lblNuoc.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numNuoc
        // 
        numNuoc.Location = new Point(538, 38);
        numNuoc.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numNuoc.Name = "numNuoc";
        numNuoc.Size = new Size(150, 36);
        numNuoc.TabIndex = 5;
        numNuoc.ThousandsSeparator = true;
        // 
        // lblTruCoc
        // 
        lblTruCoc.Location = new Point(21, 84);
        lblTruCoc.Name = "lblTruCoc";
        lblTruCoc.Size = new Size(323, 23);
        lblTruCoc.TabIndex = 6;
        lblTruCoc.Text = "Cấn trừ cọc vào công nợ";
        lblTruCoc.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboTruCoc
        // 
        cboTruCoc.Location = new Point(24, 110);
        cboTruCoc.Name = "cboTruCoc";
        cboTruCoc.Size = new Size(320, 36);
        cboTruCoc.TabIndex = 7;
        // 
        // lblHoanCoc
        // 
        lblHoanCoc.Location = new Point(365, 84);
        lblHoanCoc.Name = "lblHoanCoc";
        lblHoanCoc.Size = new Size(323, 23);
        lblHoanCoc.TabIndex = 8;
        lblHoanCoc.Text = "Hoàn cọc còn lại bằng tiền mặt";
        lblHoanCoc.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboHoanCoc
        // 
        cboHoanCoc.Location = new Point(368, 110);
        cboHoanCoc.Name = "cboHoanCoc";
        cboHoanCoc.Size = new Size(320, 36);
        cboHoanCoc.TabIndex = 9;
        // 
        // lblGhiChu
        // 
        lblGhiChu.Location = new Point(21, 156);
        lblGhiChu.Name = "lblGhiChu";
        lblGhiChu.Size = new Size(667, 23);
        lblGhiChu.TabIndex = 10;
        lblGhiChu.Text = "Ghi chú";
        lblGhiChu.TextAlign = ContentAlignment.MiddleLeft;
        lblGhiChu.Click += lblGhiChu_Click;
        // 
        // txtGhiChu
        // 
        txtGhiChu.Location = new Point(20, 178);
        txtGhiChu.Name = "txtGhiChu";
        txtGhiChu.Radius = 5;
        txtGhiChu.Size = new Size(672, 100);
        txtGhiChu.TabIndex = 11;
        // 
        // btnHuy
        // 
        btnHuy.Location = new Point(465, 295);
        btnHuy.Name = "btnHuy";
        btnHuy.Radius = 5;
        btnHuy.Size = new Size(110, 44);
        btnHuy.TabIndex = 12;
        btnHuy.Text = "Hủy";
        btnHuy.Click += btnHuy_Click;
        // 
        // btnLuu
        // 
        btnLuu.IconSvg = "SaveOutlined";
        btnLuu.Location = new Point(575, 295);
        btnLuu.Name = "btnLuu";
        btnLuu.Radius = 5;
        btnLuu.Size = new Size(117, 44);
        btnLuu.TabIndex = 13;
        btnLuu.Text = "Lưu";
        btnLuu.Type = AntdUI.TTypeMini.Primary;
        btnLuu.Click += btnLuu_Click;
        // 
        // FrmTraPhong
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(712, 360);
        Controls.Add(lblNgay);
        Controls.Add(dtpNgay);
        Controls.Add(lblDien);
        Controls.Add(numDien);
        Controls.Add(lblNuoc);
        Controls.Add(numNuoc);
        Controls.Add(lblTruCoc);
        Controls.Add(cboTruCoc);
        Controls.Add(lblHoanCoc);
        Controls.Add(cboHoanCoc);
        Controls.Add(lblGhiChu);
        Controls.Add(txtGhiChu);
        Controls.Add(btnHuy);
        Controls.Add(btnLuu);
        Font = new Font("Segoe UI", 10F);
        ForeColor = Color.FromArgb(30, 50, 78);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "FrmTraPhong";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Trả phòng";
        ((System.ComponentModel.ISupportInitialize)numDien).EndInit();
        ((System.ComponentModel.ISupportInitialize)numNuoc).EndInit();
        ResumeLayout(false);
    }
}

