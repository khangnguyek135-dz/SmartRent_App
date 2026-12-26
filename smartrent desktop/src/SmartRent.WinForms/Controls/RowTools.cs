using System.Drawing.Drawing2D;

namespace SmartRent.WinForms;

// Hai cột công cụ kế thừa cột nút, nhờ vậy mọi chỗ chỉ làm việc với cột dữ liệu
// (xuất CSV, sắp xếp, tìm trong bảng, xem chi tiết) tự bỏ qua chúng.
internal sealed class ActionColumn : DataGridViewButtonColumn;
internal sealed class PickColumn : DataGridViewButtonColumn;

internal enum RowPart { Main, Menu, Status }

/// <summary>
/// Thêm vào bảng: ô đánh dấu nhiều dòng, nhãn trạng thái có mũi tên để đổi ngay trên dòng,
/// và nút thao tác gồm việc nên làm tiếp theo cùng danh sách đầy đủ.
/// </summary>
internal sealed class RowTools
{
    private readonly DataGridView grid;
    private readonly ActionColumn actions = new() { Name = "colThaoTac", HeaderText = "Thao tác", AutoSizeMode = DataGridViewAutoSizeColumnMode.None, Resizable = DataGridViewTriState.False };
    private readonly PickColumn? pick;
    private readonly DataGridViewColumn? status;
    private readonly HashSet<int> picked = [];
    private (int Row, int Column, bool Arrow) hover = (-1, -1, false);
    private int anchor = -1;

    /// <summary>Việc nên làm tiếp theo của dòng; null thì chỉ có nút mở danh sách.</summary>
    internal Func<object, string?> Main { get; init; } = _ => null;
    internal Func<object, StatusTone> Tone { get; init; } = _ => StatusTone.Neutral;
    internal Func<object, bool> CanChange { get; init; } = _ => false;
    /// <summary>Cột phụ được ẩn dần khi cửa sổ hẹp, để nút thao tác luôn hiện. Xuất CSV và trang chi tiết vẫn có đủ.</summary>
    internal string[] Spare { get; init; } = [];
    /// <summary>Bấm vào một phần của dòng; điểm là góc để mở danh sách, tính theo bảng.</summary>
    internal event Action<object, RowPart, Point>? Pressed;
    internal event Action? PickChanged;

    private readonly Func<object, int>? key;

    internal RowTools(DataGridView grid, string? statusColumn = null, Func<object, int>? pickKey = null)
    {
        this.grid = grid;
        key = pickKey;
        status = statusColumn == null ? null : grid.Columns.Cast<DataGridViewColumn>().First(c => c.DataPropertyName == statusColumn);
        if (pickKey != null)
        {
            pick = new PickColumn { Name = "colChon", HeaderText = "", Width = Px(42), AutoSizeMode = DataGridViewAutoSizeColumnMode.None, Resizable = DataGridViewTriState.False };
            grid.Columns.Insert(0, pick);
        }
        grid.Columns.Add(actions);
        grid.RowTemplate.Height = Px(40);
        grid.CellPainting += Paint;
        grid.CellMouseMove += (_, e) => Hover(e.RowIndex, e.ColumnIndex, e.X);
        grid.CellMouseLeave += (_, _) => Hover(-1, -1, 0);
        grid.CellMouseDown += MouseDown;
        grid.CellMouseClick += MouseClick;
        grid.KeyDown += KeyDown;
        var fitted = (grid.Width, Scrolls);
        bool waiting = false;
        grid.SizeChanged += (_, _) =>
        {
            if (waiting || (grid.Width, Scrolls) == fitted || !grid.IsHandleCreated) return;
            waiting = true;
            grid.BeginInvoke(() => { waiting = false; fitted = (grid.Width, Scrolls); Fit(); });
        };
    }

    private int Px(int v) => grid.LogicalToDeviceUnits(v);
    private int ArrowWidth => Px(26);

