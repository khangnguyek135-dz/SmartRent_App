namespace SmartRent.WinForms;

// Trang Điện nước: ghi, xác nhận, chốt kỳ và chuyển thẳng sang lập hóa đơn.
public partial class FrmChinh
{
    private static StatusTone UtilityTone(string status) => status switch
    {
        "missing" => StatusTone.Danger, "entered" => StatusTone.Warning, "confirmed" => StatusTone.Primary, _ => StatusTone.Success
    };

    // Tháng chưa tới thì chưa có số để ghi.
    private bool FuturePeriod => Period > BillingMonth.FromDate(Get<IClock>().Today);

    private bool CanWrite(UtilityRow row) => Can(Permission.ManageUtilities) && !FuturePeriod && !row.PeriodLocked && row.Status != "invoiced" &&
        (row.Electricity is { Locked: false } || row.Water is { Locked: false });

    // Còn công tơ chưa ghi thì phải ghi tiếp, chưa xác nhận được.
    private static bool Incomplete(UtilityRow row) => row.Electricity is { ReadingId: null } || row.Water is { ReadingId: null };

    private bool CanConfirm(UtilityRow row) => CanWrite(row) && !Incomplete(row) &&
        (row.Electricity?.Status == ReadingStatus.Draft || row.Water?.Status == ReadingStatus.Draft);

    private bool CanBill(UtilityRow row) => Can(Permission.ManageBilling) && row is { Status: "confirmed", PeriodLocked: false, OccupancyId: not null };

    private RowAction? UtilityStep(UtilityRow row) =>
        CanConfirm(row) ? new("Xác nhận", () => ConfirmReadingsAsync([row])) :
        CanBill(row) ? new("Lập hóa đơn", () => BillReadingsAsync([row])) :
        CanWrite(row) ? new("Ghi chỉ số", () => WriteReadingsAsync([row])) :
        row.Status == "invoiced" && Can(Permission.ViewInvoices) ? new("Xem hóa đơn", () => ShowPeriodInvoiceAsync(row.OccupancyId)) : null;

    private IReadOnlyList<RowAction?> UtilityActions(UtilityRow row)
    {
        string? blocked = FuturePeriod ? "Tháng này chưa tới" : row.PeriodLocked ? "Kỳ đã chốt" : row.Status == "invoiced" ? "Đã lập hóa đơn. Hủy hóa đơn trước khi sửa chỉ số." : null;
        return
        [
            Can(Permission.ManageUtilities) ? new(row.Status == "missing" ? "Ghi chỉ số" : "Sửa chỉ số", () => WriteReadingsAsync([row]), CanWrite(row), blocked) : null,
            Can(Permission.ManageUtilities) ? new("Xác nhận chỉ số", () => ConfirmReadingsAsync([row]), CanConfirm(row), blocked ?? (Incomplete(row) ? "Cần ghi đủ điện và nước" : null)) : null,
            null,
            Can(Permission.ManageBilling) && row.Status != "invoiced" ? new("Xem và lập hóa đơn", () => BillReadingsAsync([row]), CanBill(row), row.PeriodLocked ? "Kỳ đã chốt" : "Cần xác nhận chỉ số trước") : null,
            Can(Permission.ViewInvoices) && row.Status == "invoiced" ? new("Xem hóa đơn của kỳ", () => ShowPeriodInvoiceAsync(row.OccupancyId)) : null,
            Can(Permission.ViewRooms) ? new("Xem phòng", () => ShowRoomAsync(row.RoomId)) : null
        ];
    }

    private async Task<bool> WriteReadingsAsync(IReadOnlyList<UtilityRow> rows)
    {
        if (rows.Count == 0) { MessageBox.Show(Front, Ui.Text(FuturePeriod ? "Tháng này chưa tới, chưa ghi chỉ số được." : "Không còn phòng nào cần ghi chỉ số."), lblTieuDe.Text); return false; }
        using Form form = rows.Count == 1 ? new FrmDienNuoc(Get<IUtilityService>(), rows[0], Period)
            : new FrmGhiChiSo(Get<IUtilityService>(), rows, Period, Get<ISettingsService>().GetCopy().Billing);
        bool saved = ShowEditor(form);
        return saved || form is FrmGhiChiSo { Changed: true };
    }

    // Từ trang Tính tiền: tìm lại dòng chỉ số của những phòng còn thiếu.
    private async Task<bool> WriteReadingsAsync(IReadOnlyList<BillingRow> rows)
    {
        var rooms = rows.Select(r => r.RoomId).ToHashSet();
        return await WriteReadingsAsync((await Get<IUtilityService>().GetPeriodAsync(Period, null, null)).Where(r => rooms.Contains(r.RoomId) && CanWrite(r)).ToList());
    }

