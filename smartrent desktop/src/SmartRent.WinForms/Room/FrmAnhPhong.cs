namespace SmartRent.WinForms;

/// <summary>Xem, tải lên, chọn ảnh bìa và xóa ảnh của một phòng. Mỗi thao tác được lưu ngay.</summary>
public partial class FrmAnhPhong : Form
{
    private readonly IRoomPhotoService service = null!;
    private readonly int roomId;
    private readonly bool canEdit;
    private bool busy;

    public FrmAnhPhong()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = busy;
        FormClosed += (_, _) => imlAnh.Dispose();
    }

    internal FrmAnhPhong(IRoomPhotoService photos, int roomId, string title, bool canEdit) : this()
    {
        service = photos;
        this.roomId = roomId;
        this.canEdit = canEdit;
        Text = $"{Ui.Text("Ảnh phòng")}  •  {title}";
        imlAnh.ImageSize = new Size(LogicalToDeviceUnits(200), LogicalToDeviceUnits(150));
        btnThem.Visible = btnBia.Visible = btnXoa.Visible = canEdit;
        Shown += async (_, _) => await RunAsync(LoadAsync);
    }

    private RoomPhotoItem? Current => lvwAnh.SelectedItems.Count == 0 ? null : (RoomPhotoItem)lvwAnh.SelectedItems[0].Tag!;

    private async Task LoadAsync()
    {
        int? selected = Current?.Id;
        var photos = await service.GetAsync(roomId);
        lvwAnh.BeginUpdate();
        lvwAnh.Items.Clear();
        imlAnh.Images.Clear();
        foreach (var photo in photos)
        {
            using var tile = Tile(photo.Thumbnail);
            imlAnh.Images.Add(tile);
            var item = lvwAnh.Items.Add(photo.IsCover ? "★ " + Ui.Text("Ảnh bìa") : photo.FileName, imlAnh.Images.Count - 1);
            item.Tag = photo;
            item.Selected = photo.Id == selected;
        }
        if (Current == null && lvwAnh.Items.Count > 0) lvwAnh.Items[0].Selected = true;
        lvwAnh.EndUpdate();
        lblTrong.Visible = photos.Count == 0;
        lvwAnh.Visible = photos.Count > 0;
        lblSoAnh.Text = Ui.English ? $"{photos.Count} / {IRoomPhotoService.MaxPhotos} photos   •   The cover is shown first on the website"
            : $"{photos.Count} / {IRoomPhotoService.MaxPhotos} ảnh   •   Ảnh bìa hiển thị đầu tiên trên website";
    }

    // Ảnh ngang hay dọc đều nằm giữa một ô cùng cỡ.
    private Bitmap Tile(byte[] thumbnail)
    {
        using var image = PhotoFile.Decode(thumbnail);
        var size = imlAnh.ImageSize;
        var tile = new Bitmap(size.Width, size.Height);
        using var g = Graphics.FromImage(tile);
        g.Clear(Ui.Dark ? Color.FromArgb(36, 51, 70) : Color.FromArgb(238, 243, 250));
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        var ratio = Math.Min(size.Width / (float)image.Width, size.Height / (float)image.Height);
        float w = image.Width * ratio, h = image.Height * ratio;
        g.DrawImage(image, (size.Width - w) / 2, (size.Height - h) / 2, w, h);
        return tile;
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (busy) return;
        busy = true;
        UseWaitCursor = true;
        ShowButtons();
        try { await action(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
        finally
        {
            busy = UseWaitCursor = false;
            ShowButtons();
        }
    }

    private void ShowButtons()
    {
        btnThem.Enabled = !busy && lvwAnh.Items.Count < IRoomPhotoService.MaxPhotos;
        btnBia.Enabled = !busy && Current is { IsCover: false };
        btnXem.Enabled = btnXoa.Enabled = !busy && Current != null;
    }

    private async Task SaveAsync(Task<OperationResult> work)
    {
        var result = await work;
        if (!result.Success) MessageBox.Show(this, result.ErrorSummary, Text);
        await LoadAsync();
    }

    internal Task AddFilesAsync(string[] paths) => RunAsync(async () =>
        await SaveAsync(service.AddAsync(roomId, await Task.Run(() => paths.Select(PhotoFile.Read).ToList()))));

    private async void btnThem_Click(object? sender, EventArgs e)
    {
        using var picker = new OpenFileDialog { Multiselect = true, Title = Ui.Text("Chọn ảnh phòng"), Filter = PhotoFile.Filter };
        if (picker.ShowDialog(this) == DialogResult.OK) await AddFilesAsync(picker.FileNames);
    }

    private async void btnBia_Click(object? sender, EventArgs e)
    {
        if (Current is { } photo) await RunAsync(() => SaveAsync(service.SetCoverAsync(photo.Id)));
    }

    private async void btnXoa_Click(object? sender, EventArgs e)
    {
        if (Current is not { } photo || MessageBox.Show(this, $"Xóa ảnh {photo.FileName}?", Text, MessageBoxButtons.YesNo,
            MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        await RunAsync(() => SaveAsync(service.RemoveAsync(photo.Id)));
    }

    private async void btnXem_Click(object? sender, EventArgs e)
    {
        if (Current is not { } photo) return;
        await RunAsync(async () =>
        {
            var data = await service.GetContentAsync(photo.Id) ?? throw new InvalidOperationException("Ảnh này không còn trong hệ thống.");
            using var image = PhotoFile.Decode(data);
            using var viewer = new Form
            {
                Text = photo.FileName, StartPosition = FormStartPosition.CenterParent, ShowInTaskbar = false, MinimizeBox = false,
                KeyPreview = true, BackColor = Color.Black, ClientSize = new Size(LogicalToDeviceUnits(960), LogicalToDeviceUnits(640))
            };
            viewer.Controls.Add(new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, Image = image });
            viewer.KeyDown += (_, k) => { if (k.KeyCode == Keys.Escape) viewer.Close(); };
            viewer.ShowDialog(this);
        });
    }

    private void btnDong_Click(object? sender, EventArgs e) => Close();
    private void lvwAnh_SelectedIndexChanged(object? sender, EventArgs e) => ShowButtons();
}
