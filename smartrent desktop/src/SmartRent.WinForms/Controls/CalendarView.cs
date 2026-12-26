namespace SmartRent.WinForms;

/// <summary>Lịch của DateBox: chọn ngày, bấm tiêu đề để nhảy nhanh sang tháng rồi năm.</summary>
internal sealed class CalendarView : Control
{
    private enum Level { Days, Months, Years }
    private static readonly string[] WeekVi = ["T2", "T3", "T4", "T5", "T6", "T7", "CN"], WeekEn = ["Mo", "Tu", "We", "Th", "Fr", "Sa", "Su"];
    private static readonly string[] MonthEn = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];
    private readonly DateTime selected, min, max;
    private readonly bool monthOnly;
    private Level level;
    private DateTime cursor; // Ô đang trỏ bằng bàn phím; cũng quyết định trang đang xem.
    private Point mouse = new(-1, -1);

    internal event Action<DateTime>? Picked;

    internal CalendarView(DateTime value, DateTime min, DateTime max, bool monthOnly)
    {
        (selected, this.min, this.max, this.monthOnly) = (value, min, max, monthOnly);
        cursor = value;
        level = monthOnly ? Level.Months : Level.Days;
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
        BackColor = Ui.PanelColor;
        ForeColor = Ui.Ink;
        Size = new Size(Px(300), Px(level == Level.Days ? 336 : 268));
    }

    private int Px(int v) => LogicalToDeviceUnits(v);
    private int Columns => level == Level.Days ? 7 : 3;
    private int Rows => level == Level.Days ? 6 : 4;
    private int Top0 => Px(level == Level.Days ? 74 : 48);
    private Rectangle Footer => new(Px(10), Height - Px(40), Width - Px(20), Px(32));
    private Rectangle Title => new(Px(76), Px(8), Width - Px(152), Px(32));
    private Rectangle Nav(int i) => new(i < 2 ? Px(8) + i * Px(32) : Width - Px(8) - (4 - i) * Px(32), Px(8), Px(32), Px(32)); // « ‹ › »

    private Rectangle Cell(int i)
    {
        int w = Width - Px(20), h = Footer.Top - Px(4) - Top0;
        int c = i % Columns, r = i / Columns;
        return Rectangle.FromLTRB(Px(10) + w * c / Columns, Top0 + h * r / Rows, Px(10) + w * (c + 1) / Columns, Top0 + h * (r + 1) / Rows);
    }

    private DateTime CellDate(int i)
    {
        if (level == Level.Months) return new DateTime(cursor.Year, i + 1, 1);
        if (level == Level.Years) return new DateTime(Math.Clamp(cursor.Year / 12 * 12 + i, 1, 9999), 1, 1);
        var first = new DateTime(cursor.Year, cursor.Month, 1);
        return first.AddDays(i - ((int)first.DayOfWeek + 6) % 7);
    }

    // Khoảng ngày mà một ô đại diện, để biết ô có nằm trong giới hạn được chọn không.
    private bool Allowed(DateTime d) => level switch
    {
        Level.Days => d >= min && d <= max,
        Level.Months => d.AddMonths(1).AddDays(-1) >= min && d <= max,
        _ => new DateTime(d.Year, 12, 31) >= min && d <= max
    };

    private bool Same(DateTime a, DateTime b) => a.Year == b.Year && (level == Level.Years || a.Month == b.Month && (level == Level.Months || a.Day == b.Day));
    private DateTime Fit(DateTime d) => d < min ? min : d > max ? max : d;
    private void Go(DateTime to) { cursor = Fit(to); Invalidate(); }
    private void Go(int days, int months) { try { Go(cursor.AddDays(days).AddMonths(months)); } catch (ArgumentOutOfRangeException) { } }

    private void Turn(int nav)
    {
        int step = level switch { Level.Days => nav is 0 or 3 ? 12 : 1, Level.Months => nav is 0 or 3 ? 120 : 12, _ => 144 };
        Go(0, nav < 2 ? -step : step);
    }

    private void Pick(DateTime d)
    {
        if (!Allowed(d)) return;
        if (level == Level.Years) { cursor = Fit(new DateTime(d.Year, cursor.Month, 1)); SetLevel(Level.Months); }
        else if (level == Level.Months && !monthOnly) { cursor = Fit(new DateTime(d.Year, d.Month, Math.Min(cursor.Day, DateTime.DaysInMonth(d.Year, d.Month)))); SetLevel(Level.Days); }
        else Picked?.Invoke(d);
    }

    private void SetLevel(Level next) { level = next; Invalidate(); }
    private void Zoom() { if (level != Level.Years) SetLevel(level + 1); }

    internal void Today() { var now = Fit(DateTime.Today); Picked?.Invoke(now); }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(BackColor);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var bold = new Font(Font, FontStyle.Bold);
        const TextFormatFlags middle = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;

        for (int i = 0; i < 4; i++)
        {
            var area = Nav(i);
            bool hot = area.Contains(mouse);
            if (hot) Fill(g, area, FieldPaint.Hover);
            var color = hot ? FieldPaint.Accent : Ui.Muted;
            if (i is 0 or 3)
            {
                FieldPaint.Arrow(g, this, area with { X = area.X - Px(3) }, i / 3, color);
                FieldPaint.Arrow(g, this, area with { X = area.X + Px(3) }, i / 3, color);
            }
            else FieldPaint.Arrow(g, this, area, i - 1, color);
        }
        int decade = cursor.Year / 12 * 12;
        string title = level switch
        {
            Level.Days => Ui.English ? $"{MonthEn[cursor.Month - 1]} {cursor.Year}" : $"Tháng {cursor.Month}, {cursor.Year}",
            Level.Months => cursor.Year.ToString(),
            _ => $"{decade} – {decade + 11}"
        };
        TextRenderer.DrawText(g, title, bold, Title, level != Level.Years && Title.Contains(mouse) ? FieldPaint.Accent : ForeColor, middle);

        if (level == Level.Days)
            for (int i = 0; i < 7; i++)
            {
                var cell = Cell(i);
                TextRenderer.DrawText(g, (Ui.English ? WeekEn : WeekVi)[i], Font, new Rectangle(cell.X, Px(46), cell.Width, Px(26)), i == 6 ? Ui.Bad : Ui.Muted, middle);
            }

        for (int i = 0; i < Columns * Rows; i++)
        {
            var date = CellDate(i);
            var cell = Rectangle.Inflate(Cell(i), -Px(2), -Px(2));
            bool allowed = Allowed(date), chosen = Same(date, selected), outside = level == Level.Days && date.Month != cursor.Month;
            if (chosen) Fill(g, cell, FieldPaint.Accent);
            else if (allowed && cell.Contains(mouse)) Fill(g, cell, FieldPaint.Hover);
            if (!chosen && (Same(date, DateTime.Today) || Focused && Same(date, cursor)))
            {
                using var pen = new Pen(Same(date, DateTime.Today) ? FieldPaint.Accent : FieldPaint.Line);
                using var ring = FieldPaint.Round(cell, Px(5));
                g.DrawPath(pen, ring);
            }
            string text = level switch
            {
                Level.Days => date.Day.ToString(),
                Level.Months => Ui.English ? MonthEn[date.Month - 1] : $"Tháng {date.Month}",
                _ => date.Year.ToString()
            };
            TextRenderer.DrawText(g, text, Font, cell, chosen ? Color.White : !allowed ? FieldPaint.Line : outside ? FieldPaint.Faded : ForeColor, middle);
        }

        using var line = new Pen(FieldPaint.Line);
        g.DrawLine(line, 0, Footer.Top - Px(3), Width, Footer.Top - Px(3));
        var today = monthOnly ? Ui.English ? "This month" : "Tháng này" : Ui.English ? $"Today, {DateTime.Today:dd/MM/yyyy}" : $"Hôm nay, {DateTime.Today:dd/MM/yyyy}";
        if (Footer.Contains(mouse)) Fill(g, Footer, FieldPaint.Hover);
        TextRenderer.DrawText(g, today, Font, Footer, FieldPaint.Accent, middle);
    }

    private void Fill(Graphics g, Rectangle area, Color color)
    {
        using var path = FieldPaint.Round(area, Px(5));
        using var brush = new SolidBrush(color);
        g.FillPath(brush, path);
    }

    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); mouse = e.Location; Cursor = Cursors.Hand; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); mouse = new(-1, -1); Invalidate(); }
    protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); Turn(e.Delta > 0 ? 1 : 2); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left) Press(e.Location);
    }

    internal void Press(Point at)
    {
        for (int i = 0; i < 4; i++) if (Nav(i).Contains(at)) { Turn(i); return; }
        if (Title.Contains(at)) { Zoom(); return; }
        if (Footer.Contains(at)) { Today(); return; }
        for (int i = 0; i < Columns * Rows; i++) if (Cell(i).Contains(at)) { Pick(CellDate(i)); return; }
    }

    // Tâm của ô chứa một ngày trên trang đang xem, dùng cho kiểm thử.
    internal Point CenterOf(DateTime date)
    {
        var cell = Cell(Enumerable.Range(0, Columns * Rows).First(i => Same(CellDate(i), date)));
        return new(cell.X + cell.Width / 2, cell.Y + cell.Height / 2);
    }

    internal Point TitleCenter => new(Title.X + Title.Width / 2, Title.Y + Title.Height / 2);
    internal Point NavCenter(int i) => new(Nav(i).X + Nav(i).Width / 2, Nav(i).Y + Nav(i).Height / 2);

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Up or Keys.Down or Keys.Enter || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        int side = e.KeyCode switch { Keys.Left => -1, Keys.Right => 1, Keys.Up => -Columns, Keys.Down => Columns, _ => 0 };
        if (side != 0)
        {
            if (level == Level.Days) Go(side, 0);
            else Go(0, level == Level.Months ? side : side * 12);
        }
        else if (e.KeyCode == Keys.PageUp) Turn(1);
        else if (e.KeyCode == Keys.PageDown) Turn(2);
        else if (e.KeyCode == Keys.Enter) Pick(level == Level.Days ? cursor : new DateTime(cursor.Year, level == Level.Months ? cursor.Month : 1, 1));
        else return;
        e.Handled = true;
    }
}
