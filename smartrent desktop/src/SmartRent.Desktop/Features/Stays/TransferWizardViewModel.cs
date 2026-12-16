using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Components.Forms;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Stays;

/// <summary>
/// Chuyển phòng 7 bước: lưu trú → phòng mới → ngày &amp; chốt phòng cũ → chỉ số phòng mới → hợp đồng mới → cọc &amp; quyết toán phòng cũ → xác nhận.
/// Phòng cũ được chốt hóa đơn tới ngày trước ngày chuyển; tiền cọc chuyển nguyên sang đợt ở mới (sổ cọc ghi chuyển đi/chuyển đến);
/// hợp đồng cũ thanh lý, hợp đồng mới liên kết hợp đồng cũ.
/// </summary>
public sealed partial class TransferWizardViewModel : WizardPageViewModel
{
    private readonly IOccupancyService _stays;
    private readonly IClock _clock;
    private bool _loading;

    public TransferWizardViewModel(IOccupancyService stays, IClock clock, INavigationService navigation, IDialogService dialogs, IToastService toast)
        : base(navigation, dialogs, toast)
    {
        _stays = stays;
        _clock = clock;
        Title = "Chuyển phòng";
        DefineSteps(
            ("Lưu trú", "Chọn khách đang ở cần chuyển phòng."),
            ("Phòng mới", "Phòng Còn trống, đủ sức chứa cho số người đang ở."),
            ("Chốt phòng cũ", "Ngày chuyển, chỉ số chốt và phí phát sinh của phòng cũ."),
            ("Bàn giao phòng mới", "Chỉ số điện, nước khi nhận phòng mới."),
            ("Hợp đồng mới", "Hợp đồng cho phòng mới — hợp đồng cũ sẽ được thanh lý và liên kết."),
            ("Cọc & quyết toán", "Hóa đơn chốt phòng cũ, tiền cọc chuyển sang phòng mới, trạng thái phòng cũ."),
            ("Xác nhận", "Kiểm tra lại trước khi ghi nhận."));
        Charges.CollectionChanged += OnRowsChanged;
    }

    public ObservableCollection<OccupancyInfo> Stays { get; } = [];
    public ObservableCollection<RoomOption> Rooms { get; } = [];
    public ObservableCollection<ChargeRow> Charges { get; } = [];
    public IReadOnlyList<EnumOption<PaymentMethod>> Methods => EnumOptions.CashMethods;
    public IReadOnlyList<EnumOption<RoomStatus>> RoomStatuses => EnumOptions.RoomStatusesAfterCheckOut;
    public IReadOnlyList<int> Durations => DurationPresets.Months;
    public override string FinishText => "Xác nhận chuyển phòng";

    [ObservableProperty] public partial OccupancyInfo? SelectedStay { get; set; }
    [ObservableProperty] public partial RoomOption? TargetRoom { get; set; }
    [ObservableProperty] public partial DateTime? TransferDate { get; set; }
    [ObservableProperty] public partial decimal OldLastElectricity { get; set; }
    [ObservableProperty] public partial decimal OldLastWater { get; set; }
    [ObservableProperty] public partial decimal? OldElectricity { get; set; }
    [ObservableProperty] public partial decimal? OldWater { get; set; }
    [ObservableProperty] public partial decimal NewLastElectricity { get; set; }
    [ObservableProperty] public partial decimal NewLastWater { get; set; }
    [ObservableProperty] public partial decimal? NewElectricity { get; set; }
    [ObservableProperty] public partial decimal? NewWater { get; set; }
    [ObservableProperty] public partial int DurationMonths { get; set; } = 12;
    [ObservableProperty] public partial DateTime? EndDate { get; set; }
    [ObservableProperty] public partial decimal? MonthlyRent { get; set; }
    [ObservableProperty] public partial decimal? Deposit { get; set; }
    [ObservableProperty] public partial decimal? ServiceFee { get; set; }
    [ObservableProperty] public partial int PaymentDay { get; set; } = 5;
    [ObservableProperty] public partial string? PriceNote { get; set; }
    [ObservableProperty] public partial decimal? AdditionalDeposit { get; set; } = 0;
    [ObservableProperty] public partial EnumOption<PaymentMethod>? DepositMethod { get; set; }
    [ObservableProperty] public partial EnumOption<RoomStatus>? OldRoomStatus { get; set; }
    [ObservableProperty] public partial string? OldRoomStatusNote { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial SettlementPreview? Preview { get; set; }

    public bool NeedsStatusNote => OldRoomStatus?.Value == RoomStatus.Maintenance;
    public decimal DepositShortfall => Math.Max(0, (Deposit ?? 0) - (Preview?.DepositHeld ?? 0) - (AdditionalDeposit ?? 0));

    protected override bool IsWizardDerived(string propertyName) => propertyName is nameof(Preview) or nameof(NeedsStatusNote) or nameof(DepositShortfall)
        or nameof(OldLastElectricity) or nameof(OldLastWater) or nameof(NewLastElectricity) or nameof(NewLastWater) or nameof(PriceNote);

    protected override async Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        if (isBack) return;
        StopTracking();
        _loading = true;
        State = ViewState.Loading;
        var list = await _stays.GetListAsync(new OccupancyQuery(Status: OccupancyStatus.Active, PageSize: 200, SortBy: "Room"));
        Stays.Clear();
        foreach (var s in list.Items) Stays.Add(s);
        TransferDate = _clock.Today.ToDateTime(TimeOnly.MinValue);
        DepositMethod = Methods.First(m => m.Value == PaymentMethod.BankTransfer);
        OldRoomStatus = RoomStatuses[0];
        _loading = false;
        if (parameter is int occupancyId)
        {
            SelectedStay = Stays.FirstOrDefault(s => s.OccupancyId == occupancyId);
            if (SelectedStay is not null) CurrentStep = 1;
        }
        State = ViewState.Loaded;
        StartTracking();
    }

