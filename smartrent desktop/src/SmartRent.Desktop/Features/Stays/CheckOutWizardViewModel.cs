using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Components.Forms;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Stays;

/// <summary>
/// Trả phòng 9 bước: lưu trú → ngày → chỉ số chốt → kiểm kê tài sản → phí phát sinh → quyết toán → tiền cọc → hợp đồng &amp; phòng → xác nhận.
/// Bảng quyết toán tính bằng cùng công thức tính tiền của ứng dụng; cấn trừ cọc là giao dịch riêng, không phải tiền thu mới.
/// Trả phòng không tự thanh lý hợp đồng — người dùng chọn rõ.
/// </summary>
public sealed partial class CheckOutWizardViewModel : WizardPageViewModel
{
    private readonly IOccupancyService _stays;
    private readonly IClock _clock;
    private bool _loading;

    public CheckOutWizardViewModel(IOccupancyService stays, IClock clock, INavigationService navigation, IDialogService dialogs, IToastService toast)
        : base(navigation, dialogs, toast)
    {
        _stays = stays;
        _clock = clock;
        Title = "Trả phòng";
        DefineSteps(
            ("Lưu trú", "Chọn khách/phòng đang ở cần làm thủ tục trả phòng."),
            ("Ngày trả phòng", "Ngày khách bàn giao phòng (không ghi nhận trước cho ngày tương lai)."),
            ("Chỉ số chốt", "Chỉ số điện, nước khi bàn giao — dùng tính tiền kỳ cuối và làm chỉ số cũ cho người ở sau."),
            ("Tài sản", "Kiểm kê tài sản trong phòng; ghi chú tài sản thiếu/hư hỏng."),
            ("Phí phát sinh", "Hư hỏng, vệ sinh... đưa vào hóa đơn quyết toán."),
            ("Quyết toán", "Hóa đơn quyết toán và các hóa đơn còn nợ của đợt ở."),
            ("Tiền cọc", "Cấn trừ cọc vào công nợ, hoàn phần còn lại."),
            ("Hợp đồng & phòng", "Thanh lý hợp đồng (tùy chọn) và trạng thái phòng sau khi trả."),
            ("Xác nhận", "Kiểm tra lại trước khi ghi nhận."));
        foreach (var collection in new INotifyCollectionChanged[] { Assets, Charges }) collection.CollectionChanged += OnRowsChanged;
    }

    public ObservableCollection<OccupancyInfo> Stays { get; } = [];
    public ObservableCollection<AssetCheckRow> Assets { get; } = [];
    public ObservableCollection<ChargeRow> Charges { get; } = [];
    public IReadOnlyList<EnumOption<AssetCondition>> Conditions => EnumOptions.AssetConditions;
    public IReadOnlyList<EnumOption<PaymentMethod>> Methods => EnumOptions.CashMethods;
    public IReadOnlyList<EnumOption<RoomStatus>> RoomStatuses => EnumOptions.RoomStatusesAfterCheckOut;
    public override string FinishText => "Xác nhận trả phòng";

    [ObservableProperty] public partial OccupancyInfo? SelectedStay { get; set; }
    [ObservableProperty] public partial CheckOutContext? Context { get; set; }
    [ObservableProperty] public partial DateTime? CheckOutDate { get; set; }
    [ObservableProperty] public partial decimal? ElectricityReading { get; set; }
    [ObservableProperty] public partial decimal? WaterReading { get; set; }
    [ObservableProperty] public partial SettlementPreview? Preview { get; set; }
    [ObservableProperty] public partial bool OffsetDeposit { get; set; } = true;
    [ObservableProperty] public partial bool RefundNow { get; set; } = true;
    [ObservableProperty] public partial EnumOption<PaymentMethod>? RefundMethod { get; set; }
    [ObservableProperty] public partial bool TerminateContract { get; set; } = true;
    [ObservableProperty] public partial EnumOption<RoomStatus>? RoomStatusAfter { get; set; }
    [ObservableProperty] public partial string? RoomStatusNote { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }

    public bool HasContract => Context?.Contract is not null;
    public bool NeedsStatusNote => RoomStatusAfter?.Value == RoomStatus.Maintenance;
    public decimal LastElectricity => Context?.Handover.LastElectricity ?? 0;
    public decimal LastWater => Context?.Handover.LastWater ?? 0;

    protected override bool IsWizardDerived(string propertyName) => propertyName is nameof(Context) or nameof(Preview) or nameof(HasContract)
        or nameof(NeedsStatusNote) or nameof(LastElectricity) or nameof(LastWater);

