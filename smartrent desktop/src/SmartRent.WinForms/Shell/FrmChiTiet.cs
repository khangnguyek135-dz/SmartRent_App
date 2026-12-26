namespace SmartRent.WinForms;

/// <summary>Cửa sổ xem chi tiết dùng chung cho các bảng không có màn hình chỉnh sửa riêng.</summary>
public sealed class FrmChiTiet : Form
{
    private readonly DataGridView grid = new() { Dock = DockStyle.Fill };

    public FrmChiTiet(string title, IReadOnlyList<(string Label, string Value)> values)
    {
        int Px(int v) => LogicalToDeviceUnits(v);
        Text = $"{Ui.Text("Chi tiết")} • {title}";
        Font = new Font("Segoe UI", 10F);
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        KeyPreview = true;
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) Close(); };

        FrmChinh.StyleGrid(grid);
        grid.ColumnHeadersVisible = false;
        grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        grid.DefaultCellStyle.Padding = new Padding(Px(8), Px(7), Px(8), Px(7));
        grid.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colLabel", Width = Px(190), AutoSizeMode = DataGridViewAutoSizeColumnMode.None });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colValue", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill });
        foreach (var (label, value) in values)
            grid.Rows[grid.Rows.Add(label, value.Length == 0 ? "—" : value)].Cells[0].Style = new DataGridViewCellStyle
            {
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold), ForeColor = Ui.Muted
            };

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(Px(20), Px(16), Px(20), 0) };
        body.Controls.Add(grid);
        var footer = new Panel { Dock = DockStyle.Bottom, Height = Px(68) };
        var close = new AntdUI.Button { Name = "btnDong", Text = Ui.Text("Đóng"), Radius = 5, Size = new Size(Px(110), Px(44)), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        close.Click += (_, _) => Close();
        footer.Controls.Add(close);
        Controls.Add(body);
        Controls.Add(footer);
        MinimumSize = new Size(Px(460), Px(280));
        ClientSize = new Size(Px(620), Px(560));
        close.Location = new Point(footer.Width - close.Width - Px(16), Px(12));
        Ui.Apply(this);
    }

    // Cao vừa đủ số dòng, tối đa theo màn hình.
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        int rows = grid.Rows.GetRowsHeight(DataGridViewElementStates.Visible) + LogicalToDeviceUnits(16 + 68) + 4;
        ClientSize = new Size(ClientSize.Width, Math.Min(rows, Screen.FromControl(Owner ?? this).WorkingArea.Height - LogicalToDeviceUnits(80)));
        if (Owner != null) CenterToParent();
        grid.ClearSelection();
    }
}
