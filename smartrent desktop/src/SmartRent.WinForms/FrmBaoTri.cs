namespace SmartRent.WinForms;

public partial class FrmBaoTri : Form
{
    private readonly ITicketService service = null!;
    private readonly MaintenanceTicket? original;
    public FrmBaoTri()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    internal FrmBaoTri(ITicketService tickets, ILookupService lookup, IReadOnlyList<RoomListItem> rooms, MaintenanceTicket? ticket, int? propertyId) : this()
    {
        service = tickets;
        original = ticket;
        cboCoSo.SelectedIndexChanged += (_, _) => cboPhong.Choices([new(0, "Khu vực chung"),
            .. rooms.Where(r => r.PropertyId == cboCoSo.Key()).Select(r => new LookupItem(r.Id, r.Code))], ticket?.RoomId);
        cboCoSo.Choices(lookup.GetProperties(), ticket?.PropertyId ?? propertyId);
        cboPhuTrach.Choices([new(0, "Chưa giao"), .. lookup.GetStaff()], ticket?.AssigneeUserId);
        cboLoai.Options(ticket?.Category ?? TicketCategory.Other, Labels.Of);
        cboUuTien.Options(ticket?.Priority ?? TicketPriority.Normal, p => StatusMapper.Map(p).Label);
        txtTieuDe.Text = ticket?.Title ?? "";
        txtMoTa.Text = ticket?.Description ?? "";
    }

    private async void btnLuu_Click(object? sender, EventArgs e)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = false;
        try
        {
            var input = new TicketInput(txtTieuDe.Text, txtMoTa.Text, (TicketCategory)cboLoai.Key(),
                (TicketPriority)cboUuTien.Key(), cboCoSo.Key(), cboPhong.Optional(), original?.ReporterTenantId,
                cboPhuTrach.Optional(), original?.EstimatedCost);
            OperationResult result = original == null ? await service.CreateAsync(input) : await service.UpdateAsync(original.Id, input);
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
