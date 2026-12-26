namespace SmartRent.WinForms;

/// <summary>
/// Xem đầy đủ từng khoản trước khi tạo hóa đơn. Nhiều phòng thì lật qua từng phòng rồi xác nhận một lần.
/// </summary>
internal sealed class FrmLapHoaDon : SheetForm
{
    private readonly IBillingService service;
    private readonly InvoicePrintHeader issuer;
    private readonly IReadOnlyList<BillingRow> rows;
    private readonly BillingMonth period;
    private readonly int dueDays;
    private readonly Dictionary<int, List<ManualCharge>> charges = [];
    private readonly Label caption = new() { Name = "lblNgay", AutoSize = false, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label place = new() { Name = "lblThuTu", AutoSize = false, TextAlign = ContentAlignment.MiddleCenter };
    private readonly DateBox date = new() { Name = "dtpNgay" };
    private readonly AntdUI.Button back = new() { Name = "btnTruoc", Text = "‹", Radius = 5, BorderWidth = 1 }, next = new() { Name = "btnSau", Text = "›", Radius = 5, BorderWidth = 1 };
    private readonly AntdUI.Button create, extra, remove;
    private BillingPreview? shown;
    private int index;
    private bool dated;

    internal FrmLapHoaDon(IBillingService billing, InvoicePrintHeader issuer, IReadOnlyList<BillingRow> rows, BillingMonth period, DateOnly today, int dueDays)
        : base("", 900)
    {
        (service, this.issuer, this.rows, this.period, this.dueDays) = (billing, issuer, rows, period, dueDays);
        Name = "FrmLapHoaDon";
        caption.Text = Ui.Text("Ngày lập");
        date.MaxDate = today.ToDateTime(TimeOnly.MinValue);
        date.Value = date.MaxDate;
        date.ValueChanged += (_, _) => Show(shown);
        back.Click += async (_, _) => await WorkAsync(() => GoAsync(index - 1));
        next.Click += async (_, _) => await WorkAsync(() => GoAsync(index + 1));
        foreach (var tool in new Control[] { caption, date, back, place, next }) AddTool(tool);
        back.Visible = next.Visible = place.Visible = rows.Count > 1;
        create = Action(rows.Count == 1 ? "Xác nhận tạo hóa đơn" : $"{Ui.Text("Xác nhận tạo")} {rows.Count} {Ui.Text("hóa đơn")}", CreateAsync, AntdUI.TTypeMini.Primary);
        create.Name = "btnXacNhan";
        extra = Action("Thêm khoản", AddChargeAsync);
        remove = Action("Bỏ khoản thêm", RemoveChargesAsync);
        remove.Visible = false;
    }

    internal BillingPreview? Current => shown;

    /// <summary>Nạp phòng đầu tiên. Gọi trước khi mở cửa sổ để có chiều cao đúng.</summary>
    internal Task LoadAsync() => GoAsync(0);

    internal async Task GoAsync(int target)
    {
        index = Math.Clamp(target, 0, rows.Count - 1);
        var row = rows[index];
        shown = await service.PreviewAsync(row.OccupancyId, period, charges.GetValueOrDefault(row.OccupancyId))
            ?? throw new InvalidOperationException(Ui.Text("Không tìm thấy lượt thuê của phòng này."));
        // Một phòng thì theo ngày lập của cơ sở; nhiều phòng dùng chung ngày đang chọn.
        if (!dated && rows.Count == 1) date.Value = shown.SuggestedIssueDate.ToDateTime(TimeOnly.MinValue);
        dated = true;
        Show(shown);
        ScrollTop();
    }

    private void Show(BillingPreview? preview)
    {
        if (preview == null) return;
        InvoiceSheet.Preview(Sheet, issuer, preview, DateOnly.FromDateTime(date.Selected), dueDays);
        Text = $"{Ui.Text("Xem trước hóa đơn")}  •  {preview.RoomCode}  •  {preview.TenantName}  •  {Ui.Month(period)}";
        place.Text = $"{index + 1} / {rows.Count}";
        back.Enabled = index > 0;
        next.Enabled = index + 1 < rows.Count;
        create.Enabled = rows.Count > 1 || preview.CanIssue;
        remove.Visible = charges.ContainsKey(preview.OccupancyId);
    }

    private async Task<bool> AddChargeAsync()
    {
        using var dialog = new EntryDialog($"{Ui.Text("Thêm khoản")}  •  {shown!.RoomCode}", "Thêm");
        var kind = dialog.Options("Loại", [Ui.Text("Thu thêm"), Ui.Text("Giảm trừ")]);
        var description = dialog.Input("Nội dung");
        var amount = dialog.Number("Số tiền (₫)");
        dialog.SaveAsync = () => Task.FromResult(description.Text.Trim().Length == 0 || amount.Value <= 0
            ? OperationResult.Fail(Ui.Text("Nhập nội dung và số tiền lớn hơn 0.")) : OperationResult.Ok());
        if (dialog.ShowDialog(this) != DialogResult.OK) return false;
        Charge(new(kind.SelectedIndex == 0 ? InvoiceItemKind.Surcharge : InvoiceItemKind.Discount, description.Text.Trim(), amount.Value));
        await GoAsync(index);
        return false;
    }

    internal void Charge(ManualCharge charge)
    {
        if (!charges.TryGetValue(shown!.OccupancyId, out var list)) charges[shown.OccupancyId] = list = [];
        list.Add(charge);
    }

    private async Task<bool> RemoveChargesAsync()
    {
        charges.Remove(shown!.OccupancyId);
        await GoAsync(index);
        return false;
    }

    private async Task<bool> CreateAsync()
    {
        var issue = DateOnly.FromDateTime(date.Value);
        var problems = new List<string>();
        int done = 0;
        // Phòng có khoản thêm lập riêng để giữ đúng khoản đó, các phòng còn lại lập chung một lượt.
        foreach (var row in rows.Where(r => rows.Count == 1 || charges.ContainsKey(r.OccupancyId)))
        {
            var one = await service.IssueAsync(row.OccupancyId, period, charges.GetValueOrDefault(row.OccupancyId), issue, null);
            if (one.Success) done++; else problems.Add($"{row.RoomCode}: {one.ErrorSummary}");
        }
        var rest = rows.Where(r => rows.Count > 1 && !charges.ContainsKey(r.OccupancyId)).Select(r => r.OccupancyId).ToArray();
        if (rest.Length > 0)
        {
            var bulk = await service.IssueBulkAsync(period, rest, issue);
            if (bulk.Success) { done += bulk.Value!.Issued; problems.AddRange(bulk.Value.Skipped); } else problems.Add(bulk.ErrorSummary);
        }
        if (problems.Count > 0 || rows.Count > 1)
            MessageBox.Show(this, (done > 0 ? $"{Ui.Text("Đã tạo")} {done} {Ui.Text("hóa đơn")}.\n" : "") + string.Join("\n", problems.Take(8)), Text,
                MessageBoxButtons.OK, problems.Count > 0 ? MessageBoxIcon.Warning : MessageBoxIcon.Information);
        if (done > 0) DialogResult = DialogResult.OK;
        return done > 0;
    }

    protected override void ArrangeTools(int height)
    {
        if (next == null) return;
        int x = Px(18), top = Px(12);
        int width = TextRenderer.MeasureText(caption.Text, Font).Width + Px(8);
        caption.SetBounds(x, top, width, Px(44));
        date.SetBounds(x += width, top + Px(4), Px(140), Px(36));
        x += Px(152);
        back.SetBounds(x, top, Px(44), Px(44));
        place.SetBounds(x + Px(44), top, Px(66), Px(44));
        next.SetBounds(x + Px(110), top, Px(44), Px(44));
    }
}
