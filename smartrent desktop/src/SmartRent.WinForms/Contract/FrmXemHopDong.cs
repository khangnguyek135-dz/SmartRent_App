using System.Diagnostics;

namespace SmartRent.WinForms;

/// <summary>Mở bản in của một hợp đồng. Hàm nạp chạy lại được để thấy ngay thông tin vừa bổ sung.</summary>
internal delegate Task ContractPreview(Func<Task<ContractDocument?>> load, int tenantId);

/// <summary>Xem hợp đồng đúng như bản in, tải về máy dạng PDF.</summary>
internal sealed class FrmXemHopDong : Form
{
    private static readonly int[] Zooms = [75, 100, 125, 150];

    private readonly Func<Task<ContractDocument?>> load;
    private readonly Panel body = new() { Name = "pnlTrang", Dock = DockStyle.Fill, AutoScroll = true };
    private readonly PagesView view = new() { Name = "trang" };
    private readonly Panel notice = new() { Name = "pnlThieu", Dock = DockStyle.Top, Visible = false };
    private readonly Label missing = new() { Name = "lblThieu", TextAlign = ContentAlignment.MiddleLeft };
    private readonly FlowLayoutPanel fixes = new() { Name = "flpBoSung", FlowDirection = FlowDirection.LeftToRight, WrapContents = false, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink };
    private readonly Panel footer = new() { Name = "pnlNut", Dock = DockStyle.Bottom };
    private readonly Label status = new() { Name = "lblTrang", TextAlign = ContentAlignment.MiddleLeft };
    private readonly AntdUI.Button save = Make("btnTai", AntdUI.TTypeMini.Primary), close = Make("btnDong"), smaller = Make("btnNho"), larger = Make("btnLon");
    private int zoom = 1;
    private bool working;

    internal ContractDocument? Contract { get; private set; }
    internal int PageCount => view.Count;
    /// <summary>Đã bổ sung thông tin chủ trọ hoặc khách thuê ngay từ cửa sổ này.</summary>
    internal bool Changed { get; private set; }

