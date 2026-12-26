namespace SmartRent.WinForms;

/// <summary>ComboBox chọn một giá trị, vẽ lại theo giao diện chung. Dùng như ComboBox thường.</summary>
public sealed class SelectBox : ComboBox
{
    public SelectBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        DropDownStyle = ComboBoxStyle.DropDownList;
        DrawMode = DrawMode.OwnerDrawFixed;
        MaxDropDownItems = 10;
        FitHeight();
    }

    // Chiều cao của ComboBox chỉ đổi được qua chiều cao từng dòng.
    private void FitHeight()
    {
        int wanted = LogicalToDeviceUnits(FieldPaint.FieldHeight);
        ItemHeight = wanted - 6;
        if (IsHandleCreated && Height != wanted) ItemHeight += wanted - Height;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        FitHeight();
    }

    protected override void OnDropDown(EventArgs e)
    {
        // Danh sách rộng theo mục dài nhất để không bị cắt chữ.
        int widest = Items.Cast<object>().Select(i => TextRenderer.MeasureText(GetItemText(i), Font).Width).DefaultIfEmpty().Max();
        DropDownWidth = Math.Max(Width, Math.Min(widest + LogicalToDeviceUnits(36), LogicalToDeviceUnits(640)));
        base.OnDropDown(e);
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Invalidate(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        FieldPaint.Box(e.Graphics, this, Focused || DroppedDown);
        int pad = LogicalToDeviceUnits(10), arrow = LogicalToDeviceUnits(28);
        TextRenderer.DrawText(e.Graphics, GetItemText(SelectedItem), Font, new Rectangle(pad, 0, Width - pad - arrow, Height), FieldPaint.Text(this),
            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
        FieldPaint.Arrow(e.Graphics, this, new Rectangle(Width - arrow, 0, arrow, Height), 2, FieldPaint.Faded);
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if ((e.State & DrawItemState.ComboBoxEdit) != 0) { Invalidate(); return; }
        if (e.Index < 0) return;
        bool active = (e.State & DrawItemState.Selected) != 0;
        using var back = new SolidBrush(active ? FieldPaint.Hover : BackColor);
        e.Graphics.FillRectangle(back, e.Bounds);
        var text = Rectangle.FromLTRB(e.Bounds.Left + LogicalToDeviceUnits(10), e.Bounds.Top, e.Bounds.Right - 2, e.Bounds.Bottom);
        TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, text, e.Index == SelectedIndex ? FieldPaint.Accent : ForeColor,
            TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
    }
}
