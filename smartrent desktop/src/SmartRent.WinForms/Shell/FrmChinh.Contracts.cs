namespace SmartRent.WinForms;

// Trang Hợp đồng: lọc theo trạng thái, ký, gia hạn, kết thúc, mở lại, xem và tải bản in PDF.
public partial class FrmChinh
{
    private static readonly (string Filter, string Label, Func<ContractCounts, int> Count, StatusTone Tone)[] ContractFilters =
    [
        ("all", "Tất cả hợp đồng", c => c.All, StatusTone.Neutral),
        ("missing", "Khách chưa có hợp đồng", c => c.Missing, StatusTone.Danger),
        ("Draft", "Bản nháp", c => c.Draft, StatusTone.Primary),
        ("Active", "Đang hiệu lực", c => c.Active, StatusTone.Success),
        ("ExpiringSoon", "Sắp hết hạn", c => c.ExpiringSoon, StatusTone.Warning),
        ("Expired", "Đã hết hạn", c => c.Expired, StatusTone.Danger),
        ("Terminated", "Đã kết thúc", c => c.Terminated, StatusTone.Neutral)
    ];

    private string ContractFilter { get => filters[dgvHopDong].Key; set => filters[dgvHopDong].Key = value; }

    private static StatusTone ContractTone(ContractListItem item) => item.Status switch
    {
        null => StatusTone.Danger, ContractDisplayStatus.Draft => StatusTone.Primary, { } status => StatusMapper.Map(status).Tone
    };

    private async Task LoadContractsAsync(int? propertyId)
    {
        var service = Get<IContractService>();
        var counts = await service.GetCountsAsync(propertyId);
        filters[dgvHopDong].SetCounts(ContractFilters.Select(f => f.Count(counts)).ToArray());
        Bind(dgvHopDong, await PageAsync(i => service.GetListAsync(
            new(PropertyId: propertyId, Search: txtTimKiem.Text, Filter: ContractFilter, PageIndex: i, PageSize: 50, SortBy: orderBy, Descending: descending))),
            ["Code", "TenantName", "RoomCode", "StartDate", "EndDate", "Status", "MonthlyRent", "PropertyName", "Remaining"],
            x => [x.Code ?? "—", x.TenantName, x.RoomCode, x.StartDate, x.EndDate, x.Status is { } s ? s : Ui.Text("Chưa có hợp đồng"),
                x.MonthlyRent, x.PropertyName, x.RemainingText ?? x.StayNote]);
        foreach (DataGridViewRow row in dgvHopDong.Rows)
            if (row.Tag is ContractListItem { Status: ContractDisplayStatus.Expired or ContractDisplayStatus.ExpiringSoon } item)
                row.Cells[colHopDongRemaining.Index].Style.ForeColor = Ui.Tone(ContractTone(item));
    }

    // ----- Thao tác theo dòng -----
    private RowAction? ContractStep(ContractListItem item)
    {
        bool manage = Can(Permission.ManageContracts);
        if (item.ContractId is not { } id) return manage ? new("Lập hợp đồng", () => DraftContractAsync(item.TenantId, item.RoomId)) : null;
        return item.Status switch
        {
            ContractDisplayStatus.Draft when manage => new("Ký hợp đồng", () => ContractActAsync(id, ContractAction.Sign)),
            ContractDisplayStatus.ExpiringSoon or ContractDisplayStatus.Expired when manage => new("Gia hạn", () => ContractActAsync(id, ContractAction.Renew)),
            _ => new("Xem PDF", () => ShowContractPdfAsync(item))
        };
    }