    // ----- Đánh dấu dòng -----
    private IEnumerable<DataGridViewRow> Rows => grid.Rows.Cast<DataGridViewRow>().Where(r => r.Visible && r.Tag != null);
    internal IReadOnlyList<object> Picked => key == null ? [] : Rows.Where(r => picked.Contains(key(r.Tag!))).Select(r => r.Tag!).ToList();

    internal void SetPicked(IEnumerable<int> keys)
    {
        picked.Clear();
        picked.UnionWith(keys);
        Changed();
    }

    /// <summary>Bỏ đánh dấu các dòng không còn trên bảng, để thao tác chung không đụng tới dòng đang bị ẩn.</summary>
    internal void Prune()
    {
        if (key == null) return;
        picked.IntersectWith(Rows.Select(r => key(r.Tag!)).ToHashSet());
        anchor = -1;
        Changed();
    }

    private void Changed()
    {
        if (pick != null) grid.InvalidateColumn(pick.Index);
        PickChanged?.Invoke();
    }

    private void Toggle(int row, bool range)
    {
        if (key == null || grid.Rows[row].Tag is not { } item) return;
        bool on = !picked.Contains(key(item));
        // Giữ Shift để đánh dấu cả đoạn từ dòng bấm trước.
        int from = range && anchor >= 0 && anchor < grid.Rows.Count ? anchor : row;
        for (int i = Math.Min(from, row); i <= Math.Max(from, row); i++)
            if (grid.Rows[i] is { Visible: true, Tag: { } tag }) { if (on) picked.Add(key(tag)); else picked.Remove(key(tag)); }
        anchor = row;
        Changed();
    }

    internal void ToggleAll()
    {
        if (key == null) return;
        var all = Rows.Select(r => key(r.Tag!)).ToList();
        SetPicked(all.Count > 0 && all.All(picked.Contains) ? [] : all);
    }

    // ----- Chuột và bàn phím -----
    private void Hover(int row, int column, int x)
    {
        var now = (row, column, row >= 0 && column == actions.Index && x >= grid.Columns[column].Width - Px(6) - ArrowWidth);
        bool hand = row >= 0 && (column == actions.Index || column == pick?.Index || column == status?.Index && grid.Rows[row].Tag is { } tag && CanChange(tag))
            || row == -1 && column >= 0 && column == pick?.Index;
        grid.Cursor = hand ? Cursors.Hand : Cursors.Default;
        if (now == hover) return;
        var before = hover;
        hover = now;
        foreach (var cell in new (int Row, int Column, bool Arrow)[] { before, now })
            if (cell.Row >= 0 && cell.Row < grid.Rows.Count && cell.Column >= 0) grid.InvalidateCell(cell.Column, cell.Row);
    }

