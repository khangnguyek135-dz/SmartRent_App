using System.Diagnostics;

namespace SmartRent.WinForms;

// Xem một hợp đồng và chạy các thao tác hợp lệ với trạng thái của nó.
public partial class FrmChiTietHopDong : Form
{
    private static readonly string[] FileTypes = [".jpg", ".jpeg", ".png", ".webp", ".pdf", ".doc", ".docx"];
    private readonly IContractService service = null!;
    private readonly IOccupancyService stays = null!;
    private readonly bool canEdit;
    private readonly int id;
    private readonly ContractPreview? preview;
    private ContractDetail? detail;
    internal bool Changed { get; private set; }

    public FrmChiTietHopDong()
    {
        InitializeComponent();
    }

    internal FrmChiTietHopDong(IContractService contracts, IOccupancyService occupancies, ContractDetail contract, bool canEdit, ContractPreview? preview = null) : this()
    {
        this.preview = preview;
        service = contracts;
        stays = occupancies;
        id = contract.Contract.Id;
        this.canEdit = canEdit;
        foreach (var table in new[] { dgvPhienBan, dgvHoaDon, dgvLichSu, dgvTep }) FrmChinh.StyleGrid(table);
        Display(contract);
    }

    private void Display(ContractDetail d)
    {
        detail = d;
        var c = d.Contract;
        var v = d.CurrentTerms;
        var status = StatusMapper.Map(d.Summary.Status).Label;
        Text = $"Hợp đồng {c.Code}";
        lblTen.Text = $"{c.Code}   •   {status}";
        lblMoTa.Text = $"{d.Summary.TenantName} • {d.TenantPhone}   |   Phòng {d.Room.Code}, {d.Property.Name}\n" +
            $"{c.StartDate:dd/MM/yyyy} – {c.EndDate:dd/MM/yyyy}" + d.Summary.Status switch
            {
                ContractDisplayStatus.Active or ContractDisplayStatus.ExpiringSoon => $" (còn {d.Summary.DaysRemaining} ngày)",
                ContractDisplayStatus.Expired => $" (quá hạn {-d.Summary.DaysRemaining} ngày)",
                ContractDisplayStatus.Terminated => $", đã kết thúc {c.TerminatedOn:dd/MM/yyyy}: {c.TerminationReason}",
                _ => ""
            };

        var lines = new List<string>
        {
            $"Giá thuê: {v.MonthlyRent:N0} ₫/tháng",
            $"Tiền cọc thỏa thuận: {v.Deposit:N0} ₫" + (d.Deposit is { } held ? $" (đang giữ {held.Held:N0} ₫)" : ""),
            $"Phí dịch vụ: {v.ServiceFee:N0} ₫/tháng",
            v.FixUtilityPrices ? $"Điện {v.ElectricityPrice:N0} ₫/kWh, nước {v.WaterPrice:N0} ₫/m³ (cố định theo hợp đồng)" : "Điện, nước: theo bảng giá cơ sở",
            $"Thanh toán: ngày {v.PaymentDay} hằng tháng"
        };
        if (c.SignedOn is { } signed) lines.Add($"Ngày ký: {signed:dd/MM/yyyy}");
        if (d.Previous is { } previous) lines.Add($"Tiếp nối hợp đồng {previous.Code}");
        if (d.Next is { } next) lines.Add($"Được thay bằng hợp đồng {next.Code}");
        if (d.ActivateBlockReason is { } block) lines.Add($"Chưa ký được: {block}");
        if (d.RenewBlockReason is { } renew) lines.Add($"Không gia hạn được: {renew}");
        if (d.ReopenBlockReason is { } reopen) lines.Add($"Không mở lại được: {reopen}");
        memDieuKhoan.Text = string.Join(Environment.NewLine, lines) + Environment.NewLine + Environment.NewLine + c.Terms.ReplaceLineEndings();

        FrmChinh.Bind(dgvPhienBan, c.Versions.OrderByDescending(x => x.VersionNo),
            ["No", "Kind", "EffectiveFrom", "EndDate", "MonthlyRent", "ServiceFee", "Note", "CreatedBy"],
            x => ["v" + x.VersionNo, Labels.Of(x.Kind), x.EffectiveFrom, x.EndDate, x.MonthlyRent, x.ServiceFee, x.Note, x.CreatedBy]);
        FrmChinh.Bind(dgvHoaDon, d.Invoices, ["Code", "Period", "DueDate", "Total", "Outstanding", "Status"],
            x => [x.Code, x.Period.Label, x.DueDate, x.Total, x.Outstanding, x.Status]);
        FrmChinh.Bind(dgvLichSu, d.Activities, ["At", "Actor", "Action", "Description", "Reason"],
            x => [x.At, x.Actor, x.Action, x.Description, x.Reason]);
        FrmChinh.Bind(dgvTep, c.Files, ["FileName", "Source", "AddedAt"], x => [x.FileName, x.Source, x.AddedAt]);

        btnSuaNhap.Visible = btnHuyNhap.Visible = d.CanEditDraft;
        btnKy.Visible = d.CanActivate;
        btnGiaHan.Visible = d.CanRenew;
        btnDoiGia.Visible = btnPhuLuc.Visible = d.CanAmend;
        btnXemPdf.Visible = preview != null;
        btnKetThuc.Visible = d.CanTerminate;
        btnVeNhap.Visible = d.CanTerminate && d.RevertBlockReason == null;
        btnMoLai.Visible = canEdit && c.Status == ContractStatus.Terminated && d.ReopenBlockReason == null;
        btnThemTep.Visible = btnXoaTep.Visible = canEdit;
    }

