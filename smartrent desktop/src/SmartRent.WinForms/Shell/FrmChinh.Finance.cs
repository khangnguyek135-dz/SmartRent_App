namespace SmartRent.WinForms;

public partial class FrmChinh
{
    private void ShowFinanceActions()
    {
        if (busy) return;
        var actions = FinanceMenu();
        actions.Closed += (_, _) => BeginInvoke(actions.Dispose);
        actions.Show(btnChiTiet, new Point(0, btnChiTiet.Height));
    }

    private ContextMenuStrip FinanceMenu()
    {
        var actions = new ContextMenuStrip();
        void Add(string text, Func<Task> execute, bool enabled = true)
        {
            var item = actions.Items.Add(Ui.Text(text));
            item.Enabled = enabled;
            item.Click += async (_, _) => await RunAsync(execute);
        }
        Add("Chi tiết", () => { Detail(); return Task.CompletedTask; }, Selected != null);
        switch (Selected)
        {
            case InvoiceRow invoice when invoice.Status is not (InvoiceDisplayStatus.Cancelled or InvoiceDisplayStatus.Draft):
                if (Can(Permission.AdjustInvoices))
                    Add("Điều chỉnh hóa đơn", () => AdjustInvoiceAsync(invoice));
                if (Can(Permission.CancelInvoices))
                    Add("Hủy hóa đơn", () => WithReasonAsync("Hủy hóa đơn", invoice.Code,
                        reason => Get<IInvoiceService>().CancelAsync(invoice.Id, reason)), invoice.Paid == 0);
                break;
            case PaymentRow payment when Can(Permission.VoidPayments):
                Add("Hủy phiếu thu", () => WithReasonAsync("Hủy phiếu thu", $"{payment.Code} · {Money.Format(payment.Amount)}",
                    reason => Get<IPaymentService>().VoidAsync(payment.Id, reason)), payment.Status == PaymentStatus.Completed);
                break;
            case DepositBalance deposit when Can(Permission.ManageDeposits):
                Add("Lịch sử tiền cọc", () => DepositHistoryAsync(deposit));
                break;
            case UtilityRow room:
                if (Can(Permission.ManageUtilities))
                {
                    Add("Xác nhận chỉ số phòng", () => ConfirmReadingsAsync(room), !room.PeriodLocked && room.Status == "entered");
                    Add("Thay công tơ", () => ReplaceMeterAsync(room), !room.PeriodLocked && Period == Get<IClock>().CurrentPeriod);
                }
                if (Can(Permission.LockBillingPeriod))
                {
                    if (room.PeriodLocked)
                        Add("Mở lại kỳ của cơ sở", () => WithReasonAsync("Mở lại kỳ của cơ sở", $"{room.PropertyName} · {Ui.Month(Period)}",
                            reason => Get<IUtilityService>().UnlockPeriodAsync(room.PropertyId, Period, reason)));
                    else Add("Chốt kỳ của cơ sở", () => LockPeriodAsync(room));
                }
                break;
        }
        if (grid == dgvTinhTien && Can(Permission.ManageBilling))
            Add("Lập hóa đơn hàng loạt", IssueVisibleAsync, ReadyRows().Length > 0);
        return actions;
    }

    private async Task EditFinanceAsync(EntryDialog dialog)
    {
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        await ScanNotificationsAsync();
        await ReloadAsync();
    }

    private async Task WithReasonAsync(string action, string target, Func<string, Task<OperationResult>> execute)
    {
        using var dialog = new EntryDialog($"{Ui.Text(action)} · {target}", action);
        var reason = dialog.Input("Lý do (ít nhất 5 ký tự)");
        dialog.SaveAsync = () => execute(reason.Text.Trim());
        await EditFinanceAsync(dialog);
    }

    private async Task AdjustInvoiceAsync(InvoiceRow invoice)
    {
        using var dialog = new EntryDialog($"{Ui.Text("Điều chỉnh hóa đơn")} · {invoice.Code} · {Money.Format(invoice.Total)}");
        var kind = dialog.Options("Điều chỉnh", [Ui.Text("Tăng"), Ui.Text("Giảm")]);
        var amount = dialog.Number("Số tiền (₫)");
        var description = dialog.Input("Nội dung");
        var reason = dialog.Input("Lý do (ít nhất 5 ký tự)");
        dialog.SaveAsync = () => Get<IInvoiceService>().AdjustAsync(invoice.Id,
            kind.SelectedIndex == 0 ? amount.Value : -amount.Value, description.Text, reason.Text);
        await EditFinanceAsync(dialog);
    }

    private async Task DepositHistoryAsync(DepositBalance balance)
    {
        var service = Get<IDepositService>();
        var rows = await service.GetLedgerAsync(balance.OccupancyId, null, null);
        if (rows.Count == 0) { MessageBox.Show(this, Ui.Text("Chưa có giao dịch cọc.")); return; }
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
        await EditFinanceAsync(dialog);
    }

