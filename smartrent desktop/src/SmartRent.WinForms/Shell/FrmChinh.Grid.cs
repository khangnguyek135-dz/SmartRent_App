using System.Text;

namespace SmartRent.WinForms;

public partial class FrmChinh
{
    internal static void StyleGrid(DataGridView table)
    {
        table.ReadOnly = true;
        table.AllowUserToAddRows = table.AllowUserToDeleteRows = table.AllowUserToResizeRows = false;
        table.RowHeadersVisible = false;
        table.MultiSelect = false;
        table.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        table.BackgroundColor = Color.White;
        table.BorderStyle = BorderStyle.None;
        table.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        table.GridColor = Color.FromArgb(226, 232, 241);
        table.EnableHeadersVisualStyles = false;
        table.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        table.ColumnHeadersHeight = table.LogicalToDeviceUnits(38);
        table.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Color.FromArgb(232, 239, 248), ForeColor = Color.FromArgb(46, 67, 98),
            Font = new Font("Segoe UI", 9, FontStyle.Bold), Padding = new Padding(6, 0, 0, 0),
            SelectionBackColor = Color.FromArgb(232, 239, 248), WrapMode = DataGridViewTriState.False
        };
        table.RowTemplate.Height = table.LogicalToDeviceUnits(34);
        table.DefaultCellStyle.Padding = new Padding(6, 0, 6, 0);
        table.DefaultCellStyle.SelectionBackColor = Color.FromArgb(214, 233, 255);
        table.DefaultCellStyle.SelectionForeColor = Color.FromArgb(13, 72, 157);
        table.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 250, 253);
        table.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
    }

    private static readonly string[] BadLabels = ["Quá hạn", "Bảo trì", "Khẩn cấp"], GoodLabels = ["Đang thuê", "Đã thanh toán", "Hoạt động"];

    internal static void Bind<T>(DataGridView table, IEnumerable<T> rows, string[] properties, Func<T,object?[]> values)
    {
        table.Rows.Clear();
        var mapping = table.Columns.Cast<DataGridViewColumn>()
            .Select(c => (Column: c, Source: Array.IndexOf(properties, c.DataPropertyName)))
            .Where(pair => pair.Source >= 0).ToArray();
        foreach (var row in rows)
        {
            var data = values(row);
            var line = table.Rows[table.Rows.Add()];
            line.Tag = row;
            foreach (var (column, i) in mapping)
            {
                if (data[i] is DateTime) column.DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
                if (data[i] is DateOnly) column.DefaultCellStyle.Format = "dd/MM/yyyy";
                if (data[i] is decimal)
                {
                    var style = column.DefaultCellStyle;
                    style.Format = column.DataPropertyName switch { "OccupancyRate" => "P1", "Electricity" or "Water" => "N2", _ => "N0" };
                    style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                line.Cells[column.Index].Value = data[i] switch
                {
                    DateTime dt => dt,
                    DateOnly date => date,
                    PaymentMethod method => Ui.Text(Labels.Of(method)),
                    CashDirection direction => Labels.Of(direction),
                    Enum status => Ui.Text(StatusMapper.MapAny(status).Label),
                    bool flag => Ui.Text(flag ? "Có" : "Không"),
                    _ => data[i]
                };
            }
            foreach (DataGridViewCell cell in line.Cells)
            {
                if (cell.Value is string bad && BadLabels.Any(s => bad == Ui.Text(s))) cell.Style.ForeColor = Ui.Bad;
                if (cell.Value is string good && GoodLabels.Any(s => good == Ui.Text(s))) cell.Style.ForeColor = Ui.Dark ? Color.Turquoise : Color.Teal;
            }
        }
    }

    private IEnumerable<DataGridViewColumn> DataColumns =>
        grid.Columns.Cast<DataGridViewColumn>().Where(c => c is not DataGridViewButtonColumn);

    private static IEnumerable<string> Fields(DataGridViewRow row) =>
        row.Cells.Cast<DataGridViewCell>().Where(c => c is not DataGridViewButtonCell).Select(c => c.FormattedValue?.ToString() ?? "");

    private void Filter()
    {
        if (grid == null) return;
        if (Paged(grid))
        {
            lblTrangThai.Text = $"{Ui.Text("Trang")} {pageIndex + 1} / {Math.Max(1, pageCount)}    •    {totalRows} {Ui.Text("dòng")}    •    F5  {Ui.Text("Tải lại")}" +
                (btnSua.Visible ? "    F2  " + btnSua.Text : "");
            return;
        }
        int count = 0;
        foreach (DataGridViewRow row in grid.Rows)
        {
            row.Visible = ServerSearch || grid == dgvTroLy || TextSearch.Matches(txtTimKiem.Text, Fields(row).Append((row.Tag as CashEntryRow)?.Counterparty ?? "").ToArray());
            if (row.Visible) count++;
        }
        if (grid.CurrentRow is not { Visible: true })
            grid.CurrentCell = grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => r.Visible)?.Cells.Cast<DataGridViewCell>().FirstOrDefault(c => c.Visible);
        lblTrangThai.Text = $"{count} / {grid.Rows.Count} {Ui.Text("dòng")}     •     F5  {Ui.Text("Tải lại")}      " +
            (btnSua.Visible ? "F2  " + btnSua.Text : Ui.Text("Nhấp đúp để xem chi tiết")) +
            (btnThem.Visible ? "      Insert  " + btnThem.Text : "") +
            (grid == dgvBaoCao ? $"     •     {dtpTuKy.Value:MM/yyyy} – {dtpDenKy.Value:MM/yyyy}" : "");
    }

    private void Detail()
    {
        if (grid.CurrentRow is not { Visible: true } row) return;
        var values = Fields(row).Select((value, index) =>
            (Label: DataColumns.ElementAt(index).HeaderText, Value: value)).ToList();
        using var detail = new FrmChiTiet(lblTieuDe.Text, values);
        Ui.Apply(detail);
        detail.ShowDialog(this);
    }

    private async Task ExportAsync()
    {
        if (!Can(Permission.ExportData)) return;
        using var file = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = grid.Name[3..] + ".csv" };
        if (file.ShowDialog(this) != DialogResult.OK) return;
        static string Quote(string s)
        {
            if (s.TrimStart().FirstOrDefault() is '=' or '+' or '-' or '@') s = "'" + s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }
        try
        {
            using var writer = new StreamWriter(file.FileName, false, new UTF8Encoding(true));
            writer.WriteLine(string.Join(";", DataColumns.Select(c => Quote(c.HeaderText))));
            int original = pageIndex;
            bool multiple = Paged(grid) && pageCount > 1;
            txtTimKiem.Enabled = false;
            try
            {
                for (int i = 0; i < (multiple ? pageCount : 1); i++)
                {
                    if (multiple) { pageIndex = i; await ReloadAsync(); }
                    foreach (DataGridViewRow row in grid.Rows)
                        if (row.Visible) writer.WriteLine(string.Join(";", Fields(row).Select(Quote)));
                }
            }
            finally
            {
                txtTimKiem.Enabled = true;
                if (multiple) { pageIndex = original; await ReloadAsync(); }
            }
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Xuất CSV"); }
    }
}

