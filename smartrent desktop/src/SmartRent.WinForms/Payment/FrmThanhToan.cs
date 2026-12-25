namespace SmartRent.WinForms;

public partial class FrmThanhToan : Form
{
    private readonly IPaymentService service = null!;
    private readonly InvoiceRow invoice = null!;
    private readonly string key = Guid.NewGuid().ToString("N");
    public FrmThanhToan()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    internal FrmThanhToan(IPaymentService payments, InvoiceRow row) : this()
    {
        service = payments;
        invoice = row;
        txtHoaDon.ReadOnly = true;
        txtHoaDon.Text = row.Code + "   •   " + row.TenantName;
        numSoTien.Maximum = numSoTien.Value = row.Outstanding;
        cboHinhThuc.Choices([new((int)PaymentMethod.Cash, "Tiền mặt"), new((int)PaymentMethod.BankTransfer, "Chuyển khoản")]);
    }

    private async void btnLuu_Click(object? sender, EventArgs e)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = false;
        try
        {
            var amount = numSoTien.Value;
            var result = await service.RecordAsync(new(invoice.TenantId, amount, (PaymentMethod)cboHinhThuc.Key(),
                DateTime.Now, txtThamChieu.Text, txtGhiChu.Text, [new(invoice.Id, amount)], key));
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
