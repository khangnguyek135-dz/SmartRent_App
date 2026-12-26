using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace SmartRent.WinForms;

/// <summary>
/// Ô chọn có danh sách dài: gõ vài chữ (có dấu hay không đều được) để lọc, Enter hoặc bấm chuột để chọn.
/// Chỉ nhận mục có trong danh sách; gõ sai thì giữ nguyên chữ và tô viền đỏ.
/// </summary>
[DefaultEvent(nameof(SelectedChanged))]
public sealed class SearchBox : Control
{
    private readonly TextBox edit = new() { BorderStyle = BorderStyle.None, AutoSize = false };
    private readonly SuggestList list = new();
    private IReadOnlyList<string> items = [];
    private ToolStripDropDown? popup;
    private string? selected;
    private bool filling;

    public event EventHandler? SelectedChanged;

    public SearchBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Color.White;
        TabStop = false; // Phím Tab vào thẳng ô chữ bên trong.
        Controls.Add(edit);
        edit.GotFocus += (_, _) => { if (MouseButtons == MouseButtons.None) edit.SelectAll(); Invalidate(); };
        edit.LostFocus += (_, _) => { ClosePopup(); Commit(); Invalidate(); };
        edit.TextChanged += (_, _) => { Invalidate(); if (!filling && edit.Focused) Open(edit.Text); };
        edit.MouseDown += (_, _) => { if (popup == null) { Open(""); BeginInvoke(edit.SelectAll); } };
        edit.MouseWheel += (_, e) => { if (popup != null) list.Wheel(e.Delta); };
        edit.KeyDown += Edit_KeyDown;
        // Bỏ lề sẵn có của Windows để chữ thẳng hàng với các ô khác.
        edit.HandleCreated += (_, _) => SendMessage(edit.Handle, 0xD3, 3, 0);
        list.Picked += Pick;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SendMessageW")]
    private static extern nint SendMessage(nint window, int message, nint wParam, nint lParam);

    [DefaultValue("")]
    public string PlaceholderText { get => edit.PlaceholderText; set => edit.PlaceholderText = value; }

    /// <summary>Nạp danh sách mới; giữ mục đang chọn nếu vẫn còn.</summary>
    internal void Fill(IReadOnlyList<string> source)
    {
        items = source;
        if (selected != null && !items.Contains(selected)) Selected = null;
        ClosePopup();
    }

    internal IReadOnlyList<string> Items => items;

