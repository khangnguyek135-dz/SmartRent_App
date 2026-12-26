namespace SmartRent.WinForms;

public partial class FrmChinh
{
    private void ConfigureActions()
    {
        bool finance = grid == dgvHoaDon || grid == dgvThanhToan || grid == dgvTienCoc ||
            grid == dgvDienNuoc || grid == dgvTinhTien;
        btnChiTiet.Visible = finance || grid == dgvCoSo || grid == dgvHopDong || grid == dgvThongBao;
        btnChiTiet.Text = Ui.Text(finance ? "Thao tác ▾" : grid == dgvThongBao ? "Mở" : "Chi tiết");
        btnChiTiet.Width = LogicalToDeviceUnits(finance ? 112 : 92);
        colSuaPhieu.Visible = Can(Permission.ManageFinance);
        btnChuyenPhong.Visible = grid == dgvLuuTru;
        bool writable = grid == dgvNhanVien || grid == dgvPhong && Can(Permission.ManageRooms)
            || grid == dgvCoSo && Can(Permission.ManageProperties)
            || grid == dgvKhachThue && Can(Permission.ManageTenants)
            || grid == dgvBaoTri && Can(Permission.ManageTickets)
            || grid == dgvTaiSan && Can(Permission.ManageAssets);
        btnXoa.Visible = writable && (grid == dgvPhong || grid == dgvCoSo);
        btnThem.Text = grid == dgvLuuTru ? "Nhận phòng" : grid == dgvTroLy ? "Hỏi AI" : "Thêm";
        btnThem.Width = LogicalToDeviceUnits(grid == dgvLuuTru ? 140 : 98);
        btnThem.Visible = writable || grid == dgvLuuTru || grid == dgvTroLy ||
            grid == dgvThuChi && Can(Permission.ManageFinance) || grid == dgvHopDong && Can(Permission.ManageContracts);
        btnSua.Text = grid == dgvHoaDon ? "Thu tiền" : grid == dgvTinhTien ? "Lập hóa đơn" :
            grid == dgvDienNuoc ? "Ghi chỉ số" : grid == dgvThongBao ? "Đọc / bỏ đọc" :
            grid == dgvTienCoc ? "Giao dịch" : grid == dgvLuuTru ? "Trả phòng" : "Sửa";
        btnThem.Text = Ui.Text(btnThem.Text);
        btnSua.Text = Ui.Text(btnSua.Text);
        btnSua.Width = LogicalToDeviceUnits(writable ? 92 : 145);
        btnSua.Visible = writable || grid == dgvThuChi && Can(Permission.ManageFinance) || grid == dgvCaiDat || grid == dgvThongBao || grid == dgvTienCoc ||
            grid == dgvLuuTru || grid == dgvTinhTien || grid == dgvDienNuoc && Can(Permission.ManageUtilities) ||
            grid == dgvHoaDon && Can(Permission.RecordPayments);
        btnXuat.Visible = Can(Permission.ExportData) && grid != dgvTroLy && grid != dgvCaiDat;
    }

    private async Task OpenSelectedAsync()
    {
        if (Selected is ContractListItem contract) await OpenContractAsync(contract);
        else if (Selected is NotificationItem notification) await OpenNotificationAsync(notification);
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
        if (grid == dgvPhong)
        {
            var rooms = Get<IRoomService>();
            return new FrmPhong(rooms, lookup, selected is RoomListItem r ?
                (await rooms.GetDetailAsync(r.Id))?.Room ?? throw Missing() : null, PropertyId, Get<IPropertyService>());
        }
        if (grid == dgvCoSo)
        {
            var properties = Get<IPropertyService>();
            return new FrmCoSo(properties, selected is PropertyListItem p ?
                await properties.GetDetailAsync(p.Id) ?? throw Missing() : null, Get<ISettingsService>().GetCopy().Billing);
        }
        if (grid == dgvKhachThue)
        {
            var tenants = Get<ITenantService>();
            return new FrmKhachThue(tenants, selected is TenantListItem t ?
                await tenants.GetForEditAsync(t.Id) ?? throw Missing() : null);
        }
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
        if (grid == dgvNhanVien) return new FrmNhanVien(Get<IUserAdminService>(), lookup, selected as UserRow);
        if (grid == dgvThuChi)
        {
            if (selected is CashEntryRow { IsVoided: true }) return null;
            return new FrmThuChi(Get<IFinanceService>(), lookup, PropertyId, selected as CashEntryRow);
        }
        if (grid == dgvCaiDat) return selected is SettingsRow setting ? SettingsEditor(setting) : null;
        if (grid == dgvHopDong)
            return new FrmHopDong(Get<IContractService>(), Get<IOccupancyService>(), PropertyId);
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
        else if (Selected is NotificationItem n)
            await Get<INotificationService>().MarkReadAsync(n.Id, !n.IsRead);
        else if (Selected is BillingRow row)
        {
            var service = Get<IBillingService>();
            var preview = await service.PreviewAsync(row.OccupancyId, Period);
            if (preview == null) return;
            var lines = string.Join("\n", preview.Items.Select(i => $"{i.Description}   {i.Amount:N0} ₫"));
            var message = $"{row.RoomCode}   •   {row.TenantName}\n{lines}\nTổng: {preview.Total:N0} ₫\n" +
                string.Join("\n", preview.Notes);
            if (!preview.CanIssue) { MessageBox.Show(this, message + "\n" + preview.BlockReason, Text); return; }
            if (!Confirm(message + $"\nPhát hành ngày {preview.SuggestedIssueDate:dd/MM/yyyy}?")) return;
            var result = await service.IssueAsync(row.OccupancyId, Period, null, preview.SuggestedIssueDate, null);
            if (!result.Success) MessageBox.Show(this, result.ErrorSummary, Text);
        }
        else
        {
            using var form = await EditorAsync(create, transfer);
            if (form == null) { Detail(); return; }
            form.StartPosition = FormStartPosition.CenterParent;
            form.Icon = Icon;
            form.AutoScroll = true;
            form.MaximumSize = Screen.FromControl(this).WorkingArea.Size;
            if (form is not EntryDialog) Ui.Apply(form);
            if (form.ShowDialog(this) != DialogResult.OK) return;
            if (grid == dgvCaiDat && Selected is SettingsRow { Section: SettingsSection.Appearance })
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
