using System.Drawing.Drawing2D;

namespace SmartRent.WinForms;

/// <summary>Nút của menu dọc: biểu tượng và chữ luôn thẳng một cột (nút AntdUI có biểu tượng thì luôn căn giữa).</summary>
public sealed class MenuButton : AntdUI.Button
{
    protected override void OnDraw(AntdUI.DrawEventArgs e)
    {
        int Px(int v) => LogicalToDeviceUnits(v);
        var g = e.Canvas;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (var path = FieldPaint.Round(new Rectangle(0, 1, Width - 1, Height - 2), Px(5)))
            g.Fill(ExtraMouseHover && BackHover is { } hover && BackColor == Parent?.BackColor ? hover : BackColor ?? Color.Transparent, path);
        int icon = Px(16);
        var color = ForeColor ?? Color.White;
        if (IconSvg != null)
            using (var image = AntdUI.SvgExtend.SvgToBmp(IconSvg, icon, icon, color))
                if (image != null) g.Image(image, new Rectangle(Px(14), (Height - icon) / 2, icon, icon));
        int left = Px(40);
        g.String(Text, Font, color, new Rectangle(left, 0, Width - left - Px(6), Height), AntdUI.FormatFlags.Left | AntdUI.FormatFlags.VerticalCenter | AntdUI.FormatFlags.EllipsisCharacter);
    }
}
