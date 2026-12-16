namespace SmartRent.WinForms;

public partial class FrmThuChi : Form
{
    private readonly IFinanceService service = null!;
    private readonly CashEntryRow? original;
    public FrmThuChi()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    internal FrmThuChi(IFinanceService finance, ILookupService lookup, int? propertyId, CashEntryRow? entry = null) : this()
    {
        service = finance;
        original = entry;
        if (entry is { PropertyId: null })
            cboCoSo.Choices([new(0, "Cấp công ty"), .. lookup.GetProperties(true)]);
        else
            cboCoSo.Choices(lookup.GetProperties(entry != null), entry?.PropertyId ?? propertyId);
        cboCoSo.Enabled = entry?.RoomId == null && entry?.TicketId == null;
        cboLoai.SelectedIndexChanged += (_, _) => cboDanhMuc.Choices(finance.GetCategories((CashDirection)cboLoai.Key())
            .Where(c => !c.IsArchived).Select(c => new LookupItem(c.Id, c.Name)), entry?.CategoryId);
        cboLoai.Options(entry?.Direction ?? CashDirection.Expense, Labels.Of);
        cboHinhThuc.Choices(Enum.GetValues<PaymentMethod>()
            .Where(m => m is PaymentMethod.Cash or PaymentMethod.BankTransfer || m == entry?.Method)
            .Select(m => new LookupItem((int)m, Labels.Of(m))), (int?)entry?.Method);
        if (entry == null) return;
        Text = $"Sửa phiếu {entry.Code}";
        numSoTien.Value = entry.Amount;
        dtpNgay.Value = entry.Date.ToDateTime(TimeOnly.MinValue);
        txtNoiDung.Text = entry.Description;
        if (cboDanhMuc.SelectedIndex >= 0 && cboDanhMuc.Key() != entry.CategoryId)
            cboDanhMuc.SelectedIndex = -1;
    }

    private async void btnLuu_Click(object? sender, EventArgs e)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = false;
        try
        {
            var input = new CashEntryInput((CashDirection)cboLoai.Key(), cboDanhMuc.Key(),
                numSoTien.Value, DateOnly.FromDateTime(dtpNgay.Value), cboCoSo.Optional(), original?.RoomId,
                txtNoiDung.Text, (PaymentMethod)cboHinhThuc.Key(), original?.Counterparty, original?.Reference, original?.TicketId);
            OperationResult result = original == null ? await service.CreateEntryAsync(input)
                : await service.UpdateEntryAsync(original.Id, input);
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
