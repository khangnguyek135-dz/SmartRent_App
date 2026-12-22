namespace SmartRent.WinForms;

public partial class FrmChuyenPhong : Form
{
    private readonly IOccupancyService service = null!;
    private readonly int id;
    public FrmChuyenPhong()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    internal FrmChuyenPhong(IOccupancyService stays, CheckOutContext context) : this()
    {
        service = stays;
        id = context.Occupancy.OccupancyId;
        Text = $"Chuyển phòng • {context.Occupancy.RoomCode} • {context.Occupancy.TenantName}";
        numDienCu.DecimalPlaces = numDienMoi.DecimalPlaces = numNuocCu.DecimalPlaces = numNuocMoi.DecimalPlaces = 2;
        numDienCu.Value = context.Handover.LastElectricity;
        numNuocCu.Value = context.Handover.LastWater;
        numThang.Value = 12;
        cboPhong.AccessibleName = "phòng mới";
        void RefreshTerms()
        {
            if (cboPhong.SelectedIndex < 0) return;
            var h = stays.GetRoomHandover(cboPhong.Key(), DateOnly.FromDateTime(dtpNgay.Value));
            numGia.Value = h.Defaults.MonthlyRent;
            numCoc.Value = h.Defaults.Deposit;
            numPhi.Value = h.Defaults.ServiceFee;
            numNgayThu.Value = h.Defaults.PaymentDay;
            numDienMoi.Value = h.LastElectricity;
            numNuocMoi.Value = h.LastWater;
        }
        cboPhong.SelectedIndexChanged += (_, _) => RefreshTerms();
        dtpNgay.ValueChanged += (_, _) => RefreshTerms();
        cboPhong.Choices(stays.GetRoomOptions(null, context.Occupancy.RoomId)
            .Where(r => r.Selectable).Select(r => new LookupItem(r.Id, r.Display)));
    }

    private async void btnLuu_Click(object? sender, EventArgs e)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = false;
        try
        {
            var date = DateOnly.FromDateTime(dtpNgay.Value);
            int months = (int)numThang.Value;
            var terms = new ContractTermsInput(date, months, ContractRules.EndDate(date, months), numGia.Value,
                numCoc.Value, numPhi.Value, false, 0, 0, (int)numNgayThu.Value, null);
            var input = new TransferInput(id, cboPhong.Key(), date, numDienCu.Value, numNuocCu.Value, numDienMoi.Value,
                numNuocMoi.Value, [], terms, numThu.Value, PaymentMethod.Cash, RoomStatus.Available, null, null);
            var preview = service.PreviewTransfer(input);
            if (MessageBox.Show(this, $"Quyết toán: {preview.FinalInvoiceTotal:N0} ₫\nCọc chuyển: {preview.DepositHeld:N0} ₫\n" +
                string.Join("\n", preview.Notes) + $"\nChuyển sang {cboPhong.Text} và lập hợp đồng mới?", Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            var result = await service.TransferAsync(input);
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

    private void numDienMoi_ValueChanged(object sender, EventArgs e)
    {

    }

    private void FrmChuyenPhong_Load(object sender, EventArgs e)
    {

    }
}