    private IReadOnlyList<RowAction?> ContractActions(ContractListItem item)
    {
        bool manage = Can(Permission.ManageContracts);
        RowAction? tenant = Can(Permission.ViewTenants) ? new("Xem khách thuê", () => ShowTenantAsync(item.TenantId)) : null;
        if (item.ContractId is not { } id)
            return [manage ? new("Lập hợp đồng", () => DraftContractAsync(item.TenantId, item.RoomId)) : null, null, tenant];
        bool draft = item.Status == ContractDisplayStatus.Draft, ended = item.Status == ContractDisplayStatus.Terminated, signed = !draft && !ended;
        return
        [
            new("Xem chi tiết hợp đồng", () => ShowContractAsync(id)),
            new("Xem hợp đồng PDF", () => ShowContractPdfAsync(item)),
            new("Tải file PDF", () => DownloadContractAsync(id)),
            null,
            manage && draft ? new("Ký hợp đồng", () => ContractActAsync(id, ContractAction.Sign)) : null,
            manage && draft ? new("Sửa bản nháp", () => EditDraftAsync(id)) : null,
            manage && signed ? new("Gia hạn", () => ContractActAsync(id, ContractAction.Renew)) : null,
            manage && signed ? new("Điều chỉnh giá thuê", () => ContractActAsync(id, ContractAction.AdjustPrice), item.Status != ContractDisplayStatus.Expired, "Gia hạn hợp đồng trước") : null,
            manage && signed ? new("Lập phụ lục", () => ContractActAsync(id, ContractAction.Amend), item.Status != ContractDisplayStatus.Expired, "Gia hạn hợp đồng trước") : null,
            null,
            manage && signed ? new("Kết thúc hợp đồng", () => ContractActAsync(id, ContractAction.Terminate)) : null,
            manage && signed ? new("Đưa về bản nháp", () => RevertContractAsync(id, item.Code!)) : null,
            manage && ended ? new("Mở lại hợp đồng", () => ReopenContractAsync(id, item.Code!)) : null,
            manage && draft ? new("Hủy bản nháp", () => ContractActAsync(id, ContractAction.CancelDraft)) : null,
            null,
            tenant
        ];
    }

    /// <summary>Đổi trạng thái ngay trên dòng. "Sắp hết hạn", "Đã hết hạn" do ngày kết thúc quyết định nên chỉ đổi được bằng gia hạn.</summary>
    private IReadOnlyList<RowAction?> ContractStates(ContractListItem item)
    {
        if (item.ContractId is not { } id) return [new("Lập hợp đồng", () => DraftContractAsync(item.TenantId, item.RoomId))];
        bool draft = item.Status == ContractDisplayStatus.Draft, ended = item.Status == ContractDisplayStatus.Terminated;
        bool late = item.Status is ContractDisplayStatus.Expired or ContractDisplayStatus.ExpiringSoon;
        return
        [
            new("Bản nháp", () => RevertContractAsync(id, item.Code!), !draft && !ended, ended ? "Mở lại hợp đồng trước" : null, draft),
            new(late ? "Đang hiệu lực (gia hạn)" : draft ? "Đang hiệu lực (ký hợp đồng)" : ended ? "Đang hiệu lực (mở lại)" : "Đang hiệu lực",
                () => draft ? ContractActAsync(id, ContractAction.Sign) : ended ? ReopenContractAsync(id, item.Code!) : ContractActAsync(id, ContractAction.Renew), true, null,
                item.Status == ContractDisplayStatus.Active),
            new("Đã kết thúc", () => ContractActAsync(id, ContractAction.Terminate), !draft, "Bản nháp chưa có hiệu lực, chỉ có thể hủy", ended),
            null,
            draft ? new("Hủy bản nháp", () => ContractActAsync(id, ContractAction.CancelDraft)) : null
        ];
    }

    private async Task<ContractDetail> ContractOfAsync(int id) => await Get<IContractService>().GetDetailAsync(id)
        ?? throw new InvalidOperationException("Không tìm thấy hợp đồng hoặc thiếu quyền truy cập.");

    // Kiểm tra điều kiện trước khi mở form, để không phải nhập xong mới biết là không làm được.
    private async Task<bool> ContractActAsync(int id, ContractAction action)
    {
        var detail = await ContractOfAsync(id);
        var block = action switch
        {
            ContractAction.Sign when !detail.CanActivate => detail.ActivateBlockReason,
            ContractAction.Renew when !detail.CanRenew => detail.RenewBlockReason,
            _ => null
        };
        if (block != null) { Report(OperationResult.Fail(block)); return false; }
        using var form = new FrmThaoTacHopDong(Get<IContractService>(), detail, action);
        return ShowEditor(form);
    }

