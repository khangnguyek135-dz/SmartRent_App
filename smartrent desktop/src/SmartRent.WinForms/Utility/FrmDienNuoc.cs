namespace SmartRent.WinForms;

public partial class FrmDienNuoc : Form
{
    private readonly IUtilityService service = null!;
    private readonly UtilityRow room = null!;
    private readonly BillingMonth period;
    public FrmDienNuoc()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    internal FrmDienNuoc(IUtilityService utilities, UtilityRow row, BillingMonth month) : this()
    {
        service = utilities;
        room = row;
        period = month;
        Text = $"{Ui.Text("Ghi chỉ số")} • {row.RoomCode} • {month.Month:00}/{month.Year}";
        lblDien.Text = $"{Ui.Text("Điện")}   /   {(Ui.English ? "Previous" : "Chỉ số cũ")}: {row.Electricity?.Previous}";
        lblNuoc.Text = $"{Ui.Text("Nước")}   /   {(Ui.English ? "Previous" : "Chỉ số cũ")}: {row.Water?.Previous}";
        numDien.Enabled = row.Electricity is { Locked: false };
        numNuoc.Enabled = row.Water is { Locked: false };
        numDien.DecimalPlaces = numNuoc.DecimalPlaces = 2;
        numDien.Value = row.Electricity?.Current ?? row.Electricity?.Previous ?? 0;
        numNuoc.Value = row.Water?.Current ?? row.Water?.Previous ?? 0;
    }

    private async void btnLuu_Click(object? sender, EventArgs e)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = false;
        try
        {
            var entries = new List<ReadingEntry>();
            if (numDien.Enabled) entries.Add(new(room.RoomId, MeterKind.Electricity, numDien.Value, Reason: txtLyDo.Text));
            if (numNuoc.Enabled) entries.Add(new(room.RoomId, MeterKind.Water, numNuoc.Value, Reason: txtLyDo.Text));
            var result = await service.SaveReadingsAsync(period, entries);
            if (result.Success && result.Value!.Problems.Count > 0)
                MessageBox.Show(this, string.Join(Environment.NewLine, result.Value.Problems), Text);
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
