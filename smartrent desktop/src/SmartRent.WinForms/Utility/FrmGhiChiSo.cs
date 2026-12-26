namespace SmartRent.WinForms;

/// <summary>
/// Ghi chỉ số cho nhiều phòng trên một bảng: gõ số mới, bấm Enter xuống phòng kế tiếp,
/// số đã dùng và cảnh báo hiện ngay bên cạnh.
/// </summary>
internal sealed class FrmGhiChiSo : Form
{
    private sealed class ReadingGrid : DataGridView
    {
        internal int[] Editable = [];

        // Phím Tab nhảy thẳng tới ô cần gõ tiếp theo, bỏ qua các ô chỉ xem.
        private bool Next(bool back)
        {
            if (CurrentCell == null || RowCount == 0) return false;
            var all = Enumerable.Range(0, RowCount).SelectMany(r => Editable.Select(c => this[c, r])).Where(c => !c.ReadOnly).ToList();
            if (back) all.Reverse();
            int here = CurrentCell.RowIndex * 100 + CurrentCell.ColumnIndex;
            var target = all.FirstOrDefault(c => back ? c.RowIndex * 100 + c.ColumnIndex < here : c.RowIndex * 100 + c.ColumnIndex > here);
            if (target == null) return false;
            CurrentCell = target;
            return true;
        }

        protected override bool ProcessDialogKey(Keys keyData) =>
            (keyData & Keys.KeyCode) == Keys.Tab && Next(keyData.HasFlag(Keys.Shift)) || base.ProcessDialogKey(keyData);

        protected override bool ProcessDataGridViewKey(KeyEventArgs e) => e.KeyCode == Keys.Tab && Next(e.Shift) || base.ProcessDataGridViewKey(e);
    }

