namespace SmartRent.WinForms;

/// <summary>Ô nhập số vẽ lại theo giao diện chung. Dùng như NumericUpDown thường.</summary>
public sealed class NumberBox : NumericUpDown
{
    public NumberBox()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BorderStyle = BorderStyle.None;
        Controls[0].Visible = false; // Nút tăng giảm của Windows không đổi được màu, nên tự vẽ.
        FitHeight();
    }

    // Nút tăng giảm từng đơn vị chỉ có ích với số nhỏ như số tháng, số tầng; tiền và chỉ số thì gõ trực tiếp.
    private bool Stepper => Maximum - Minimum <= 1000;

    // NumericUpDown tính chiều cao từ chiều cao chữ, nên đặt lại số đó để ô cao bằng các ô khác.
    private void FitHeight()
    {
        FontHeight = LogicalToDeviceUnits(FieldPaint.FieldHeight) - 3;
        Height = PreferredHeight;
        Arrange();
    }

    private Rectangle StepZone(bool up)
    {
        int w = LogicalToDeviceUnits(28), half = Height / 2;
        return new(Width - w, up ? half / 4 : half, w, half - half / 4);
    }

    private void Arrange()
    {
        if (Controls.Count < 2) return;
        int pad = LogicalToDeviceUnits(10), line = TextRenderer.MeasureText("0", Font).Height;
        Controls[1].SetBounds(pad, (Height - line) / 2, Math.Max(1, Width - pad - (Stepper ? StepZone(true).Width : pad)), line);
    }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); FitHeight(); }
    protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); FitHeight(); }
    protected override void OnLayout(LayoutEventArgs e) { base.OnLayout(e); Arrange(); }
    protected override void OnTextBoxResize(object? source, EventArgs e) { }
    protected override void OnLeave(EventArgs e) { base.OnLeave(e); Invalidate(); }

    // Lăn chuột để cuộn trang không được làm đổi số tiền trong ô.
    protected override void OnMouseWheel(MouseEventArgs e) { if (e is HandledMouseEventArgs h) h.Handled = true; }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        Controls[1].Focus();
        if (!Stepper || ReadOnly) return;
        if (StepZone(true).Contains(e.Location)) UpButton();
        else if (StepZone(false).Contains(e.Location)) DownButton();
    }

    // Vào ô bằng bàn phím là chọn sẵn cả số để gõ đè, không phải xóa số cũ.
    protected override void OnEnter(EventArgs e)
    {
        base.OnEnter(e);
        Invalidate();
        if (MouseButtons == MouseButtons.None) Select(0, Text.Length);
    }

    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (Controls[1].BackColor != FieldPaint.Fill(this)) Controls[1].BackColor = FieldPaint.Fill(this);
        FieldPaint.Box(e.Graphics, this, ContainsFocus);
        if (!Stepper) return;
        FieldPaint.Arrow(e.Graphics, this, StepZone(true), 3, FieldPaint.Faded);
        FieldPaint.Arrow(e.Graphics, this, StepZone(false), 2, FieldPaint.Faded);
    }
}