    /// <param name="editOwner">Mở thông tin chủ trọ; null nếu tài khoản không được sửa.</param>
    /// <param name="editTenant">Mở hồ sơ khách thuê; null nếu tài khoản không được sửa.</param>
    internal FrmXemHopDong(Func<Task<ContractDocument?>> load, Func<Task<bool>>? editOwner = null, Func<Task<bool>>? editTenant = null)
    {
        this.load = load;
        Name = "FrmXemHopDong";
        Text = Ui.Text("Xem hợp đồng");
        Font = new Font("Segoe UI", 10F);
        StartPosition = FormStartPosition.CenterParent;
        MinimizeBox = ShowInTaskbar = false;
        KeyPreview = true;
        body.Controls.Add(view);
        notice.Controls.AddRange([missing, fixes]);
        save.Text = Ui.Text("Tải file PDF");
        save.IconSvg = "DownloadOutlined";
        close.Text = Ui.Text("Đóng");
        smaller.Text = "−";
        larger.Text = "+";
        smaller.AccessibleName = Ui.Text("Thu nhỏ");
        larger.AccessibleName = Ui.Text("Phóng to");
        footer.Controls.AddRange([save, close, smaller, larger, status]);
        Controls.AddRange([body, notice, footer]);
        AddFix("Điền thông tin chủ trọ", "chủ trọ", editOwner);
        AddFix("Bổ sung hồ sơ khách", "khách", editTenant);
        save.Click += (_, _) => Download();
        close.Click += (_, _) => Close();
        smaller.Click += async (_, _) => await ZoomAsync(-1);
        larger.Click += async (_, _) => await ZoomAsync(1);
        footer.Resize += (_, _) => Arrange();
        notice.Resize += (_, _) => Arrange();
        body.Resize += (_, _) => view.Center();
        KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) Close();
            else if (e.Control && e.KeyCode == Keys.S) Download();
            else if (e.Control && e.KeyCode is Keys.Add or Keys.Oemplus) await ZoomAsync(1);
            else if (e.Control && e.KeyCode is Keys.Subtract or Keys.OemMinus) await ZoomAsync(-1);
            else return;
            e.Handled = e.SuppressKeyPress = true;
        };
        MinimumSize = new Size(Px(640), Px(420));
        ClientSize = new Size(Px(900), Px(760));
    }

    private int Px(int v) => LogicalToDeviceUnits(v);

    private static AntdUI.Button Make(string name, AntdUI.TTypeMini type = AntdUI.TTypeMini.Default) =>
        new() { Name = name, Type = type, Radius = 5, Margin = Padding.Empty, BorderWidth = type == AntdUI.TTypeMini.Default ? 1 : 0 };

    // Nút bổ sung chỉ hiện khi đúng nhóm thông tin đó còn thiếu.
    private void AddFix(string text, string about, Func<Task<bool>>? edit)
    {
        if (edit == null) return;
        var button = Make(about == "khách" ? "btnKhach" : "btnChuTro");
        button.Text = Ui.Text(text);
        button.Tag = about;
        button.Size = new Size(TextRenderer.MeasureText(button.Text, Font).Width + Px(32), Px(42));
        button.Click += async (_, _) =>
        {
            if (working || !await edit()) return;
            Changed = true;
            await LoadAsync();
        };
        fixes.Controls.Add(button);
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        Ui.Apply(this);
        body.BackColor = Ui.Page;
        var area = Screen.FromControl(Owner ?? this).WorkingArea;
        ClientSize = new Size(Math.Min(ClientSize.Width, area.Width - Px(40)), Math.Min(Px(1000), area.Height - Px(70)));
        if (Owner != null) CenterToParent();
        Arrange();
        if (Contract == null) await LoadAsync();
    }

    /// <summary>Nạp dữ liệu và dựng lại các trang.</summary>
    internal async Task LoadAsync()
    {
        await WorkAsync(async () =>
        {
            Contract = await load() ?? throw new InvalidOperationException(Ui.Text("Không tìm thấy hợp đồng hoặc thiếu quyền truy cập."));
            Text = $"{Ui.Text("Hợp đồng")} {(Contract.Code.Length > 0 ? Contract.Code : Ui.Text("chưa lưu"))}  •  {Contract.RoomCode}  •  {Contract.Tenant.Name}";
            notice.Visible = Contract.Missing.Count > 0;
            missing.Text = $"{Ui.Text("Còn thiếu")}: {string.Join(", ", Contract.Missing.Select(Ui.Text))}. {Ui.Text("Bản in chừa dòng chấm ở các mục này để điền tay.")}";
            foreach (Control fix in fixes.Controls) fix.Visible = Contract.Missing.Any(m => m.Contains((string)fix.Tag!));
            await RenderAsync();
        });
    }

    private async Task RenderAsync()
    {
        var contract = Contract!;
        int dpi = Math.Max(72, DeviceDpi * Zooms[zoom] / 100);
        view.Set(await Task.Run(() => ContractPdf.Pages(contract, dpi)));
    }

    private async Task ZoomAsync(int step)
    {
        int next = Math.Clamp(zoom + step, 0, Zooms.Length - 1);
        if (next == zoom || working || Contract == null) return;
        zoom = next;
        await WorkAsync(RenderAsync);
    }

    private async Task WorkAsync(Func<Task> work)
    {
        if (working) return;
        working = true;
        footer.Enabled = fixes.Enabled = false;
        status.Text = Ui.Text("Đang dựng hợp đồng…");
        try { await work(); }
        catch (Exception ex) { if (!IsDisposed) MessageBox.Show(this, ex.Message, Text); }
        finally
        {
            working = false;
            if (!IsDisposed)
            {
                footer.Enabled = fixes.Enabled = true;
                save.Enabled = Contract != null;
                smaller.Enabled = zoom > 0;
                larger.Enabled = zoom < Zooms.Length - 1;
                status.Text = Contract == null ? "" : $"{Zooms[zoom]}%   •   {view.Count} {Ui.Text("trang")}";
                Arrange();
            }
        }
    }

    internal void SaveTo(string path) => File.WriteAllBytes(path, ContractPdf.Create(Contract!));

    private void Download()
    {
        if (working || Contract == null) return;
        SaveCopy(this, Contract);
    }

    /// <summary>Hỏi chỗ lưu, ghi tệp PDF rồi đề nghị mở ra để in.</summary>
    internal static void SaveCopy(Form owner, ContractDocument contract)
    {
        using var file = new SaveFileDialog { Title = Ui.Text("Tải hợp đồng PDF"), Filter = "PDF (*.pdf)|*.pdf", FileName = ContractPdf.FileName(contract), AddExtension = true, OverwritePrompt = true };
        if (file.ShowDialog(owner) != DialogResult.OK) return;
        try { File.WriteAllBytes(file.FileName, ContractPdf.Create(contract)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(owner, $"{Ui.Text("Chưa lưu được tệp. Hãy đóng tệp nếu đang mở ở chương trình khác, hoặc chọn thư mục khác.")}\n{ex.Message}", owner.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (MessageBox.Show(owner, $"{Ui.Text("Đã lưu")} {file.FileName}\n{Ui.Text("Mở tệp để in ngay?")}", owner.Text, MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes) return;
        try { Process.Start(new ProcessStartInfo(file.FileName) { UseShellExecute = true })?.Dispose(); }
        catch (Exception ex) { MessageBox.Show(owner, ex.Message, owner.Text); }
    }

    private void Arrange()
    {
        footer.Height = Px(68);
        int right = footer.ClientSize.Width - Px(14);
        foreach (var button in new[] { save, close })
        {
            int width = Math.Max(Px(96), TextRenderer.MeasureText(button.Text, Font).Width + Px(button.IconSvg == null ? 36 : 62));
            button.SetBounds(right -= width, Px(12), width, Px(44));
            right -= Px(2);
        }
        smaller.SetBounds(Px(14), Px(12), Px(48), Px(44));
        larger.SetBounds(Px(64), Px(12), Px(48), Px(44));
        status.SetBounds(Px(122), Px(12), Math.Max(1, right - Px(130)), Px(44));
        if (!notice.Visible) return;
        // Danh sách thiếu dài thì xuống dòng; nút bổ sung nằm dưới phần chữ.
        int wide = Math.Max(Px(200), notice.ClientSize.Width - Px(32));
        int text = TextRenderer.MeasureText(missing.Text, Font, new Size(wide, 0), TextFormatFlags.WordBreak).Height + Px(6);
        bool any = fixes.Controls.Cast<Control>().Any(c => c.Tag is string about && Contract?.Missing.Any(m => m.Contains(about)) == true);
        missing.SetBounds(Px(16), Px(10), wide, text);
        fixes.Location = new Point(Px(12), missing.Bottom + Px(2));
        fixes.Visible = any;
        int height = missing.Bottom + (any ? Px(50) : Px(8));
        if (notice.Height != height) notice.Height = height;
        notice.BackColor = Ui.Blend(Ui.Warn, Ui.PanelColor, 0.12f);
        missing.BackColor = fixes.BackColor = notice.BackColor;
        missing.ForeColor = Ui.Ink;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        body.AutoScrollPosition = new Point(-body.AutoScrollPosition.X, -body.AutoScrollPosition.Y - e.Delta);
    }

    // Các trang xếp dọc như trong trình đọc PDF.
    private sealed class PagesView : Control
    {
        private List<Image> pages = [];

        internal PagesView()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            AccessibleRole = AccessibleRole.Document;
        }

        internal int Count => pages.Count;
        private int Gap => LogicalToDeviceUnits(14);

        internal void Set(IReadOnlyList<byte[]> images)
        {
            var old = pages;
            pages = images.Select(bytes => Image.FromStream(new MemoryStream(bytes))).ToList();
            foreach (var page in old) page.Dispose();
            Size = new Size(pages.Max(p => p.Width) + 2 * Gap, pages.Sum(p => p.Height + Gap) + Gap);
            Center();
            Invalidate();
        }

        internal void Center()
        {
            if (Parent is not Panel panel) return;
            Location = new Point(panel.AutoScrollPosition.X + Math.Max(0, (panel.ClientSize.Width - Width) / 2), panel.AutoScrollPosition.Y);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Ui.Page);
            int y = Gap;
            using var line = new Pen(FieldPaint.Line);
            foreach (var page in pages)
            {
                var area = new Rectangle(Gap, y, page.Width, page.Height);
                if (area.IntersectsWith(e.ClipRectangle))
                {
                    e.Graphics.DrawImage(page, area);
                    e.Graphics.DrawRectangle(line, area.X - 1, area.Y - 1, area.Width + 1, area.Height + 1);
                }
                y += page.Height + Gap;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) foreach (var page in pages) page.Dispose();
            base.Dispose(disposing);
        }
    }
}
