using System.Drawing.Drawing2D;

namespace SmartRent.WinForms;

/// <summary>Khung bo góc dùng chung để ô chọn, ô số và ô ngày trông giống ô chữ của AntdUI.</summary>
internal static class FieldPaint
{
    /// <summary>Chiều cao chung của các ô nhập, bằng phần nhìn thấy của ô chữ AntdUI cao 44.</summary>
    internal const int FieldHeight = 36;
    internal static readonly Color Accent = Color.FromArgb(22, 119, 255);
    internal static Color Line => Ui.Dark ? Color.FromArgb(72, 92, 118) : Color.FromArgb(217, 217, 217);
    internal static Color Hover => Ui.Dark ? Color.FromArgb(48, 68, 94) : Color.FromArgb(230, 240, 255);
    private static Color Locked => Ui.Dark ? Color.FromArgb(36, 48, 64) : Color.FromArgb(245, 246, 248);
    internal static Color Faded => Ui.Dark ? Color.FromArgb(110, 128, 150) : Color.FromArgb(150, 158, 170);
    internal static Color Fill(Control c) => c.Enabled ? c.BackColor : Locked;
    internal static Color Text(Control c) => c.Enabled ? c.ForeColor : Faded;

    internal static GraphicsPath Round(Rectangle r, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    internal static void Box(Graphics g, Control c, bool focused, bool error = false)
    {
        g.Clear(c.Parent?.BackColor ?? c.BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var path = Round(new Rectangle(0, 0, c.Width - 1, c.Height - 1), c.LogicalToDeviceUnits(5));
        using var fill = new SolidBrush(Fill(c));
        using var pen = new Pen(error ? Ui.Bad : focused && c.Enabled ? Accent : Line, error || focused ? 1.4f : 1f);
        g.FillPath(fill, path);
        g.DrawPath(pen, path);
    }

    /// <summary>Mũi tên nhỏ. Hướng: 0 trái, 1 phải, 2 xuống, 3 lên.</summary>
    internal static void Arrow(Graphics g, Control c, Rectangle area, int direction, Color color)
    {
        float s = c.LogicalToDeviceUnits(4), x = area.X + area.Width / 2f, y = area.Y + area.Height / 2f;
        using var pen = new Pen(color, c.LogicalToDeviceUnits(10) * 0.14f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.DrawLines(pen, direction switch
        {
            0 => [new(x + s / 2, y - s), new(x - s / 2, y), new(x + s / 2, y + s)],
            1 => [new(x - s / 2, y - s), new(x + s / 2, y), new(x - s / 2, y + s)],
            3 => [new(x - s, y + s / 2), new(x, y - s / 2), new(x + s, y + s / 2)],
            _ => new PointF[] { new(x - s, y - s / 2), new(x, y + s / 2), new(x + s, y - s / 2) }
        });
    }
}
