namespace SmartRent.WinForms;

/// <summary>Hộp thoại nhập liệu. Giữ nguyên dữ liệu khi service từ chối thao tác.</summary>
internal sealed class EntryDialog : Form
{
    private readonly TableLayoutPanel fields = new()
    {
        AutoSize = true, Dock = DockStyle.Top, ColumnCount = 2, Padding = new Padding(12, 8, 12, 8)
    };
    private readonly Button submit = new() { AutoSize = true, MinimumSize = new Size(118, 36) };
    private readonly Button cancel = new() { AutoSize = true, MinimumSize = new Size(96, 36), DialogResult = DialogResult.Cancel };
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
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        fields.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        var body = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        body.Controls.Add(fields);
        var footer = new FlowLayoutPanel
        {
            Dock = DockStyle.Bottom, Height = 62, FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(10, 6, 10, 6)
        };
        submit.Text = Ui.Text(action);
        cancel.Text = Ui.Text("Đóng");
        footer.Controls.AddRange([submit, cancel]);
        Controls.AddRange([body, footer]);
        CancelButton = cancel;
        submit.Click += Submit_Click;
        FormClosing += (_, e) => e.Cancel = saving;
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var available = Screen.FromControl(Owner ?? this).WorkingArea;
        ClientSize = new Size(Math.Min(available.Width - 48, LogicalToDeviceUnits(580)),
            Math.Min(available.Height - 96, fields.PreferredSize.Height + submit.Parent!.Height + LogicalToDeviceUnits(10)));
        Ui.Apply(this);
        submit.FlatStyle = FlatStyle.Flat;
        submit.FlatAppearance.BorderSize = 0;
        submit.BackColor = Color.FromArgb(30, 105, 219);
        submit.ForeColor = Color.White;
    }

    private async void Submit_Click(object? sender, EventArgs e)
    {
        if (saving || SaveAsync == null) return;
        if (ConfirmText != null && MessageBox.Show(this, ConfirmText(), Text, MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        saving = true;
        submit.Enabled = cancel.Enabled = fields.Enabled = false;
        try
        {
            var result = await SaveAsync();
            if (!result.Success)
            {
                MessageBox.Show(this, result.ErrorSummary, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (result.Message != null) MessageBox.Show(this, result.Message, Text);
            DialogResult = DialogResult.OK;
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
        finally { saving = false; submit.Enabled = cancel.Enabled = fields.Enabled = true; }
    }

    private T Field<T>(string caption, T control) where T : Control
    {
        var row = fields.RowCount++;
        fields.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        fields.Controls.Add(new Label { Text = Ui.Text(caption), AutoSize = true, Anchor = AnchorStyles.Left }, 0, row);
        control.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        control.Margin = new Padding(3, 7, 3, 7);
        fields.Controls.Add(control, 1, row);
        return control;
    }

    internal TextBox Input(string label, string value = "") => Field(label, new TextBox { Text = value });
    internal NumericUpDown Number(string label, decimal value = 0, decimal min = 0, decimal max = 1_000_000_000_000m, int decimals = 0)
        => Field(label, new NumericUpDown { Minimum = min, Maximum = max, DecimalPlaces = decimals, ThousandsSeparator = true, Value = value });
    internal CheckBox Flag(string label, bool value) => Field(label, new CheckBox { Checked = value });
    internal DateTimePicker Date(string label, DateOnly value) => Field(label,
        new DateTimePicker { Format = DateTimePickerFormat.Short, Value = value.ToDateTime(TimeOnly.MinValue) });

    internal ComboBox Options(string label, string[] items, int initial = 0)
    {
        var list = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
        list.Items.AddRange(items);
        list.SelectedIndex = initial;
        return Field(label, list);
    }
}