    private async Task<bool> RevertContractAsync(int id, string code)
    {
        if ((await ContractOfAsync(id)).RevertBlockReason is { } block) { Report(OperationResult.Fail(block)); return false; }
        return await WithReasonAsync("Đưa về bản nháp", code, reason => Get<IContractService>().RevertToDraftAsync(id, reason), "Dùng khi vừa ký nhầm. Sửa lại điều khoản rồi ký lại.");
    }

    private async Task<bool> ReopenContractAsync(int id, string code)
    {
        if ((await ContractOfAsync(id)).ReopenBlockReason is { } block) { Report(OperationResult.Fail(block)); return false; }
        return await WithReasonAsync("Mở lại hợp đồng", code, reason => Get<IContractService>().ReopenAsync(id, reason), "Hợp đồng có hiệu lực trở lại với thời hạn cũ.");
    }

    // ----- Lập và sửa bản nháp -----
    private FrmHopDong ContractEditor(int? propertyId, ContractDetail? edit = null, int? tenantId = null, int? roomId = null) =>
        new(Get<IContractService>(), Get<IOccupancyService>(), propertyId, edit, tenantId, roomId, PreviewContractAsync);

    private async Task<bool> EditDraftAsync(int id)
    {
        using var form = ContractEditor(null, await ContractOfAsync(id));
        return ShowEditor(form);
    }

    /// <summary>Lập hợp đồng nháp; lưu xong mở luôn bản in để kiểm tra và tải về.</summary>
    private async Task<bool> DraftContractAsync(int? tenantId, int? roomId)
    {
        using var form = ContractEditor(PropertyId, null, tenantId, roomId);
        if (!ShowEditor(form)) return false;
        if (form.SavedId is { } id) await PreviewContractAsync(() => Get<IContractService>().GetDocumentAsync(id), form.SavedTenant);
        return true;
    }

    // ----- Xem chi tiết và bản in -----
    private async Task<FrmChiTietHopDong> ContractFormAsync(int id) =>
        new(Get<IContractService>(), Get<IOccupancyService>(), await ContractOfAsync(id), Can(Permission.ManageContracts), PreviewContractAsync) { Icon = Icon };

    private async Task<bool> ShowContractAsync(int id)
    {
        using var form = await ContractFormAsync(id);
        Ui.Apply(form);
        form.ShowDialog(Front);
        return form.Changed;
    }

    private async Task<bool> ShowContractPdfAsync(ContractListItem item)
    {
        await PreviewContractAsync(() => Get<IContractService>().GetDocumentAsync(item.ContractId!.Value), item.TenantId);
        return false;
    }

    private async Task<bool> DownloadContractAsync(int id)
    {
        var contract = await Get<IContractService>().GetDocumentAsync(id) ?? throw new InvalidOperationException("Không tìm thấy hợp đồng hoặc thiếu quyền truy cập.");
        FrmXemHopDong.SaveCopy(Front, contract);
        return false;
    }

    private Task PreviewContractAsync(Func<Task<ContractDocument?>> load, int tenantId)
    {
        using var form = ContractPdfForm(load, tenantId);
        form.ShowDialog(Front);
        return Task.CompletedTask;
    }

    private FrmXemHopDong ContractPdfForm(Func<Task<ContractDocument?>> load, int tenantId) => new(load,
        !Can(Permission.ManageSettings) ? null : () =>
        {
            using var form = SettingsEditor(new(SettingsSection.Organization, Ui.Text("Thông tin chủ trọ"), ""));
            return Task.FromResult(ShowEditor(form));
        },
        !Can(Permission.ManageTenants) ? null : async () =>
        {
            using var form = await TenantEditorAsync(tenantId);
            return ShowEditor(form);
        }) { Icon = Icon };

    private async Task OpenContractAsync(ContractListItem item)
    {
        bool changed;
        if (item.ContractId is { } id) changed = await ShowContractAsync(id);
        else if (Can(Permission.ManageContracts)) changed = await DraftContractAsync(item.TenantId, item.RoomId);
        else { Detail(); return; }
        if (!changed) return;
        await ScanNotificationsAsync();
        await ReloadAsync();
    }
}
