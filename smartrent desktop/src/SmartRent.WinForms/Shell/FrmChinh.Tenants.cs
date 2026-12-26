namespace SmartRent.WinForms;

// Trang Khách thuê: một trang gồm thông tin khách, phòng đang ở, hợp đồng và các khoản tiền.
public partial class FrmChinh
{
    private IReadOnlyList<RowAction?> TenantActions(TenantListItem tenant) =>
    [
        new("Xem chi tiết khách thuê", () => ShowTenantAsync(tenant.Id)),
        tenant.RoomId is { } room && Can(Permission.ViewRooms) ? new("Xem phòng đang ở", () => ShowRoomAsync(room)) : null,
        Can(Permission.ViewContracts) ? new("Xem hợp đồng", () => ShowTenantContractAsync(tenant.Id), tenant.ContractStatus != null, "Khách chưa có hợp đồng") : null,
        null,
        Can(Permission.ManageTenants) ? new("Sửa hồ sơ", async () => { using var form = await TenantEditorAsync(tenant.Id); return ShowEditor(form); }) : null
    ];

    private async Task<FrmKhachThue> TenantEditorAsync(int? id)
    {
        var tenants = Get<ITenantService>();
        return new FrmKhachThue(tenants, Get<AddressDirectory>(), id is { } known
            ? await tenants.GetForEditAsync(known) ?? throw new InvalidOperationException("Không tìm thấy hồ sơ hoặc thiếu quyền truy cập.") : null);
    }

    private async Task<bool> ShowTenantContractAsync(int tenantId)
    {
        var detail = await Get<ITenantService>().GetDetailAsync(tenantId);
        var contract = detail?.CurrentContract ?? detail?.Contracts.OrderByDescending(c => c.StartDate).FirstOrDefault();
        return contract != null && await ShowContractAsync(contract.Id);
    }

    private async Task<bool> ShowTenantAsync(int id)
    {
        using var form = await TenantFormAsync(id);
        form.ShowDialog(Front);
        return form.Changed;
    }

    private async Task<SheetForm> TenantFormAsync(int id)
    {
        SheetForm form = null!;
        bool reveal = false;
        form = new SheetForm(Ui.Text("Chi tiết khách thuê"), 920) { Name = "FrmChiTietKhach", Icon = Icon, Refill = FillAsync };
        if (!await FillAsync()) throw new InvalidOperationException("Không tìm thấy khách thuê hoặc thiếu quyền truy cập.");
        return form;

        async Task<bool> FillAsync()
        {
            if (await Get<ITenantService>().GetDetailAsync(id, reveal) is not { } d) return false;
            form.Text = $"{Ui.Text("Khách thuê")}  •  {d.Tenant.FullName}";
            Fill(form.Sheet, d);
            form.ClearActions();
            var contract = d.CurrentContract ?? d.Contracts.OrderByDescending(c => c.StartDate).FirstOrDefault();
            if (contract != null && Can(Permission.ViewContracts)) form.Action("Xem hợp đồng", () => ShowContractAsync(contract.Id), AntdUI.TTypeMini.Primary);
            else if (contract == null && d.Current is { } stay && Can(Permission.ManageContracts)) form.Action("Lập hợp đồng", () => DraftContractAsync(id, stay.RoomId), AntdUI.TTypeMini.Primary);
            if (d.Current is { } current && Can(Permission.ViewRooms)) form.Action("Xem phòng", () => ShowRoomAsync(current.RoomId));
            if (Can(Permission.ManageTenants)) form.Action("Sửa hồ sơ", async () => { using var editor = await TenantEditorAsync(id); return ShowEditor(editor); });
            if (d is { SensitiveVisible: false, CanRevealSensitive: true })
                form.Action("Hiện giấy tờ", async () => { reveal = true; await FillAsync(); return false; });
            return true;
        }
    }

