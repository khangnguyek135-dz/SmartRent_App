namespace SmartRent.WinForms;

// Trang Tính tiền phòng và Hóa đơn: xem đầy đủ rồi mới tạo, đổi trạng thái ngay trên từng dòng.
public partial class FrmChinh
{
    // ----- Tính tiền phòng -----
    private static StatusTone BillingTone(string state) => state switch
    {
        "missing-readings" => StatusTone.Danger, "ready" => StatusTone.Primary, "issued" => StatusTone.Warning, _ => StatusTone.Success
    };

    private static string BillingLabel(string state) => Ui.Text(state switch
    {
        "missing-readings" => "Thiếu chỉ số", "ready" => "Chờ lập hóa đơn", "issued" => "Chưa thanh toán", "paid" => "Đã thanh toán", _ => state
    });

    private RowAction? BillingStep(BillingRow row) => row.State switch
    {
        "ready" => new("Xem và lập", () => IssueInvoicesAsync([row])),
        "missing-readings" when Can(Permission.ManageUtilities) => new("Ghi chỉ số", () => WriteReadingsAsync([row])),
        "issued" when row.InvoiceOutstanding > 0 && Can(Permission.RecordPayments) => new("Thu tiền", () => PayAsync(row.InvoiceId!.Value)),
        _ when row.InvoiceId is { } id => new("Xem hóa đơn", () => ShowInvoiceAsync(id)),
        _ => new("Xem trước", () => IssueInvoicesAsync([row]))
    };

    private IReadOnlyList<RowAction?> BillingActions(BillingRow row) =>
    [
        row.InvoiceId is { } id ? new("Xem hóa đơn", () => ShowInvoiceAsync(id)) : new(row.State == "ready" ? "Xem và lập hóa đơn" : "Xem trước hóa đơn", () => IssueInvoicesAsync([row])),
        row.State == "missing-readings" && Can(Permission.ManageUtilities) ? new("Ghi chỉ số", () => WriteReadingsAsync([row])) : null,
        row is { InvoiceId: { } owed, InvoiceOutstanding: > 0 } && Can(Permission.RecordPayments) ? new("Thu tiền", () => PayAsync(owed)) : null,
        null,
        Can(Permission.ViewRooms) ? new("Xem phòng", () => ShowRoomAsync(row.RoomId)) : null,
        Can(Permission.ViewTenants) ? new("Xem khách thuê", () => ShowTenantAsync(row.TenantId)) : null
    ];

    private async Task<bool> IssueInvoicesAsync(IReadOnlyList<BillingRow> rows)
    {
        if (rows.Count == 0) { MessageBox.Show(Front, Ui.Text("Không có phòng nào đủ điều kiện lập hóa đơn."), lblTieuDe.Text); return false; }
        using var form = await InvoiceEditorAsync(rows);
        form.ShowDialog(Front);
        return form.Changed;
    }

    private async Task<FrmLapHoaDon> InvoiceEditorAsync(IReadOnlyList<BillingRow> rows)
    {
        var form = new FrmLapHoaDon(Get<IBillingService>(), Get<IInvoiceService>().GetPrintHeader(), rows, Period, Get<IClock>().Today,
            Get<ISettingsService>().GetCopy().Billing.DueDays) { Icon = Icon };
        await form.LoadAsync();
        return form;
    }

    private BillingRow[] ReadyRows() => dgvTinhTien.Rows.Cast<DataGridViewRow>().Where(r => r.Visible).Select(r => r.Tag).OfType<BillingRow>().Where(b => b.State == "ready").ToArray();

    // Nút trên thanh công cụ: các dòng đang đánh dấu, nếu không có thì mọi dòng sẵn sàng đang hiện.
    private async Task<bool> IssueReadyAsync()
    {
        // Ô tìm kiếm vừa đổi nhưng bảng chưa kịp tải lại: lọc xong mới lấy các dòng để lập.
        if (searchDelay.Enabled) await ReloadAsync();
        var picked = Picks<BillingRow>().Where(r => r.State == "ready").ToArray();
        return await IssueInvoicesAsync(picked.Length > 0 ? picked : ReadyRows());
    }

