using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace SmartRent.WinForms;

public enum ChartKind { Revenue, CashFlow, Rooms }

[ToolboxItem(true)]
public sealed class DashboardChart : Control
{
    private static Color Ink => Ui.Dark ? Ui.Ink : Color.FromArgb(26, 48, 79);
    private static Color Muted => Ui.Dark ? Color.LightSteelBlue : Color.FromArgb(82, 104, 133);
    private static Color Grid => Ui.Dark ? Color.FromArgb(52, 70, 91) : Color.FromArgb(222, 230, 241);
    private static readonly Color Blue = Color.FromArgb(29, 103, 219);
    private static readonly Color Green = Color.FromArgb(0, 147, 125);
    private static readonly Color Orange = Color.FromArgb(234, 138, 43);
    private readonly ToolTip tip = new() { InitialDelay = 150, ReshowDelay = 50 };
    private DashboardData? data;
    private ChartKind kind;
    private int hover = -1;
    private RectangleF plot;
    private float ScaleFactor => DeviceDpi / 96f;

    [DefaultValue(ChartKind.Revenue)]
    public ChartKind Kind
    {
        get => kind;
        set { kind = value; Invalidate(); }
    }

    public DashboardChart()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.White;
        TabStop = false;
    }

    internal DashboardData? DisplayedData => data;

    internal void ShowData(DashboardData value)
    {
        data = value;
        hover = -1;
        tip.RemoveAll();
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) tip.Dispose();
        base.Dispose(disposing);
    }

    private IReadOnlyList<TrendPoint> Points => kind == ChartKind.Revenue
        ? data?.RevenueTrend ?? [] : data?.CashFlowTrend ?? [];

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (kind == ChartKind.Rooms || Points.Count == 0) return;
        float x = e.X / ScaleFactor;
        int index = plot.Contains(x, e.Y / ScaleFactor)
            ? Math.Clamp((int)((x - plot.Left) / plot.Width * Points.Count), 0, Points.Count - 1) : -1;
        if (hover == index) return;
        hover = index;
        if (hover < 0) tip.RemoveAll();
        else
        {
            var p = Points[index];
            var text = kind == ChartKind.Revenue
                ? $"Doanh thu   {p.Primary:N0} ₫\nĐã thu   {p.Secondary:N0} ₫"
                : $"Thu   {p.Primary:N0} ₫\nChi   {p.Secondary:N0} ₫\nChênh lệch   {p.Tertiary:N0} ₫";
            tip.SetToolTip(this, p.Period.Label + "\n" + text);
        }
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        hover = -1;
        tip.RemoveAll();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        var scale = ScaleFactor;
        float w = Width / scale, h = Height / scale;
        if (w < 130 || h < 130) return;
        g.ScaleTransform(scale, scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var title = new Font("Segoe UI", 14, FontStyle.Bold, GraphicsUnit.Pixel);
        using var small = new Font("Segoe UI", 11.5f, GraphicsUnit.Pixel);
        using var number = new Font("Segoe UI", 20, FontStyle.Bold, GraphicsUnit.Pixel);
        using var border = new Pen(Grid);
        using var format = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };
        void TextAt(string value, float x, float y, Font font, Color color, StringAlignment align = StringAlignment.Near)
        {
            format.Alignment = align;
            using var brush = new SolidBrush(color);
            g.DrawString(value, font, brush, new PointF(x,y), format);
        }
        void Key(float x, float y, string label, Color color)
        {
            using var dot = new SolidBrush(color);
            g.FillEllipse(dot, x, y - 4, 8, 8);
            TextAt(label, x + 11, y, small, Muted);
        }
        g.DrawRectangle(border, .5f, .5f, w - 1, h - 1);
        TextAt(kind switch
        {
            ChartKind.Revenue => Ui.Text("Doanh thu  ·  12 tháng"),
            ChartKind.CashFlow => Ui.Text("Thu chi  ·  6 tháng"),
            _ => Ui.Text("Tình trạng phòng")
        }, 11, 18, title, Ink);

        if (data == null)
        {
            TextAt("Chờ dữ liệu", w/2, h/2, small, Muted, StringAlignment.Center);
            return;
        }
        if (kind == ChartKind.Rooms)
        {
            var groups = new[] { (Ui.Text("Đang thuê"), data.OccupiedRooms, Blue), (Ui.Text("Trống"), data.AvailableRooms, Green),
                (Ui.Text("Bảo trì"), data.MaintenanceRooms, Orange), (Ui.Text("Tạm ẩn"), data.HiddenRooms, Color.SlateGray) };
            float size = Math.Min(w - 38, h - 109), cx = w / 2, cy = 37 + size / 2;
            var circle = new RectangleF(cx-size/2, cy-size/2, size, size);
            using var ring = new Pen(Grid, 13);
            g.DrawEllipse(ring, circle);
            float angle = -90;
            for (int i = 0; i < groups.Length; i++)
            {
                var (name, count, color) = groups[i];
                float arc = data.RoomCount == 0 ? 0 : count * 360f / data.RoomCount;
                ring.Color = color;
                if (arc > 0) g.DrawArc(ring, circle, angle, arc >= 360 ? 360 : Math.Max(.2f, arc - 2));
                angle += arc;
                Key(11 + (i % 2) * (w/2 - 1), h - 39 + i/2 * 22, $"{name} {count}", color);
            }
            TextAt(data.RoomCount.ToString(), cx, cy - 8, number, Ink, StringAlignment.Center);
            TextAt(Ui.Text("phòng"), cx, cy + 12, small, Muted, StringAlignment.Center);
            return;
        }

        bool revenue = kind == ChartKind.Revenue;
        Key(13, 43, revenue ? Ui.Text("Doanh thu") : Ui.Text("Thu"), revenue ? Blue : Green);
        Key(revenue ? 96 : 62, 43, revenue ? Ui.Text("Đã thu") : Ui.Text("Chi"), revenue ? Green : Orange);
        TextAt(Ui.Text("triệu ₫"), w - 11, 43, small, Muted, StringAlignment.Far);
        var points = Points;
        if (points.Count == 0) return;
        plot = new RectangleF(37, 67, w - 48, h - 96);
        double max = (double)points.Max(p => Math.Max(p.Primary,p.Secondary)) / 1e6;
        double step = Math.Max(1, Math.Ceiling(max / 4 / (max > 40 ? 5 : 1)) * (max > 40 ? 5 : 1));
        float Y(decimal v) => plot.Bottom - (float)((double)v / (step * 4e6)) * plot.Height;
        float space = plot.Width / points.Count;
        float X(int i) => plot.Left + space * (i + .5f);
        for (int i = 0; i <= 4; i++)
        {
            float y = plot.Bottom - i * plot.Height / 4;
            TextAt((step * i).ToString("0"), plot.Left - 5, y, small, Muted, StringAlignment.Far);
            g.DrawLine(border, plot.Left, y, plot.Right, y);
        }
        using var income = new SolidBrush(Green);
        using var expense = new SolidBrush(Orange);
        for (int i = 0; i < points.Count; i++)
        {
            var p = points[i];
            float x = X(i);
            if (space >= 20 || (points.Count - i) % 2 == 1)
                TextAt($"{p.Period.Month:00}", x, h - 15, small, Muted, StringAlignment.Center);
            if (hover == i) g.DrawLine(Pens.SlateGray, x, plot.Top, x, plot.Bottom);
            if (revenue) continue;
            float bar = Math.Min(20, space * .31f);
            g.FillRectangle(income, x-bar-1, Y(p.Primary), bar, plot.Bottom - Y(p.Primary));
            g.FillRectangle(expense, x+1, Y(p.Secondary), bar, plot.Bottom - Y(p.Secondary));
        }
        if (!revenue || points.Count < 2) return;
        void Line(Color color, Func<TrendPoint,decimal> value, bool dashed)
        {
            var path = points.Select((p,i) => new PointF(X(i), Y(value(p)))).ToArray();
            using var stroke = new Pen(color, dashed ? 2 : 3) { LineJoin = LineJoin.Round };
            if (dashed) stroke.DashStyle = DashStyle.Dash;
            g.DrawLines(stroke, path);
            for (int i = 0; i < path.Length; i++)
            {
                float radius = i == hover ? 4 : 2;
                g.FillEllipse(Brushes.White, path[i].X-radius, path[i].Y-radius, radius*2, radius*2);
                g.DrawEllipse(stroke, path[i].X-radius, path[i].Y-radius, radius*2, radius*2);
            }
        }
        Line(Blue, p => p.Primary, false);
        Line(Green, p => p.Secondary, true);
    }
}