    /// <summary>Mục đang chọn, null nếu để trống hoặc chữ đang gõ không có trong danh sách.</summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    internal string? Selected
    {
        get => selected;
        set
        {
            var next = value != null && items.Contains(value) ? value : null;
            bool changed = next != selected;
            selected = next;
            Show(next ?? "");
            if (changed) SelectedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Chữ đang có trong ô, kể cả khi chưa khớp mục nào.</summary>
    [AllowNull]
    public override string Text { get => edit.Text; set { Show(value ?? ""); Commit(); } }

    /// <summary>Có chữ nhưng không khớp mục nào trong danh sách.</summary>
    internal bool Unknown => edit.Text.Trim().Length > 0 && selected != edit.Text;

    private void Show(string text)
    {
        filling = true;
        edit.Text = text;
        edit.SelectionStart = 0;
        filling = false;
        Invalidate();
    }

    // Chữ gõ tay khớp đúng một mục (bỏ qua dấu và hoa thường) thì nhận mục đó.
    private void Commit()
    {
        var text = edit.Text.Trim();
        if (text == selected) return;
        if (text.Length == 0) { if (selected != null) Selected = null; return; }
        var wanted = TextSearch.Normalize(text);
        var exact = items.Where(i => string.Equals(i, text, StringComparison.CurrentCultureIgnoreCase)).ToList();
        if (exact.Count == 0) exact = items.Where(i => TextSearch.Normalize(i) == wanted).ToList();
        if (exact.Count == 0) exact = Match(text);
        if (exact.Count == 1) { Selected = exact[0]; return; }
        if (selected == null) return;
        selected = null;
        Invalidate();
        SelectedChanged?.Invoke(this, EventArgs.Empty);
    }

    // Mục bắt đầu bằng chữ vừa gõ đứng trước, rồi tới mục có chứa chữ đó. "Phường", "Xã" ở đầu tên không tính.
    private List<string> Match(string text)
    {
        var wanted = TextSearch.Normalize(text);
        if (wanted.Length == 0) return [.. items];
        return items.Select(i => (Item: i, Plain: TextSearch.Normalize(i))).Where(i => TextSearch.Matches(text, i.Item))
            .OrderBy(i => i.Plain.StartsWith(wanted, StringComparison.Ordinal) ? 0 : i.Plain.Contains(" " + wanted, StringComparison.Ordinal) ? 1 : 2)
            .Select(i => i.Item).ToList();
    }

    private void Pick(string item)
    {
        ClosePopup();
        Selected = item;
        edit.Focus();
        edit.SelectionStart = edit.TextLength;
    }

    private void Edit_KeyDown(object? sender, KeyEventArgs e)
    {
        bool open = popup != null;
        switch (e.KeyCode)
        {
            case Keys.Down when !open: case Keys.F4 when !open: Open(""); break;
            case Keys.Down: list.Step(1); break;
            case Keys.Up when open: list.Step(-1); break;
            case Keys.PageDown when open: list.Step(8); break;
            case Keys.PageUp when open: list.Step(-8); break;
            case Keys.Enter when open: if (list.Current is { } item) Pick(item); break;
            case Keys.Escape when open: ClosePopup(); Show(selected ?? ""); break;
            default: return;
        }
        e.Handled = e.SuppressKeyPress = true;
    }

    // Esc đang đóng danh sách thì không đóng luôn cả form.
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (popup == null || keyData is not (Keys.Escape or Keys.Enter)) return base.ProcessCmdKey(ref msg, keyData);
        Edit_KeyDown(edit, new KeyEventArgs(keyData));
        return true;
    }

    internal bool Opened => popup != null;
    internal IReadOnlyList<string> Shown => list.Items;

    /// <summary>Mở danh sách đã lọc. Ô chữ vẫn giữ con trỏ để gõ tiếp.</summary>
    internal void Open(string filter)
    {
        if (!Enabled || items.Count == 0) return;
        list.Font = Font;
        list.Set(Match(filter), selected, Width);
        if (popup == null)
        {
            var host = new ToolStripControlHost(list) { Margin = Padding.Empty, Padding = Padding.Empty, AutoSize = false };
            popup = new ToolStripDropDown { AutoClose = false, Padding = new Padding(1), BackColor = FieldPaint.Line, DropShadowEnabled = true };
            popup.Items.Add(host);
            if (FindForm() is { } form) { form.Deactivate += CloseWithForm; form.Move += CloseWithForm; }
        }
        popup.Items[0].Size = list.Size;
        int gap = LogicalToDeviceUnits(3);
        bool below = PointToScreen(new Point(0, Height + gap + list.Height)).Y <= Screen.FromControl(this).WorkingArea.Bottom;
        popup.Show(this, new Point(0, below ? Height + gap : -list.Height - gap));
        Invalidate();
    }

    private void CloseWithForm(object? sender, EventArgs e) => ClosePopup();

    private void ClosePopup()
    {
        if (popup is not { } old) return;
        popup = null;
        if (FindForm() is { } form) { form.Deactivate -= CloseWithForm; form.Move -= CloseWithForm; }
        ((ToolStripControlHost)old.Items[0]).Control.Parent?.Controls.Remove(list); // Danh sách còn dùng lại lần sau.
        old.Close();
        if (IsHandleCreated) BeginInvoke(old.Dispose);
        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { ClosePopup(); list.Dispose(); }
        base.Dispose(disposing);
    }

    // ----- Kích thước, vẽ, chuột -----
    protected override Size DefaultSize => new(200, FieldPaint.FieldHeight);
    protected override bool ScaleChildren => false;
    public override Size GetPreferredSize(Size proposedSize) => new(Width, LogicalToDeviceUnits(FieldPaint.FieldHeight));
    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified) =>
        base.SetBoundsCore(x, y, width, LogicalToDeviceUnits(FieldPaint.FieldHeight), specified);

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int line = TextRenderer.MeasureText("0", Font).Height;
        edit.SetBounds(LogicalToDeviceUnits(10), (Height - line) / 2, Math.Max(1, Width - LogicalToDeviceUnits(38)), line);
    }

    protected override void OnFontChanged(EventArgs e) { base.OnFontChanged(e); PerformLayout(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); edit.Focus(); }
    protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e); edit.BackColor = FieldPaint.Fill(this); Invalidate(); }
    protected override void OnBackColorChanged(EventArgs e) { base.OnBackColorChanged(e); edit.BackColor = FieldPaint.Fill(this); Invalidate(); }
    protected override void OnForeColorChanged(EventArgs e) { base.OnForeColorChanged(e); edit.ForeColor = ForeColor; Invalidate(); }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (edit.BackColor != FieldPaint.Fill(this)) edit.BackColor = FieldPaint.Fill(this);
        FieldPaint.Box(e.Graphics, this, ContainsFocus, Unknown && !edit.Focused);
        int arrow = LogicalToDeviceUnits(28);
        FieldPaint.Arrow(e.Graphics, this, new Rectangle(Width - arrow, 0, arrow, Height), popup == null ? 2 : 3, FieldPaint.Faded);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        bool open = popup != null;
        edit.Focus();
        if (open) ClosePopup(); else Open("");
    }

    // ----- Danh sách gợi ý -----
    private sealed class SuggestList : Control
    {
        private IReadOnlyList<string> items = [];
        private string? selected;
        private int first, current;
        private bool dragging;
        internal event Action<string>? Picked;

        internal SuggestList()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            SetStyle(ControlStyles.Selectable, false);
            AccessibleRole = AccessibleRole.List;
        }

        internal IReadOnlyList<string> Items => items;
        internal string? Current => current >= 0 && current < items.Count ? items[current] : null;
        private int Line => LogicalToDeviceUnits(32);
        private int Rows => Math.Max(1, Height / Line);
        private int Bar => items.Count > Rows ? LogicalToDeviceUnits(10) : 0;

        internal void Set(IReadOnlyList<string> source, string? chosen, int width)
        {
            items = source;
            selected = chosen;
            Size = new Size(width - 2, Line * Math.Clamp(items.Count, 1, 9));
            current = Math.Max(0, chosen == null ? 0 : items.ToList().IndexOf(chosen));
            first = Math.Clamp(current - 3, 0, Math.Max(0, items.Count - Rows));
            BackColor = Ui.PanelColor;
            Invalidate();
        }

        internal void Step(int step)
        {
            if (items.Count == 0) return;
            current = Math.Clamp(current + step, 0, items.Count - 1);
            first = Math.Clamp(first, current - Rows + 1, current);
            Invalidate();
        }

        internal void Wheel(int delta)
        {
            first = Math.Clamp(first - Math.Sign(delta) * 3, 0, Math.Max(0, items.Count - Rows));
            Invalidate();
        }

        // Bấm vào danh sách không lấy mất con trỏ của ô chữ.
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x21) { m.Result = 3; return; }
            base.WndProc(ref m);
        }

        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); Wheel(e.Delta); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            dragging = Bar > 0 && e.X >= Width - Bar;
            if (dragging) Drag(e.Y);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging) { Drag(e.Y); return; }
            int now = first + e.Y / Line;
            if (now == current || now >= items.Count || e.X >= Width - Bar) return;
            current = now;
            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (dragging) { dragging = false; return; }
            int now = first + e.Y / Line;
            if (e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location) && now < items.Count) Picked?.Invoke(items[now]);
        }

        private void Drag(int y)
        {
            first = Math.Clamp((int)((y - Height * Rows / (2f * items.Count)) / Height * items.Count), 0, items.Count - Rows);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Ui.PanelColor);
            const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
            int pad = LogicalToDeviceUnits(10);
            if (items.Count == 0) { TextRenderer.DrawText(g, Ui.Text("Không có tên nào khớp"), Font, new Rectangle(pad, 0, Width - pad, Height), Ui.Muted, flags); return; }
            for (int i = first; i < Math.Min(items.Count, first + Rows); i++)
            {
                var row = new Rectangle(0, (i - first) * Line, Width - Bar, Line);
                if (i == current) { using var back = new SolidBrush(FieldPaint.Hover); g.FillRectangle(back, row); }
                TextRenderer.DrawText(g, items[i], Font, new Rectangle(pad, row.Y, row.Width - pad, row.Height), items[i] == selected ? FieldPaint.Accent : Ui.Ink, flags);
            }
            if (Bar == 0) return;
            float length = Math.Max(LogicalToDeviceUnits(24), Height * (float)Rows / items.Count), top = (Height - length) * first / (items.Count - Rows);
            using var thumb = new SolidBrush(FieldPaint.Faded);
            g.FillRectangle(thumb, Width - Bar + LogicalToDeviceUnits(2), top, Bar - LogicalToDeviceUnits(4), length);
        }
    }
}
