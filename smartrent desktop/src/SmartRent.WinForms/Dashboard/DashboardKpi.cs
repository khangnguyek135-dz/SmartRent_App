using System.ComponentModel;

namespace SmartRent.WinForms;

/// <summary>Dải 8 chỉ số đầu trang Tổng quan. Chỉ vẽ số liệu đã có trong DashboardData, không tự truy vấn.</summary>
[ToolboxItem(true)]
public sealed class DashboardKpi : Control
{
    internal sealed record Item(string Title, string Value, string Note, Color NoteColor);
    internal IReadOnlyList<Item> Items { get; private set; } = [];

    public DashboardKpi()
    {
        DoubleBuffered = true;
        ResizeRedraw = true;
        BackColor = Color.AliceBlue;
        TabStop = false;
    }

    internal void ShowData(DashboardData d)
    {
        Items =
        [
            new(Ui.Text("Doanh thu"), Money.Format(d.Revenue), Change(d.Revenue, d.RevenuePrevious, d.ComparisonLabel),
                d.Revenue >= d.RevenuePrevious ? Ui.Good : Ui.Bad),
            new(Ui.Text("Đã thu của kỳ"), Money.Format(d.CollectedForPeriod), $"{d.CollectionRate:P1} {(Ui.English ? "of revenue" : "doanh thu")}", Ui.Muted),
            new(Ui.Text("Chi phí"), Money.Format(d.Expenses), Change(d.Expenses, d.ExpensesPrevious, d.ComparisonLabel),
                d.Expenses <= d.ExpensesPrevious ? Ui.Good : Ui.Bad),
            new(Ui.Text("Kết quả vận hành"), Money.Format(d.OperatingResult), Ui.Text("Doanh thu trừ chi phí"), d.OperatingResult < 0 ? Ui.Bad : Ui.Muted),
            new(Ui.Text("Còn nợ hiện tại"), Money.Format(d.Outstanding), Ui.Text("Gồm mọi kỳ"), Ui.Muted),
            new(Ui.Text("Quá hạn"), Money.Format(d.OverdueAmount), $"{d.OverdueCount} {(Ui.English ? "invoices" : "hóa đơn")}", d.OverdueCount > 0 ? Ui.Bad : Ui.Good),
            new(Ui.Text("Lấp đầy"), $"{d.OccupancyRate:P1}", $"{d.OccupiedRooms}/{d.RentableRooms} {(Ui.English ? "rentable rooms" : "phòng cho thuê được")}", Ui.Muted),
            new(Ui.Text("Cọc đang giữ"), Money.Format(d.DepositsHeld), Ui.Text("Không tính vào doanh thu"), Ui.Muted)
        ];
        AccessibleName = string.Join(", ", Items.Select(i => $"{i.Title} {i.Value}"));
        Invalidate();
    }

    internal static string Change(decimal current, decimal previous, string label)
    {
        if (previous == 0) return Ui.Text("Kỳ trước không có số liệu");
        if (Ui.English) label = label.Replace("so với", "vs");
        var rate = (current - previous) / previous;
        return rate == 0 ? $"{Ui.Text("Không đổi")} {label}" : $"{(rate > 0 ? "▲" : "▼")} {Math.Abs(rate):P1} {label}";
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        float scale = DeviceDpi / 96f;
        float width = Width / scale, height = Height / scale;
        var g = e.Graphics;
        g.ScaleTransform(scale, scale);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        using var small = new Font("Segoe UI", 11.5f, GraphicsUnit.Pixel);
        using var bold = new Font("Segoe UI", 16, FontStyle.Bold, GraphicsUnit.Pixel);
        using var line = new Pen(Ui.Dark ? Color.FromArgb(52, 70, 91) : Color.FromArgb(210, 225, 243));
        using var format = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap };
        float cell = width / 4, row = height / 2;
        g.DrawLine(line, 10, row, width - 10, row);
        for (int i = 0; i < Items.Count; i++)
        {
            var item = Items[i];
            float x = i % 4 * cell, y = i / 4 * row;
            if (i % 4 > 0) g.DrawLine(line, x, y + 8, x, y + row - 8);
            void TextAt(string text, Font font, Color color, float top, float size)
            {
                using var brush = new SolidBrush(color);
                g.DrawString(text, font, brush, new RectangleF(x + 10, y + top, cell - 14, size), format);
            }
            TextAt(item.Title, small, Ui.Muted, 5, 16);
            TextAt(item.Value, bold, Ui.Ink, 20, 22);
            TextAt(item.Note, small, item.NoteColor, 42, 16);
        }
    }
}