    partial void OnSelectedStayChanged(OccupancyInfo? value)
    {
        Rooms.Clear();
        if (value is null) return;
        Title = $"Chuyển phòng · {value.TenantName}";
        foreach (var r in _stays.GetRoomOptions(excludeRoomId: value.RoomId).Where(r => r.Selectable && r.Capacity >= value.OccupantCount)) Rooms.Add(r);
        var old = _stays.GetRoomHandover(value.RoomId, _clock.Today);
        OldLastElectricity = old.LastElectricity;
        OldLastWater = old.LastWater;
        OldElectricity = old.LastElectricity;
        OldWater = old.LastWater;
        if (_loading) return;
        TargetRoom = null;
    }

    partial void OnTargetRoomChanged(RoomOption? value)
    {
        if (value is null) return;
        var handover = _stays.GetRoomHandover(value.Id, _clock.Today);
        NewLastElectricity = handover.LastElectricity;
        NewLastWater = handover.LastWater;
        NewElectricity = handover.LastElectricity;
        NewWater = handover.LastWater;
        MonthlyRent = handover.Defaults.MonthlyRent;
        Deposit = handover.Defaults.Deposit;
        ServiceFee = handover.Defaults.ServiceFee;
        PaymentDay = handover.Defaults.PaymentDay;
        PriceNote = handover.Defaults.PriceNote;
        RecalculateEnd();
    }

    partial void OnTransferDateChanged(DateTime? value) => RecalculateEnd();
    partial void OnDurationMonthsChanged(int value) => RecalculateEnd();
    partial void OnOldRoomStatusChanged(EnumOption<RoomStatus>? value) => OnPropertyChanged(nameof(NeedsStatusNote));
    partial void OnAdditionalDepositChanged(decimal? value) => OnPropertyChanged(nameof(DepositShortfall));
    partial void OnDepositChanged(decimal? value) => OnPropertyChanged(nameof(DepositShortfall));
    partial void OnPreviewChanged(SettlementPreview? value) => OnPropertyChanged(nameof(DepositShortfall));

    private void RecalculateEnd()
    {
        if (TransferDate is { } s && DurationMonths is >= 1 and <= 60)
            EndDate = ContractRules.EndDate(DateOnly.FromDateTime(s), DurationMonths).ToDateTime(TimeOnly.MinValue);
    }