    private static void Fill(SheetView sheet, TenantDetail d)
    {
        var t = d.Tenant;
        sheet.Clear();
        sheet.Header(t.FullName, $"{t.Code}  •  {t.Phone}" + (string.IsNullOrWhiteSpace(t.Email) ? "" : $"  •  {t.Email}"), Ui.Text(StatusMapper.Map(d.Residency).Label), StatusMapper.Map(d.Residency).Tone,
            d.Outstanding > 0 ? $"{Ui.Text("Còn nợ")} {Money.Format(d.Outstanding)}" : Ui.Text("Không nợ"), $"{Ui.Text("Đã trả tổng cộng")} {Money.Format(d.TotalPaid)}");
        sheet.Section("Thông tin cá nhân");
        sheet.Facts(("Ngày sinh", t.DateOfBirth?.ToString("dd/MM/yyyy")), ("Giới tính", t.Gender == Gender.Unspecified ? null : Labels.Of(t.Gender)),
            ("Giấy tờ", string.IsNullOrWhiteSpace(t.IdNumber) ? null : $"{Labels.Of(t.IdType)} {t.IdNumber}"), ("Xác minh", Ui.Text(StatusMapper.Map(t.Verification).Label)),
            ("Ngày cấp", t.IdIssuedOn?.ToString("dd/MM/yyyy")), ("Nơi cấp", t.IdIssuedPlace), ("Địa chỉ thường trú", t.PermanentAddress), ("Nghề nghiệp", t.Occupation),
            ("Liên hệ khẩn cấp", string.Join(", ", new[] { t.EmergencyContactName, t.EmergencyContactPhone }.Where(x => !string.IsNullOrWhiteSpace(x)))), ("Biển số xe", string.Join(", ", t.Vehicles)), ("Ghi chú", t.Note));
        sheet.Section("Phòng đang ở");
        if (d.Current is { } stay)
            sheet.Facts(("Phòng", stay.RoomCode), ("Cơ sở", stay.PropertyName), ("Vào ở từ", stay.CheckInDate.ToString("dd/MM/yyyy")), ("Số người ở", stay.OccupantCount.ToString()),
                ("Cọc đang giữ", Money.Format(stay.Deposit.Held)), ("Đã trả đến", stay.PaidThrough?.ToString("dd/MM/yyyy")),
                ("Người ở cùng", string.Join(", ", stay.CoResidents.Where(c => c.ToDate == null).Select(c => $"{c.FullName} ({c.Relationship})"))));
        else sheet.Note("Khách hiện không ở phòng nào.");
        sheet.Section("Hợp đồng");
        sheet.Table([new("Hợp đồng", 22), new("Phòng", 14), new("Thời hạn", 30), new("Trạng thái", 18), new("Giá thuê", 18, true, true)],
            d.Contracts.OrderByDescending(c => c.StartDate).Select(c => new string?[] { c.Code, c.RoomCode, $"{c.StartDate:dd/MM/yyyy} – {c.EndDate:dd/MM/yyyy}", Ui.Text(StatusMapper.Map(c.Status).Label), Money.Format(c.MonthlyRent) }),
            "Khách chưa có hợp đồng.");
        sheet.Section("Hóa đơn gần đây");
        sheet.Table([new("Hóa đơn", 24), new("Kỳ", 18), new("Trạng thái", 20), new("Tổng", 20, true), new("Còn nợ", 20, true, true)],
            d.Invoices.OrderByDescending(i => i.Period).Take(6).Select(i => new string?[] { i.Code, Ui.Month(i.Period), InvoiceSheet.State(i.Status), Money.Format(i.Total), Money.Format(i.Outstanding) }), "Chưa có hóa đơn.");
        if (d.Payments.Count > 0)
        {
            sheet.Section("Các lần trả tiền gần đây");
            sheet.Table([new("Mã phiếu", 24), new("Thời gian", 26), new("Hình thức", 24), new("Số tiền", 26, true, true)],
                d.Payments.OrderByDescending(p => p.ReceivedAt).Take(5).Select(p => new string?[] { p.Code + (p.Status == PaymentStatus.Voided ? $"\n{Ui.Text("Đã hủy")}" : ""), p.ReceivedAt.ToString("HH:mm dd/MM/yyyy"), Ui.Text(Labels.Of(p.Method)), Money.Format(p.Amount) }));
        }
        if (d.History.Count > 1)
        {
            sheet.Section("Những phòng đã ở");
            sheet.Table([new("Phòng", 30), new("Vào ở", 35), new("Trả phòng", 35)], d.History.OrderByDescending(h => h.CheckIn).Select(h => new string?[] { h.RoomCode, h.CheckIn.ToString("dd/MM/yyyy"), h.CheckOut?.ToString("dd/MM/yyyy") ?? Ui.Text("Đang ở") }));
        }
        sheet.Done();
    }
}
