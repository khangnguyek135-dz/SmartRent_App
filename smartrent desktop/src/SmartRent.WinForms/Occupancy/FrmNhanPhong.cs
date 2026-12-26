namespace SmartRent.WinForms;

public partial class FrmNhanPhong : Form
{
    private readonly IOccupancyService service = null!;
    public FrmNhanPhong()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    /// <param name="roomId">Mở từ một phòng cụ thể thì phòng đó được chọn sẵn và không đổi được.</param>
    internal FrmNhanPhong(IOccupancyService stays, int? propertyId, int? roomId = null) : this()
    {
        service = stays;
        Text = "Nhận phòng và ký hợp đồng";
        cboKhach.AccessibleName = "khách thuê";
        cboPhong.AccessibleName = "phòng trống";
        numThang.Value = 12;
        void RefreshTerms()
        {
            if (cboPhong.SelectedIndex < 0 || cboKhach.SelectedIndex < 0) return;
            var h = stays.GetRoomHandover(cboPhong.Key(), DateOnly.FromDateTime(dtpNgay.Selected));
            numGia.Value = h.Defaults.MonthlyRent;
            numCoc.Value = h.Defaults.Deposit;
            numPhi.Value = h.Defaults.ServiceFee;
            numNgay.Value = h.Defaults.PaymentDay;
            numDien.Value = Math.Ceiling(h.LastElectricity);
            numNuoc.Value = Math.Ceiling(h.LastWater);
            cboHopDong.Choices([new(0, "Lập hợp đồng mới"), .. stays.GetDraftContracts(cboKhach.Key(), cboPhong.Key())
                .Select(c => new LookupItem(c.Id, c.Display))]);
        }
        cboHopDong.SelectedIndexChanged += (_, _) =>
            numThang.Enabled = numGia.Enabled = numCoc.Enabled = numPhi.Enabled = numNgay.Enabled = cboHopDong.SelectedIndex <= 0;
        cboKhach.SelectedIndexChanged += (_, _) => RefreshTerms();
        cboPhong.SelectedIndexChanged += (_, _) => RefreshTerms();
        dtpNgay.ValueChanged += (_, _) => RefreshTerms();
        cboKhach.Choices(stays.GetTenantOptions().Where(t => t.Selectable).Select(t => new LookupItem(t.Id, t.Display)));
        var rooms = stays.GetRoomOptions(propertyId);
        if (roomId is { } id && rooms.FirstOrDefault(r => r.Id == id) is not { Selectable: true })
            throw new InvalidOperationException(rooms.FirstOrDefault(r => r.Id == id)?.BlockReason ?? Ui.Text("Phòng này chưa nhận khách được."));
        cboPhong.Choices(rooms.Where(r => r.Selectable).Select(r => new LookupItem(r.Id, r.Display)), roomId);
        cboPhong.Enabled = roomId == null;
    }

    private async void btnLuu_Click(object? sender, EventArgs e)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = false;
        try
        {
            var start = DateOnly.FromDateTime(dtpNgay.Value);
            int months = (int)numThang.Value;
            var terms = new ContractTermsInput(start, months, ContractRules.EndDate(start, months), numGia.Value,
                numCoc.Value, numPhi.Value, false, 0, 0, (int)numNgay.Value, null);
            var roomId = cboPhong.Key();
            var tenantId = cboKhach.Key();
            var handover = service.GetRoomHandover(roomId, start);
            var existing = cboHopDong.Optional();
            var result = await service.CheckInAsync(new(tenantId, roomId, start, existing.HasValue ? ContractMode.UseExisting : ContractMode.CreateNew,
                    existing, existing.HasValue ? null : terms, start, numDaNhan.Value, PaymentMethod.Cash, numDien.Value,
                    numNuoc.Value, handover.Assets, [], new Dictionary<string, decimal>(), null));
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

    private void FrmNhanPhong_Load(object sender, EventArgs e)
    {

    }
}
