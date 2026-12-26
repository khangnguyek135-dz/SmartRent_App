namespace SmartRent.WinForms;

// Thao tác trên từng dòng, đổi trạng thái ngay trong bảng và thao tác chung cho nhiều dòng.
public partial class FrmChinh
{
    /// <summary>Một thao tác. Run trả về true khi dữ liệu đã đổi để bảng tải lại.</summary>
    internal sealed record RowAction(string Text, Func<Task<bool>> Run, bool Enabled = true, string? Hint = null, bool Current = false);

    private readonly Dictionary<DataGridView, RowTools> tools = [];
    private readonly Dictionary<DataGridView, FilterBar> filters = [];

    private string FilterKey => filters.TryGetValue(grid, out var bar) ? bar.Key : "all";

    // Cửa sổ đang mở trên cùng, để hộp thoại tiếp theo hiện đúng phía trước nó.
    private Form Front
    {
        get
        {
            Form top = this;
            while (top.OwnedForms.LastOrDefault(f => f.Visible && f.Modal) is { } next) top = next;
            return top;
        }
    }

    private void PrepareRowTools()
    {
        void Add(DataGridView table, RowTools row, params FilterBar.Item[] items)
        {
            if (!menu.ContainsKey(table)) return;
            tools[table] = row;
            row.Pressed += (item, part, at) => PressRow(table, item, part, at);
            row.PickChanged += () => ShowPicks(table);
            if (items.Length == 0) return;
            var bar = new FilterBar(items) { Name = "loc" + table.Name[3..] };
            filters[table] = bar;
            bar.Picked += async () => await RunAsync(ReloadAsync);
            table.Parent!.Controls.Add(bar);
            table.BringToFront(); // Bảng lấp phần còn lại dưới thanh lọc.
        }

        string? Next(object item) => NextStep(item)?.Text;
        Add(dgvPhong, new RowTools(dgvPhong, "Status") { Main = Next, Spare = ["FloorName", "Type", "PropertyName", "Outstanding"], Tone = i => RoomTone((RoomListItem)i), CanChange = _ => Can(Permission.ManageRooms) || Can(Permission.ManageOccupancy) },
            new("all", "Tất cả phòng"), new("free", "Còn trống", StatusTone.Success), new("occupied", "Đang thuê", StatusTone.Primary),
            new("reserved", "Đã đặt cọc", StatusTone.Purple), new("maintenance", "Bảo trì", StatusTone.Warning), new("hidden", "Tạm ẩn"));
        Add(dgvKhachThue, new RowTools(dgvKhachThue) { Main = Next, Spare = ["Verification", "PropertyName", "Code"] });
        Add(dgvHopDong, new RowTools(dgvHopDong, "Status") { Main = Next, Spare = ["PropertyName", "StartDate", "MonthlyRent", "Remaining"], Tone = i => ContractTone((ContractListItem)i), CanChange = _ => Can(Permission.ManageContracts) },
            ContractFilters.Select(f => new FilterBar.Item(f.Filter, f.Label, f.Tone)).ToArray());
        Add(dgvDienNuoc, new RowTools(dgvDienNuoc, "Status", i => ((UtilityRow)i).RoomId) { Main = Next, Spare = ["PeriodLocked", "PropertyName"], Tone = i => UtilityTone(((UtilityRow)i).Status) },
            new("all", "Tất cả"), new("missing", "Thiếu chỉ số", StatusTone.Danger), new("entered", "Chờ xác nhận", StatusTone.Warning),
            new("confirmed", "Đã xác nhận", StatusTone.Primary), new("invoiced", "Đã lập hóa đơn", StatusTone.Success));
        Add(dgvTinhTien, new RowTools(dgvTinhTien, "State", i => ((BillingRow)i).OccupancyId) { Main = Next, Spare = ["PropertyName", "InvoiceCode"], Tone = i => BillingTone(((BillingRow)i).State) },
            new("all", "Tất cả"), new("missing-readings", "Thiếu chỉ số", StatusTone.Danger), new("ready", "Chờ lập hóa đơn", StatusTone.Primary),
            new("issued", "Chưa thanh toán", StatusTone.Warning), new("paid", "Đã thanh toán", StatusTone.Success));
        Add(dgvHoaDon, new RowTools(dgvHoaDon, "Status") { Main = Next, Spare = ["PropertyName", "Paid", "Period", "DueDate"], Tone = i => InvoiceTone((InvoiceRow)i), CanChange = i => InvoiceStates((InvoiceRow)i).Any(a => a.Enabled) },
            new("all", "Tất cả hóa đơn"), new("unpaid", "Chưa thanh toán", StatusTone.Warning), new("Overdue", "Quá hạn", StatusTone.Danger),
            new("Paid", "Đã thanh toán", StatusTone.Success), new("Cancelled", "Đã hủy"));
        Add(dgvNhanVien, new RowTools(dgvNhanVien, "Role") { Main = Next, Spare = ["Title", "Phone"], Tone = i => RoleTone(((UserRow)i).Role), CanChange = i => !((UserRow)i).IsCurrentUser });
    }

    // ----- Thao tác theo dòng -----
    /// <summary>Việc nên làm tiếp theo của một dòng, hiện thành nút ngay trên dòng.</summary>
    private RowAction? NextStep(object item) => item switch
    {
        RoomListItem room => RoomStep(room),
        TenantListItem tenant => new("Chi tiết", () => ShowTenantAsync(tenant.Id)),
        ContractListItem contract => ContractStep(contract),
        UtilityRow utility => UtilityStep(utility),
        BillingRow billing => BillingStep(billing),
        InvoiceRow invoice => InvoiceStep(invoice),
        UserRow user => StaffStep(user),
        _ => null
    };