    private const int Room = 0, Tenant = 1, OldPower = 2, NewPower = 3, UsedPower = 4, OldWater = 5, NewWater = 6, UsedWater = 7, Remark = 8;
    private readonly IUtilityService service;
    private readonly BillingMonth period;
    private readonly BillingDefaults limits;
    private readonly ReadingGrid table = new() { Name = "dgvChiSo", Dock = DockStyle.Fill };
    private readonly Label summary = new() { Name = "lblTomTat", AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
    private readonly Label reasonLabel = new() { Name = "lblLyDo", AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
    private readonly AntdUI.Input reason = new() { Name = "txtLyDo", Radius = 5 };
    private readonly AntdUI.Button close = new() { Name = "btnHuy", Radius = 5, BorderWidth = 1 }, draft = new() { Name = "btnLuu", Radius = 5, BorderWidth = 1 },
        confirm = new() { Name = "btnXacNhan", Radius = 5, Type = AntdUI.TTypeMini.Primary };
    private readonly Panel footer = new() { Name = "pnlNut", Dock = DockStyle.Bottom };
    private readonly bool corrects;
    private bool saving;

    /// <summary>Đã lưu được ít nhất một chỉ số.</summary>
    internal bool Changed { get; private set; }

    internal FrmGhiChiSo(IUtilityService utilities, IReadOnlyList<UtilityRow> rows, BillingMonth month, BillingDefaults settings)
    {
        (service, period, limits) = (utilities, month, settings);
        Name = "FrmGhiChiSo";
        Text = $"{Ui.Text("Ghi chỉ số")}  •  {Ui.Month(month)}  •  {rows.Count} {Ui.Text("phòng")}";
        Font = new Font("Segoe UI", 10F);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = ShowInTaskbar = false;
        corrects = rows.Any(r => r.Electricity?.Status == ReadingStatus.Confirmed || r.Water?.Status == ReadingStatus.Confirmed);

        FrmChinh.StyleGrid(table);
        table.ReadOnly = false;
        table.EditMode = DataGridViewEditMode.EditOnEnter;
        table.SelectionMode = DataGridViewSelectionMode.CellSelect;
        table.RowTemplate.Height = Px(40);
        table.AlternatingRowsDefaultCellStyle.BackColor = Color.Empty;
        string power = Ui.English ? "Power" : "Điện", water = Ui.Text("Nước"), old = Ui.Text("cũ"), fresh = Ui.Text("mới");
        foreach (var (text, weight, number) in new[]
        {
            (Ui.Text("Phòng"), 95, false), (Ui.Text("Khách thuê"), 150, false), ($"{power} {old}", 80, true), ($"{power} {fresh}", 100, true), (Ui.Text("Dùng") + " (kWh)", 85, true),
            ($"{water} {old}", 80, true), ($"{water} {fresh}", 100, true), (Ui.Text("Dùng") + " (m³)", 80, true), (Ui.Text("Ghi chú"), 185, false)
        })
        {
            var column = new DataGridViewTextBoxColumn { HeaderText = text, FillWeight = weight, ReadOnly = true, SortMode = DataGridViewColumnSortMode.NotSortable };
            if (number) column.DefaultCellStyle.Alignment = column.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            table.Columns.Add(column);
        }
        table.Editable = [NewPower, NewWater];
        // Ô chữ khi đang gõ nằm gọn trong khung, không che mất viền.
        foreach (int c in table.Editable) table.Columns[c].DefaultCellStyle.Padding = new Padding(Px(8), Px(8), Px(9), Px(8));
        foreach (var row in rows)
        {
            var line = table.Rows[table.Rows.Add()];
            line.Tag = row;
            line.Cells[Room].Value = row.RoomCode;
            line.Cells[Tenant].Value = row.TenantName ?? "—";
            Fill(line, row.Electricity, OldPower, NewPower);
            Fill(line, row.Water, OldWater, NewWater);
            Judge(line);
        }
        table.CellEndEdit += (_, e) => { Judge(table.Rows[e.RowIndex]); Summary(); };
        table.EditingControlShowing += (_, e) =>
        {
            if (e.Control is not TextBox box) return;
            box.KeyPress -= DigitsOnly;
            box.KeyPress += DigitsOnly;
            box.BackColor = Ui.PanelColor;
            box.ForeColor = Ui.Ink;
        };
        table.CellPainting += PaintBox;

        close.Text = Ui.Text("Đóng");
        draft.Text = Ui.Text("Lưu nháp");
        confirm.Text = Ui.Text("Lưu và xác nhận");
        reasonLabel.Text = Ui.Text("Lý do sửa chỉ số đã xác nhận");
        reasonLabel.Visible = reason.Visible = corrects;
        close.Click += (_, _) => Close();
        draft.Click += async (_, _) => await SaveAsync(false);
        confirm.Click += async (_, _) => await SaveAsync(true);
        FormClosing += (_, e) => e.Cancel = saving;
        footer.Height = Px(corrects ? 122 : 72);
        footer.Controls.AddRange([summary, reasonLabel, reason, close, draft, confirm]);
        footer.Resize += (_, _) => ArrangeFooter();
        var body = new Panel { Name = "pnlBang", Dock = DockStyle.Fill, Padding = new Padding(Px(16), Px(14), Px(16), 0) };
        body.Controls.Add(table);
        Controls.AddRange([body, footer]);
        MinimumSize = new Size(Px(820), Px(300));
        ClientSize = new Size(Px(1040), Px(420));
    }

    private int Px(int v) => LogicalToDeviceUnits(v);

    private static void Fill(DataGridViewRow line, MeterReadingCell? cell, int previous, int current)
    {
        line.Cells[previous].Value = cell == null ? "—" : cell.Previous.ToString("N0");
        line.Cells[current].Value = cell?.Current?.ToString("N0") ?? "";
        line.Cells[current].ReadOnly = cell is null or { Locked: true };
    }

    private static void DigitsOnly(object? sender, KeyPressEventArgs e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar is not ('.' or ' ');

    /// <summary>Đọc số nguyên người dùng gõ; dấu chấm và dấu cách là dấu ngăn hàng nghìn. Để trống trả về null, gõ sai trả về -1.</summary>
    internal static decimal? Read(string? text)
    {
        var digits = (text ?? "").Replace(".", "").Replace(" ", "").Trim();
        return digits.Length == 0 ? null : digits.Length <= 12 && digits.All(char.IsAsciiDigit) ? decimal.Parse(digits) : -1;
    }

    // Tính số đã dùng và viết nhận xét ngay khi gõ xong một ô.
    private void Judge(DataGridViewRow line)
    {
        var row = (UtilityRow)line.Tag!;
        var notes = new List<string>();
        bool bad = false, odd = false;
        void One(MeterReadingCell? cell, int current, int used, string name, decimal minimum)
        {
            if (cell == null) { notes.Add($"{name}: {Ui.Text("chưa có công tơ")}"); return; }
            var value = Read(line.Cells[current].Value?.ToString());
            line.Cells[used].Value = null;
            if (value == null) return;
            if (value >= 0) line.Cells[current].Value = value.Value.ToString("N0");
            if (value < 0) { bad = true; notes.Add($"{name}: {Ui.Text("số không hợp lệ")}"); return; }
            if (value < cell.Previous) { bad = true; notes.Add($"{name}: {Ui.Text("nhỏ hơn số cũ")}"); return; }
            var usage = value.Value - cell.Previous;
            line.Cells[used].Value = usage.ToString("N0");
            if (cell.Average is { } average && ConsumptionRules.IsAnomaly(usage, [average], limits.AnomalyFactor, minimum))
            { odd = true; notes.Add($"{name}: {Ui.Text("cao hơn thường lệ")} ({average:N0})"); }
        }
        One(row.Electricity, NewPower, UsedPower, Ui.Text("Điện"), limits.AnomalyMinElectricity);
        One(row.Water, NewWater, UsedWater, Ui.Text("Nước"), limits.AnomalyMinWater);
        if (row.Electricity?.Locked == true || row.Water?.Locked == true) notes.Add(row.Electricity?.LockReason ?? row.Water?.LockReason ?? "");
        line.Cells[Remark].Value = string.Join(", ", notes.Where(n => n.Length > 0));
        line.Cells[Remark].ToolTipText = line.Cells[Remark].Value!.ToString();
        line.Cells[Remark].Style.ForeColor = bad ? Ui.Bad : odd ? Ui.Tone(StatusTone.Warning) : Ui.Muted;
        line.ErrorText = "";
        line.Cells[Remark].Tag = bad;
    }

    private void Summary()
    {
        int filled = table.Rows.Cast<DataGridViewRow>().Count(r => table.Editable.All(c => r.Cells[c].ReadOnly || Read(r.Cells[c].Value?.ToString()) >= 0));
        summary.Text = Ui.English ? $"{filled} / {table.RowCount} rooms filled in" : $"Đã nhập đủ {filled} / {table.RowCount} phòng";
    }

    // Ô cần gõ có khung như các ô nhập khác để phân biệt với ô chỉ xem.
    private void PaintBox(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || !table.Editable.Contains(e.ColumnIndex) || table[e.ColumnIndex, e.RowIndex].ReadOnly || e.Graphics == null) return;
        e.PaintBackground(e.CellBounds, false);
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var box = new Rectangle(e.CellBounds.X + Px(4), e.CellBounds.Y + Px(5), e.CellBounds.Width - Px(8) - 1, e.CellBounds.Height - Px(10) - 1);
        using var path = FieldPaint.Round(box, Px(4));
        using var fill = new SolidBrush(Ui.PanelColor);
        using var line = new Pen(table.CurrentCellAddress == new Point(e.ColumnIndex, e.RowIndex) ? FieldPaint.Accent : FieldPaint.Line);
        e.Graphics.FillPath(fill, path);
        e.Graphics.DrawPath(line, path);
        TextRenderer.DrawText(e.Graphics, e.FormattedValue?.ToString(), Font, Rectangle.Inflate(box, -Px(6), 0), Ui.Ink,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
        e.Handled = true;
    }

    internal async Task<bool> SaveAsync(bool approve)
    {
        if (saving) return false;
        table.EndEdit();
        var entries = new List<ReadingEntry>();
        foreach (DataGridViewRow line in table.Rows)
        {
            Judge(line);
            var row = (UtilityRow)line.Tag!;
            if (line.Cells[Remark].Tag is true)
            {
                MessageBox.Show(this, $"{Ui.Text("Phòng")} {row.RoomCode}: {line.Cells[Remark].Value}.", Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                table.CurrentCell = line.Cells[NewPower];
                return false;
            }
            void Take(MeterReadingCell? cell, int column, MeterKind kind)
            {
                if (cell is { Locked: false } && Read(line.Cells[column].Value?.ToString()) is { } value) entries.Add(new(row.RoomId, kind, value, cell.Note, reason.Text.Trim()));
            }
            Take(row.Electricity, NewPower, MeterKind.Electricity);
            Take(row.Water, NewWater, MeterKind.Water);
        }
        if (entries.Count == 0) { MessageBox.Show(this, Ui.Text("Chưa nhập chỉ số nào."), Text); return false; }
        saving = true;
        footer.Enabled = table.Enabled = false;
        try
        {
            var result = await service.SaveReadingsAsync(period, entries);
            if (!result.Success) { MessageBox.Show(this, result.ErrorSummary, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
            Changed = true;
            var problems = result.Value!.Problems;
            if (approve)
            {
                // Chỉ số đã xác nhận từ trước thì không còn gì để xác nhận, không phải lỗi.
                await service.ConfirmReadingsAsync(period, entries.Select(e => e.RoomId).Distinct().ToArray());
            }
            if (problems.Count > 0) { MessageBox.Show(this, string.Join(Environment.NewLine, problems), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning); return false; }
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); return false; }
        finally { saving = false; footer.Enabled = table.Enabled = true; }
        DialogResult = DialogResult.OK;
        return true;
    }

    private void ArrangeFooter()
    {
        int right = footer.ClientSize.Width - Px(12), top = footer.ClientSize.Height - Px(58);
        foreach (var button in new[] { confirm, draft, close })
        {
            int width = Math.Max(Px(100), TextRenderer.MeasureText(button.Text, Font).Width + Px(36));
            button.SetBounds(right -= width, top, width, Px(44));
            right -= Px(2);
        }
        summary.SetBounds(Px(18), top, Math.Max(1, right - Px(24)), Px(44));
        int caption = TextRenderer.MeasureText(reasonLabel.Text, Font).Width + Px(8);
        reasonLabel.SetBounds(Px(18), Px(12), caption, Px(44));
        reason.SetBounds(Px(18) + caption, Px(12), Math.Max(1, footer.ClientSize.Width - caption - Px(34)), Px(44));
    }

    // Cao vừa đủ số phòng, tối đa theo màn hình; con trỏ đặt sẵn ở ô đầu tiên còn trống.
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Ui.Apply(this);
        table.DefaultCellStyle.SelectionBackColor = Ui.PanelColor;
        table.DefaultCellStyle.SelectionForeColor = Ui.Ink;
        table.AlternatingRowsDefaultCellStyle.BackColor = Ui.PanelColor;
        var area = Screen.FromControl(Owner ?? this).WorkingArea;
        int rows = table.ColumnHeadersHeight + Math.Max(3, table.RowCount) * table.RowTemplate.Height + Px(20);
        ClientSize = new Size(Math.Min(ClientSize.Width, area.Width - Px(40)), Math.Min(rows + footer.Height, area.Height - Px(70)));
        if (Owner != null && StartPosition == FormStartPosition.CenterParent) CenterToParent();
        ArrangeFooter();
        Summary();
        var empty = table.Rows.Cast<DataGridViewRow>().SelectMany(r => table.Editable.Select(c => r.Cells[c])).Where(c => !c.ReadOnly).ToList();
        if ((empty.FirstOrDefault(c => string.IsNullOrEmpty(c.Value?.ToString())) ?? empty.FirstOrDefault()) is { } first) { table.CurrentCell = first; ActiveControl = table; }
    }
}
