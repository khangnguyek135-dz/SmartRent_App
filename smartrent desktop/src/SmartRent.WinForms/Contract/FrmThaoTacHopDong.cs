namespace SmartRent.WinForms;

internal enum ContractAction { Sign, Renew, Amend, AdjustPrice, Terminate, CancelDraft }

// Một form nhập liệu chung cho các thao tác trên hợp đồng; mỗi thao tác chỉ hiện những ô cần dùng.
public partial class FrmThaoTacHopDong : Form
{
    private readonly IContractService service = null!;
    private readonly ContractDetail detail = null!;
    private readonly ContractAction action;

    public FrmThaoTacHopDong()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    internal FrmThaoTacHopDong(IContractService contracts, ContractDetail contract, ContractAction kind) : this()
    {
        service = contracts;
        detail = contract;
        action = kind;
        var last = contract.Contract.Current;
        var today = DateTime.Today;
        numGia.Value = last.MonthlyRent;
        numPhi.Value = last.ServiceFee;
        chkCoDinh.Checked = last.FixUtilityPrices;
        numDien.Value = last.ElectricityPrice;
        numNuoc.Value = last.WaterPrice;
        numNgayTT.Value = last.PaymentDay;
        numDien.Enabled = numNuoc.Enabled = chkCoDinh.Checked;
        chkCoDinh.CheckedChanged += (_, _) => numDien.Enabled = numNuoc.Enabled = chkCoDinh.Checked;

        // Thay đổi điều khoản không áp dụng hồi tố và không chen trước phiên bản mới nhất.
        var latest = contract.Contract.Versions.Max(v => v.EffectiveFrom).ToDateTime(TimeOnly.MinValue);
        switch (kind)
        {
            case ContractAction.Sign:
                Use("Ký hợp đồng", "Ký hợp đồng", dtpNgay);
                lblNgay.Text = "Ngày ký";
                dtpNgay.MaxDate = today;
                break;
            case ContractAction.Renew:
                Use("Gia hạn", "Gia hạn", numThang, numGia, txtLyDo);
                lblLyDo.Text = "Ghi chú";
                numThang.ValueChanged += (_, _) => Summary();
                break;
            case ContractAction.Amend:
                Use("Lập phụ lục", "Lập phụ lục", dtpNgay, numPhi, chkCoDinh, numDien, numNuoc, numNgayTT, txtLyDo);
                lblNgay.Text = "Hiệu lực từ";
                lblLyDo.Text = "Nội dung phụ lục";
                dtpNgay.MinDate = latest > today ? latest : today;
                break;
            case ContractAction.AdjustPrice:
                Use("Điều chỉnh giá thuê", "Đổi giá", dtpNgay, numGia, txtLyDo);
                lblNgay.Text = "Hiệu lực từ";
                dtpNgay.MinDate = latest > today ? latest : today;
                break;
            case ContractAction.Terminate:
                Use("Kết thúc hợp đồng", "Kết thúc hợp đồng", dtpNgay, txtLyDo);
                lblNgay.Text = "Ngày kết thúc";
                dtpNgay.MaxDate = today.AddDays(90);
                break;
            default:
                Use("Hủy hợp đồng nháp", "Hủy nháp", txtLyDo);
                break;
        }
        Summary();
    }

    private void Use(string title, string save, params Control[] inputs)
    {
        Text = $"{title} • {detail.Contract.Code}";
        btnLuu.Text = save;
        btnLuu.IconSvg = null;
        if (action is ContractAction.Terminate or ContractAction.CancelDraft)
        {
            btnLuu.Type = AntdUI.TTypeMini.Error;
            btnHuy.Text = "Quay lại";
        }
        for (int row = 0; row < 9; row++)
        {
            var input = tlpTruong.GetControlFromPosition(1, row);
            if (input == null) continue;
            tlpTruong.GetControlFromPosition(0, row)!.Visible = input.Visible = inputs.Contains(input);
        }
    }

    // Thu gọn chiều cao theo số ô đang hiện.
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        int right = btnLuu.Right;
        btnLuu.Width = Math.Max(btnLuu.Width, TextRenderer.MeasureText(btnLuu.Text, Font).Width + LogicalToDeviceUnits(36));
        btnLuu.Left = right - btnLuu.Width;
        btnHuy.Left = btnLuu.Left - btnHuy.Width - LogicalToDeviceUnits(3);
        btnHuy.Top = btnLuu.Top = tlpTruong.Top + tlpTruong.PreferredSize.Height + LogicalToDeviceUnits(14);
        ClientSize = new Size(ClientSize.Width, btnLuu.Bottom + LogicalToDeviceUnits(16));
    }

    private void Summary()
    {
        var c = detail.Contract;
        string who = $"{detail.Summary.TenantName} • phòng {detail.Room.Code}";
        lblTomTat.Text = action switch
        {
            ContractAction.Sign => $"{who}\n{c.StartDate:dd/MM/yyyy} – {c.EndDate:dd/MM/yyyy}, {c.Current.MonthlyRent:N0} ₫/tháng.\n" +
                "Nếu khách chưa ở, làm Nhận phòng sau khi ký.",
            ContractAction.Renew => $"{who}\nHiện kết thúc {c.EndDate:dd/MM/yyyy}. " +
                $"Sau gia hạn: {ContractRules.EndDate(c.EndDate.AddDays(1), (int)numThang.Value):dd/MM/yyyy}.\nGiá mới tính từ {c.EndDate.AddDays(1):dd/MM/yyyy}.",
            ContractAction.Amend => $"{who}\nHóa đơn đã phát hành giữ nguyên.",
            ContractAction.AdjustPrice => $"{who}\nGiá mới nhất đang ghi: {c.Current.MonthlyRent:N0} ₫/tháng.\nHóa đơn đã phát hành giữ nguyên.",
            ContractAction.Terminate => $"{who}\nHợp đồng hết hiệu lực ngay khi lưu.\nKhách vẫn ở cho tới khi làm thủ tục Trả phòng.",
            _ => $"{who}\nBản nháp sẽ bị xóa. Lý do được lưu vào nhật ký."
        };
    }

    private async void btnLuu_Click(object? sender, EventArgs e)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = false;
        try
        {
            int id = detail.Contract.Id;
            var date = DateOnly.FromDateTime(dtpNgay.Value);
            var result = action switch
            {
                ContractAction.Sign => await service.ActivateAsync(id, date),
                ContractAction.Renew => await service.RenewAsync(id, new((int)numThang.Value, numGia.Value, txtLyDo.Text)),
                ContractAction.Amend => await service.AmendAsync(id, new(date, numPhi.Value, chkCoDinh.Checked, numDien.Value,
                    numNuoc.Value, (int)numNgayTT.Value, txtLyDo.Text)),
                ContractAction.AdjustPrice => await service.AdjustPriceAsync(id, date, numGia.Value, txtLyDo.Text),
                ContractAction.Terminate => await service.TerminateAsync(id, date, txtLyDo.Text),
                _ => await service.CancelDraftAsync(id, txtLyDo.Text)
            };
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
