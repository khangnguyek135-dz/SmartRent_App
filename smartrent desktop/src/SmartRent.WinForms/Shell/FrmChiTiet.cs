namespace SmartRent.WinForms;

/// <summary>Cửa sổ xem chi tiết dùng chung cho các bảng không có màn hình chỉnh sửa riêng.</summary>
public sealed class FrmChiTiet : Form
{
    private readonly DataGridView grid = new();

    public FrmChiTiet(string title, IReadOnlyList<(string Label, string Value)> values)
    {
        Text = $"{Ui.Text("Chi tiết")} • {title}";
        StartPosition = FormStartPosition.CenterParent;
        MinimumSize = new Size(560, 360);
        ClientSize = new Size(680, Math.Min(620, Math.Max(360, 170 + values.Count * 34)));
        BackColor = Color.White;
        Font = new Font("Segoe UI", 10F);

        var header = new Label { Text = title, Dock = DockStyle.Top, Height = 54, Padding = new Padding(20, 12, 10, 0), Font = new Font("Segoe UI", 16F, FontStyle.Bold), ForeColor = Color.FromArgb(30, 50, 78) };
        var close = new AntdUI.Button { Text = "Đóng", Dock = DockStyle.Bottom, Height = 42, Radius = 5, Type = AntdUI.TTypeMini.Primary };
        close.Click += (_, _) => Close();

        grid.Dock = DockStyle.Fill;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.RowHeadersVisible = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = false;
        grid.BorderStyle = BorderStyle.None;
        grid.BackgroundColor = Color.White;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.GridColor = Color.FromArgb(226, 232, 241);
        grid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
        grid.ColumnHeadersHeight = 36;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(232, 239, 248), ForeColor = Color.FromArgb(46, 67, 98), Font = new Font("Segoe UI", 9F, FontStyle.Bold), Padding = new Padding(10, 0, 10, 0) };
        grid.DefaultCellStyle = new DataGridViewCellStyle { Padding = new Padding(10, 7, 10, 7), SelectionBackColor = Color.FromArgb(214, 233, 255), SelectionForeColor = Color.FromArgb(13, 72, 157), WrapMode = DataGridViewTriState.True };
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colLabel", HeaderText = "Thông tin", Width = 210, AutoSizeMode = DataGridViewAutoSizeColumnMode.None, ReadOnly = true });
        grid.Columns.Add(new DataGridViewTextBoxColumn { Name = "colValue", HeaderText = "Giá trị", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, ReadOnly = true });
        foreach (var value in values)
        {
            var row = grid.Rows[grid.Rows.Add(value.Label, value.Value)];
            row.Cells[0].Style.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            row.Cells[0].Style.ForeColor = Ui.Ink;
        }
        Controls.Add(grid);
        Controls.Add(close);
        Controls.Add(header);
    }
}
