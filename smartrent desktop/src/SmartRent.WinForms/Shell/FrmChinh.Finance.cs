namespace SmartRent.WinForms;

// Hộp thoại dùng chung và các thao tác của trang Lịch sử thu tiền, Tiền cọc.
public partial class FrmChinh
{
    /// <summary>Mở form nhập liệu; trả về true khi người dùng đã lưu.</summary>
    private bool ShowEditor(Form form)
    {
        form.StartPosition = FormStartPosition.CenterParent;
        form.Icon = Icon;
        if (form is not (EntryDialog or FrmGhiChiSo or SheetForm))
        {
            form.AutoScroll = true;
            form.MaximumSize = Screen.FromControl(this).WorkingArea.Size;
            Ui.Apply(form);
        }
        return form.ShowDialog(Front) == DialogResult.OK;
    }

    // Báo lỗi nếu thao tác không thành công. Thành công thì bảng tải lại là đủ, không cần bấm OK thêm lần nữa.
    private bool Report(OperationResult result)
    {
        if (!result.Success) MessageBox.Show(Front, result.ErrorSummary, lblTieuDe.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        return result.Success;
    }

    private Task<bool> WithReasonAsync(string action, string target, Func<string, Task<OperationResult>> execute, string? note = null)
    {
        using var dialog = new EntryDialog($"{Ui.Text(action)} · {target}", action);
        if (note != null) dialog.Note(note);
        var reason = dialog.Input("Lý do (ít nhất 5 ký tự)");
        dialog.SaveAsync = async () => Quiet(await execute(reason.Text.Trim()));
        return Task.FromResult(ShowEditor(dialog));
    }

    private void ShowFinanceActions()
    {
        if (!busy && Selected is { } item) ShowMenu(RowActions(item), btnChiTiet, new Point(0, btnChiTiet.Height));
    }

    private RowAction DetailAction() => new("Chi tiết", () => { Detail(); return Task.FromResult(false); });

    private IReadOnlyList<RowAction?> PaymentActions(PaymentRow payment) =>
    [
        DetailAction(),
        Can(Permission.VoidPayments) ? new("Hủy phiếu thu", () => VoidPaymentAsync(payment), payment.Status == PaymentStatus.Completed) : null
    ];

    private Task<bool> VoidPaymentAsync(PaymentRow payment) => WithReasonAsync("Hủy phiếu thu", $"{payment.Code} · {Money.Format(payment.Amount)}",
        reason => Get<IPaymentService>().VoidAsync(payment.Id, reason));

    private IReadOnlyList<RowAction?> DepositActions(DepositBalance deposit) =>
    [
        DetailAction(),
        Can(Permission.ManageDeposits) ? new("Lịch sử tiền cọc", () => DepositHistoryAsync(deposit)) : null
    ];

    private async Task<bool> DepositHistoryAsync(DepositBalance balance)
    {
        var service = Get<IDepositService>();
        var rows = await service.GetLedgerAsync(balance.OccupancyId, null, null);
        if (rows.Count == 0) { MessageBox.Show(Front, Ui.Text("Chưa có giao dịch cọc.")); return false; }
        using var dialog = new EntryDialog($"{Ui.Text("Lịch sử tiền cọc")} · {balance.RoomCode} · {balance.TenantName}", "Hủy giao dịch");
        var list = dialog.Options("Giao dịch", rows.Select(r =>
            $"{r.Code} · {r.Date:dd/MM/yy} · {Ui.Text(Labels.Of(r.Type))} · {r.Amount:N0} ₫" +
            (r.IsVoided ? " · " + Ui.Text("Đã hủy") : "")).ToArray());
        list.DropDownWidth = LogicalToDeviceUnits(510);
        var reason = dialog.Input("Lý do (ít nhất 5 ký tự)");
        dialog.ConfirmText = () => $"{Ui.Text("Hủy giao dịch")} {rows[list.SelectedIndex].Code} · {Money.Format(rows[list.SelectedIndex].Amount)}?";
        dialog.SaveAsync = () =>
        {
            var txn = rows[list.SelectedIndex];
            if (txn.IsVoided || txn.Type is DepositTxnType.TransferIn or DepositTxnType.TransferOut)
                return Task.FromResult(OperationResult.Fail(Ui.Text("Không thể hủy riêng giao dịch này.")));
            return service.VoidAsync(txn.Id, reason.Text);
        };
        return ShowEditor(dialog);
    }
}
