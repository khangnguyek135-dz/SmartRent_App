namespace SmartRent.WinForms;

public partial class FrmTienCoc : Form
{
    private readonly IDepositService service = null!;
    private readonly int stay;
    public FrmTienCoc()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    internal FrmTienCoc(IDepositService deposits, DepositBalance row) : this()
    {
        service = deposits;
        stay = row.OccupancyId;
        Text = $"{Ui.Text("Phòng")} {row.RoomCode} • {Ui.Text("Tiền cọc")} {row.Summary.Held:N0} ₫";
        cboLoai.SelectedIndexChanged += (_, _) => cboHinhThuc.Enabled = cboLoai.SelectedIndex != 2;
        cboLoai.Choices([new(0, Ui.Text("Nhận thêm")), new(1, Ui.Text("Hoàn cọc")), new(2, Ui.Text("Cấn trừ hóa đơn"))]);
        cboHinhThuc.Choices([new((int)PaymentMethod.Cash, Ui.Text("Tiền mặt")), new((int)PaymentMethod.BankTransfer, Ui.Text("Chuyển khoản"))]);
    }

    private async void btnLuu_Click(object? sender, EventArgs e)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = false;
        try
        {
            var result = cboLoai.Key() == 2 ? await service.OffsetToInvoicesAsync(stay, numSoTien.Value, txtGhiChu.Text) :
                await service.RecordAsync(stay, cboLoai.Key() == 0 ? DepositTxnType.Received : DepositTxnType.Refund,
                    numSoTien.Value, (PaymentMethod)cboHinhThuc.Key(), txtGhiChu.Text);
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
}