    private void MouseDown(object? sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.ColumnIndex < 0) return;
        if (e.Button == MouseButtons.Left && e.ColumnIndex == pick?.Index)
        {
            if (e.RowIndex < 0) ToggleAll(); else Toggle(e.RowIndex, Control.ModifierKeys.HasFlag(Keys.Shift));
        }
        if (e.Button == MouseButtons.Right && e.RowIndex >= 0) grid.CurrentCell = grid.Rows[e.RowIndex].Cells[e.ColumnIndex];
    }

    private void MouseClick(object? sender, DataGridViewCellMouseEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex < 0 || grid.Rows[e.RowIndex].Tag is not { } item) return;
        var cell = grid.GetCellDisplayRectangle(e.ColumnIndex, e.RowIndex, false);
        if (e.Button == MouseButtons.Right) Pressed?.Invoke(item, RowPart.Menu, new Point(cell.Left + e.X, cell.Top + e.Y));
        else if (e.Button != MouseButtons.Left) return;
        else if (e.ColumnIndex == actions.Index)
        {
            bool arrow = Main(item) == null || e.X >= cell.Width - Px(6) - ArrowWidth;
            Pressed?.Invoke(item, arrow ? RowPart.Menu : RowPart.Main, new Point(cell.Left + Px(6), cell.Bottom - Px(4)));
        }
        else if (e.ColumnIndex == status?.Index && CanChange(item))
            Pressed?.Invoke(item, RowPart.Status, new Point(cell.Left + Px(6), cell.Bottom - Px(4)));
    }

    // Phím cách đánh dấu dòng, phím Menu hoặc Shift+F10 mở danh sách thao tác.
    private void KeyDown(object? sender, KeyEventArgs e)
    {
        if (grid.CurrentRow is not { Visible: true, Tag: { } item } row) return;
        if (e.KeyCode == Keys.Space && key != null) Toggle(row.Index, e.Shift);
        else if (e.KeyCode == Keys.A && e.Control && key != null) ToggleAll();
        else if (e.KeyCode == Keys.Apps || e.KeyCode == Keys.F10 && e.Shift)
        {
            var cell = grid.GetCellDisplayRectangle(actions.Index, row.Index, false);
            Pressed?.Invoke(item, RowPart.Menu, new Point(cell.Left + Px(6), cell.Bottom));
        }
        else return;
        e.Handled = e.SuppressKeyPress = true;
    }

    // ----- Bề ngang -----
    /// <summary>Chỉnh cột sau khi nạp dữ liệu: nút vừa chữ dài nhất, cột trạng thái chừa chỗ cho khung và mũi tên.</summary>
    internal void Fit()
    {
        var spare = Spare.Select(name => grid.Columns.Cast<DataGridViewColumn>().First(c => c.DataPropertyName == name)).ToList();
        foreach (var column in spare) column.Visible = true;
        FrmChinh.FitColumns(grid);
        var labels = Rows.Select(r => Main(r.Tag!)).OfType<string>().Distinct().ToList();
        int text = labels.Count == 0 ? 0 : labels.Max(t => TextRenderer.MeasureText(Ui.Text(t), ButtonFont, Size.Empty, TextFormatFlags.NoPadding).Width) + Px(22);
        actions.Width = Math.Max(Px(82), text + ArrowWidth + Px(12));
        if (status == null || grid.Rows.Count == 0) { Hide(spare); return; }
        int widest = Rows.Select(r => PillWidth(r)).DefaultIfEmpty().Max() + Px(12);
        status.MinimumWidth = Math.Max(Px(60), widest);
        status.FillWeight = Math.Max(1, widest);
        Hide(spare);
    }

    // Ẩn lần lượt từng cột phụ cho tới khi các cột còn lại đủ chỗ hiện trọn chữ.
    // Tự tính bề ngang từng cột: chế độ tự giãn của bảng làm tròn dư vài điểm và giữ tỉ lệ cũ, đẩy nút thao tác ra ngoài.
    private void Hide(List<DataGridViewColumn> spare)
    {
        int room = grid.ClientSize.Width - (Scrolls ? SystemInformation.VerticalScrollBarWidth : 0);
        float Full(DataGridViewColumn c) => Math.Max(c.FillWeight, c.MinimumWidth);
        float Need(DataGridViewColumn c) => Math.Max(c.MinimumWidth, Math.Min(c.FillWeight,
            Px(c.DataPropertyName switch { "PropertyName" => 130, "TenantName" => 230, var name => name.EndsWith("Name", StringComparison.Ordinal) ? 170 : 150 })));
        List<DataGridViewColumn> Shown() => grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible && c is not DataGridViewButtonColumn).ToList();
        room -= grid.Columns.Cast<DataGridViewColumn>().Where(c => c.Visible && c is DataGridViewButtonColumn).Sum(c => c.Width);
        foreach (var column in spare)
        {
            if (Shown().Sum(Need) <= room) break;
            column.Visible = false;
        }
        var list = Shown();
        if (list.Count == 0 || room < list.Count * Px(20)) return;
        // Đủ chỗ thì chia theo chữ dài nhất; chật dần thì lùi về mức cần thiết, rồi mức tối thiểu.
        var levels = new[] { list.Select(c => (float)c.MinimumWidth).ToArray(), list.Select(Need).ToArray(), list.Select(Full).ToArray() };
        float[] result;
        if (room >= levels[2].Sum()) result = levels[2].Select(w => w * room / levels[2].Sum()).ToArray();
        else if (room <= levels[0].Sum())
        {
            // Tên người, tên cơ sở co trước; mã, số tiền và trạng thái giữ nguyên nếu còn được.
            bool IsName(int i) => list[i].DataPropertyName.EndsWith("Name", StringComparison.Ordinal);
            float names = levels[0].Where((_, i) => IsName(i)).Sum(), rest = names - (levels[0].Sum() - room);
            bool enough = rest >= Px(70) * list.Where((_, i) => IsName(i)).Count() && names > 0;
            result = levels[0].Select((w, i) => !enough ? w * room / levels[0].Sum() : IsName(i) ? w * rest / names : w).ToArray();
        }
        else
        {
            int i = room >= levels[1].Sum() ? 1 : 0;
            float low = levels[i].Sum(), part = (room - low) / (levels[i + 1].Sum() - low);
            result = levels[i].Zip(levels[i + 1], (from, to) => from + (to - from) * part).ToArray();
        }
        int left = room;
        for (int i = 0; i < list.Count; i++)
        {
            int width = i == list.Count - 1 ? left : (int)result[i];
            left -= width;
            list[i].AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
            list[i].MinimumWidth = Math.Min(list[i].MinimumWidth, width);
            list[i].Width = width;
        }
    }

    private bool Scrolls => grid.ColumnHeadersHeight + grid.Rows.Count * grid.RowTemplate.Height > grid.ClientSize.Height;

    private int PillWidth(DataGridViewRow row) => TextRenderer.MeasureText(row.Cells[status!.Index].FormattedValue?.ToString() ?? "", ButtonFont, Size.Empty, TextFormatFlags.NoPadding).Width
        + Px(20) + (CanChange(row.Tag!) ? Px(16) : 0);

    private Font? buttonFont;
    private Font ButtonFont => buttonFont ??= new Font("Segoe UI", 9F);

    // ----- Vẽ -----
    private void Paint(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.ColumnIndex < 0 || e.Graphics == null) return;
        if (e.ColumnIndex == pick?.Index) PaintPick(e);
        else if (e.RowIndex >= 0 && e.ColumnIndex == actions.Index) PaintAction(e);
        else if (e.RowIndex >= 0 && e.ColumnIndex == status?.Index) PaintStatus(e);
    }

    private static void Background(DataGridViewCellPaintingEventArgs e)
    {
        e.PaintBackground(e.CellBounds, (e.State & DataGridViewElementStates.Selected) != 0);
        e.Graphics!.SmoothingMode = SmoothingMode.AntiAlias;
        e.Handled = true;
    }

    private void PaintPick(DataGridViewCellPaintingEventArgs e)
    {
        Background(e);
        bool on, some = false;
        if (e.RowIndex < 0)
        {
            int all = Rows.Count(), count = Rows.Count(r => picked.Contains(key!(r.Tag!)));
            on = all > 0 && count == all;
            some = count > 0 && !on;
        }
        else if (grid.Rows[e.RowIndex].Tag is { } item) on = picked.Contains(key!(item));
        else return;
        int size = Px(17);
        var box = new Rectangle(e.CellBounds.X + (e.CellBounds.Width - size) / 2, e.CellBounds.Y + (e.CellBounds.Height - size) / 2, size, size);
        using var path = FieldPaint.Round(box, Px(4));
        using var fill = new SolidBrush(on || some ? FieldPaint.Accent : Ui.PanelColor);
        using var line = new Pen(on || some || hover.Row == e.RowIndex && hover.Column == e.ColumnIndex ? FieldPaint.Accent : FieldPaint.Faded);
        e.Graphics!.FillPath(fill, path);
        e.Graphics.DrawPath(line, path);
        using var mark = new Pen(Color.White, Px(10) * 0.18f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        if (on) e.Graphics.DrawLines(mark, new PointF[] { new(box.X + size * .24f, box.Y + size * .52f), new(box.X + size * .43f, box.Y + size * .7f), new(box.X + size * .76f, box.Y + size * .32f) });
        else if (some) e.Graphics.DrawLine(mark, box.X + size * .28f, box.Y + size * .5f, box.X + size * .72f, box.Y + size * .5f);
    }

    private void PaintAction(DataGridViewCellPaintingEventArgs e)
    {
        Background(e);
        if (grid.Rows[e.RowIndex].Tag is not { } item) return;
        var g = e.Graphics!;
        string? main = Main(item);
        int height = Px(28);
        var all = new Rectangle(e.CellBounds.X + Px(6), e.CellBounds.Y + (e.CellBounds.Height - height) / 2, e.CellBounds.Width - Px(12) - 1, height - 1);
        var arrow = new Rectangle(all.Right - ArrowWidth, all.Y, ArrowWidth, all.Height);
        if (main == null) all = arrow;
        bool here = hover.Row == e.RowIndex && hover.Column == e.ColumnIndex;
        using var path = FieldPaint.Round(all, Px(5));
        using var fill = new SolidBrush(Ui.PanelColor);
        using var over = new SolidBrush(FieldPaint.Hover);
        using var line = new Pen(here ? FieldPaint.Accent : FieldPaint.Line);
        g.FillPath(fill, path);
        if (here)
        {
            var state = g.Save();
            g.SetClip(hover.Arrow || main == null ? arrow : Rectangle.FromLTRB(all.X, all.Y, arrow.X, all.Bottom + 1));
            g.FillPath(over, path);
            g.Restore(state);
        }
        g.DrawPath(line, path);
        FieldPaint.Arrow(g, grid, arrow, 2, here && hover.Arrow ? FieldPaint.Accent : Ui.Muted);
        if (main == null) return;
        g.DrawLine(line, arrow.X, all.Y + Px(5), arrow.X, all.Bottom - Px(5));
        TextRenderer.DrawText(g, Ui.Text(main), ButtonFont, Rectangle.FromLTRB(all.X, all.Y, arrow.X, all.Bottom), Ui.Tone(StatusTone.Primary),
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
    }

    private void PaintStatus(DataGridViewCellPaintingEventArgs e)
    {
        Background(e);
        var text = e.FormattedValue?.ToString();
        if (string.IsNullOrEmpty(text) || grid.Rows[e.RowIndex].Tag is not { } item) return;
        bool change = CanChange(item), here = change && hover.Row == e.RowIndex && hover.Column == e.ColumnIndex;
        int height = Px(26), width = Math.Min(e.CellBounds.Width - Px(8), PillWidth(grid.Rows[e.RowIndex]));
        var pill = new Rectangle(e.CellBounds.X + Px(6), e.CellBounds.Y + (e.CellBounds.Height - height) / 2, width - 1, height - 1);
        Pill(e.Graphics!, grid, pill, text, Ui.Tone(Tone(item)), ButtonFont, change, here);
    }

    /// <summary>Nhãn trạng thái: nền nhạt cùng tông với chữ, có mũi tên nếu bấm đổi được.</summary>
    internal static void Pill(Graphics g, Control owner, Rectangle area, string text, Color tone, Font font, bool arrow = false, bool hover = false)
    {
        int Px(int v) => owner.LogicalToDeviceUnits(v);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = FieldPaint.Round(area, area.Height / 2 - 1);
        using var fill = new SolidBrush(Ui.Blend(tone, Ui.PanelColor, hover ? 0.26f : 0.13f));
        g.FillPath(fill, path);
        if (arrow)
        {
            using var line = new Pen(Ui.Blend(tone, Ui.PanelColor, hover ? 1f : 0.45f));
            g.DrawPath(line, path);
            FieldPaint.Arrow(g, owner, new Rectangle(area.Right - Px(22), area.Y, Px(16), area.Height), 2, tone);
        }
        TextRenderer.DrawText(g, text, font, Rectangle.FromLTRB(area.X + Px(9), area.Y, area.Right - (arrow ? Px(22) : Px(7)), area.Bottom), tone,
            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
    }
}