    private void OnRowsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null) foreach (INotifyPropertyChanged item in e.NewItems) item.PropertyChanged += OnRowChanged;
        if (e.OldItems is not null) foreach (INotifyPropertyChanged item in e.OldItems) item.PropertyChanged -= OnRowChanged;
        MarkDirty();
    }

    private void OnRowChanged(object? sender, PropertyChangedEventArgs e) => MarkDirty();

    [RelayCommand] private void SetDuration(int months) => DurationMonths = months;
    [RelayCommand] private void AddCharge() => Charges.Add(new ChargeRow());
    [RelayCommand] private void RemoveCharge(ChargeRow? row) { if (row is not null) Charges.Remove(row); }

    private TransferInput? BuildInput() => SelectedStay is null || TargetRoom is null || TransferDate is null || EndDate is null ? null : new TransferInput(
        SelectedStay.OccupancyId, TargetRoom.Id, DateOnly.FromDateTime(TransferDate.Value), OldElectricity ?? 0, OldWater ?? 0, NewElectricity ?? 0, NewWater ?? 0,
        Charges.Where(c => (c.Amount ?? 0) > 0).Select(c => c.ToLine()).ToList(),
        new ContractTermsInput(DateOnly.FromDateTime(TransferDate.Value), DurationMonths, DateOnly.FromDateTime(EndDate.Value), MonthlyRent ?? 0, Deposit ?? 0,
            ServiceFee ?? 0, false, 0, 0, PaymentDay, $"Chuyển từ phòng {SelectedStay.RoomCode}"),
        AdditionalDeposit ?? 0, DepositMethod?.Value ?? PaymentMethod.Cash, OldRoomStatus?.Value ?? RoomStatus.Available, OldRoomStatusNote, Note);

    protected override Task OnStepEnteredAsync(int index)
    {
        if (index >= 5 && BuildInput() is { } input)
        {
            try { Preview = _stays.PreviewTransfer(input); }
            catch (Exception ex) { Toast.Error("Không tính được quyết toán phòng cũ", ex.Message); }
        }
        return Task.CompletedTask;
    }

    protected override bool ValidateStep(int index)
    {
        var today = _clock.Today;
        switch (index)
        {
            case 0:
                SetError(nameof(SelectedStay), SelectedStay is null ? "Vui lòng chọn lưu trú." : null);
                break;
            case 1:
                SetError(nameof(TargetRoom), TargetRoom is null ? "Vui lòng chọn phòng mới." : null);
                break;
            case 2:
                SetError(nameof(TransferDate), TransferDate is null ? "Vui lòng chọn ngày chuyển."
                    : DateOnly.FromDateTime(TransferDate.Value) > today ? "Chỉ ghi nhận chuyển phòng đã diễn ra (≤ hôm nay)."
                    : SelectedStay is { } s && DateOnly.FromDateTime(TransferDate.Value) <= s.CheckInDate ? "Ngày chuyển phải sau ngày nhận phòng hiện tại." : null);
                SetError(nameof(OldElectricity), OldElectricity is null || OldElectricity < OldLastElectricity ? $"Chỉ số điện ≥ {Money.FormatNumber(OldLastElectricity)}." : null);
                SetError(nameof(OldWater), OldWater is null || OldWater < OldLastWater ? $"Chỉ số nước ≥ {Money.FormatNumber(OldLastWater)}." : null);
                SetError(nameof(Charges), Charges.Any(c => (c.Amount ?? 0) > 0 && string.IsNullOrWhiteSpace(c.Description)) ? "Phí phát sinh cần ghi nội dung." : null);
                break;
            case 3:
                SetError(nameof(NewElectricity), NewElectricity is null || NewElectricity < NewLastElectricity ? $"Chỉ số điện ≥ {Money.FormatNumber(NewLastElectricity)}." : null);
                SetError(nameof(NewWater), NewWater is null || NewWater < NewLastWater ? $"Chỉ số nước ≥ {Money.FormatNumber(NewLastWater)}." : null);
                break;
            case 4:
                SetError(nameof(DurationMonths), Validators.Range(DurationMonths, 1, 60, "thời hạn (tháng)"));
                SetError(nameof(EndDate), EndDate is null ? "Vui lòng chọn ngày kết thúc." : TransferDate is { } t && EndDate <= t ? "Ngày kết thúc phải sau ngày bắt đầu." : null);
                SetError(nameof(MonthlyRent), Validators.Positive(MonthlyRent, "giá thuê"));
                SetError(nameof(Deposit), Validators.NonNegative(Deposit, "tiền cọc"));
                SetError(nameof(ServiceFee), Validators.NonNegative(ServiceFee, "phí dịch vụ"));
                SetError(nameof(PaymentDay), Validators.Range(PaymentDay, 1, 28, "ngày thanh toán"));
                break;
            case 5:
                SetError(nameof(AdditionalDeposit), Validators.NonNegative(AdditionalDeposit, "tiền cọc nộp thêm"));
                SetError(nameof(OldRoomStatusNote), NeedsStatusNote && string.IsNullOrWhiteSpace(OldRoomStatusNote) ? "Vui lòng ghi lý do bảo trì phòng cũ." : null);
                break;
        }
        return !HasErrors;
    }

    protected override async Task<OperationResult> SubmitAsync(CancellationToken ct) => await _stays.TransferAsync(BuildInput()!, ct);

    protected override Task OnSavedAsync(OperationResult result) =>
        TargetRoom is { } room ? Navigation.NavigateAsync(PageKey.RoomDetail, room.Id, replace: true) : base.OnSavedAsync(result);
}
