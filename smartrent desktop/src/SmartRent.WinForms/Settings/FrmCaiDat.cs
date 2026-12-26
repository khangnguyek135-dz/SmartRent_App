namespace SmartRent.WinForms;

public partial class FrmCaiDat : Form
{
    private readonly ISettingsService service = null!;
    public FrmCaiDat()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    internal FrmCaiDat(ISettingsService settings, bool demo) : this()
    {
        service = settings;
        var general = settings.GetCopy().General;
        txtTen.Text = general.WorkspaceName;
        numTre.Value = general.SimulatedLatencyMs;
        if (demo) return;
        // Độ trễ chỉ để minh họa khi chạy không có SQL Server.
        lblTre.Visible = numTre.Visible = false;
        int gap = btnLuu.Top - lblTre.Top - btnLuu.Height / 4;
        btnLuu.Top -= gap;
        btnHuy.Top -= gap;
        ClientSize = new Size(ClientSize.Width, ClientSize.Height - gap);
    }

    private async void btnLuu_Click(object? sender, EventArgs e)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = false;
        try
        {
            var settings = service.GetCopy();
            settings.General.WorkspaceName = txtTen.Text;
            settings.General.SimulatedLatencyMs = (int)numTre.Value;
            var result = await service.SaveSectionAsync(SettingsSection.General, settings);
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