    // ----- Hóa đơn -----
    private async Task LoadInvoicesAsync(int? propertyId)
    {
        var service = Get<IInvoiceService>();
        var counts = await service.GetCountsAsync(propertyId, null);
        filters[dgvHoaDon].SetCounts(counts.All, counts.Unpaid, counts.Overdue, counts.Paid, counts.Cancelled);
        Bind(dgvHoaDon, await PageAsync(i => service.GetListAsync(new(PropertyId: propertyId, Search: txtTimKiem.Text, Filter: FilterKey,
                PageIndex: i, PageSize: 50, SortBy: orderBy, Descending: descending))),
            ["Code", "Period", "RoomCode", "TenantName", "Status", "Total", "Paid", "Outstanding", "DueDate", "PropertyName"],
            x => [x.Code, Ui.Month(x.Period), x.RoomCode, x.TenantName, InvoiceSheet.State(x.Status), x.Total, x.Paid, x.Outstanding, x.DueDate, x.PropertyName]);
        // Quá hạn không phải một trạng thái riêng, chỉ tô đỏ hạn thanh toán.
        foreach (DataGridViewRow row in dgvHoaDon.Rows)
            if (row.Tag is InvoiceRow { Status: InvoiceDisplayStatus.Overdue }) row.Cells[colHoaDonDueDate.Index].Style.ForeColor = Ui.Bad;
    }

    private static StatusTone InvoiceTone(InvoiceRow row) => InvoiceSheet.Tone(row);

    private RowAction? InvoiceStep(InvoiceRow row) => row.Outstanding > 0 && row.Status != InvoiceDisplayStatus.Cancelled && Can(Permission.RecordPayments)
        ? new("Thu tiền", () => PayAsync(row.Id)) : new("Chi tiết", () => ShowInvoiceAsync(row.Id));

    private IReadOnlyList<RowAction?> InvoiceActions(InvoiceRow row) =>
    [
        new("Xem chi tiết hóa đơn", () => ShowInvoiceAsync(row.Id)),
        null,
        .. InvoiceStates(row).Where(a => !a.Current).Select(a => a with { Text = Ui.Text("Chuyển sang") + ": " + Ui.Text(a.Text).ToLower() }),
        null,
        Can(Permission.AdjustInvoices) && row.Status is not (InvoiceDisplayStatus.Cancelled or InvoiceDisplayStatus.Draft) ? new("Điều chỉnh số tiền", () => AdjustInvoiceAsync(row)) : null,
        Can(Permission.ViewTenants) ? new("Xem khách thuê", () => ShowTenantAsync(row.TenantId)) : null
    ];

    /// <summary>Ba trạng thái của hóa đơn; mỗi lần chuyển đều đi qua đúng nghiệp vụ thu tiền, hủy phiếu thu hoặc hủy hóa đơn.</summary>
    private List<RowAction> InvoiceStates(InvoiceRow row)
    {
        bool paid = row.Status == InvoiceDisplayStatus.Paid, cancelled = row.Status == InvoiceDisplayStatus.Cancelled;
        if (row.Status == InvoiceDisplayStatus.Draft) return [];
        const string denied = "Tài khoản này không có quyền thực hiện";
        bool pay = Can(Permission.RecordPayments), refund = Can(Permission.VoidPayments), cancel = Can(Permission.CancelInvoices);
        return
        [
            new("Chưa thanh toán", () => cancelled ? RestoreInvoiceAsync(row) : UnpayInvoiceAsync(row), paid ? refund : cancelled && cancel, (paid ? refund : cancel) ? null : denied, !paid && !cancelled),
            new("Đã thanh toán", async () => (!cancelled || await RestoreInvoiceAsync(row)) && await PayAsync(row.Id) || cancelled, !paid && pay && (!cancelled || cancel), pay ? null : denied, paid),
            new("Đã hủy", () => CancelInvoiceAsync(row), !cancelled && cancel && (row.Paid == 0 || refund), cancel ? null : denied, cancelled)
        ];
    }

    private async Task<bool> PayAsync(int invoiceId)
    {
        var detail = await Get<IInvoiceService>().GetDetailAsync(invoiceId) ?? throw new InvalidOperationException("Không tìm thấy hóa đơn.");
        if (detail.Row.Outstanding <= 0) return false;
        using var form = new FrmThanhToan(Get<IPaymentService>(), detail.Row);
        return ShowEditor(form);
    }

