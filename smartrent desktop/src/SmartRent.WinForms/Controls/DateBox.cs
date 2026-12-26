using System.ComponentModel;
using System.Globalization;

namespace SmartRent.WinForms;

/// <summary>
/// Ô chọn ngày hoặc tháng của cả chương trình.
/// Ngày: gõ 5/3, 05032026 hay 5-3-26 đều hiểu, hoặc bấm vào ô để mở lịch.
/// Tháng (MonthOnly): bấm ‹ › để lùi, tiến một tháng, bấm vào giữa để chọn tháng và năm.
/// </summary>
[DefaultEvent(nameof(ValueChanged))]
public sealed class DateBox : Control
{
    private readonly TextBox edit = new() { BorderStyle = BorderStyle.None, MaxLength = 10, AutoSize = false };
    // Bấm ‹ › liên tục thì chỉ báo thay đổi một lần khi đã dừng tay, tránh tải dữ liệu nhiều lần.
    private readonly System.Windows.Forms.Timer settle = new() { Interval = 250 };
    private DateTime value = DateTime.Today, min = new(1900, 1, 1), max = new(2099, 12, 31);
    private ToolStripDropDown? popup;
    private long closedAt;
    private bool monthOnly, allowEmpty, empty;
    private int hover = -1;

    public event EventHandler? ValueChanged;

