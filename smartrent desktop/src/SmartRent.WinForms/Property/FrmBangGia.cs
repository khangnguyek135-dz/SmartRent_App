namespace SmartRent.WinForms;

public partial class FrmBangGia : Form
{
    private readonly IPropertyService? service;
    private readonly int propertyId;
    private TariffSet prices = new();
    internal TariffSet? RoomPrices { get; private set; }

    public FrmBangGia()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    internal FrmBangGia(IPropertyService service, PropertyDetail detail, bool canEdit) : this()
    {
        this.service = service;
        propertyId = detail.Property.Id;
        lblTen.Text = detail.Property.Name;
        lblMoTa.Text = $"{detail.Property.FullAddress}   •   {detail.Rooms} phòng, {detail.Occupied} đang thuê\n" +
            "Chọn bảng giá để xem. Lưu giá mới sẽ giữ nguyên các hóa đơn đã lập.";
        dtpHieuLuc.MinDate = DateTime.Today;
        while (detail.Tariffs.Any(t => t.State != TariffState.Cancelled &&
            t.EffectiveFrom == DateOnly.FromDateTime(dtpHieuLuc.Value)))
            dtpHieuLuc.Value = dtpHieuLuc.Value.AddDays(1);

        cboBangGia.SelectedIndexChanged += (_, _) =>
        {
            var item = detail.Tariffs.FirstOrDefault(t => t.Id == cboBangGia.Key());
            Display(item?.Prices ?? new());
            numNgayLap.Value = item?.InvoiceDay ?? 1;
        };
        var list = detail.Tariffs.OrderByDescending(t => t.EffectiveFrom).Select(t =>
            new LookupItem(t.Id, $"{State(t.State)}   •   Từ {t.EffectiveFrom:dd/MM/yyyy}   •   {t.CreatedBy}")).ToList();
        if (detail.CurrentTariff == null) list.Insert(0, new(0, "Chưa có bảng giá đang áp dụng"));
        cboBangGia.Choices(list, detail.CurrentTariff?.Id);
        AllowEditing(canEdit);
        btnLuu.Visible = dtpHieuLuc.Visible = lblHieuLuc.Visible = canEdit;
        btnXoa.Visible = canEdit;
        chkKeThua.Visible = false; // Chỉ dùng khi đặt đơn giá riêng cho phòng.
        numNgayLap.Enabled = canEdit;
    }

    private static string State(TariffState state) => state switch
    {
        TariffState.Active => "Đang áp dụng",
        TariffState.Scheduled => "Đã lên lịch",
        TariffState.Cancelled => "Đã hủy",
        _ => "Đã thay thế"
    };

    internal FrmBangGia(TariffItem? current, TariffSet? custom) : this()
    {
        lblTen.Text = Text = "Đơn giá phòng";
        lblMoTa.Text = (current == null ? "Cơ sở chưa có bảng giá đang áp dụng." :
            $"Bảng giá cơ sở có hiệu lực từ {current.EffectiveFrom:dd/MM/yyyy}.") +
            "\nBỏ chọn để nhập giá riêng. Thay đổi có hiệu lực khi lưu phòng.";
        cboBangGia.Visible = lblHieuLuc.Visible = dtpHieuLuc.Visible = lblNgayLap.Visible = numNgayLap.Visible = false;
        chkKeThua.Visible = true;
        btnLuu.Text = "Áp dụng cho phòng";
        // Đơn giá riêng của phòng không cần phần ngày hiệu lực, nên thu gọn form.
        btnDong.Top = btnLuu.Top = LogicalToDeviceUnits(395);
        ClientSize = LogicalToDeviceUnits(new Size(712, 460));
        var inherited = current?.Prices ?? new();
        var draft = custom ?? inherited;
        chkKeThua.Checked = custom == null;
        Display(draft);
        AllowEditing(custom != null);
        chkKeThua.CheckedChanged += (_, _) =>
        {
            if (chkKeThua.Checked) draft = ReadPrices();
            Display(chkKeThua.Checked ? inherited : draft);
            AllowEditing(!chkKeThua.Checked);
        };
    }

    private void AllowEditing(bool enabled)
    {
        numDien.Enabled = numNuoc.Enabled = numDichVu.Enabled = numInternet.Enabled =
            numRac.Enabled = numQuanLy.Enabled = enabled;
    }

    private void Display(TariffSet value)
    {
        prices = value;
        numDien.Value = prices.ElectricityPrice;
        numNuoc.Value = prices.WaterPrice;
        numDichVu.Value = prices.ServiceFee;
        numInternet.Value = prices.InternetFee;
        numRac.Value = prices.GarbageFee;
        numQuanLy.Value = prices.ManagementFee;
        txtPhiKhac.ScrollBars = prices.ExtraFees.Count > 3 ? ScrollBars.Vertical : ScrollBars.None;
        txtPhiKhac.Text = prices.ExtraFees.Count == 0 ? "Không có phụ phí" :
            string.Join(Environment.NewLine, prices.ExtraFees.Select(f =>
                $"{f.Name}   {f.Amount:N0} ₫   •   {(f.Cycle == FeeCycle.Monthly ? "Hàng tháng" : "Một lần")}"));
    }

    private TariffSet ReadPrices()
    {
        var result = prices.Clone();
        result.ElectricityPrice = numDien.Value;
        result.WaterPrice = numNuoc.Value;
        result.ServiceFee = numDichVu.Value;
        result.InternetFee = numInternet.Value;
        result.GarbageFee = numRac.Value;
        result.ManagementFee = numQuanLy.Value;
        return result;
    }

    private async void btnLuu_Click(object? sender, EventArgs e)
    {
        if (service == null)
        {
            RoomPrices = chkKeThua.Checked ? null : ReadPrices();
            DialogResult = DialogResult.OK;
            return;
        }
        btnLuu.Enabled = false;
        try
        {
            var t = ReadPrices();
            var result = await service.AddTariffAsync(propertyId, new(DateOnly.FromDateTime(dtpHieuLuc.Value),
                t.ElectricityPrice, t.WaterPrice, t.ServiceFee, t.InternetFee, t.GarbageFee, t.ManagementFee,
                (int)numNgayLap.Value, t.ExtraFees, null));
            if (result.Success) DialogResult = DialogResult.OK;
            else MessageBox.Show(this, result.ErrorSummary, Text);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
        finally { btnLuu.Enabled = true; }
    }

    private async void btnXoa_Click(object? sender, EventArgs e)
    {
        if (service == null) return;

        var selected = cboBangGia.Key();
        var tariff = selected is int id ?
            (await service.GetDetailAsync(propertyId))?.Tariffs.FirstOrDefault(t => t.Id == id) : null;
        if (tariff == null || tariff.EffectiveFrom <= DateOnly.FromDateTime(DateTime.Today))
        {
            MessageBox.Show(this, "Chỉ có thể xóa bảng giá đã lên lịch, có ngày hiệu lực sau hôm nay.", Text);
            return;
        }

        if (MessageBox.Show(this,
            $"Xóa bảng giá có hiệu lực từ {tariff.EffectiveFrom:dd/MM/yyyy}?",
            "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

        btnXoa.Enabled = false;
        try
        {
            var result = await service.CancelTariffAsync(tariff.Id, "Xóa bảng giá đã lên lịch");
            if (result.Success) DialogResult = DialogResult.OK;
            else MessageBox.Show(this, result.ErrorSummary, Text);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
        finally { btnXoa.Enabled = true; }
    }

    private void numNgayLap_ValueChanged(object sender, EventArgs e)
    {

    }

    private void btnDong_Click(object sender, EventArgs e)
    {

    }
}
