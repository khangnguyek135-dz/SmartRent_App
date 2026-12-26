namespace SmartRent.WinForms;

public partial class FrmPhong : Form
{
    private readonly IRoomService service = null!;
    private readonly Room? original;
    private readonly IPropertyService properties = null!;
    private readonly Func<int, string, Form> photoForm = null!;
    private TariffSet? customPrices;
    public FrmPhong()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    internal FrmPhong(IRoomService rooms, ILookupService lookup, Room? room, int? propertyId, IPropertyService properties, Func<int, string, Form> photoForm) : this()
    {
        this.photoForm = photoForm;
        btnAnhPhong.Visible = room != null;
        if (room == null) btnGiaPhong.Left = btnAnhPhong.Left; // Phòng chưa lưu thì chưa có ảnh.
        this.properties = properties;
        service = rooms;
        original = room;
        Text = room == null ? "Thêm phòng" : $"Sửa phòng {room.Code}";
        cboCoSo.AccessibleName = "cơ sở";
        cboCoSo.SelectedIndexChanged += (_, _) =>
        {
            if (cboCoSo.SelectedIndex < 0) return;
            customPrices = null;
            btnGiaPhong.Text = "Giá theo cơ sở";
            var floors = rooms.GetFloors(cboCoSo.Key());
            cboTang.Choices([new(0, "Không phân tầng"), .. floors], room?.FloorId);
        };
        cboTang.SelectedIndexChanged += (_, _) =>
        {
            if (room == null && cboTang.SelectedIndex >= 0)
                txtMaPhong.Text = rooms.SuggestCode(cboCoSo.Key(), cboTang.Optional());
        };
        cboCoSo.Choices(lookup.GetProperties(true).Where(p => room == null || p.Id == room.PropertyId), room?.PropertyId ?? propertyId);
        customPrices = room is { InheritTariff: false } ? room.CustomTariff?.Clone() : null;
        if (customPrices != null) btnGiaPhong.Text = "Giá riêng";
        cboCoSo.Enabled = numDien.Enabled = numNuoc.Enabled = room == null;
        txtLyDo.Enabled = room != null;
        cboLoaiPhong.Options(room?.Type ?? RoomType.Boarding, Labels.Of);
        cboTrangThai.Choices(Enum.GetValues<RoomStatus>()
            .Where(s => s != RoomStatus.Occupied || room?.Status == s)
            .Select(s => new LookupItem((int)s, StatusMapper.Map(s).Label)), (int?)room?.Status);
        cboTrangThai.Enabled = room?.Status != RoomStatus.Occupied;
        if (room != null) txtMaPhong.Text = room.Code;
        txtTenPhong.Text = room?.Name ?? "";
        txtGhiChu.Text = room?.StatusNote ?? "";
        numDienTich.DecimalPlaces = 2;
        numDienTich.Value = room?.Area ?? 20;
        numSucChua.Value = room?.Capacity ?? 2;
        numGiaThue.Value = room?.MonthlyRent ?? 0;
        numTienCoc.Value = room?.Deposit ?? 0;
    }

    private async void btnLuu_Click(object? sender, EventArgs e)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = false;
        try
        {
            var r = original;
            var input = new RoomInput(cboCoSo.Key(), cboTang.Optional(), txtMaPhong.Text, txtTenPhong.Text,
                (RoomType)cboLoaiPhong.Key(), numDienTich.Value, (int)numSucChua.Value, r?.Position,
                numGiaThue.Value, numTienCoc.Value, customPrices == null, customPrices,
                r?.Amenities ?? [], r?.CustomAmenities ?? [], r?.InfoNotes ?? [], r?.Description, r?.Note,
                r?.Images ?? [], (RoomStatus)cboTrangThai.Key(), txtGhiChu.Text, numDien.Value, numNuoc.Value, txtLyDo.Text);
            OperationResult result = r == null ? await service.CreateAsync(input) : await service.UpdateAsync(r.Id, input);
            if (result.Success) DialogResult = DialogResult.OK;
            else MessageBox.Show(this, result.ErrorSummary, Text);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
        finally { btnLuu.Enabled = true; }
    }

    private void btnHuy_Click(object? sender, EventArgs e)
    {
        DialogResult = DialogResult.Cancel;
    }

    // Ảnh được lưu ngay trong cửa sổ ảnh, không phụ thuộc nút Lưu của form này.
    private void btnAnhPhong_Click(object? sender, EventArgs e)
    {
        if (original == null) return;
        using var form = photoForm(original.Id, $"{original.Code}, {cboCoSo.Text}");
        form.ShowDialog(this);
    }

    private void btnGiaPhong_Click(object? sender, EventArgs e)
    {
        if (cboCoSo.SelectedIndex < 0) return;
        var tariff = properties.GetEffectiveTariff(cboCoSo.Key(), DateOnly.FromDateTime(DateTime.Today));
        using var form = new FrmBangGia(tariff, customPrices) { Icon = Icon };
        if (form.ShowDialog(this) != DialogResult.OK) return;
        customPrices = form.RoomPrices;
        btnGiaPhong.Text = customPrices == null ? "Giá theo cơ sở" : "Giá riêng";
    }

    private decimal tienCocNhapTay;

    private void chkCocTheoGiaThue_CheckedChanged(object? sender, EventArgs e)
    {
        if (chkCocTheoGiaThue.Checked)
        {
            tienCocNhapTay = numTienCoc.Value;
            numTienCoc.Value = numGiaThue.Value;
        }
        else
        {
            numTienCoc.Value = tienCocNhapTay;
        }
        numTienCoc.Enabled = !chkCocTheoGiaThue.Checked;
    }

    private void numGiaThue_ValueChanged(object? sender, EventArgs e)
    {
        if (chkCocTheoGiaThue.Checked) numTienCoc.Value = numGiaThue.Value;
    }

    private void cboTrangThai_SelectedIndexChanged(object sender, EventArgs e)
    {

    }
}
