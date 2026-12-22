namespace SmartRent.WinForms;

public partial class FrmNhanPhong : Form
{
    private readonly IOccupancyService service = null!;
    private readonly IContractService contractService = null!;
    private readonly bool draftOnly;
    public FrmNhanPhong()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    internal FrmNhanPhong(IOccupancyService stays, IContractService contracts, int? propertyId, bool draft) : this()
    {
        service = stays;
        contractService = contracts;
        draftOnly = draft;
        Text = draft ? "Tạo hợp đồng nháp" : "Nhận phòng và ký hợp đồng";
        cboKhach.AccessibleName = "khách thuê";
        cboPhong.AccessibleName = "phòng trống";
        numThang.Value = 12;
        numDien.DecimalPlaces = numNuoc.DecimalPlaces = 2;
        numDien.Enabled = numNuoc.Enabled = numDaNhan.Enabled = cboHopDong.Enabled = !draft;
        void RefreshTerms()
        {
            if (cboPhong.SelectedIndex < 0 || cboKhach.SelectedIndex < 0) return;
            var h = stays.GetRoomHandover(cboPhong.Key(), DateOnly.FromDateTime(dtpNgay.Value));
            numGia.Value = h.Defaults.MonthlyRent;
            numCoc.Value = h.Defaults.Deposit;
            numPhi.Value = h.Defaults.ServiceFee;
            numNgay.Value = h.Defaults.PaymentDay;
            numDien.Value = h.LastElectricity;
            numNuoc.Value = h.LastWater;
            cboHopDong.Choices([new(0, "Lập hợp đồng mới"), .. stays.GetDraftContracts(cboKhach.Key(), cboPhong.Key())
                .Select(c => new LookupItem(c.Id, c.Display))]);
        }
        cboHopDong.SelectedIndexChanged += (_, _) =>
            numThang.Enabled = numGia.Enabled = numCoc.Enabled = numPhi.Enabled = numNgay.Enabled = cboHopDong.SelectedIndex <= 0;
        cboKhach.SelectedIndexChanged += (_, _) => RefreshTerms();
        cboPhong.SelectedIndexChanged += (_, _) => RefreshTerms();
        dtpNgay.ValueChanged += (_, _) => RefreshTerms();
        cboKhach.Choices(stays.GetTenantOptions().Where(t => t.Selectable).Select(t => new LookupItem(t.Id, t.Display)));
        cboPhong.Choices(stays.GetRoomOptions(propertyId).Where(r => r.Selectable).Select(r => new LookupItem(r.Id, r.Display)));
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
            var result = draftOnly ? await contractService.CreateDraftAsync(new(tenantId, roomId, terms, null, [])) :
                await service.CheckInAsync(new(tenantId, roomId, start, existing.HasValue ? ContractMode.UseExisting : ContractMode.CreateNew,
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
