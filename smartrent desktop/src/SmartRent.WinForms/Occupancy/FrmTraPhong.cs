namespace SmartRent.WinForms;

public partial class FrmTraPhong : Form
{
    private readonly IOccupancyService service = null!;
    private readonly CheckOutContext current = null!;
    public FrmTraPhong()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    internal FrmTraPhong(IOccupancyService stays, CheckOutContext context) : this()
    {
        service = stays;
        current = context;
        Text = $"Trả phòng {context.Occupancy.RoomCode} • {context.Occupancy.TenantName}";
        numDien.DecimalPlaces = numNuoc.DecimalPlaces = 2;
        numDien.Value = context.Handover.LastElectricity;
        numNuoc.Value = context.Handover.LastWater;
        cboTruCoc.Choices([new(0, "Không"), new(1, "Có")]);
        cboHoanCoc.Choices([new(0, "Chưa hoàn"), new(1, "Hoàn ngay")]);
    }

    private async void btnLuu_Click(object? sender, EventArgs e)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = false;
        try
        {
            var input = new CheckOutInput(current.Occupancy.OccupancyId, DateOnly.FromDateTime(dtpNgay.Value),
                numDien.Value, numNuoc.Value, current.Handover.Assets, [], cboTruCoc.Key() == 1, cboHoanCoc.Key() == 1,
                PaymentMethod.Cash, true, RoomStatus.Available, null, txtGhiChu.Text);
            var s = service.PreviewCheckOut(input);
            if (MessageBox.Show(this, $"Quyết toán: {s.FinalInvoiceTotal:N0} ₫\nCấn trừ: {s.Offset:N0} ₫\nHoàn cọc: {s.Refund:N0} ₫\nCòn nợ: {s.RemainingDebt:N0} ₫\n" +
                string.Join("\n", s.Notes) + "\nThanh lý hợp đồng và trả phòng về trạng thái trống?", Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            var result = await service.CheckOutAsync(input);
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

    private void lblDien_Click(object sender, EventArgs e)
    {

    }

    private void lblGhiChu_Click(object sender, EventArgs e)
    {

    }
}
