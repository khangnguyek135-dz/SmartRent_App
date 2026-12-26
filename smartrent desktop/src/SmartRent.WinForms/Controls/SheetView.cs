using System.Text;

namespace SmartRent.WinForms;

/// <summary>
/// Trang xem hồ sơ được vẽ trực tiếp: tiêu đề, các cặp thông tin, bảng và phần tổng cộng.
/// Hóa đơn, phòng và khách thuê dùng chung nên trông giống nhau và tự co theo cửa sổ.
/// </summary>
internal sealed class SheetView : Control
{
    internal sealed record Column(string Text, float Weight, bool Right = false, bool Bold = false);

    private delegate int Block(Graphics g, int y, bool draw);
    private const TextFormatFlags Wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

    private readonly List<Block> blocks = [];
    private readonly StringBuilder plain = new();
    private readonly Font normal = new("Segoe UI", 10F), bold = new("Segoe UI", 10F, FontStyle.Bold), small = new("Segoe UI", 9F),
        smallBold = new("Segoe UI", 9F, FontStyle.Bold), title = new("Segoe UI Semibold", 15F), big = new("Segoe UI Semibold", 14F);

    internal SheetView()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Dock = DockStyle.Top;
        AccessibleRole = AccessibleRole.Document;
        var copy = Ui.Menu();
        copy.Items.Add(Ui.Text("Sao chép nội dung")).Click += (_, _) => { if (plain.Length > 0) Clipboard.SetText(PlainText); };
        ContextMenuStrip = copy;
    }

    /// <summary>Toàn bộ chữ trên trang, dùng khi sao chép, cho trình đọc màn hình và kiểm thử.</summary>
    internal string PlainText => plain.ToString();

    private int Px(int v) => LogicalToDeviceUnits(v);
    private int Edge => Px(24);
    private int Wide => Math.Max(Px(200), Width - 2 * Edge);

    internal void Clear() { blocks.Clear(); plain.Clear(); }

    /// <summary>Gọi sau khi thêm xong nội dung để tính lại chiều cao.</summary>
    internal void Done()
    {
        AccessibleDescription = PlainText;
        Measure();
        Invalidate();
    }

    private void Measure()
    {
        if (blocks.Count == 0) return;
        using var g = CreateGraphics();
        int y = Px(20);
        foreach (var block in blocks) y += block(g, y, false);
        Height = y + Px(18);
    }

    protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); if (IsHandleCreated) Measure(); }
    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Measure(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Parent?.BackColor ?? Ui.PanelColor);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using (var path = FieldPaint.Round(new Rectangle(0, 0, Width - 1, Height - 1), Px(8)))
        using (var fill = new SolidBrush(Ui.PanelColor))
        using (var line = new Pen(FieldPaint.Line))
        {
            g.FillPath(fill, path);
            g.DrawPath(line, path);
        }
        int y = Px(20);
        foreach (var block in blocks) y += block(g, y, true);
    }

    private static Size Fit(Graphics g, string text, Font font, int width) => TextRenderer.MeasureText(g, text, font, new Size(Math.Max(1, width), int.MaxValue), Wrap);
    private static void Write(Graphics g, string text, Font font, Rectangle area, Color color, TextFormatFlags extra = 0) => TextRenderer.DrawText(g, text, font, area, color, Wrap | extra);

    // ----- Các phần nội dung -----
    internal void Header(string caption, string? sub, string? status = null, StatusTone tone = StatusTone.Neutral, string? right = null, string? rightSub = null)
    {
        plain.AppendLine(caption).AppendLine(sub).AppendLine(string.Join("  ", new[] { right, rightSub, status }.Where(t => t != null)));
        blocks.Add((g, y, draw) =>
        {
            int half = right == null && status == null ? Wide : Wide * 58 / 100, other = Wide - half - Px(12), x = Edge + half + Px(12);
            var name = Fit(g, caption, title, half);
            var under = string.IsNullOrEmpty(sub) ? Size.Empty : Fit(g, sub, small, half);
            int left = name.Height + (under.Height == 0 ? 0 : Px(3) + under.Height), top = y;
            var code = right == null ? Size.Empty : Fit(g, right, bold, other);
            var note = rightSub == null ? Size.Empty : Fit(g, rightSub, small, other);
            int side = code.Height + (note.Height == 0 ? 0 : Px(3) + note.Height) + (status == null ? 0 : Px(34));
            if (draw)
            {
                Write(g, caption, title, new(Edge, y, half, name.Height), Ui.Ink);
                if (under.Height > 0) Write(g, sub!, small, new(Edge, y + name.Height + Px(3), half, under.Height), Ui.Muted);
                if (right != null) Write(g, right, bold, new(x, top, other, code.Height), Ui.Ink, TextFormatFlags.Right);
                top += code.Height + Px(3);
                if (rightSub != null) { Write(g, rightSub, small, new(x, top, other, note.Height), Ui.Muted, TextFormatFlags.Right); top += note.Height; }
                if (status != null)
                {
                    int width = Math.Min(other, TextRenderer.MeasureText(g, status, smallBold, Size.Empty, TextFormatFlags.NoPadding).Width + Px(20));
                    RowTools.Pill(g, this, new(Edge + Wide - width, top + Px(6), width - 1, Px(26)), status, Ui.Tone(tone), smallBold);
                }
            }
            return Math.Max(left, side) + Px(14);
        });
    }

    internal void Section(string text)
    {
        text = Ui.Text(text);
        plain.AppendLine().AppendLine(text.ToUpper());
        blocks.Add((g, y, draw) =>
        {
            int height = Fit(g, text, bold, Wide).Height;
            if (draw)
            {
                Write(g, text, bold, new(Edge, y + Px(12), Wide, height), Ui.Tone(StatusTone.Primary));
                using var line = new Pen(FieldPaint.Line);
                g.DrawLine(line, Edge, y + Px(17) + height, Edge + Wide, y + Px(17) + height);
            }
            return height + Px(26);
        });
    }

    /// <summary>Các cặp tên và giá trị, xếp hai cột khi đủ rộng. Giá trị trống được bỏ qua.</summary>
    internal void Facts(params (string Label, string? Value)[] items)
    {
        var shown = items.Where(i => !string.IsNullOrWhiteSpace(i.Value)).Select(i => (Label: Ui.Text(i.Label), Value: i.Value!.Trim())).ToArray();
        foreach (var (label, value) in shown) plain.AppendLine($"{label}: {value}");
        blocks.Add((g, y, draw) =>
        {
            int columns = Wide > Px(560) ? 2 : 1, gap = Px(24), width = (Wide - (columns - 1) * gap) / columns;
            int caption = Math.Min(width * 45 / 100, shown.Select(i => TextRenderer.MeasureText(g, i.Label, small, Size.Empty, TextFormatFlags.NoPadding).Width).DefaultIfEmpty().Max() + Px(14));
            int start = y;
            for (int i = 0; i < shown.Length; i += columns)
            {
                int height = 0;
                for (int c = 0; c < columns && i + c < shown.Length; c++)
                {
                    var (label, value) = shown[i + c];
                    int x = Edge + c * (width + gap);
                    height = Math.Max(height, Math.Max(Fit(g, value, normal, width - caption).Height, Fit(g, label, small, caption - Px(8)).Height));
                    if (!draw) continue;
                    Write(g, label, small, new(x, y + Px(1), caption - Px(8), Px(200)), Ui.Muted);
                    Write(g, value, normal, new(x + caption, y, width - caption, Px(400)), Ui.Ink);
                }
                y += height + Px(7);
            }
            return y - start + Px(2);
        });
    }

    /// <summary>Bảng. Dòng đầu của ô là nội dung chính, các dòng sau in nhỏ và nhạt để giải thích.</summary>
    internal void Table(Column[] columns, IEnumerable<string?[]> source, string? empty = null)
    {
        var rows = source.ToArray();
        if (rows.Length == 0) { Note(empty ?? "Chưa có dữ liệu"); return; }
        var heads = columns.Select(c => Ui.Text(c.Text)).ToArray();
        plain.AppendLine(string.Join("  |  ", heads));
        foreach (var row in rows) plain.AppendLine(string.Join("  |  ", row.Select(t => (t ?? "").ReplaceLineEndings("; "))));
        float all = columns.Sum(c => c.Weight);
        blocks.Add((g, y, draw) =>
        {
            int gap = Px(12), start = y, x = Edge + Px(10), room = Wide - Px(20) - gap * (columns.Length - 1);
            var cells = new (int X, int Width)[columns.Length];
            for (int c = 0; c < columns.Length; c++) { cells[c] = (x, (int)(room * columns[c].Weight / all)); x += cells[c].Width + gap; }
            int head = heads.Select((h, c) => Fit(g, h, smallBold, cells[c].Width).Height).Max() + Px(12);
            if (draw)
            {
                using var back = new SolidBrush(Ui.Blend(Ui.Tone(StatusTone.Primary), Ui.PanelColor, 0.07f));
                using var path = FieldPaint.Round(new(Edge, y, Wide, head), Px(4));
                g.FillPath(back, path);
                for (int c = 0; c < columns.Length; c++)
                    Write(g, heads[c], smallBold, new(cells[c].X, y + Px(6), cells[c].Width, head), Ui.Muted, columns[c].Right ? TextFormatFlags.Right : 0);
            }
            y += head;
            using var line = new Pen(FieldPaint.Line);
            for (int r = 0; r < rows.Length; r++)
            {
                int height = 0;
                for (int c = 0; c < columns.Length; c++)
                {
                    int top = y + Px(7);
                    bool first = true;
                    foreach (var part in (rows[r][c] ?? "").Split('\n'))
                    {
                        var font = !first ? small : columns[c].Bold ? bold : normal;
                        int tall = Fit(g, part.Length == 0 ? " " : part, font, cells[c].Width).Height;
                        if (draw) Write(g, part, font, new(cells[c].X, top, cells[c].Width, tall), first ? Ui.Ink : Ui.Muted, columns[c].Right ? TextFormatFlags.Right : 0);
                        top += tall + Px(1);
                        first = false;
                    }
                    height = Math.Max(height, top - y + Px(6));
                }
                y += height;
                if (draw && r < rows.Length - 1) g.DrawLine(line, Edge, y, Edge + Wide, y);
            }
            return y - start + Px(6);
        });
    }

    /// <summary>Dòng tổng cộng sát mép phải, thẳng với cột tiền của bảng.</summary>
    internal void Sum(string label, string value, bool strong = false, StatusTone tone = StatusTone.Neutral)
    {
        label = Ui.Text(label);
        plain.AppendLine($"{label}: {value}");
        blocks.Add((g, y, draw) =>
        {
            int right = Edge + Wide - Px(10), width = Fit(g, value, strong ? big : bold, Wide).Width, height = Fit(g, value, strong ? big : bold, Wide).Height;
            int row = height + Px(strong ? 16 : 8), pad = Px(strong ? 8 : 4), from = Edge + Wide / 2;
            if (draw)
            {
                if (strong)
                {
                    using var back = new SolidBrush(Ui.Blend(Ui.Tone(StatusTone.Primary), Ui.PanelColor, 0.09f));
                    using var path = FieldPaint.Round(new(from, y, Edge + Wide - from, row), Px(5));
                    g.FillPath(back, path);
                }
                var font = strong ? bold : normal;
                Write(g, label, font, new(from + Px(12), y + (row - Fit(g, label, font, Wide).Height) / 2, right - width - from - Px(20), row), strong ? Ui.Ink : Ui.Muted);
                Write(g, value, strong ? big : bold, new(right - width - Px(2), y + pad, width + Px(2), height), strong ? Ui.Tone(StatusTone.Primary) : tone == StatusTone.Neutral ? Ui.Ink : Ui.Tone(tone), TextFormatFlags.Right);
            }
            return row + Px(strong ? 6 : 1);
        });
    }

    internal void Note(string text, StatusTone tone = StatusTone.Neutral)
    {
        text = Ui.Text(text);
        plain.AppendLine(text);
        blocks.Add((g, y, draw) =>
        {
            bool plainNote = tone == StatusTone.Neutral;
            int pad = plainNote ? 0 : Px(12), height = Fit(g, text, small, Wide - 2 * pad).Height, box = height + (plainNote ? 0 : Px(16));
            if (draw && !plainNote)
            {
                using var back = new SolidBrush(Ui.Blend(Ui.Tone(tone), Ui.PanelColor, 0.11f));
                using var path = FieldPaint.Round(new(Edge, y, Wide, box), Px(5));
                g.FillPath(back, path);
            }
            if (draw) Write(g, text, small, new(Edge + pad, y + (plainNote ? 0 : Px(8)), Wide - 2 * pad, height), plainNote ? Ui.Muted : Ui.Tone(tone));
            return box + Px(8);
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) foreach (var font in new[] { normal, bold, small, smallBold, title, big }) font.Dispose();
        if (disposing) ContextMenuStrip?.Dispose();
        base.Dispose(disposing);
    }
}
