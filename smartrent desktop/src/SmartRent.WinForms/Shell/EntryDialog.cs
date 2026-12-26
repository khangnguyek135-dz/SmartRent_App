namespace SmartRent.WinForms;

/// <summary>Hộp thoại nhập liệu. Giữ nguyên dữ liệu khi service từ chối thao tác.</summary>
internal sealed class EntryDialog : Form
{
    private readonly TableLayoutPanel fields = new()
    {
        AutoSize = true, Dock = DockStyle.Top, ColumnCount = 2, Padding = new Padding(20, 12, 20, 4)
    };
    private readonly Panel footer = new() { Dock = DockStyle.Bottom, Height = 72 };
    private readonly AntdUI.Button submit = Command(AntdUI.TTypeMini.Primary);
    private readonly AntdUI.Button cancel = Command(AntdUI.TTypeMini.Default);
    private bool saving;
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal Func<Task<OperationResult>>? SaveAsync { get; set; }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal Func<string>? ConfirmText { get; set; }

    internal EntryDialog(string title, string action = "Lưu")
    {
        Text = title;
        Font = new Font("Segoe UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = MinimizeBox = ShowInTaskbar = false;
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
        var body = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        body.Controls.Add(fields);
        cancel.DialogResult = DialogResult.Cancel;
        submit.Text = Ui.Text(action);
        cancel.Text = Ui.Text("Đóng");
        footer.Controls.AddRange([submit, cancel]);
        Controls.AddRange([body, footer]);
        CancelButton = cancel;
        submit.Click += Submit_Click;
        FormClosing += (_, e) => e.Cancel = saving;
    }

    private static AntdUI.Button Command(AntdUI.TTypeMini type) => new() { Type = type, Radius = 5, Margin = Padding.Empty };

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        int width = LogicalToDeviceUnits(600);
        foreach (Control field in fields.Controls)
            if (field is AntdUI.Input) field.Height = LogicalToDeviceUnits(44);
            else if (field is DateBox or SearchBox) fields.RowStyles[fields.GetRow(field)] = new RowStyle(SizeType.Absolute, field.Height + field.Margin.Vertical);
            else if (fields.GetColumnSpan(field) == 2) field.MaximumSize = new Size(width - LogicalToDeviceUnits(48), 0);
        var available = Screen.FromControl(Owner ?? this).WorkingArea;
        ClientSize = new Size(Math.Min(available.Width - 48, width),
            Math.Min(available.Height - 96, fields.GetPreferredSize(new Size(width, 0)).Height + footer.Height + LogicalToDeviceUnits(6)));
        // Nút xếp từ phải sang, mép phải thẳng với các ô nhập.
        int right = footer.ClientSize.Width - fields.Padding.Right - 4 + LogicalToDeviceUnits(4);
        foreach (Control button in footer.Controls)
        {
            int w = Math.Max(LogicalToDeviceUnits(110), TextRenderer.MeasureText(button.Text, Font).Width + LogicalToDeviceUnits(44));
            button.SetBounds(right -= w, LogicalToDeviceUnits(10), w, LogicalToDeviceUnits(44));
        }
        Ui.Apply(this);
    }