    public DateBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Color.White;
        TabStop = false; // Phím Tab vào thẳng ô chữ bên trong.
        Controls.Add(edit);
        edit.GotFocus += (_, _) => { if (MouseButtons == MouseButtons.None) edit.SelectAll(); Invalidate(); };
        edit.LostFocus += (_, _) => { Commit(); Invalidate(); };
        edit.TextChanged += (_, _) => Invalidate();
        edit.MouseUp += (_, _) => Open();
        edit.KeyPress += (_, e) => e.Handled = !char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar) && e.KeyChar is not ('/' or '-' or '.' or ' ');
        edit.KeyDown += Edit_KeyDown;
        // Bỏ lề sẵn có của Windows để chữ thẳng hàng với các ô khác.
        edit.HandleCreated += (_, _) => SendMessage(edit.Handle, 0xD3, 3, 0);
        settle.Tick += (_, _) => { settle.Stop(); ValueChanged?.Invoke(this, EventArgs.Empty); };
        ShowValue();
    }

    [DefaultValue(false)]
    public bool MonthOnly
    {
        get => monthOnly;
        set { monthOnly = value; edit.Visible = !value; TabStop = value; this.value = Clamp(this.value); ShowValue(); }
    }

    /// <summary>Cho phép để trống, dùng cho ngày sinh, ngày cấp giấy tờ. Đọc và ghi qua <see cref="Optional"/>.</summary>
    [DefaultValue(false)]
    public bool AllowEmpty
    {
        get => allowEmpty;
        set { allowEmpty = empty = value; edit.PlaceholderText = value ? "dd/mm/yyyy" : ""; ShowValue(); }
    }

    /// <summary>Ngày đang chọn, null khi ô để trống. Để trống vẫn nhớ ngày trước đó làm chỗ bắt đầu khi mở lịch.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime? Optional
    {
        get => allowEmpty && Blank ? null : Value;
        set
        {
            if (value is { } date) { Value = date; return; }
            empty = allowEmpty;
            ShowValue();
        }
    }

    /// <summary>Ngày đang chọn. Ném lỗi kèm lời giải thích nếu chữ đang gõ dở không phải ngày hợp lệ.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime Value
    {
        get => !Typing ? value : Read(edit.Text) is { } typed && InRange(typed) ? typed : throw new InvalidOperationException(Problem);
        set
        {
            var next = Clamp(value);
            settle.Stop();
            bool changed = next != this.value || empty;
            this.value = next;
            empty = false;
            ShowValue();
            if (changed) ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Ngày hợp lệ gần nhất, không báo lỗi khi đang gõ dở. Dùng cho phần tính sẵn trên màn hình, không dùng để lưu.</summary>
    [Browsable(false)]
    public DateTime Selected => value;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime MinDate { get => min; set { min = value.Date; if (this.value < min) Limit(min); } }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime MaxDate { get => max; set { max = value.Date; if (this.value > max) Limit(max); } }

    private void Limit(DateTime edge) { if (empty) value = edge; else Value = edge; }

    private bool Blank => edit.Text.Trim().Length == 0;
    private bool Typing => !monthOnly && !(allowEmpty && Blank) && (empty || edit.Text != Format(value));
    private bool Wrong => Typing && !(Read(edit.Text) is { } typed && InRange(typed)) && !edit.Focused;
    private string Problem => Read(edit.Text) is { } d
        ? Ui.English ? $"{Format(d)} must be between {Format(min)} and {Format(max)}." : $"Ngày {Format(d)} phải nằm trong khoảng {Format(min)} – {Format(max)}."
        : Ui.English ? $"“{edit.Text}” is not a valid date. Use day/month/year." : $"“{edit.Text}” không phải ngày hợp lệ. Hãy nhập theo dạng ngày/tháng/năm.";

    private static string Format(DateTime d) => d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    private bool InRange(DateTime d) => d >= min && d <= max;
    private DateTime Clamp(DateTime d)
    {
        d = d.Date;
        if (monthOnly)
        {
            var first = new DateTime(d.Year, d.Month, 1);
            var low = new DateTime(min.Year, min.Month, 1);
            return first < low ? low : first > max ? new DateTime(max.Year, max.Month, 1) : first;
        }
        return d < min ? min : d > max ? max : d;
    }

    internal static DateTime? Read(string text)
    {
        var parts = text.Split(['/', '-', '.', ' '], StringSplitOptions.RemoveEmptyEntries);
        if (parts is [{ Length: 6 or 8 } all]) parts = [all[..2], all[2..4], all[4..]];
        if (parts.Length is < 2 or > 3 || !parts.All(p => int.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out _))) return null;
        int day = int.Parse(parts[0]), month = int.Parse(parts[1]), year = parts.Length == 3 ? int.Parse(parts[2]) : DateTime.Today.Year;
        if (parts.Length == 3 && parts[2].Length <= 2) year += 2000;
        return year is >= 1900 and <= 2099 && month is >= 1 and <= 12 && day >= 1 && day <= DateTime.DaysInMonth(year, month) ? new(year, month, day) : null;
    }

    private void ShowValue()
    {
        edit.Text = empty ? "" : Format(value);
        AccessibleDescription = monthOnly ? Caption : edit.Text;
        Invalidate();
    }

    private string Caption => Ui.Month(BillingMonth.FromDate(value));

    // Nhận ngày vừa gõ. Gõ sai thì giữ nguyên chữ và tô viền đỏ, không âm thầm lấy lại ngày cũ.
    private void Commit()
    {
        if (allowEmpty && Blank && !empty)
        {
            empty = true;
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
        if (!Typing) return;
        if (Read(edit.Text) is { } typed && InRange(typed))
        {
            if (typed == value && !empty) ShowValue(); else Value = typed;
        }
        Invalidate();
    }

    private void Edit_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Up or Keys.Down && !e.Alt)
        {
            Commit();
            if (!Typing) Value = empty ? value : value.AddDays(e.KeyCode == Keys.Up ? 1 : -1);
            edit.SelectAll();
        }
        else if (e.KeyCode == Keys.F4 || e.Alt && e.KeyCode == Keys.Down) Open();
        else if (e.KeyCode == Keys.Enter) Commit();
        else return;
        e.Handled = true;
        e.SuppressKeyPress = true;
    }

    private void Step(int months)
    {
        var next = Clamp(value.AddMonths(months));
        if (next == value) return;
        value = next;
        ShowValue();
        settle.Stop();
        settle.Start();
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);

    // ----- Kích thước, vẽ, chuột -----
    protected override Size DefaultSize => new(150, FieldPaint.FieldHeight);
    protected override bool ScaleChildren => false; // Ô chữ bên trong tự tính theo kích thước ngoài.
    public override Size GetPreferredSize(Size proposedSize) => new(Width, LogicalToDeviceUnits(FieldPaint.FieldHeight));

    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified) =>
        base.SetBoundsCore(x, y, width, LogicalToDeviceUnits(FieldPaint.FieldHeight), specified);

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int line = TextRenderer.MeasureText("0", Font).Height;
        edit.SetBounds(LogicalToDeviceUnits(10), (Height - line) / 2, Math.Max(1, Width - LogicalToDeviceUnits(44)), line);
    }

    protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); PerformLayout(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); if (monthOnly) Invalidate(); else edit.Focus(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); edit.BackColor = FieldPaint.Fill(this); Invalidate(); }
    protected override void OnBackColorChanged(EventArgs e) { base.OnBackColorChanged(e); edit.BackColor = FieldPaint.Fill(this); Invalidate(); }
    protected override void OnForeColorChanged(EventArgs e) { base.OnForeColorChanged(e); edit.ForeColor = ForeColor; Invalidate(); }

    /// <summary>Tên tháng có vừa chỗ giữa hai mũi tên không, dùng cho kiểm thử.</summary>
    internal bool Fits => !monthOnly || TextRenderer.MeasureText(Caption, Font, Size.Empty, TextFormatFlags.NoPadding).Width <= Zone(2).Width;

    private Rectangle Zone(int index)
    {
        int w = LogicalToDeviceUnits(26);
        return index switch { 0 => new(0, 0, w, Height), 1 => new(Width - w, 0, w, Height), _ => new(w, 0, Width - 2 * w, Height) };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        if (edit.BackColor != FieldPaint.Fill(this)) edit.BackColor = FieldPaint.Fill(this);
        FieldPaint.Box(g, this, ContainsFocus || popup is { Visible: true }, Wrong);
        if (!monthOnly)
        {
            DrawCalendar(g, Zone(1));
            return;
        }
        for (int i = 0; i < 2; i++)
            FieldPaint.Arrow(g, this, Zone(i), i, !Enabled ? FieldPaint.Faded : hover == i ? FieldPaint.Accent : ForeColor);
        TextRenderer.DrawText(g, Caption, Font, Zone(2), !Enabled ? FieldPaint.Faded : hover == 2 ? FieldPaint.Accent : ForeColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    private void DrawCalendar(Graphics g, Rectangle area)
    {
        int s = LogicalToDeviceUnits(14), x = area.X + (area.Width - s) / 2 - LogicalToDeviceUnits(2), y = (Height - s) / 2;
        using var pen = new Pen(Enabled ? Ui.Muted : FieldPaint.Faded, LogicalToDeviceUnits(10) * 0.12f);
        using var frame = FieldPaint.Round(new Rectangle(x, y + s / 7, s, s - s / 7), Math.Max(1, s / 7));
        g.DrawPath(pen, frame);
        g.DrawLine(pen, x, y + s * 3 / 7, x + s, y + s * 3 / 7);
        g.DrawLine(pen, x + s * 2 / 7, y, x + s * 2 / 7, y + s / 4);
        g.DrawLine(pen, x + s * 5 / 7, y, x + s * 5 / 7, y + s / 4);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int now = monthOnly ? Enumerable.Range(0, 3).First(i => i == 2 || Zone(i).Contains(e.Location)) : -1;
        Cursor = Cursors.Hand;
        if (now == hover) return;
        hover = now;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = -1; Invalidate(); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        Focus();
        if (monthOnly && Zone(0).Contains(e.Location)) Step(-1);
        else if (monthOnly && Zone(1).Contains(e.Location)) Step(1);
        else Open();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (monthOnly && Focused) Step(e.Delta > 0 ? 1 : -1);
    }

    protected override bool IsInputKey(Keys keyData) =>
        monthOnly && (keyData & Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (!monthOnly) return;
        if (e.KeyCode is Keys.Left or Keys.Down && !e.Alt) Step(-1);
        else if (e.KeyCode is Keys.Right or Keys.Up) Step(1);
        else if (e.KeyCode is Keys.Space or Keys.F4 or Keys.Down) Open();
    }

    // ----- Lịch bật lên -----
    internal CalendarView? Calendar { get; private set; }

    internal void Open()
    {
        // Bấm vào ô khi lịch đang mở thì lịch vừa tự đóng, không mở lại ngay.
        if (!Enabled || popup is { Visible: true } || Environment.TickCount64 - closedAt < 200) return;
        Commit();
        var view = new CalendarView(value, min, max, monthOnly) { Font = Font };
        var host = new ToolStripControlHost(view) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false, Size = view.Size };
        var drop = new ToolStripDropDown { Padding = new Padding(1), BackColor = FieldPaint.Line, DropShadowEnabled = true };
        drop.Items.Add(host);
        view.Picked += date => { drop.Close(); Value = date; Invalidate(); };
        // Đang mở lịch mà gõ số thì đóng lịch và nhận luôn số vừa gõ.
        view.KeyPress += (_, e) =>
        {
            if (monthOnly || !char.IsDigit(e.KeyChar)) return;
            drop.Close();
            edit.Focus();
            edit.Text = e.KeyChar.ToString();
            edit.SelectionStart = 1;
        };
        drop.Closed += (_, _) =>
        {
            closedAt = Environment.TickCount64;
            popup = null;
            Calendar = null;
            Invalidate();
            if (IsHandleCreated) BeginInvoke(drop.Dispose);
        };
        popup = drop;
        Calendar = view;
        // Sát mép dưới màn hình thì mở lịch lên phía trên.
        int gap = LogicalToDeviceUnits(3);
        bool below = PointToScreen(new Point(0, Height + gap + view.Height)).Y <= Screen.FromControl(this).WorkingArea.Bottom;
        drop.Show(this, new Point(0, below ? Height + gap : -view.Height - gap));
        view.Focus();
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { settle.Dispose(); popup?.Dispose(); }
        base.Dispose(disposing);
    }
}
