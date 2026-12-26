namespace SmartRent.WinForms;

// Trang Phòng cho thuê: ai đang ở, đổi trạng thái, nhận khách và làm trống phòng.
public partial class FrmChinh
{
    private static readonly RoomStatus[] FilterStatus = [RoomStatus.Available, RoomStatus.Occupied, RoomStatus.Available, RoomStatus.Maintenance, RoomStatus.Hidden];

    private static StatusTone RoomTone(RoomListItem room) => room is { Status: RoomStatus.Available, HasReservation: true } ? StatusTone.Purple : StatusMapper.Map(room.Status).Tone;
    private static string RoomState(RoomListItem room) => Ui.Text(room is { Status: RoomStatus.Available, HasReservation: true } ? "Đã đặt cọc" : StatusMapper.Map(room.Status).Label);

    // Cột "Khách đang ở": tên kèm số điện thoại, hoặc người đã đặt cọc, hoặc lý do bảo trì.
    private static string? RoomGuest(RoomListItem room) => room.TenantName is { } tenant ? string.Join("  •  ", new[] { tenant, room.TenantPhone }.Where(t => !string.IsNullOrEmpty(t)))
        : room.HasReservation ? $"{Ui.Text("Đặt cọc")}: {room.ReservationText}" : room.StatusNote;

    private async Task LoadRoomsAsync(int? propertyId)
    {
        var service = Get<IRoomService>();
        var counts = await service.GetStatusCountsAsync(propertyId);
        filters[dgvPhong].SetCounts(counts.All, counts.Free, counts.Occupied, counts.Reserved, counts.Maintenance, counts.Hidden);
        int filter = Array.FindIndex([.. filters[dgvPhong].Items], i => i.Key == FilterKey) - 1;
        Bind(dgvPhong, await PageAsync(i => service.GetListAsync(new(PropertyId: propertyId, Search: txtTimKiem.Text, Status: filter < 0 ? null : FilterStatus[filter],
                ReservedOnly: FilterKey == "reserved", ExcludeReserved: FilterKey == "free", PageIndex: i, PageSize: 50, SortBy: orderBy, Descending: descending))),
            ["Code", "Status", "TenantName", "MonthlyRent", "PropertyName", "FloorName", "Type", "Outstanding"],
            x => [x.Code, RoomState(x), RoomGuest(x), x.MonthlyRent, x.PropertyName, x.FloorName, Labels.Of(x.Type), x.Outstanding]);
        foreach (DataGridViewRow row in dgvPhong.Rows)
            if (row.Tag is RoomListItem { TenantName: null }) row.Cells[colPhongTenantName.Index].Style.ForeColor = Ui.Muted;
    }

    private RowAction? RoomStep(RoomListItem room) => room.Status switch
    {
        RoomStatus.Occupied when Can(Permission.ManageOccupancy) => new("Làm trống", () => VacateAsync(room.OccupancyId)),
        RoomStatus.Available when Can(Permission.ManageOccupancy) => new("Nhận khách", () => CheckInAsync(room.Id)),
        RoomStatus.Maintenance or RoomStatus.Hidden when Can(Permission.ManageRooms) => new("Mở lại", () => ChangeRoomAsync(room, RoomStatus.Available)),
        _ => new("Chi tiết", () => ShowRoomAsync(room.Id))
    };

    private IReadOnlyList<RowAction?> RoomActions(RoomListItem room)
    {
        bool stays = Can(Permission.ManageOccupancy), rooms = Can(Permission.ManageRooms), occupied = room.Status == RoomStatus.Occupied;
        return
        [
            new("Xem chi tiết phòng", () => ShowRoomAsync(room.Id)),
            occupied && Can(Permission.ViewTenants) && room.TenantId is { } tenant ? new("Xem khách đang ở", () => ShowTenantAsync(tenant)) : null,
            null,
            stays && !occupied ? new("Nhận khách vào ở", () => CheckInAsync(room.Id), room.Status == RoomStatus.Available, "Mở lại phòng trước khi nhận khách") : null,
            stays && occupied ? new("Làm trống phòng (khách trả phòng)", () => VacateAsync(room.OccupancyId)) : null,
            stays && occupied ? new("Chuyển khách sang phòng khác", () => VacateAsync(room.OccupancyId, true)) : null,
            null,
            .. RoomStates(room).Where(a => a is { Current: false, Enabled: true } && !occupied && a.Text != "Đang thuê").Select(a => a! with { Text = Ui.Text("Chuyển sang") + ": " + Ui.Text(a.Text).ToLower() }),
            null,
            new("Ảnh phòng", () => ShowPhotosAsync(room.Id, $"{room.Code}, {room.PropertyName}")),
            rooms ? new("Sửa thông tin phòng", async () => { using var form = await RoomEditorAsync(room.Id); return ShowEditor(form); }) : null,
            rooms ? new("Xóa phòng", () => DeleteRoomAsync(room), !occupied, "Phòng đang có khách") : null
        ];
    }