    private async Task<bool> UnpayInvoiceAsync(InvoiceRow row)
    {
        // Một phiếu thu có thể trả cho nhiều hóa đơn, nên phải nói rõ hóa đơn nào bị ảnh hưởng.
        var receipts = (await Get<IInvoiceService>().GetDetailAsync(row.Id))?.Payments.Where(p => p.Status == PaymentStatus.Completed).ToList() ?? [];
        var others = receipts.SelectMany(p => p.InvoiceCodes.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)).Where(c => c != row.Code).Distinct().ToList();
        var note = Ui.English ? $"Receipts {string.Join(", ", receipts.Select(p => p.Code))} will be voided." : $"Các phiếu thu {string.Join(", ", receipts.Select(p => p.Code))} sẽ bị hủy.";
        if (others.Count > 0) note += Ui.English ? $" These invoices share a receipt and become unpaid too: {string.Join(", ", others)}." : $" Hóa đơn {string.Join(", ", others)} trả chung phiếu nên cũng trở về chưa thanh toán.";
        return await WithReasonAsync("Chuyển về chưa thanh toán", row.Code, reason => Get<IInvoiceService>().MarkUnpaidAsync(row.Id, reason), note);
    }

    private Task<bool> CancelInvoiceAsync(InvoiceRow row) => WithReasonAsync("Hủy hóa đơn", $"{row.Code} · {Money.Format(row.Total)}",
        reason => Get<IInvoiceService>().CancelAsync(row.Id, reason, row.Paid > 0), row.Paid == 0 ? null :
            Ui.English ? $"{Money.Format(row.Paid)} has been received. Its receipts will be voided as well." : $"Hóa đơn đã thu {Money.Format(row.Paid)}. Các phiếu thu của hóa đơn cũng bị hủy theo.");

    private Task<bool> RestoreInvoiceAsync(InvoiceRow row) => WithReasonAsync("Dùng lại hóa đơn", $"{row.Code} · {Money.Format(row.Total)}",
        reason => Get<IInvoiceService>().RestoreAsync(row.Id, reason), "Hóa đơn trở về chưa thanh toán. Không dùng lại được nếu kỳ đó đã có hóa đơn khác.");

    private Task<bool> AdjustInvoiceAsync(InvoiceRow invoice)
    {
        using var dialog = new EntryDialog($"{Ui.Text("Điều chỉnh hóa đơn")} · {invoice.Code} · {Money.Format(invoice.Total)}");
        var kind = dialog.Options("Điều chỉnh", [Ui.Text("Tăng"), Ui.Text("Giảm")]);
        var amount = dialog.Number("Số tiền (₫)");
        var description = dialog.Input("Nội dung");
        var reason = dialog.Input("Lý do (ít nhất 5 ký tự)");
        dialog.SaveAsync = () => Get<IInvoiceService>().AdjustAsync(invoice.Id,
            kind.SelectedIndex == 0 ? amount.Value : -amount.Value, description.Text, reason.Text);
        return Task.FromResult(ShowEditor(dialog));
    }

    private async Task<bool> ShowInvoiceAsync(int id)
    {
        using var form = await InvoiceFormAsync(id);
        form.ShowDialog(Front);
        return form.Changed;
    }

    private async Task<SheetForm> InvoiceFormAsync(int id)
    {
        SheetForm form = null!;
        form = new SheetForm(Ui.Text("Chi tiết hóa đơn")) { Name = "FrmHoaDon", Icon = Icon, Refill = FillAsync };
        if (!await FillAsync()) throw new InvalidOperationException("Không tìm thấy hóa đơn hoặc thiếu quyền truy cập.");
        return form;

        async Task<bool> FillAsync()
        {
            var service = Get<IInvoiceService>();
            if (await service.GetDetailAsync(id) is not { } d) return false;
            form.Text = $"{Ui.Text("Hóa đơn")} {d.Row.Code}  •  {d.Row.RoomCode}  •  {d.Row.TenantName}";
            InvoiceSheet.Detail(form.Sheet, service.GetPrintHeader(), d);
            form.ClearActions();
            foreach (var state in InvoiceStates(d.Row).Where(s => s.Enabled && !s.Current))
                form.Action(state.Text switch { "Đã thanh toán" => "Thu tiền", "Đã hủy" => "Hủy hóa đơn", _ => d.Row.Status == InvoiceDisplayStatus.Cancelled ? "Dùng lại hóa đơn" : "Chuyển về chưa thanh toán" },
                    state.Run, state.Text == "Đã thanh toán" ? AntdUI.TTypeMini.Primary : AntdUI.TTypeMini.Default);
            if (Can(Permission.AdjustInvoices) && d.CanAdjust) form.Action("Điều chỉnh", () => AdjustInvoiceAsync(d.Row));
            return true;
        }
    }
}
