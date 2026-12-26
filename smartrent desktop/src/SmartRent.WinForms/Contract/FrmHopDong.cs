namespace SmartRent.WinForms;

// Lập mới hoặc sửa hợp đồng nháp. Nháp chưa tạo công nợ và chưa gán phòng.
public partial class FrmHopDong : Form
{
    private readonly IContractService service = null!;
    private readonly ContractDetail? draft;
    private readonly ContractPreview? preview;
    /// <summary>Bản nháp vừa lập, để màn hình gọi mở luôn bản in.</summary>
    internal int? SavedId { get; private set; }
    internal int SavedTenant { get; private set; }
    private IReadOnlyList<TenantOption> tenants = [];
    private IReadOnlyList<RoomOption> rooms = [];
    private bool loading;

    public FrmHopDong()
    {
        InitializeComponent();
        FormClosing += (_, e) => e.Cancel = !btnLuu.Enabled && DialogResult != DialogResult.OK;
    }

    // tenantId, roomId: điền sẵn cho khách đang ở nhưng chưa có hợp đồng.
    internal FrmHopDong(IContractService contracts, IOccupancyService stays, int? propertyId,
        ContractDetail? edit = null, int? tenantId = null, int? roomId = null, ContractPreview? preview = null) : this()
    {
        this.preview = preview;
        btnXem.Visible = preview != null;
        service = contracts;
        draft = edit;
        Text = edit == null ? "Lập hợp đồng nháp" : $"Sửa hợp đồng nháp {edit.Contract.Code}";
        tenants = stays.GetTenantOptions();
        rooms = stays.GetRoomOptions(edit == null && roomId == null ? propertyId : null);

        loading = true;
        cboKhach.Choices(tenants.Select(t => new LookupItem(t.Id, t.BlockReason == null ? t.Display : $"{t.Display} · {t.BlockReason}")),
            edit?.Contract.TenantId ?? tenantId);
        LoadRooms(edit?.Contract.RoomId ?? roomId);
        memDieuKhoan.Text = (edit?.Contract.Terms ?? contracts.DefaultTerms).ReplaceLineEndings();
        if (edit != null)
        {
            var v = edit.Contract.Original;
            dtpNgay.Value = v.StartDate.ToDateTime(TimeOnly.MinValue);
            numThang.Value = Math.Clamp(v.DurationMonths, 1, 60);
            numGia.Value = v.MonthlyRent;
            numCoc.Value = v.Deposit;
            numPhi.Value = v.ServiceFee;
            numNgayTT.Value = v.PaymentDay;
            chkCoDinh.Checked = v.FixUtilityPrices;
            numDien.Value = v.ElectricityPrice;
            numNuoc.Value = v.WaterPrice;
            txtGhiChu.Text = v.Note ?? "";
        }
        loading = false;
        if (edit == null) Suggest();
        ShowEnd();
        numDien.Enabled = numNuoc.Enabled = chkCoDinh.Checked;

        cboKhach.SelectedIndexChanged += (_, _) => { LoadRooms(null); Suggest(); };
        cboPhong.SelectedIndexChanged += (_, _) => Suggest();
        dtpNgay.ValueChanged += (_, _) => ShowEnd();
        numThang.ValueChanged += (_, _) => ShowEnd();
        chkCoDinh.CheckedChanged += (_, _) =>
        {
            numDien.Enabled = numNuoc.Enabled = chkCoDinh.Checked;
            if (chkCoDinh.Checked && numDien.Value == 0 && numNuoc.Value == 0) SuggestUtilities();
        };
    }

    private DateOnly Start => DateOnly.FromDateTime(dtpNgay.Selected);

    // Khách đang ở chỉ lập được hợp đồng cho phòng của mình; khách khác chọn trong các phòng trống.
    private void LoadRooms(int? selected)
    {
        var tenant = tenants.FirstOrDefault(t => t.Id == (cboKhach.SelectedItem as LookupItem)?.Id);
        bool before = loading;
        loading = true;
        cboPhong.Choices(rooms.Where(r => tenant?.RoomId is { } home ? r.Id == home : r.Selectable || r.Id == selected)
            .Select(r => new LookupItem(r.Id, r.Display)), selected);
        loading = before;
    }

    private void Suggest()
    {
        if (loading || cboPhong.SelectedIndex < 0) return;
        var d = service.GetDefaults(cboPhong.Key(), Start);
        numGia.Value = d.MonthlyRent;
        numCoc.Value = d.Deposit;
        numPhi.Value = d.ServiceFee;
        numNgayTT.Value = d.PaymentDay;
        lblGoiY.Text = d.PriceNote;
        SuggestUtilities();
    }

    private void SuggestUtilities()
    {
        if (cboPhong.SelectedIndex < 0) return;
        var d = service.GetDefaults(cboPhong.Key(), Start);
        numDien.Value = d.ElectricityPrice;
        numNuoc.Value = d.WaterPrice;
    }

    private void ShowEnd() => lblKetThuc.Text = $"Kết thúc ngày {ContractRules.EndDate(Start, (int)numThang.Value):dd/MM/yyyy}";

    private async void btnLuu_Click(object? sender, EventArgs e)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = false;
        try
        {
            var input = Entered();
            OperationResult result;
            if (draft == null)
            {
                var created = await service.CreateDraftAsync(input);
                if (created.Success) SavedId = created.Value;
                SavedTenant = input.TenantId;
                result = created;
            }
            else result = await service.UpdateDraftAsync(draft.Contract.Id, input);
            if (result.Success) DialogResult = DialogResult.OK;
            else MessageBox.Show(this, result.ErrorSummary, Text);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
        finally { btnLuu.Enabled = true; }
    }

    private ContractDraftInput Entered()
    {
        int months = (int)numThang.Value;
        var start = DateOnly.FromDateTime(dtpNgay.Value);
        var terms = new ContractTermsInput(start, months, ContractRules.EndDate(start, months), numGia.Value, numCoc.Value, numPhi.Value,
            chkCoDinh.Checked, numDien.Value, numNuoc.Value, (int)numNgayTT.Value, txtGhiChu.Text);
        return new(cboKhach.Key(), cboPhong.Key(), terms, memDieuKhoan.Text, draft?.Contract.Files ?? []);
    }

    // Xem bản in theo đúng những gì đang nhập, chưa lưu gì.
    private async void btnXem_Click(object? sender, EventArgs e)
    {
        if (!btnLuu.Enabled) return;
        btnLuu.Enabled = btnXem.Enabled = false;
        try
        {
            var input = Entered();
            await preview!(() => service.PreviewDocumentAsync(input, draft?.Contract.Id), input.TenantId);
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, Text); }
        finally { btnLuu.Enabled = btnXem.Enabled = true; }
    }

    private void btnHuy_Click(object? sender, EventArgs e)
    {
        DialogResult = DialogResult.Cancel;
    }
}
