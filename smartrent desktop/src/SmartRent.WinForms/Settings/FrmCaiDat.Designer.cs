namespace SmartRent.WinForms;

partial class FrmCaiDat
{
    private Label lblTen;
    private AntdUI.Input txtTen;
    private Label lblTre;
    private NumberBox numTre;
    private AntdUI.Button btnHuy;
    private AntdUI.Button btnLuu;

    private void InitializeComponent()
    {
        lblTen = new Label();
        txtTen = new AntdUI.Input();
        lblTre = new Label();
        numTre = new NumberBox();
        btnHuy = new AntdUI.Button();
        btnLuu = new AntdUI.Button();
        SuspendLayout();
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        BackColor = Color.White;
        ForeColor = Color.FromArgb(30, 50, 78);
        Font = new Font("Segoe UI", 10F);
        ClientSize = new Size(466, 244);
        lblTen.Name = "lblTen";
        lblTen.Location = new Point(21, 12);
        lblTen.Size = new Size(421, 23);
        lblTen.Text = "Tên không gian làm việc";
        lblTen.TextAlign = ContentAlignment.MiddleLeft;
        Controls.Add(lblTen);
        txtTen.Name = "txtTen";
        txtTen.Location = new Point(20, 34);
        txtTen.Size = new Size(426, 44);
        txtTen.Radius = 5;
        Controls.Add(txtTen);
        lblTre.Name = "lblTre";
        lblTre.Location = new Point(21, 84);
        lblTre.Size = new Size(421, 23);
        lblTre.Text = "Độ trễ mô phỏng (ms)";
        lblTre.TextAlign = ContentAlignment.MiddleLeft;
        Controls.Add(lblTre);
        numTre.Name = "numTre";
        numTre.Location = new Point(24, 110);
        numTre.Size = new Size(418, 36);
        numTre.Maximum = 1000000000000M;
        numTre.ThousandsSeparator = true;
        Controls.Add(numTre);
        btnHuy.Name = "btnHuy";
        btnHuy.Location = new Point(216, 179);
        btnHuy.Size = new Size(110, 44);
        btnHuy.Text = "Hủy";
        btnHuy.Radius = 5;
        btnHuy.Click += btnHuy_Click;
        Controls.Add(btnHuy);
        btnLuu.Name = "btnLuu";
        btnLuu.Location = new Point(329, 179);
        btnLuu.Size = new Size(117, 44);
        btnLuu.Text = "Lưu";
        btnLuu.Radius = 5;
        btnLuu.Type = AntdUI.TTypeMini.Primary;
        btnLuu.IconSvg = "SaveOutlined";
        btnLuu.Click += btnLuu_Click;
        Controls.Add(btnLuu);
        Name = "FrmCaiDat";
        Text = "Cài đặt chung";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ResumeLayout(false);
    }
}