    private IReadOnlyList<RowAction?> RoomStates(RoomListItem room)
    {
        bool stays = Can(Permission.ManageOccupancy), rooms = Can(Permission.ManageRooms), occupied = room.Status == RoomStatus.Occupied,
            reserved = room is { Status: RoomStatus.Available, HasReservation: true }, free = room.Status == RoomStatus.Available && !reserved;
        const string leave = "Phòng đang có khách. Chọn “Còn trống” để làm thủ tục trả phòng trước.";
        return
        [
            new("Còn trống", () => occupied ? VacateAsync(room.OccupancyId) : ChangeRoomAsync(room, RoomStatus.Available), occupied ? stays : rooms, null, free),
            new("Đang thuê", () => CheckInAsync(room.Id), stays && room.Status == RoomStatus.Available, "Mở lại phòng trước khi nhận khách", occupied),
            new("Đã đặt cọc", () => ReserveAsync(room), rooms && free, occupied ? leave : "Mở lại phòng trước khi nhận đặt cọc", reserved),
            new("Bảo trì", () => ChangeRoomAsync(room, RoomStatus.Maintenance), rooms && !occupied, occupied ? leave : null, room.Status == RoomStatus.Maintenance),
            new("Tạm ẩn", () => ChangeRoomAsync(room, RoomStatus.Hidden), rooms && !occupied, occupied ? leave : null, room.Status == RoomStatus.Hidden)
        ];
    }

    // Phòng đang có người đặt cọc thì phải hủy đặt cọc trước, có ghi lý do.
    private async Task<bool> ChangeRoomAsync(RoomListItem room, RoomStatus status)
    {
        var service = Get<IRoomService>();
        if (room is { HasReservation: true, ReservationId: { } reservation })
        {
            if (!await WithReasonAsync("Hủy đặt cọc", $"{room.Code} · {room.ReservationText}", reason => service.CancelReservationAsync(reservation, reason),
                "Tiền cọc giữ chỗ được trả lại hay giữ là do hai bên thỏa thuận, chương trình không tự chi.")) return false;
            if (status == room.Status) return true;
        }
        if (status == RoomStatus.Available) return Report(await service.ChangeStatusAsync(room.Id, status, null));
        return await WithReasonAsync(status == RoomStatus.Maintenance ? "Chuyển sang bảo trì" : "Tạm ẩn phòng", room.Code, reason => service.ChangeStatusAsync(room.Id, status, reason),
            status == RoomStatus.Hidden ? "Phòng tạm ẩn không nhận khách và không hiện trên website." : null) || room.HasReservation;
    }

    private Task<bool> ReserveAsync(RoomListItem room)
    {
        using var dialog = new EntryDialog($"{Ui.Text("Nhận đặt cọc")}  •  {room.Code}, {room.PropertyName}");
        var today = Get<IClock>().Today;
        var name = dialog.Input("Người đặt cọc");
        var phone = dialog.Input("Số điện thoại");
        var amount = dialog.Number("Tiền cọc giữ chỗ (₫)", room.Deposit > 0 ? Math.Min(room.Deposit, room.MonthlyRent) : room.MonthlyRent);
        var move = dialog.Date("Dự kiến vào ở", today.AddDays(7));
        var hold = dialog.Date("Giữ phòng đến hết ngày", today.AddDays(7));
        var note = dialog.Input("Ghi chú");
        move.MinDate = hold.MinDate = today.ToDateTime(TimeOnly.MinValue);
        dialog.Note("Tiền giữ chỗ chưa tính vào doanh thu và chưa vào sổ tiền cọc. Khi khách vào ở, bấm Nhận khách và ghi số cọc đã nhận.");
        dialog.SaveAsync = async () => Quiet(await Get<IRoomService>().CreateReservationAsync(room.Id, new(name.Text, phone.Text,
            DateOnly.FromDateTime(move.Value), DateOnly.FromDateTime(hold.Value), amount.Value, note.Text)));
        return Task.FromResult(ShowEditor(dialog));
    }

    private Task<bool> CheckInAsync(int roomId)
    {
        using var form = new FrmNhanPhong(Get<IOccupancyService>(), null, roomId);
        return Task.FromResult(ShowEditor(form));
    }

