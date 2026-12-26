using System.ComponentModel;

namespace SmartRent.WinForms;

/// <summary>Dải 8 chỉ số đầu trang Tổng quan. Chỉ vẽ số liệu đã có trong DashboardData, không tự truy vấn.</summary>
[ToolboxItem(true)]
public sealed class DashboardKpi : Control
{
    private static readonly Color Ink = Color.FromArgb(26, 48, 79);
    private static readonly Color Muted = Color.FromArgb(82, 104, 133);
    private static readonly Color Good = Color.FromArgb(0, 122, 104);
    private static readonly Color Bad = Color.Firebrick;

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
            new("Doanh thu", Money.Format(d.Revenue), Change(d.Revenue, d.RevenuePrevious, d.ComparisonLabel),
                d.Revenue >= d.RevenuePrevious ? Good : Bad),
            new("Đã thu của kỳ", Money.Format(d.CollectedForPeriod), $"{d.CollectionRate:P1} doanh thu", Muted),
            new("Chi phí", Money.Format(d.Expenses), Change(d.Expenses, d.ExpensesPrevious, d.ComparisonLabel),
                d.Expenses <= d.ExpensesPrevious ? Good : Bad),
            new("Kết quả vận hành", Money.Format(d.OperatingResult), "Doanh thu trừ chi phí", d.OperatingResult < 0 ? Bad : Muted),
            new("Còn nợ hiện tại", Money.Format(d.Outstanding), "Gồm mọi kỳ", Muted),
            new("Quá hạn", Money.Format(d.OverdueAmount), $"{d.OverdueCount} hóa đơn", d.OverdueCount > 0 ? Bad : Good),
            new("Lấp đầy", $"{d.OccupancyRate:P1}", $"{d.OccupiedRooms}/{d.RentableRooms} phòng cho thuê được", Muted),
            new("Cọc đang giữ", Money.Format(d.DepositsHeld), "Không tính vào doanh thu", Muted)
        ];
        AccessibleName = string.Join(", ", Items.Select(i => $"{i.Title} {i.Value}"));
        Invalidate();
    }

    internal static string Change(decimal current, decimal previous, string label)
    {
        if (previous == 0) return "Kỳ trước không có số liệu";
        var rate = (current - previous) / previous;
        return rate == 0 ? $"Không đổi {label}" : $"{(rate > 0 ? "▲" : "▼")} {Math.Abs(rate):P1} {label}";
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
        using var line = new Pen(Color.FromArgb(210, 225, 243));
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
            TextAt(item.Title, small, Muted, 5, 16);
            TextAt(item.Value, bold, Ink, 20, 22);
            TextAt(item.Note, small, item.NoteColor, 42, 16);
        }
    }
}
