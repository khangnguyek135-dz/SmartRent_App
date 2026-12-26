namespace SmartRent.WinForms;

/// <summary>
/// Thanh lọc nhanh phía trên bảng: mỗi trạng thái một nút kèm số dòng, tự xuống hàng khi cửa sổ hẹp.
/// Khi có dòng được đánh dấu, thanh này đổi thành các thao tác cho những dòng đó.
/// </summary>
internal sealed class FilterBar : Control
{
    internal sealed record Item(string Key, string Text, StatusTone Tone = StatusTone.Neutral);
    internal sealed record Command(string Text, Action Run, bool Primary = false, bool Enabled = true);

    private readonly Item[] items;
    private readonly int[] counts;
    private readonly List<(Rectangle Area, int Index)> spots = [];
    private int selected, hover = -1, focus;
    private string? caption;
    private Command[] commands = [];
    private Command? side;

    /// <summary>Chỉ báo khi người dùng bấm, không báo khi chương trình tự đổi.</summary>
    internal event Action? Picked;

    internal FilterBar(params Item[] items)
    {
        this.items = items;
        counts = new int[items.Length];
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        Font = new Font("Segoe UI", 9.5F);
        TabStop = true;
        Dock = DockStyle.Top;
        AccessibleRole = AccessibleRole.PageTabList;
        Height = 44;
    }

    internal IReadOnlyList<Item> Items => items;
    internal int Count(string key) => counts[Array.FindIndex(items, i => i.Key == key)];
    internal bool Selecting => caption != null;
    internal IReadOnlyList<Command> Commands => commands;
    internal Command? Side => side;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal string Key
    {
        get => items[selected].Key;
        set { selected = Math.Max(0, Array.FindIndex(items, i => i.Key == value)); focus = selected; Arrange(); }
    }

    internal void SetCounts(params int[] values)
    {
        for (int i = 0; i < counts.Length; i++) counts[i] = i < values.Length ? values[i] : 0;
        Arrange();
    }

    /// <summary>Nút phụ sát mép phải, ví dụ tình trạng chốt kỳ.</summary>
    internal void SetSide(Command? command) { side = command; Arrange(); }

    internal void ShowCommands(string text, params Command[] list) { caption = text; commands = list; hover = -1; focus = 0; Arrange(); }
    internal void ShowFilters() { if (caption == null) return; caption = null; commands = []; hover = -1; focus = selected; Arrange(); }

    private int Px(int v) => LogicalToDeviceUnits(v);
    private int ChipHeight => Px(30);
    private int Total => caption == null ? items.Length : commands.Length;
    private string Label(int index) => index == Total ? Ui.Text(side!.Text) : Ui.Text(caption == null ? items[index].Text : commands[index].Text);

    private int WidthOf(int index)
    {
        int width = TextRenderer.MeasureText(Label(index), Font, Size.Empty, TextFormatFlags.NoPadding).Width + Px(24);
        return caption == null && index < Total ? width + Px(8) + TextRenderer.MeasureText(counts[index].ToString(), Font, Size.Empty, TextFormatFlags.NoPadding).Width : width;
    }

    private Rectangle CaptionArea => new(Px(2), Px(6), caption == null ? 0 : TextRenderer.MeasureText(caption, Font).Width + Px(12), ChipHeight);

    // Xếp nút từ trái sang, hết chỗ thì xuống hàng. Chiều cao thanh đi theo số hàng.
    private void Arrange()
    {
        spots.Clear();
        int x = CaptionArea.Right, y = Px(6), right = Math.Max(Px(200), ClientSize.Width);
        for (int i = 0; i < Total + (side != null && caption == null ? 1 : 0); i++)
        {
            int width = WidthOf(i);
            if (x + width > right && x > Px(2)) { x = Px(2); y += ChipHeight + Px(6); }
            if (i == Total) x = Math.Max(x, right - width - 1);
            spots.Add((new Rectangle(x, y, width, ChipHeight), i));
            x += width + Px(8);
        }
        int height = y + ChipHeight + Px(9);
        if (Height != height) Height = height;
        AccessibleName = string.Join(", ", spots.Select(s => Label(s.Index)));
        Invalidate();
    }

    protected override void OnResize(EventArgs e) { base.OnResize(e); if (items != null) Arrange(); }
    protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); if (items != null) Arrange(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Ui.PanelColor);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
        if (caption != null) TextRenderer.DrawText(g, caption, Font, CaptionArea, Ui.Ink, flags);
        foreach (var (area, i) in spots)
        {
            bool filter = caption == null && i < Total, on = filter && i == selected || caption != null && commands[i].Primary;
            bool enabled = Enabled && (filter || (i == Total ? side! : commands[i]).Enabled);
            using var path = FieldPaint.Round(new Rectangle(area.X, area.Y, area.Width - 1, area.Height - 1), filter ? area.Height / 2 - 1 : Px(5));
            using var fill = new SolidBrush(on && enabled ? FieldPaint.Accent : hover == i && enabled ? FieldPaint.Hover : Ui.PanelColor);
            using var line = new Pen(on && enabled || Focused && i == focus && ShowFocusCues ? FieldPaint.Accent : FieldPaint.Line);
            g.FillPath(fill, path);
            g.DrawPath(line, path);
            var ink = !enabled ? FieldPaint.Faded : on ? Color.White : Ui.Ink;
            var inner = new Rectangle(area.X + Px(12), area.Y, area.Width - Px(24), area.Height);
            TextRenderer.DrawText(g, Label(i), Font, inner, ink, flags);
            if (!filter) continue;
            var tone = on ? Color.White : counts[i] == 0 || items[i].Tone == StatusTone.Neutral ? Ui.Muted : Ui.Tone(items[i].Tone);
            TextRenderer.DrawText(g, counts[i].ToString(), Font, inner, tone, flags | TextFormatFlags.Right);
        }
    }

    private int At(Point p) => spots.Where(s => s.Area.Contains(p)).Select(s => s.Index).DefaultIfEmpty(-1).First();

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int now = At(e.Location);
        Cursor = now >= 0 ? Cursors.Hand : Cursors.Default;
        if (now == hover) return;
        hover = now;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = -1; Invalidate(); }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button == MouseButtons.Left) Press(At(e.Location));
    }

    /// <summary>Bấm nút theo vị trí, dùng chung cho chuột, bàn phím và kiểm thử.</summary>
    internal void Press(int index)
    {
        if (index < 0 || !Enabled) return;
        focus = index;
        if (index == Total) { if (side!.Enabled) side.Run(); return; }
        if (caption != null) { if (commands[index].Enabled) commands[index].Run(); return; }
        if (index == selected) return;
        selected = index;
        Invalidate();
        Picked?.Invoke();
    }

    /// <summary>Góc dưới bên trái của nút sát mép phải, để mở danh sách ngay dưới nút.</summary>
    internal Point SideCorner => spots.Count == 0 ? Point.Empty : new Point(spots[^1].Area.Left, spots[^1].Area.Bottom + Px(2));

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is Keys.Left or Keys.Right || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (spots.Count == 0) return;
        if (e.KeyCode is Keys.Left or Keys.Right)
        {
            focus = Math.Clamp(focus + (e.KeyCode == Keys.Right ? 1 : -1), 0, spots.Count - 1);
            Invalidate();
        }
        else if (e.KeyCode is Keys.Space or Keys.Enter) { Press(Math.Min(focus, spots.Count - 1)); e.SuppressKeyPress = true; }
    }
}