    private async Task<bool> VacateAsync(int? occupancyId, bool transfer = false)
    {
        var stays = Get<IOccupancyService>();
        var context = occupancyId is { } id ? await stays.GetCheckOutContextAsync(id) : null;
        if (context == null) throw new InvalidOperationException("Không tìm thấy lượt thuê của phòng này.");
        using Form form = transfer ? new FrmChuyenPhong(stays, context) : new FrmTraPhong(stays, context);
        return ShowEditor(form);
    }

    private async Task<bool> DeleteRoomAsync(RoomListItem room) =>
        Confirm($"{Ui.Text("Xóa phòng")} {room.Code}, {room.PropertyName}?") && Report(await Get<IRoomService>().DeleteAsync(room.Id));

    private Task<bool> ShowPhotosAsync(int roomId, string title)
    {
        using var photos = PhotoForm(roomId, title);
        photos.ShowDialog(Front);
        return Task.FromResult(false);
    }

    private async Task<FrmPhong> RoomEditorAsync(int? roomId)
    {
        var rooms = Get<IRoomService>();
        var room = roomId is { } id ? (await rooms.GetDetailAsync(id))?.Room ?? throw new InvalidOperationException("Không tìm thấy phòng hoặc thiếu quyền truy cập.") : null;
        return new FrmPhong(rooms, Get<ILookupService>(), room, PropertyId, Get<IPropertyService>(), PhotoForm);
    }

    // ----- Trang chi tiết phòng -----
    private async Task<bool> ShowRoomAsync(int id)
    {
        using var form = await RoomFormAsync(id);
        form.ShowDialog(Front);
        return form.Changed;
    }

    private async Task<SheetForm> RoomFormAsync(int id)
    {
        SheetForm form = null!;
        form = new SheetForm(Ui.Text("Chi tiết phòng"), 920) { Name = "FrmChiTietPhong", Icon = Icon, Refill = FillAsync };
        if (!await FillAsync()) throw new InvalidOperationException("Không tìm thấy phòng hoặc thiếu quyền truy cập.");
        return form;

        async Task<bool> FillAsync()
        {
            var service = Get<IRoomService>();
            if (await service.GetDetailAsync(id) is not { } d) return false;
            var item = (await service.GetListAsync(new(Search: d.Room.Code, PropertyId: d.Property.Id, PageSize: 200))).Items.First(r => r.Id == id);
            form.Text = $"{Ui.Text("Phòng")} {d.Room.Code}  •  {d.Property.Name}";
            Fill(form.Sheet, d, item);
            form.ClearActions();
            if (Can(Permission.ManageOccupancy) && item.Status == RoomStatus.Occupied)
            {
                form.Action("Làm trống phòng", () => VacateAsync(item.OccupancyId), AntdUI.TTypeMini.Primary);
                form.Action("Chuyển phòng", () => VacateAsync(item.OccupancyId, true));
            }
            else if (Can(Permission.ManageOccupancy) && item.Status == RoomStatus.Available) form.Action("Nhận khách", () => CheckInAsync(id), AntdUI.TTypeMini.Primary);
            else if (Can(Permission.ManageRooms) && item.Status != RoomStatus.Occupied) form.Action("Mở lại phòng", () => ChangeRoomAsync(item, RoomStatus.Available), AntdUI.TTypeMini.Primary);
            if (d.CurrentContract is { } contract && Can(Permission.ViewContracts)) form.Action("Hợp đồng", () => ShowContractAsync(contract.Id));
            if (d.CurrentOccupancy is { } stay && Can(Permission.ViewTenants)) form.Action("Khách thuê", () => ShowTenantAsync(stay.TenantId));
            form.Action("Ảnh phòng", () => ShowPhotosAsync(id, $"{d.Room.Code}, {d.Property.Name}"));
            if (Can(Permission.ManageRooms)) form.Action("Sửa", async () => { using var editor = await RoomEditorAsync(id); return ShowEditor(editor); });
            return true;
        }
    }