    private async Task ApplyFinanceAsync(OperationResult result)
    {
        MessageBox.Show(this, result.Success ? result.Message : result.ErrorSummary, lblTieuDe.Text);
        if (!result.Success) return;
        await ScanNotificationsAsync();
        await ReloadAsync();
    }

    private async Task ConfirmReadingsAsync(UtilityRow room)
    {
        if (!Confirm($"{Ui.Text("Xác nhận chỉ số phòng")} {room.RoomCode} · {room.PropertyName} · {Ui.Month(Period)}?")) return;
        await ApplyFinanceAsync(await Get<IUtilityService>().ConfirmReadingsAsync(Period, [room.RoomId]));
    }

    private async Task LockPeriodAsync(UtilityRow room)
    {
        var utilities = Get<IUtilityService>();
        var info = await utilities.GetSummaryAsync(Period, room.PropertyId);
        var prompt = $"{Ui.Text("Chốt kỳ của cơ sở")} {room.PropertyName} · {Ui.Month(Period)}?\n" +
            $"{Ui.Text("Thiếu chỉ số")}: {info.Missing} / {info.Rooms}\n" +
            Ui.Text("Toàn bộ cơ sở sẽ bị khóa ghi chỉ số và lập hóa đơn cho kỳ này.");
        if (Confirm(prompt)) await ApplyFinanceAsync(await utilities.LockPeriodAsync(room.PropertyId, Period));
    }

    private async Task ReplaceMeterAsync(UtilityRow room)
    {
        var service = Get<IUtilityService>();
        var meters = (await service.GetMetersAsync(room.PropertyId, null))
            .Where(m => m.RoomId == room.RoomId && m.Status == MeterStatus.Active).ToArray();
        if (meters.Length == 0) { MessageBox.Show(this, Ui.Text("Không có công tơ đang dùng.")); return; }
        using var dialog = new EntryDialog($"{Ui.Text("Thay công tơ")} · {room.PropertyName} · {room.RoomCode}");
        var choice = dialog.Options("Công tơ", meters.Select(m => Ui.Text(Labels.Of(m.Kind)) + " · " + m.SerialNumber).ToArray());
        var final = dialog.Number("Chỉ số chốt", meters[0].LastValue, decimals: 2);
        choice.SelectedIndexChanged += (_, _) => final.Value = meters[choice.SelectedIndex].LastValue;
        var serial = dialog.Input("Số công tơ mới");
        var initial = dialog.Number("Chỉ số đầu", decimals: 2);
        var reason = dialog.Input("Lý do thay");
        var today = Get<IClock>().Today;
        var date = dialog.Date("Ngày thay", today);
        date.MinDate = Period.FirstDay.ToDateTime(TimeOnly.MinValue);
        date.MaxDate = today.ToDateTime(TimeOnly.MaxValue);
        dialog.SaveAsync = () => service.ReplaceMeterAsync(new(room.RoomId, meters[choice.SelectedIndex].Kind,
            DateOnly.FromDateTime(date.Value), final.Value, serial.Text, initial.Value, reason.Text));
        await EditFinanceAsync(dialog);
    }

    private BillingRow[] ReadyRows() => dgvTinhTien.Rows.Cast<DataGridViewRow>()
        .Where(r => r.Visible).Select(r => r.Tag).OfType<BillingRow>().Where(b => b.State == "ready").ToArray();

    private async Task IssueVisibleAsync()
    {
        // Ô tìm kiếm vừa đổi nhưng bảng chưa kịp tải lại: lọc xong mới lấy các dòng để lập.
        if (searchDelay.Enabled) await ReloadAsync();
        var rows = ReadyRows();
        var today = Get<IClock>().Today;
        if (rows.Length == 0 || !Confirm(Ui.Text("Chỉ phát hành cho các dòng sẵn sàng đang hiển thị.") +
            $"\n{Ui.Month(Period)} · {rows.Length} {Ui.Text("hóa đơn")} · {Ui.Text("Dự tính (₫)")}: {rows.Sum(r => r.EstimatedTotal):N0}" +
            $"\n{Ui.Text("Ngày phát hành")}: {today:dd/MM/yyyy}?")) return;
        var result = await Get<IBillingService>().IssueBulkAsync(Period, rows.Select(r => r.OccupancyId).ToArray(), today);
        var skipped = result.Value?.Skipped ?? [];
        MessageBox.Show(this, result.ErrorSummary + (skipped.Count == 0 ? "" : "\n" + string.Join("\n", skipped.Take(8))), lblTieuDe.Text);
        await ScanNotificationsAsync();
        await ReloadAsync();
    }
}
