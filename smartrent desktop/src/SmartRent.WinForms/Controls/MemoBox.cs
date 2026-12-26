using System.ComponentModel;

namespace SmartRent.WinForms;

/// <summary>Ô nhập nhiều dòng có cùng khung với các ô khác.</summary>
public sealed class MemoBox : Control
{
    private readonly TextBox edit = new() { Multiline = true, BorderStyle = BorderStyle.None, AcceptsReturn = true };

    public MemoBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Color.White;
        TabStop = false; // Phím Tab vào thẳng ô chữ bên trong.
        Controls.Add(edit);
        edit.GotFocus += (_, _) => Invalidate();
        edit.LostFocus += (_, _) => Invalidate();
        edit.TextChanged += (_, _) => OnTextChanged(EventArgs.Empty);
    }

    [System.Diagnostics.CodeAnalysis.AllowNull]
    public override string Text { get => edit.Text; set => edit.Text = value; }

    [DefaultValue(ScrollBars.None)]
    public ScrollBars ScrollBars { get => edit.ScrollBars; set => edit.ScrollBars = value; }

    protected override Size DefaultSize => new(200, 72);
    protected override bool ScaleChildren => false; // Ô chữ bên trong tự tính theo kích thước ngoài.

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int x = LogicalToDeviceUnits(8), y = LogicalToDeviceUnits(7);
        edit.SetBounds(x, y, Math.Max(1, Width - x - LogicalToDeviceUnits(4)), Math.Max(1, Height - 2 * y));
    }

    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); edit.Focus(); }
    protected override void OnBackColorChanged(EventArgs e) { base.OnBackColorChanged(e); edit.BackColor = BackColor; }
    protected override void OnForeColorChanged(EventArgs e) { base.OnForeColorChanged(e); edit.ForeColor = ForeColor; }
    protected override void OnPaint(PaintEventArgs e) => FieldPaint.Box(e.Graphics, this, ContainsFocus);
}
