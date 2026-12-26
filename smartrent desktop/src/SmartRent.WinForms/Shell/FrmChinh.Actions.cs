namespace SmartRent.WinForms;

public partial class FrmChinh
{
    private void ConfigureActions()
    {
        // Nút trên thanh công cụ làm việc với dòng đang chọn; các thao tác còn lại nằm ngay trên từng dòng.
        bool finance = grid == dgvThanhToan || grid == dgvTienCoc;
        btnChiTiet.Visible = finance || OpensDetail || grid == dgvCoSo || grid == dgvNhanVien;
        btnChiTiet.Text = Ui.Text(finance ? "Thao tác ▾" : grid == dgvThongBao ? "Mở" : grid == dgvCoSo ? "Bảng giá" : grid == dgvNhanVien ? "Gán chức vụ" : "Chi tiết");
        colSuaPhieu.Visible = Can(Permission.ManageFinance);
        btnChuyenPhong.Visible = grid == dgvLuuTru;
        bool writable = grid == dgvNhanVien || grid == dgvPhong && Can(Permission.ManageRooms)
            || grid == dgvCoSo && Can(Permission.ManageProperties)
            || grid == dgvKhachThue && Can(Permission.ManageTenants)
            || grid == dgvBaoTri && Can(Permission.ManageTickets)
            || grid == dgvTaiSan && Can(Permission.ManageAssets);
        btnXoa.Visible = writable && (grid == dgvPhong || grid == dgvCoSo);
        btnThem.Text = grid == dgvLuuTru ? "Nhận phòng" : grid == dgvTroLy ? "Hỏi AI" : grid == dgvHopDong ? "Lập hợp đồng" : grid == dgvDienNuoc ? "Ghi chỉ số" :
            grid == dgvTinhTien ? "Lập hóa đơn" : grid == dgvNhanVien ? "Tạo tài khoản" : "Thêm";
        btnThem.Visible = writable || grid == dgvLuuTru || grid == dgvTroLy ||
            grid == dgvThuChi && Can(Permission.ManageFinance) || grid == dgvHopDong && Can(Permission.ManageContracts) ||
            grid == dgvDienNuoc && Can(Permission.ManageUtilities) || grid == dgvTinhTien;
        btnSua.Text = grid == dgvHoaDon ? "Thu tiền" : grid == dgvThongBao ? "Đọc / bỏ đọc" :
            grid == dgvTienCoc ? "Giao dịch" : grid == dgvLuuTru ? "Trả phòng" : "Sửa";
        btnThem.Text = Ui.Text(btnThem.Text);
        btnSua.Text = Ui.Text(btnSua.Text);
        btnSua.Visible = writable || grid == dgvThuChi && Can(Permission.ManageFinance) || grid == dgvCaiDat || grid == dgvThongBao || grid == dgvTienCoc ||
            grid == dgvLuuTru || grid == dgvHoaDon && Can(Permission.RecordPayments);
        btnXuat.Visible = Can(Permission.ExportData) && grid != dgvTroLy && grid != dgvCaiDat;
    }

    // Các bảng có trang chi tiết riêng: nhấp đúp hoặc bấm nút Chi tiết.
    private bool OpensDetail => grid == dgvPhong || grid == dgvKhachThue || grid == dgvHopDong || grid == dgvHoaDon || grid == dgvTinhTien || grid == dgvThongBao;

    private async Task OpenSelectedAsync()
    {
        switch (Selected)
        {
            case ContractListItem contract: await OpenContractAsync(contract); break;
            case NotificationItem notification: await OpenNotificationAsync(notification); break;
            case RoomListItem room: await DoAsync(new("Chi tiết", () => ShowRoomAsync(room.Id))); break;
            case TenantListItem tenant: await DoAsync(new("Chi tiết", () => ShowTenantAsync(tenant.Id))); break;
            case InvoiceRow invoice: await DoAsync(new("Chi tiết", () => ShowInvoiceAsync(invoice.Id))); break;
            case BillingRow { InvoiceId: { } id }: await DoAsync(new("Chi tiết", () => ShowInvoiceAsync(id))); break;
            case BillingRow billing: await DoAsync(new("Chi tiết", () => IssueInvoicesAsync([billing]))); break;
            case UserRow user: await DoAsync(new("Gán chức vụ", () => AssignRoleAsync(user.IsCurrentUser || user.Role == UserRole.Owner ? null : user, null))); break;
        }
    }

    private FrmAnhPhong PhotoForm(int roomId, string title)
    {
        var form = new FrmAnhPhong(Get<IRoomPhotoService>(), roomId, title, Can(Permission.ManageRooms)) { Icon = Icon };
        Ui.Apply(form);
        return form;
    }

