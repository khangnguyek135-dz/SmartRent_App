namespace SmartRent.WinForms;

// Ghi chỉ số cho một phòng. Nhiều phòng cùng lúc thì dùng FrmGhiChiSo.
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
        lblDien.Text = $"{Ui.Text("Điện")}   •   {Ui.Text("số cũ")} {row.Electricity?.Previous:N0}";
        lblNuoc.Text = $"{Ui.Text("Nước")}   •   {Ui.Text("số cũ")} {row.Water?.Previous:N0}";
        numDien.Enabled = row.Electricity is { Locked: false };
        numNuoc.Enabled = row.Water is { Locked: false };
        numDien.Value = row.Electricity?.Current ?? row.Electricity?.Previous ?? 0;
        numNuoc.Value = row.Water?.Current ?? row.Water?.Previous ?? 0;
        // Chỉ khi sửa chỉ số đã xác nhận mới cần lý do.
        txtLyDo.Enabled = row.Electricity?.Status == ReadingStatus.Confirmed || row.Water?.Status == ReadingStatus.Confirmed;
        txtLyDo.PlaceholderText = Ui.Text(txtLyDo.Enabled ? "Bắt buộc khi sửa chỉ số đã xác nhận" : "Không cần với chỉ số mới");
        numDien.ValueChanged += (_, _) => ShowUsage();
        numNuoc.ValueChanged += (_, _) => ShowUsage();
        ShowUsage();
    }

    private void ShowUsage()
    {
        void One(Label label, MeterReadingCell? cell, decimal value, string unit)
        {
            decimal used = value - (cell?.Previous ?? 0);
            label.Text = cell == null ? Ui.Text("Chưa có công tơ") : used < 0 ? Ui.Text("Nhỏ hơn số cũ") : $"{Ui.Text("Đã dùng")} {used:N0} {unit}";
            label.ForeColor = used < 0 ? Ui.Bad : Ui.Good;
        }
        One(lblDienDung, room.Electricity, numDien.Value, "kWh");
        One(lblNuocDung, room.Water, numNuoc.Value, "m³");
    }

    private async void btnLuu_Click(object? sender, EventArgs e) => await SaveAsync(false);
    private async void btnXacNhan_Click(object? sender, EventArgs e) => await SaveAsync(true);

    private async Task SaveAsync(bool approve)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = btnXacNhan.Enabled = false;
        try
        {
            var entries = new List<ReadingEntry>();
            if (numDien.Enabled) entries.Add(new(room.RoomId, MeterKind.Electricity, numDien.Value, room.Electricity?.Note, txtLyDo.Text));
            if (numNuoc.Enabled) entries.Add(new(room.RoomId, MeterKind.Water, numNuoc.Value, room.Water?.Note, txtLyDo.Text));
            var result = await service.SaveReadingsAsync(period, entries);
            if (result.Success && approve) await service.ConfirmReadingsAsync(period, [room.RoomId]);
            if (result.Success && result.Value!.Problems.Count > 0)
                MessageBox.Show(this, string.Join(Environment.NewLine, result.Value.Problems), Text);
            if (result.Success) DialogResult = DialogResult.OK;
            else MessageBox.Show(this, result.ErrorSummary, Text);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
        finally { btnLuu.Enabled = btnXacNhan.Enabled = true; }
    }

    private void btnHuy_Click(object? sender, EventArgs e)
    {
        DialogResult = DialogResult.Cancel;
    }
}