    protected override async Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        if (isBack) return;
        StopTracking();
        _loading = true;
        State = ViewState.Loading;
        var list = await _stays.GetListAsync(new OccupancyQuery(Status: OccupancyStatus.Active, PageSize: 200, SortBy: "Room"));
        Stays.Clear();
        foreach (var s in list.Items) Stays.Add(s);
        CheckOutDate = _clock.Today.ToDateTime(TimeOnly.MinValue);
        RefundMethod = Methods.First(m => m.Value == PaymentMethod.BankTransfer);
        RoomStatusAfter = RoomStatuses[0];
        _loading = false;
        if (parameter is int occupancyId)
        {
            SelectedStay = Stays.FirstOrDefault(s => s.OccupancyId == occupancyId);
            if (SelectedStay is null) Toast.Warning("Không tìm thấy lưu trú đang hiệu lực", "Khách có thể đã trả phòng hoặc nằm ngoài phạm vi được phân quyền.");
        }
        if (SelectedStay is not null)
        {
            await LoadContextAsync();
            CurrentStep = 1;
        }
        State = ViewState.Loaded;
        StartTracking();
    }

    partial void OnSelectedStayChanged(OccupancyInfo? value)
    {
        if (!_loading) _ = LoadContextAsync();
    }

    private async Task LoadContextAsync()
    {
        Assets.Clear();
        Context = SelectedStay is null ? null : await _stays.GetCheckOutContextAsync(SelectedStay.OccupancyId);
        if (Context is null) return;
        Title = $"Trả phòng {Context.Occupancy.RoomCode}";
        ElectricityReading = Context.Handover.LastElectricity;
        WaterReading = Context.Handover.LastWater;
        foreach (var a in Context.Handover.Assets) Assets.Add(AssetCheckRow.From(a));
        TerminateContract = Context.Contract is not null;
        foreach (var name in new[] { nameof(HasContract), nameof(LastElectricity), nameof(LastWater) }) OnPropertyChanged(name);
    }

    partial void OnRoomStatusAfterChanged(EnumOption<RoomStatus>? value) => OnPropertyChanged(nameof(NeedsStatusNote));
    partial void OnOffsetDepositChanged(bool value) => RefreshPreview();

    private void OnRowsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null) foreach (INotifyPropertyChanged item in e.NewItems) item.PropertyChanged += OnRowChanged;
        if (e.OldItems is not null) foreach (INotifyPropertyChanged item in e.OldItems) item.PropertyChanged -= OnRowChanged;
        MarkDirty();
    }

    private void OnRowChanged(object? sender, PropertyChangedEventArgs e) => MarkDirty();

    [RelayCommand] private void AddCharge() => Charges.Add(new ChargeRow());
    [RelayCommand] private void RemoveCharge(ChargeRow? row) { if (row is not null) Charges.Remove(row); }

    protected override Task OnStepEnteredAsync(int index)
    {
        if (index >= 5) RefreshPreview();
        return Task.CompletedTask;
    }

    private CheckOutInput? BuildInput() => SelectedStay is null || CheckOutDate is null ? null : new CheckOutInput(
        SelectedStay.OccupancyId, DateOnly.FromDateTime(CheckOutDate.Value), ElectricityReading ?? 0, WaterReading ?? 0,
        Assets.Select(a => a.ToItem()).ToList(), Charges.Where(c => (c.Amount ?? 0) > 0).Select(c => c.ToLine()).ToList(),
        OffsetDeposit, RefundNow, RefundMethod?.Value ?? PaymentMethod.Cash, TerminateContract && HasContract,
        RoomStatusAfter?.Value ?? RoomStatus.Available, RoomStatusNote, Note);

    private void RefreshPreview()
    {
        if (BuildInput() is not { } input) return;
        try
        {
            Preview = _stays.PreviewCheckOut(input);
        }
        catch (Exception ex)
        {
            Toast.Error("Không tính được bảng quyết toán", ex.Message);
        }
    }

    protected override bool ValidateStep(int index)
    {
        switch (index)
        {
            case 0:
                SetError(nameof(SelectedStay), SelectedStay is null ? "Vui lòng chọn lưu trú cần trả phòng." : Context is null ? "Đang tải dữ liệu lưu trú…" : null);
                break;
            case 1:
                var today = _clock.Today;
                SetError(nameof(CheckOutDate), CheckOutDate is null ? "Vui lòng chọn ngày trả phòng."
                    : DateOnly.FromDateTime(CheckOutDate.Value) > today ? "Chỉ ghi nhận trả phòng đã diễn ra (≤ hôm nay)."
                    : SelectedStay is { } s && DateOnly.FromDateTime(CheckOutDate.Value) < s.CheckInDate ? "Không được trước ngày nhận phòng." : null);
                break;
            case 2:
                SetError(nameof(ElectricityReading), ElectricityReading is null ? "Vui lòng nhập chỉ số điện."
                    : ElectricityReading < LastElectricity ? $"Không nhỏ hơn chỉ số gần nhất ({Money.FormatNumber(LastElectricity)})." : null);
                SetError(nameof(WaterReading), WaterReading is null ? "Vui lòng nhập chỉ số nước."
                    : WaterReading < LastWater ? $"Không nhỏ hơn chỉ số gần nhất ({Money.FormatNumber(LastWater)})." : null);
                break;
            case 3:
                SetError(nameof(Assets), Assets.Any(a => !a.Present && string.IsNullOrWhiteSpace(a.Note)) ? "Tài sản thiếu cần ghi chú." : null);
                break;
            case 4:
                SetError(nameof(Charges), Charges.Any(c => (c.Amount ?? 0) < 0) ? "Phí phát sinh không được âm."
                    : Charges.Any(c => (c.Amount ?? 0) > 0 && string.IsNullOrWhiteSpace(c.Description)) ? "Phí phát sinh cần ghi nội dung." : null);
                break;
            case 6:
                SetError(nameof(RefundMethod), RefundNow && Preview?.Refund > 0 && RefundMethod is null ? "Chọn hình thức hoàn cọc." : null);
                break;
            case 7:
                SetError(nameof(RoomStatusNote), NeedsStatusNote && string.IsNullOrWhiteSpace(RoomStatusNote) ? "Vui lòng ghi lý do bảo trì." : null);
                break;
        }
        return !HasErrors;
    }

    protected override Task<OperationResult> SubmitAsync(CancellationToken ct) => _stays.CheckOutAsync(BuildInput()!, ct);

    protected override Task OnSavedAsync(OperationResult result) =>
        SelectedStay is { } s ? Navigation.NavigateAsync(PageKey.RoomDetail, s.RoomId, replace: true) : base.OnSavedAsync(result);
}
