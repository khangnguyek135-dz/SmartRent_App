namespace SmartRent.WinForms;

partial class FrmTraPhong
{
    private Label lblNgay;
    private DateTimePicker dtpNgay;
    private Label lblDien;
    private NumericUpDown numDien;
    private Label lblNuoc;
    private NumericUpDown numNuoc;
    private Label lblTruCoc;
    private ComboBox cboTruCoc;
    private Label lblHoanCoc;
    private ComboBox cboHoanCoc;
    private Label lblGhiChu;
    private AntdUI.Input txtGhiChu;
    private AntdUI.Button btnHuy;
    private AntdUI.Button btnLuu;

    private void InitializeComponent()
    {
        lblNgay = new Label();
        dtpNgay = new DateTimePicker();
        lblDien = new Label();
        numDien = new NumericUpDown();
        lblNuoc = new Label();
        numNuoc = new NumericUpDown();
        lblTruCoc = new Label();
        cboTruCoc = new ComboBox();
        lblHoanCoc = new Label();
        cboHoanCoc = new ComboBox();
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
        lblNgay.Location = new Point(34, 33);
        lblNgay.Name = "lblNgay";
        lblNgay.Size = new Size(208, 57);
        lblNgay.TabIndex = 0;
        lblNgay.Text = "Ngày trả phòng";
        lblNgay.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // dtpNgay
        // 
        dtpNgay.Format = DateTimePickerFormat.Short;
        dtpNgay.Location = new Point(34, 93);
        dtpNgay.Name = "dtpNgay";
        dtpNgay.Size = new Size(202, 43);
        dtpNgay.TabIndex = 1;
        // 
        // lblDien
        // 
        lblDien.Location = new Point(34, 163);
        lblDien.Name = "lblDien";
        lblDien.Size = new Size(208, 53);
        lblDien.TabIndex = 2;
        lblDien.Text = "Chỉ số điện cuối";
        lblDien.TextAlign = ContentAlignment.MiddleLeft;
        lblDien.Click += lblDien_Click;
        // 
        // numDien
        // 
        numDien.Location = new Point(34, 219);
        numDien.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numDien.Name = "numDien";
        numDien.Size = new Size(202, 43);
        numDien.TabIndex = 3;
        numDien.ThousandsSeparator = true;
        // 
        // lblNuoc
        // 
        lblNuoc.Location = new Point(34, 286);
        lblNuoc.Name = "lblNuoc";
        lblNuoc.Size = new Size(226, 52);
        lblNuoc.TabIndex = 4;
        lblNuoc.Text = "Chỉ số nước cuối";
        lblNuoc.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // numNuoc
        // 
        numNuoc.Location = new Point(34, 341);
        numNuoc.Maximum = new decimal(new int[] { -727379968, 232, 0, 0 });
        numNuoc.Name = "numNuoc";
        numNuoc.Size = new Size(202, 43);
        numNuoc.TabIndex = 5;
        numNuoc.ThousandsSeparator = true;
        // 
        // lblTruCoc
        // 
        lblTruCoc.Location = new Point(327, 37);
        lblTruCoc.Name = "lblTruCoc";
        lblTruCoc.Size = new Size(530, 55);
        lblTruCoc.TabIndex = 6;
        lblTruCoc.Text = "Cấn trừ cọc vào công nợ";
        lblTruCoc.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboTruCoc
        // 
        cboTruCoc.DropDownStyle = ComboBoxStyle.DropDownList;
        cboTruCoc.Location = new Point(327, 95);
        cboTruCoc.Name = "cboTruCoc";
        cboTruCoc.Size = new Size(530, 45);
        cboTruCoc.TabIndex = 7;
        // 
        // lblHoanCoc
        // 
        lblHoanCoc.Location = new Point(327, 164);
        lblHoanCoc.Name = "lblHoanCoc";
        lblHoanCoc.Size = new Size(530, 48);
        lblHoanCoc.TabIndex = 8;
        lblHoanCoc.Text = "Hoàn cọc còn lại bằng tiền mặt";
        lblHoanCoc.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // cboHoanCoc
        // 
        cboHoanCoc.DropDownStyle = ComboBoxStyle.DropDownList;
        cboHoanCoc.Location = new Point(328, 215);
        cboHoanCoc.Name = "cboHoanCoc";
        cboHoanCoc.Size = new Size(529, 45);
        cboHoanCoc.TabIndex = 9;
        // 
        // lblGhiChu
        // 
        lblGhiChu.Location = new Point(328, 284);
        lblGhiChu.Name = "lblGhiChu";
        lblGhiChu.Size = new Size(530, 38);
        lblGhiChu.TabIndex = 10;
        lblGhiChu.Text = "Ghi chú";
        lblGhiChu.TextAlign = ContentAlignment.MiddleLeft;
        lblGhiChu.Click += lblGhiChu_Click;
        // 
        // txtGhiChu
        // 
        txtGhiChu.Location = new Point(328, 325);
        txtGhiChu.Name = "txtGhiChu";
        txtGhiChu.Radius = 5;
        txtGhiChu.Size = new Size(530, 251);
        txtGhiChu.TabIndex = 11;
        // 
        // btnHuy
        // 
        btnHuy.Location = new Point(571, 633);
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
        btnLuu.Location = new Point(707, 623);
        btnLuu.Name = "btnLuu";
        btnLuu.Radius = 5;
        btnLuu.Size = new Size(151, 72);
        btnLuu.TabIndex = 13;
        btnLuu.Text = "Lưu";
        btnLuu.Type = AntdUI.TTypeMini.Primary;
        btnLuu.Click += btnLuu_Click;
        // 
        // FrmTraPhong
        // 
        AutoScaleDimensions = new SizeF(192F, 192F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ClientSize = new Size(887, 723);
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
        Name = "FrmTraPhong";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Trả phòng";
        ((System.ComponentModel.ISupportInitialize)numDien).EndInit();
        ((System.ComponentModel.ISupportInitialize)numNuoc).EndInit();
        ResumeLayout(false);
    }
}