    private static void Fill(SheetView sheet, RoomDetail d, RoomListItem item)
    {
        var room = d.Room;
        sheet.Clear();
        sheet.Header($"{Ui.Text("Phòng")} {room.Code}", $"{d.Property.Name}\n{d.Property.FullAddress}", RoomState(item), RoomTone(item), Money.Format(room.MonthlyRent), Ui.Text("mỗi tháng"));
        if (!string.IsNullOrWhiteSpace(room.StatusNote)) sheet.Note(room.StatusNote, StatusTone.Warning);
        sheet.Section("Khách đang thuê");
        if (d.CurrentOccupancy is { } stay)
        {
            var contract = d.CurrentContract;
            sheet.Facts(("Khách thuê", stay.TenantName), ("Điện thoại", stay.TenantPhone), ("Vào ở từ", stay.CheckInDate.ToString("dd/MM/yyyy")),
                ("Số người ở", $"{stay.OccupantCount} / {room.Capacity}"), ("Hợp đồng", contract == null ? Ui.Text("Chưa có hợp đồng") : $"{contract.Code}, {Ui.Text(StatusMapper.Map(contract.Status).Label).ToLower()}"),
                ("Thời hạn", contract == null ? null : $"{contract.StartDate:dd/MM/yyyy} – {contract.EndDate:dd/MM/yyyy}"), ("Cọc đang giữ", Money.Format(stay.Deposit.Held)),
                ("Công nợ", Money.Format(d.Outstanding)), ("Đã trả đến", stay.PaidThrough?.ToString("dd/MM/yyyy")));
            var others = stay.CoResidents.Where(c => c.ToDate == null).ToArray();
            if (others.Length > 0) sheet.Table([new("Người ở cùng", 45), new("Quan hệ", 28), new("Điện thoại", 27)], others.Select(c => new string?[] { c.FullName, c.Relationship, c.Phone ?? "—" }));
        }
        else if (d.Reservation is { } hold)
            sheet.Facts(("Người đặt cọc", hold.ContactName), ("Điện thoại", hold.Phone), ("Tiền giữ chỗ", Money.Format(hold.HoldAmount)), ("Dự kiến vào ở", hold.ExpectedMoveIn.ToString("dd/MM/yyyy")),
                ("Giữ đến", hold.HoldUntil.ToString("dd/MM/yyyy")), ("Ghi chú", hold.Note));
        else sheet.Note("Phòng chưa có khách.");
        sheet.Section("Thông tin phòng");
        sheet.Facts(("Loại phòng", Labels.Of(room.Type)), ("Diện tích", $"{Money.FormatNumber(room.Area)} m²"), ("Tầng", d.Floor?.Name), ("Sức chứa", $"{room.Capacity} {Ui.Text("người")}"),
            ("Tiền cọc", Money.Format(room.Deposit)), ("Giá điện", $"{Money.Format(d.Prices.ElectricityPrice)}/kWh"), ("Phí dịch vụ", Money.Format(d.Prices.ServiceFee)), ("Giá nước", $"{Money.Format(d.Prices.WaterPrice)}/m³"),
            ("Tiện nghi", string.Join(", ", room.Amenities.Select(AmenityCatalog.NameOf).Concat(room.CustomAmenities.Select(a => a.Name)))), ("Ghi chú", room.Note));
        if (d.Readings.Count > 0)
        {
            sheet.Section("Điện nước gần đây");
            sheet.Table([new("Kỳ", 24), new("Loại", 16), new("Số cũ", 18, true), new("Số mới", 18, true), new("Đã dùng", 24, true, true)],
                d.Readings.OrderByDescending(r => r.Period).ThenBy(r => r.Kind).Take(6).Select(r => new string?[] { Ui.Month(r.Period), Ui.Text(Labels.Of(r.Kind)), r.Previous.ToString("N0"), r.Current.ToString("N0"),
                    $"{r.Consumption:N0} {(r.Kind == MeterKind.Electricity ? "kWh" : "m³")}" }));
        }
        if (d.Invoices.Count > 0)
        {
            sheet.Section("Hóa đơn gần đây");
            sheet.Table([new("Hóa đơn", 26), new("Kỳ", 22), new("Trạng thái", 24), new("Tổng", 28, true, true)],
                d.Invoices.OrderByDescending(i => i.Period).Take(5).Select(i => new string?[] { i.Code, Ui.Month(i.Period), InvoiceSheet.State(i.Status), Money.Format(i.Total) }));
        }
        if (d.Occupancies.Count > 0)
        {
            sheet.Section("Lịch sử thuê");
            sheet.Table([new("Khách thuê", 36), new("Vào ở", 20), new("Trả phòng", 20), new("Hợp đồng", 24)], d.Occupancies.OrderByDescending(o => o.CheckIn).Take(8).Select(o => new string?[]
                { o.TenantName, o.CheckIn.ToString("dd/MM/yyyy"), o.CheckOut?.ToString("dd/MM/yyyy") ?? Ui.Text("Đang ở"), o.ContractCode ?? "—" }));
        }
        sheet.Done();
    }
}