    // Nút trên thanh công cụ: các dòng đang đánh dấu, nếu không có thì mọi phòng đang hiện còn thiếu chỉ số.
    private async Task<bool> WriteMissingReadingsAsync()
    {
        var picked = Picks<UtilityRow>().Where(CanWrite).ToList();
        return await WriteReadingsAsync(picked.Count > 0 ? picked : dgvDienNuoc.Rows.Cast<DataGridViewRow>().Select(r => r.Tag).OfType<UtilityRow>().Where(r => CanWrite(r) && Incomplete(r)).ToList());
    }

    private async Task<bool> ConfirmReadingsAsync(IReadOnlyList<UtilityRow> rows)
    {
        // Số tăng bất thường thì hỏi lại, còn lại xác nhận ngay cho nhanh.
        var odd = rows.Where(r => r.Electricity?.IsAnomaly == true || r.Water?.IsAnomaly == true).ToList();
        if (odd.Count > 0 && !Confirm($"{Ui.Text("Chỉ số cao hơn thường lệ")}:\n" + string.Join("\n", odd.Take(8).Select(r =>
            $"{r.RoomCode}: {Ui.Text("Điện")} {r.Electricity?.Consumption:N0} kWh, {Ui.Text("Nước")} {r.Water?.Consumption:N0} m³")) + $"\n\n{Ui.Text("Vẫn xác nhận?")}")) return false;
        if (rows.Count > 1 && odd.Count == 0 && !Confirm($"{Ui.Text("Xác nhận chỉ số")}: {rows.Count} {Ui.Text("phòng")}, {Ui.Month(Period)}?")) return false;
        return Report(await Get<IUtilityService>().ConfirmReadingsAsync(Period, rows.Select(r => r.RoomId).ToArray()));
    }

    private async Task<bool> BillReadingsAsync(IReadOnlyList<UtilityRow> rows)
    {
        var stays = rows.Select(r => r.OccupancyId).OfType<int>().ToHashSet();
        return await IssueInvoicesAsync((await Get<IBillingService>().GetPeriodAsync(Period, null, null)).Where(r => stays.Contains(r.OccupancyId)).ToList());
    }

    private async Task<bool> ShowPeriodInvoiceAsync(int? occupancyId)
    {
        var row = (await Get<IBillingService>().GetPeriodAsync(Period, null, null)).FirstOrDefault(r => r.OccupancyId == occupancyId);
        return row?.InvoiceId is { } id && await ShowInvoiceAsync(id);
    }

    // ----- Chốt kỳ -----
    private IReadOnlyList<PeriodLockInfo> locks = [];

    // Tình trạng chốt kỳ nằm sát mép phải thanh lọc, bấm vào để chốt hoặc mở lại từng cơ sở.
    private async Task ShowLocksAsync()
    {
        locks = (await Get<IUtilityService>().GetSummaryAsync(Period, PropertyId)).Locks;
        int locked = locks.Count(l => l.Locked);
        var text = locked == 0 ? "Kỳ đang mở" : locked == locks.Count ? "Kỳ đã chốt" : $"{Ui.Text("Đã chốt")} {locked}/{locks.Count} {Ui.Text("cơ sở")}";
        var bar = filters[dgvDienNuoc];
        bar.SetSide(new(Ui.Text(text) + "  ▾", () => ShowMenu(LockActions(), bar, bar.SideCorner)));
    }

    private IReadOnlyList<RowAction?> LockActions()
    {
        bool allowed = Can(Permission.LockBillingPeriod);
        return locks.Select(l => (RowAction?)new RowAction($"{Ui.Text(l.Locked ? "Mở lại kỳ" : "Chốt kỳ")}: {l.PropertyName}",
            () => l.Locked ? UnlockPeriodAsync(l) : LockPeriodAsync(l), allowed, allowed ? null : "Tài khoản này không có quyền chốt kỳ")).ToList();
    }

    private Task<bool> UnlockPeriodAsync(PeriodLockInfo info) => WithReasonAsync("Mở lại kỳ của cơ sở", $"{info.PropertyName} · {Ui.Month(Period)}",
        reason => Get<IUtilityService>().UnlockPeriodAsync(info.PropertyId, Period, reason));

    private async Task<bool> LockPeriodAsync(PeriodLockInfo info)
    {
        var utilities = Get<IUtilityService>();
        var summary = await utilities.GetSummaryAsync(Period, info.PropertyId);
        var prompt = $"{Ui.Text("Chốt kỳ của cơ sở")} {info.PropertyName} · {Ui.Month(Period)}?\n" +
            $"{Ui.Text("Thiếu chỉ số")}: {summary.Missing} / {summary.Rooms}\n" + Ui.Text("Toàn bộ cơ sở sẽ bị khóa ghi chỉ số và lập hóa đơn cho kỳ này.");
        return Confirm(prompt) && Report(await utilities.LockPeriodAsync(info.PropertyId, Period));
    }
}