    private bool Confirm(string question) => MessageBox.Show(this, question, lblTieuDe.Text,
        MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    private async Task DeleteAsync()
    {
        if (!btnXoa.Visible) return;
        OperationResult result;
        if (Selected is RoomListItem room && Confirm($"Xóa phòng {room.Code} tại {room.PropertyName}?"))
            result = await Get<IRoomService>().DeleteAsync(room.Id);
        else if (Selected is PropertyListItem property && Confirm($"Xóa cơ sở {property.Name}?"))
            result = await Get<IPropertyService>().DeleteAsync(property.Id);
        else return;
        if (!result.Success) MessageBox.Show(this, result.ErrorSummary, Text);
        else { LoadProperties(); await ReloadAsync(); }
    }

    private async Task<Form?> EditorAsync(bool create, bool transfer = false)
    {
        var lookup = Get<ILookupService>();
        var selected = create ? null : Selected;
        if (!create && selected == null) return null;
        if (grid == dgvPhong) return await RoomEditorAsync((selected as RoomListItem)?.Id);
        if (grid == dgvCoSo)
        {
            var properties = Get<IPropertyService>();
            return new FrmCoSo(properties, Get<AddressDirectory>(), selected is PropertyListItem p ?
                await properties.GetDetailAsync(p.Id) ?? throw Missing() : null, Get<ISettingsService>().GetCopy().Billing);
        }
        if (grid == dgvKhachThue) return await TenantEditorAsync((selected as TenantListItem)?.Id);
        if (grid == dgvBaoTri || grid == dgvTaiSan)
        {
            if (grid == dgvBaoTri)
            {
                var tickets = Get<ITicketService>();
                return new FrmBaoTri(tickets, lookup, selected is TicketRow t ?
                    (await tickets.GetDetailAsync(t.Id))?.Ticket ?? throw Missing() : null, PropertyId);
            }
            var assets = Get<IAssetService>();
            return new FrmTaiSan(assets, lookup, selected is AssetRow a ?
                (await assets.GetDetailAsync(a.Id))?.Asset ?? throw Missing() : null, PropertyId);
        }
        if (grid == dgvNhanVien) return create ? AccountEditor() : new FrmNhanVien(Get<IUserAdminService>(), lookup, selected as UserRow);
        if (grid == dgvThuChi)
        {
            if (selected is CashEntryRow { IsVoided: true }) return null;
            return new FrmThuChi(Get<IFinanceService>(), lookup, PropertyId, selected as CashEntryRow);
        }
        if (grid == dgvCaiDat) return selected is SettingsRow setting ? SettingsEditor(setting) : null;
        if (grid == dgvHopDong) return ContractEditor(PropertyId);
        if (grid == dgvLuuTru && create)
            return new FrmNhanPhong(Get<IOccupancyService>(), PropertyId);
        if (selected is OccupancyInfo { Status: OccupancyStatus.Active } stay)
        {
            var stays = Get<IOccupancyService>();
            var context = await stays.GetCheckOutContextAsync(stay.OccupancyId) ?? throw Missing();
            return transfer ? new FrmChuyenPhong(stays, context) : new FrmTraPhong(stays, context);
        }
        if (selected is DepositBalance deposit) return new FrmTienCoc(Get<IDepositService>(), deposit);
        if (selected is InvoiceRow invoice && invoice.Outstanding > 0)
            return new FrmThanhToan(Get<IPaymentService>(), invoice);
        if (selected is UtilityRow utility && !utility.PeriodLocked &&
            (utility.Electricity is { Locked: false } || utility.Water is { Locked: false }))
            return new FrmDienNuoc(Get<IUtilityService>(), utility, Period);
        return null;

        static Exception Missing() => new InvalidOperationException("Không tìm thấy hồ sơ hoặc thiếu quyền truy cập.");
    }

    private async Task EditAsync(bool create, bool transfer = false)
    {
        if (grid == dgvTroLy)
        {
            var ai = Get<IAiAssistantService>();
            if (string.IsNullOrWhiteSpace(txtTimKiem.Text))
            {
                MessageBox.Show(this, string.Join("\n", ai.GetSuggestions()), "Gợi ý câu hỏi");
                return;
            }
            var reply = await ai.AskAsync(null, txtTimKiem.Text);
            var answer = reply.Value?.Answer;
            MessageBox.Show(this, answer == null ? reply.ErrorSummary : answer.Text + "\n" +
                string.Join("\n", answer.Cards.Select(c => $"{c.Title}  {c.Value}  {c.Subtitle}")), "Trợ lý mô phỏng");
        }
        else if (grid == dgvDienNuoc) { await DoAsync(new("Ghi chỉ số", WriteMissingReadingsAsync)); return; }
        else if (grid == dgvTinhTien) { await DoAsync(new("Lập hóa đơn", IssueReadyAsync)); return; }
        else if (grid == dgvHopDong) { await DoAsync(new("Lập hợp đồng", () => DraftContractAsync(null, null))); return; }
        else if (Selected is NotificationItem n)
            await Get<INotificationService>().MarkReadAsync(n.Id, !n.IsRead);
        else
        {
            using var form = await EditorAsync(create, transfer);
            if (form == null) { if (OpensDetail) await OpenSelectedAsync(); else Detail(); return; }
            form.StartPosition = FormStartPosition.CenterParent;
            form.Icon = Icon;
            form.AutoScroll = true;
            form.MaximumSize = Screen.FromControl(this).WorkingArea.Size;
            if (form is not EntryDialog) Ui.Apply(form);
            if (form.ShowDialog(this) != DialogResult.OK) return;
            if (grid == dgvCaiDat && Selected is SettingsRow { Section: SettingsSection.Appearance or SettingsSection.General })
            {
                RefreshAppearance();
                await OpenAsync(dgvCaiDat);
                return;
            }
            if (grid == dgvCoSo) LoadProperties();
            if (create) txtTimKiem.Text = "";
            await ScanNotificationsAsync();
        }
        await ReloadAsync();
    }
}