    private async Task ReloadAsync()
    {
        Changed = true;
        if (await service.GetDetailAsync(id) is { } fresh) Display(fresh);
        else Close(); // Bản nháp vừa bị hủy.
    }

    private async Task DoAsync(Func<Task> work)
    {
        flpThaoTac.Enabled = flpTep.Enabled = false;
        try { await work(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
        finally { flpThaoTac.Enabled = flpTep.Enabled = true; }
    }

    private Task ActAsync(ContractAction action) => DoAsync(async () =>
    {
        using var form = new FrmThaoTacHopDong(service, detail!, action) { Icon = Icon };
        Ui.Apply(form);
        if (form.ShowDialog(this) == DialogResult.OK) await ReloadAsync();
    });

    private async void btnKy_Click(object? sender, EventArgs e) => await ActAsync(ContractAction.Sign);
    private async void btnGiaHan_Click(object? sender, EventArgs e) => await ActAsync(ContractAction.Renew);
    private async void btnPhuLuc_Click(object? sender, EventArgs e) => await ActAsync(ContractAction.Amend);
    private async void btnDoiGia_Click(object? sender, EventArgs e) => await ActAsync(ContractAction.AdjustPrice);
    private async void btnKetThuc_Click(object? sender, EventArgs e) => await ActAsync(ContractAction.Terminate);
    private async void btnHuyNhap_Click(object? sender, EventArgs e) => await ActAsync(ContractAction.CancelDraft);

    private async void btnXemPdf_Click(object? sender, EventArgs e) => await DoAsync(() => preview!(() => service.GetDocumentAsync(id), detail!.Contract.TenantId));

    private async void btnVeNhap_Click(object? sender, EventArgs e) => await ReasonAsync("Đưa về bản nháp",
        "Dùng khi vừa ký nhầm. Sửa lại điều khoản rồi ký lại.", reason => service.RevertToDraftAsync(id, reason));

    private async void btnMoLai_Click(object? sender, EventArgs e) => await ReasonAsync("Mở lại hợp đồng",
        "Hợp đồng có hiệu lực trở lại với thời hạn cũ.", reason => service.ReopenAsync(id, reason));

    private Task ReasonAsync(string action, string note, Func<string, Task<OperationResult>> run) => DoAsync(async () =>
    {
        using var form = new EntryDialog($"{Ui.Text(action)} · {detail!.Contract.Code}", action) { Icon = Icon };
        form.Note(note);
        var reason = form.Input("Lý do (ít nhất 5 ký tự)");
        form.SaveAsync = async () => await run(reason.Text.Trim()) is { Success: false } failed ? failed : OperationResult.Ok();
        if (form.ShowDialog(this) == DialogResult.OK) await ReloadAsync();
    });

    private async void btnSuaNhap_Click(object? sender, EventArgs e) => await DoAsync(async () =>
    {
        using var form = new FrmHopDong(service, stays, null, detail, preview: preview) { Icon = Icon };
        Ui.Apply(form);
        if (form.ShowDialog(this) == DialogResult.OK) await ReloadAsync();
    });

    private async void btnThemTep_Click(object? sender, EventArgs e) => await DoAsync(async () =>
    {
        using var picker = new OpenFileDialog
        {
            Multiselect = true, Title = "Chọn ảnh hoặc bản scan hợp đồng",
            Filter = "Ảnh, PDF, Word|" + string.Join(";", FileTypes.Select(x => "*" + x))
        };
        if (picker.ShowDialog(this) != DialogResult.OK) return;
        var added = picker.FileNames.Where(Allowed).Select(p => new ContractFile { FileName = Path.GetFileName(p), Source = p });
        await SaveFilesAsync([.. detail!.Contract.Files, .. added]);
    });

    private async void btnXoaTep_Click(object? sender, EventArgs e) => await DoAsync(async () =>
    {
        if (dgvTep.CurrentRow?.Tag is not ContractFile file ||
            MessageBox.Show(this, $"Bỏ {file.FileName} khỏi hợp đồng? Tệp gốc trên máy vẫn còn.", Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        await SaveFilesAsync(detail!.Contract.Files.Where(f => f.Id != file.Id).ToList());
    });

    private async Task SaveFilesAsync(IReadOnlyList<ContractFile> files)
    {
        var result = await service.SetFilesAsync(id, files);
        if (result.Success) await ReloadAsync();
        else MessageBox.Show(this, result.ErrorSummary, Text);
    }

    private static bool Allowed(string path) => FileTypes.Contains(Path.GetExtension(path).ToLowerInvariant());

    // Chỉ mở ảnh và tài liệu, vì đường dẫn đọc từ cơ sở dữ liệu dùng chung.
    private void btnMoTep_Click(object? sender, EventArgs e)
    {
        if (dgvTep.CurrentRow?.Tag is not ContractFile file) return;
        if (!Allowed(file.Source) || !File.Exists(file.Source))
        {
            MessageBox.Show(this, "Không tìm thấy tệp trên máy này:\n" + file.Source, Text);
            return;
        }
        try { Process.Start(new ProcessStartInfo(file.Source) { UseShellExecute = true })?.Dispose(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
    }

    private void btnDong_Click(object? sender, EventArgs e) => Close();
}