    /// <summary>Mọi thao tác của một dòng; null là vạch ngăn.</summary>
    private IReadOnlyList<RowAction?> RowActions(object item) => item switch
    {
        RoomListItem room => RoomActions(room),
        TenantListItem tenant => TenantActions(tenant),
        ContractListItem contract => ContractActions(contract),
        UtilityRow utility => UtilityActions(utility),
        BillingRow billing => BillingActions(billing),
        InvoiceRow invoice => InvoiceActions(invoice),
        PaymentRow payment => PaymentActions(payment),
        DepositBalance deposit => DepositActions(deposit),
        UserRow user => StaffActions(user),
        _ => []
    };

    /// <summary>Các trạng thái có thể chuyển sang, mở từ mũi tên ở ô trạng thái.</summary>
    private IReadOnlyList<RowAction?> StatusActions(object item) => item switch
    {
        RoomListItem room => RoomStates(room),
        ContractListItem contract => ContractStates(contract),
        InvoiceRow invoice => [.. InvoiceStates(invoice)],
        UserRow user => StaffRoles(user),
        _ => []
    };

    private async void PressRow(DataGridView table, object item, RowPart part, Point at)
    {
        if (busy || table != grid) return;
        if (part == RowPart.Main && NextStep(item) is { } step) { await RunAsync(() => DoAsync(step)); return; }
        ShowMenu(part == RowPart.Status ? StatusActions(item) : RowActions(item), table, at);
    }

    private void ShowMenu(IReadOnlyList<RowAction?> actions, Control owner, Point at)
    {
        if (actions.Count == 0) return;
        var list = MenuOf(actions);
        list.Closed += (_, _) => { if (IsHandleCreated) BeginInvoke(list.Dispose); };
        list.Show(owner, at);
    }

    private ContextMenuStrip MenuOf(IReadOnlyList<RowAction?> actions)
    {
        var list = Ui.Menu();
        foreach (var action in actions)
        {
            if (action == null)
            {
                if (list.Items.Count > 0 && list.Items[^1] is not ToolStripSeparator) list.Items.Add(new ToolStripSeparator());
                continue;
            }
            var entry = new ToolStripMenuItem((action.Current ? "●  " : "") + Ui.Text(action.Text))
            {
                Enabled = action.Enabled && !action.Current, ToolTipText = action.Hint == null ? "" : Ui.Text(action.Hint), ForeColor = Ui.Ink, Padding = new Padding(4, 5, 4, 5)
            };
            entry.Click += async (_, _) => await RunAsync(() => DoAsync(action));
            list.Items.Add(entry);
        }
        if (list.Items.Count > 0 && list.Items[^1] is ToolStripSeparator last) list.Items.Remove(last);
        return list;
    }

    private async Task DoAsync(RowAction action)
    {
        if (!await action.Run()) return;
        await ScanNotificationsAsync();
        await ReloadAsync();
    }

    // ----- Đánh dấu nhiều dòng -----
    private IReadOnlyList<T> Picks<T>() => tools.TryGetValue(grid, out var row) ? row.Picked.OfType<T>().ToList() : [];

    // Có dòng được đánh dấu thì thanh lọc đổi thành các thao tác cho đúng những dòng đó.
    private void ShowPicks(DataGridView table)
    {
        if (!filters.TryGetValue(table, out var bar)) return;
        int count = tools[table].Picked.Count;
        if (count == 0) { bar.ShowFilters(); return; }
        FilterBar.Command Command(string text, int fit, Func<Task<bool>> run, bool primary = false) =>
            new($"{Ui.Text(text)} ({fit})", async () => await RunAsync(() => DoAsync(new(text, run))), primary && fit > 0, fit > 0);
        var clear = new FilterBar.Command("Bỏ chọn", () => tools[table].SetPicked([]));
        var picked = Ui.English ? $"{count} selected" : $"Đã chọn {count} phòng";
        if (table == dgvDienNuoc)
        {
            var rows = tools[table].Picked.Cast<UtilityRow>().ToList();
            bar.ShowCommands(picked,
                Command("Ghi chỉ số", rows.Count(CanWrite), () => WriteReadingsAsync(rows.Where(CanWrite).ToList()), rows.Any(r => r.Status == "missing")),
                Command("Xác nhận chỉ số", rows.Count(CanConfirm), () => ConfirmReadingsAsync(rows.Where(CanConfirm).ToList()), rows.All(r => r.Status != "missing") && rows.Any(CanConfirm)),
                Command("Lập hóa đơn", rows.Count(CanBill), () => BillReadingsAsync(rows.Where(CanBill).ToList()), rows.All(CanBill)), clear);
        }
        else if (table == dgvTinhTien)
        {
            var rows = tools[table].Picked.Cast<BillingRow>().ToList();
            var ready = rows.Where(r => r.State == "ready").ToList();
            var missing = rows.Where(r => r.State == "missing-readings").ToList();
            bar.ShowCommands(picked + (ready.Count == 0 ? "" : $"  •  {Money.Format(ready.Sum(r => r.EstimatedTotal))}"),
                Command("Xem và lập hóa đơn", ready.Count, () => IssueInvoicesAsync(ready), true),
                Command("Ghi chỉ số còn thiếu", missing.Count, () => WriteReadingsAsync(missing)), clear);
        }
    }
}