    private async void Submit_Click(object? sender, EventArgs e)
    {
        if (SaveAsync == null) return;
        if (!saving && ConfirmText != null && MessageBox.Show(this, ConfirmText(), Text, MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        if (await RunAsync(SaveAsync)) DialogResult = DialogResult.OK;
    }

    private async Task<bool> RunAsync(Func<Task<OperationResult>> work)
    {
        if (saving) return false;
        saving = true;
        footer.Enabled = fields.Enabled = false;
        UseWaitCursor = true;
        try
        {
            var result = await work();
            if (!result.Success) MessageBox.Show(this, result.ErrorSummary, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            else if (result.Message != null) MessageBox.Show(this, result.Message, Text);
            return result.Success;
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); return false; }
        finally { saving = false; UseWaitCursor = false; footer.Enabled = fields.Enabled = true; }
    }

    /// <summary>Nút phụ cạnh nút lưu, chạy xong vẫn giữ hộp thoại mở.</summary>
    internal void Extra(string caption, Func<Task<OperationResult>> work)
    {
        var button = Command(AntdUI.TTypeMini.Default);
        button.Text = Ui.Text(caption);
        button.Click += async (_, _) => await RunAsync(work);
        footer.Controls.Add(button);
    }

    /// <summary>Dòng giải thích trải hết chiều ngang.</summary>
    internal Label Note(string text)
    {
        var note = new Label { Name = "lblGoiY", Text = Ui.Text(text), AutoSize = true, Margin = new Padding(1, 6, 1, 6) };
        fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        fields.Controls.Add(note, 0, fields.RowCount++);
        fields.SetColumnSpan(note, 2);
        return note;
    }

    private T Field<T>(string caption, T control) where T : Control
    {
        var row = fields.RowCount++;
        fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        fields.Controls.Add(new Label { Text = Ui.Text(caption), AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        control.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        control.Margin = control is AntdUI.Input ? new Padding(0, 1, 0, 1) : new Padding(4, 5, 4, 5); // Ô AntdUI có sẵn lề 4 điểm.
        fields.Controls.Add(control, 1, row);
        return control;
    }

    internal AntdUI.Input Input(string label, string value = "") => Field(label, new AntdUI.Input { Text = value, Radius = 5, Size = new Size(200, 44) });
    internal AntdUI.Input Secret(string label, string hint = "")
    {
        var box = Input(label);
        box.UseSystemPasswordChar = true;
        box.PlaceholderText = Ui.Text(hint);
        return box;
    }
    internal NumberBox Number(string label, decimal value = 0, decimal min = 0, decimal max = 1_000_000_000_000m, int decimals = 0)
        => Field(label, new NumberBox { Minimum = min, Maximum = max, DecimalPlaces = decimals, ThousandsSeparator = true, Value = value });
    internal CheckBox Flag(string label, bool value) => Field(label, new CheckBox { Checked = value, Height = 28 });
    internal DateBox Date(string label, DateOnly value) => Field(label, new DateBox { Value = value.ToDateTime(TimeOnly.MinValue) });

    /// <summary>Danh sách đánh dấu được nhiều mục.</summary>
    internal CheckedListBox Checks(string label, IEnumerable<LookupItem> items, IEnumerable<int> selected)
    {
        var chosen = selected.ToHashSet();
        var list = new CheckedListBox { CheckOnClick = true, IntegralHeight = false, BorderStyle = BorderStyle.None, AccessibleName = Ui.Text(label), Height = LogicalToDeviceUnits(112) };
        foreach (var item in items) list.Items.Add(item, chosen.Contains(item.Id));
        Field(label, list);
        // Viền bo góc như các ô nhập khác.
        list.Margin = new Padding(12, 11, 12, 11);
        fields.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var path = FieldPaint.Round(Rectangle.Inflate(list.Bounds, LogicalToDeviceUnits(7), LogicalToDeviceUnits(6)), LogicalToDeviceUnits(5));
            using var line = new Pen(FieldPaint.Line);
            e.Graphics.DrawPath(line, path);
        };
        return list;
    }

    /// <summary>Ô địa chỉ: chọn tỉnh, phường rồi nhập số nhà, đường.</summary>
    internal AddressPicker Address(AddressDirectory directory, string label, string? address)
    {
        var province = Field("Tỉnh / thành phố", new SearchBox());
        var ward = Field("Phường / xã", new SearchBox());
        var picker = new AddressPicker(directory, Input(label), ward, province);
        picker.Set(address);
        return picker;
    }

    internal DateBox OptionalDate(string label, DateOnly? value, DateTime start)
    {
        var box = new DateBox { AllowEmpty = true, Value = start };
        box.Optional = value?.ToDateTime(TimeOnly.MinValue);
        return Field(label, box);
    }

    internal SelectBox Options(string label, string[] items, int initial = 0)
    {
        var list = new SelectBox();
        list.Items.AddRange(items);
        list.SelectedIndex = initial;
        return Field(label, list);
    }
}
