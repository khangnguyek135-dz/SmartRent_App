namespace SmartRent.WinForms;

/// <summary>Cửa sổ xem chi tiết: một trang nội dung cuộn được và hàng nút thao tác bên dưới.</summary>
internal class SheetForm : Form
{
    private readonly Panel body = new() { Name = "pnlNoiDung", Dock = DockStyle.Fill, AutoScroll = true };
    private readonly Panel footer = new() { Name = "pnlNut", Dock = DockStyle.Bottom };
    private readonly AntdUI.Button close;
    private readonly List<AntdUI.Button> buttons = [];
    private bool working;

    internal SheetView Sheet { get; } = new() { Name = "trang" };
    /// <summary>Có dữ liệu đã đổi, màn hình phía sau cần tải lại.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal bool Changed { get; private protected set; }
    /// <summary>Nạp lại nội dung sau một thao tác; trả về false khi hồ sơ không còn.</summary>
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal Func<Task<bool>>? Refill { get; init; }

    internal SheetForm(string title, int width = 880)
    {
        Text = title;
        Font = new Font("Segoe UI", 10F);
        StartPosition = FormStartPosition.CenterParent;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        KeyPreview = true;
        footer.Height = Px(68);
        body.Padding = new Padding(Px(16), Px(16), Px(16), Px(4));
        body.Controls.Add(Sheet);
        Controls.AddRange([body, footer]);
        close = Make(Ui.Text("Đóng"), AntdUI.TTypeMini.Default);
        close.Name = "btnDong";
        close.Click += (_, _) => Close();
        footer.Resize += (_, _) => ArrangeFooter();
        KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape && !working) Close(); };
        FormClosing += (_, e) => e.Cancel = working;
        MinimumSize = new Size(Px(560), Px(380));
        ClientSize = new Size(Px(width), Px(720));
    }

    protected int Px(int v) => LogicalToDeviceUnits(v);

    private AntdUI.Button Make(string text, AntdUI.TTypeMini type)
    {
        var button = new AntdUI.Button { Text = text, Type = type, Radius = 5, Margin = Padding.Empty };
        footer.Controls.Add(button);
        return button;
    }

    internal void ClearActions()
    {
        foreach (var button in buttons) { footer.Controls.Remove(button); button.Dispose(); }
        buttons.Clear();
    }

    /// <summary>Thêm nút thao tác. Nút thêm trước nằm ngoài cùng bên phải. Thao tác trả về true nếu dữ liệu đã đổi.</summary>
    internal AntdUI.Button Action(string text, Func<Task<bool>> run, AntdUI.TTypeMini type = AntdUI.TTypeMini.Default)
    {
        var button = Make(Ui.Text(text), type);
        if (type == AntdUI.TTypeMini.Default) button.BorderWidth = 1;
        button.Click += async (_, _) => await WorkAsync(async () =>
        {
            if (!await run()) return;
            Changed = true;
            if (DialogResult == DialogResult.OK) return;
            if (Refill != null && !await Refill()) { working = false; Close(); }
        });
        buttons.Add(button);
        ArrangeFooter();
        return button;
    }

    /// <summary>Phần điều khiển riêng bên trái hàng nút, ví dụ ngày lập hóa đơn.</summary>
    protected void AddTool(Control tool) => footer.Controls.Add(tool);
    protected virtual void ArrangeTools(int height) { }

    protected async Task WorkAsync(Func<Task> work)
    {
        if (working) return;
        working = true;
        footer.Enabled = false;
        UseWaitCursor = true;
        try { await work(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
        finally
        {
            working = false;
            if (!IsDisposed) { footer.Enabled = true; UseWaitCursor = false; }
        }
        if (Changed && !IsDisposed && DialogResult == DialogResult.OK) Close();
    }

    private void ArrangeFooter()
    {
        int right = footer.ClientSize.Width - Px(14);
        void Place(AntdUI.Button button)
        {
            int width = Math.Max(Px(96), TextRenderer.MeasureText(button.Text, Font).Width + Px(36));
            button.SetBounds(right -= width, Px(12), width, Px(44));
            right -= Px(2);
        }
        if (buttons.Count > 0) Place(buttons[0]);
        Place(close);
        foreach (var button in buttons.Skip(1)) Place(button);
        ArrangeTools(footer.ClientSize.Height);
    }

    // Cao vừa đủ nội dung, tối đa theo màn hình.
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Ui.Apply(this);
        body.BackColor = Ui.Page;
        var area = Screen.FromControl(Owner ?? this).WorkingArea;
        ClientSize = new Size(Math.Min(ClientSize.Width, area.Width - Px(40)), Math.Min(Sheet.Height + Px(24) + footer.Height, area.Height - Px(70)));
        if (Owner != null && StartPosition == FormStartPosition.CenterParent) CenterToParent();
        ArrangeFooter();
    }

    // Lăn chuột ở bất kỳ đâu trong trang cũng cuộn được nội dung.
    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        body.AutoScrollPosition = new Point(0, -body.AutoScrollPosition.Y - e.Delta);
    }

    internal void ScrollTop() => body.AutoScrollPosition = Point.Empty;
}
