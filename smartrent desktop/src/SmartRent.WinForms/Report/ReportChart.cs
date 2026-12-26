using System.Drawing.Drawing2D;

namespace SmartRent.WinForms;

public sealed class ReportChart : Control
{
    private readonly ToolTip tip = new() { InitialDelay = 100, ReshowDelay = 50 };
    private readonly List<(RectangleF Bounds, ReportMonthRow Month)> targets = [];
    private ReportMonthRow? hovered;
    internal ReportData? Data { get; private set; }

    public ReportChart()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.White;
    }

    internal void ShowData(ReportData report)
    {
        Data = report;
        hovered = null;
        tip.RemoveAll();
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) tip.Dispose();
        base.Dispose(disposing);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        float scale = DeviceDpi / 96f;
        var m = targets.FirstOrDefault(t => t.Bounds.Contains(e.X / scale, e.Y / scale)).Month;
        if (m == hovered) return;
        hovered = m;
        tip.SetToolTip(this, m == null ? null :
            $"{m.Period.Label}\nDoanh thu   {m.Revenue:N0} ₫\nĐã thu   {m.Collected:N0} ₫\nChi phí   {m.Expenses:N0} ₫" +
            $"\nLấp đầy   {m.OccupancyRate:P1}\nĐúng hạn   {m.OnTimeRate:P1}");
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        targets.Clear();
        float scale = DeviceDpi / 96f;
        float width = Width / scale, height = Height / scale;
        if (Data is not { Months.Count: > 0 } d || width < 400 || height < 190) return;
        var g = e.Graphics;
        g.ScaleTransform(scale, scale);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var small = new Font("Segoe UI", 12, GraphicsUnit.Pixel);
        using var bold = new Font("Segoe UI", 15, FontStyle.Bold, GraphicsUnit.Pixel);
        using var ink = new SolidBrush(Ui.Ink);
        using var blue = new SolidBrush(Color.FromArgb(38, 105, 221));
        using var green = new SolidBrush(Color.FromArgb(0, 138, 100));
        using var orange = new SolidBrush(Color.FromArgb(235, 137, 22));
        using var violet = new SolidBrush(Color.FromArgb(126, 74, 210));
        using var grid = new Pen(Ui.Dark ? Color.FromArgb(52, 70, 91) : Color.FromArgb(225, 233, 244));
        var months = d.Months;
        var now = BillingMonth.FromDate(DateTime.Today);
        var average = months.Where(m => m.Period <= now).Select(m => m.OccupancyRate).DefaultIfEmpty().Average();
        (string Title, string Value, Brush Color)[] cards =
        [
            (Ui.Text("Doanh thu"), $"{d.Revenue:N0} ₫", blue),
            (Ui.Text("Đã thu theo kỳ"), $"{d.Collected:N0} ₫", green),
            (Ui.Text("Còn nợ"), $"{d.Outstanding:N0} ₫", orange),
            (Ui.Text("Kết quả vận hành"), $"{d.OperatingResult:N0} ₫", violet),
            (Ui.Text("Lấp đầy bình quân"), $"{average:P1}", ink),
            (Ui.Text("Thanh toán đúng hạn"), $"{d.OnTimeRate:P1}", ink),
            (Ui.Text("Cọc đang giữ"), $"{d.DepositsHeld:N0} ₫", ink),
            (Ui.Text("Chi phí vận hành"), $"{d.Expenses:N0} ₫", ink)
        ];
        for (int i = 0; i < cards.Length; i++)
        {
            var (title, value, color) = cards[i];
            float x = i % 4 * width / 4 + 10, y = i / 4 * 43 + 2;
            g.DrawString(title, small, Brushes.SlateGray, x, y);
            g.DrawString(value, bold, color, x, y + 15);
        }
        g.DrawLine(grid, 0, 89, width, 89);

        float split = width * .61f;
        g.DrawLine(grid, split, 93, split, height - 8);
        void Key(float x, Brush color, string title)
        {
            g.FillEllipse(color, x, 103, 9, 9);
            g.DrawString(title, small, ink, x + 13, 98);
        }
        Key(12, blue, Ui.Text("Doanh thu"));
        Key(114, green, Ui.Text("Đã thu"));
        Key(195, orange, Ui.Text("Chi phí"));
        g.DrawString(Ui.Text("Triệu ₫"), small, Brushes.SlateGray, split - 60, 98);
        Key(split + 12, blue, Ui.Text("Lấp đầy"));
        Key(split + 102, violet, Ui.Text("Thanh toán đúng hạn"));

        var max = months.Max(m => Math.Max(m.Revenue, Math.Max(m.Collected, m.Expenses)));
        decimal ceiling = Math.Max(1, Math.Ceiling(max / 4000000m)) * 4000000m;
        Draw(new RectangleF(50, 128, split - 62, height - 155), false);
        Draw(new RectangleF(split + 47, 128, width - split - 60, height - 155), true);

        void Draw(RectangleF plot, bool rates)
        {
            float step = plot.Width / months.Count;
            float X(int i) => plot.Left + (i + .5f) * step;
            float Y(decimal v) => plot.Bottom - plot.Height * (float)(v / (rates ? 1 : ceiling));
            for (int i = 0; i <= 4; i++)
            {
                float y = plot.Bottom - plot.Height * i / 4;
                g.DrawLine(grid, plot.Left, y, plot.Right, y);
                string label = rates ? $"{25*i}%" : $"{ceiling * i / 4000000:N0}";
                g.DrawString(label, small, Brushes.SlateGray, plot.Left - g.MeasureString(label, small).Width - 4, y - 8);
            }
            int interval = Math.Max(1, (int)Math.Ceiling(43 / step));
            for (int i = 0; i < months.Count; i++)
            {
                var m = months[i];
                float x = X(i);
                targets.Add((new RectangleF(x - step / 2, plot.Top, step, plot.Height + 20), m));
                if (i % interval == 0)
                {
                    var label = m.Period.ShortLabel;
                    float size = g.MeasureString(label, small).Width;
                    g.DrawString(label, small, Brushes.SlateGray, Math.Clamp(x - size / 2, plot.Left - 10, plot.Right + 10 - size), plot.Bottom + 4);
                }
                if (rates) continue;
                float bar = Math.Min(step * .34f, 30);
                g.FillRectangle(blue, x - bar - .5f, Y(m.Revenue), bar, plot.Bottom - Y(m.Revenue));
                g.FillRectangle(orange, x + .5f, Y(m.Expenses), bar, plot.Bottom - Y(m.Expenses));
            }

            void Line(Brush color, Func<ReportMonthRow, decimal> value)
            {
                using var pen = new Pen(color, 2);
                PointF previous = default;
                for (int i = 0; i < months.Count; i++)
                {
                    var point = new PointF(X(i), Y(value(months[i])));
                    if (i > 0) g.DrawLine(pen, previous, point);
                    if (step > 9)
                    {
                        g.FillEllipse(Brushes.White, point.X - 2.5f, point.Y - 2.5f, 5, 5);
                        g.DrawEllipse(pen, point.X - 2.5f, point.Y - 2.5f, 5, 5);
                    }
                    previous = point;
                }
            }
            if (rates)
            {
                Line(blue, m => m.OccupancyRate);
                Line(violet, m => m.OnTimeRate);
            }
            else Line(green, m => m.Collected);
        }
    }
}
