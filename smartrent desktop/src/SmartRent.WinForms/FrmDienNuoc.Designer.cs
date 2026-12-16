namespace SmartRent.WinForms;

partial class FrmDienNuoc
{
    private Label lblDien;
    private NumericUpDown numDien;
    private Label lblNuoc;
    private NumericUpDown numNuoc;
    private Label lblLyDo;
    private AntdUI.Input txtLyDo;
    private AntdUI.Button btnHuy;
    private AntdUI.Button btnLuu;

    private void InitializeComponent()
    {
        lblDien = new Label();
        numDien = new NumericUpDown();
        lblNuoc = new Label();
        numNuoc = new NumericUpDown();
        lblLyDo = new Label();
        txtLyDo = new AntdUI.Input();
        btnHuy = new AntdUI.Button();
        btnLuu = new AntdUI.Button();
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ForeColor = Color.FromArgb(30, 50, 78);
        Font = new Font("Segoe UI", 10F);
        ClientSize = new Size(466, 316);
        lblDien.Name = "lblDien";
        lblDien.Location = new Point(24, 12);
        lblDien.Size = new Size(421, 23);
        lblDien.Text = "Điện";
        lblDien.TextAlign = ContentAlignment.MiddleLeft;
        Controls.Add(lblDien);
        numDien.Name = "numDien";
        numDien.Location = new Point(25, 42);
        numDien.Size = new Size(416, 29);
        numDien.Maximum = 1000000000000M;
        numDien.ThousandsSeparator = true;
        Controls.Add(numDien);
        lblNuoc.Name = "lblNuoc";
        lblNuoc.Location = new Point(24, 84);
        lblNuoc.Size = new Size(421, 23);
        lblNuoc.Text = "Nước";
        lblNuoc.TextAlign = ContentAlignment.MiddleLeft;
        Controls.Add(lblNuoc);
        numNuoc.Name = "numNuoc";
        numNuoc.Location = new Point(25, 114);
        numNuoc.Size = new Size(416, 29);
        numNuoc.Maximum = 1000000000000M;
        numNuoc.ThousandsSeparator = true;
        Controls.Add(numNuoc);
        lblLyDo.Name = "lblLyDo";
        lblLyDo.Location = new Point(24, 156);
        lblLyDo.Size = new Size(421, 23);
        lblLyDo.Text = "Lý do điều chỉnh";
        lblLyDo.TextAlign = ContentAlignment.MiddleLeft;
        Controls.Add(lblLyDo);
        txtLyDo.Name = "txtLyDo";
        txtLyDo.Location = new Point(20, 178);
        txtLyDo.Size = new Size(426, 44);
        txtLyDo.Radius = 5;
        Controls.Add(txtLyDo);
        btnHuy.Name = "btnHuy";
        btnHuy.Location = new Point(216, 251);
        btnHuy.Size = new Size(110, 44);
        btnHuy.Text = "Hủy";
        btnHuy.Radius = 5;
        btnHuy.Click += btnHuy_Click;
        Controls.Add(btnHuy);
        btnLuu.Name = "btnLuu";
        btnLuu.Location = new Point(329, 251);
        btnLuu.Size = new Size(117, 44);
        btnLuu.Text = "Lưu";
        btnLuu.Radius = 5;
        btnLuu.Type = AntdUI.TTypeMini.Primary;
        btnLuu.IconSvg = "SaveOutlined";
        btnLuu.Click += btnLuu_Click;
        Controls.Add(btnLuu);
        Name = "FrmDienNuoc";
        Text = "Ghi chỉ số";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        ResumeLayout(false);
    }
}

