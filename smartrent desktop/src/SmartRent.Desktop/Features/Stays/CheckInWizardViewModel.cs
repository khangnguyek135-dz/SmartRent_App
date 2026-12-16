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
using SmartRent.Desktop.Features.Tenants;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Stays;

/// <summary>
/// Nhận phòng 8 bước: khách → phòng → ngày &amp; hợp đồng → tiền cọc → chỉ số công tơ → tài sản bàn giao → người ở cùng &amp; phí số lượng → xác nhận.
/// Chỉ ghi dữ liệu ở bước cuối (một thao tác: lưu trú, phòng “Đang thuê”, hợp đồng, sổ cọc, biên bản bàn giao).
/// </summary>
public sealed partial class CheckInWizardViewModel : WizardPageViewModel
{
    private readonly IOccupancyService _stays;
    private readonly IClock _clock;
    private bool _loading;

    public CheckInWizardViewModel(IOccupancyService stays, IClock clock, INavigationService navigation, IDialogService dialogs, IToastService toast)
        : base(navigation, dialogs, toast)
    {
        _stays = stays;
        _clock = clock;
        Title = "Nhận phòng";
        DefineSteps(
            ("Khách thuê", "Chọn hồ sơ khách sẽ nhận phòng. Khách chưa có hồ sơ: tạo ở mục Khách thuê trước."),
            ("Phòng", "Chỉ phòng Còn trống, không có người ở mới nhận khách. Phòng đang giữ chỗ sẽ chuyển sang “đã nhận phòng”."),
            ("Hợp đồng", "Ngày nhận phòng và hợp đồng: lập mới, dùng hợp đồng có sẵn, hoặc ghi nhận ở trước khi ký (sẽ bị đánh dấu thiếu hợp đồng)."),
            ("Tiền cọc", "Ghi nhận số tiền cọc thực nhận. Tiền cọc là khoản giữ hộ — không tính vào doanh thu."),
            ("Chỉ số công tơ", "Chỉ số điện, nước lúc bàn giao — dùng làm chỉ số đầu kỳ của khách."),
            ("Tài sản", "Kiểm kê tài sản trong phòng khi bàn giao."),
            ("Người ở & phí", "Người ở cùng (trong sức chứa phòng) và số lượng cho phí tính theo số lượng."),
            ("Xác nhận", "Kiểm tra lại toàn bộ thông tin trước khi ghi nhận."));
        foreach (var collection in new INotifyCollectionChanged[] { CoResidents, Assets, QuantityFees }) collection.CollectionChanged += OnRowsChanged;
    }

    public ObservableCollection<TenantOption> Tenants { get; } = [];
    public ObservableCollection<RoomOption> Rooms { get; } = [];
    public ObservableCollection<DraftContractOption> ExistingContracts { get; } = [];
    public ObservableCollection<AssetCheckRow> Assets { get; } = [];
    public ObservableCollection<CoResidentRow> CoResidents { get; } = [];
    public ObservableCollection<FeeQuantityRow> QuantityFees { get; } = [];
    public IReadOnlyList<EnumOption<AssetCondition>> Conditions => EnumOptions.AssetConditions;
    public IReadOnlyList<EnumOption<PaymentMethod>> Methods => EnumOptions.CashMethods;
    public IReadOnlyList<int> Durations => DurationPresets.Months;
    public IReadOnlyList<string> Relationships { get; } = ["Vợ/chồng", "Con", "Bố/mẹ", "Anh/chị/em", "Người thân", "Bạn cùng phòng"];
    public override string FinishText => "Xác nhận nhận phòng";
    public int UnavailableRooms { get; private set; }

    [ObservableProperty] public partial TenantOption? SelectedTenant { get; set; }
    [ObservableProperty] public partial RoomOption? SelectedRoom { get; set; }
    [ObservableProperty] public partial DateTime? CheckInDate { get; set; }
    [ObservableProperty] public partial ContractMode Mode { get; set; } = ContractMode.CreateNew;
    [ObservableProperty] public partial DraftContractOption? SelectedContract { get; set; }
    [ObservableProperty] public partial DateTime? StartDate { get; set; }
    [ObservableProperty] public partial int DurationMonths { get; set; } = 12;
    [ObservableProperty] public partial DateTime? EndDate { get; set; }
    [ObservableProperty] public partial decimal? MonthlyRent { get; set; }
    [ObservableProperty] public partial decimal? Deposit { get; set; }
    [ObservableProperty] public partial decimal? ServiceFee { get; set; }
    [ObservableProperty] public partial int PaymentDay { get; set; } = 5;
    [ObservableProperty] public partial bool FixUtilityPrices { get; set; }
    [ObservableProperty] public partial decimal? ElectricityPrice { get; set; }
    [ObservableProperty] public partial decimal? WaterPrice { get; set; }
    [ObservableProperty] public partial DateTime? SignedOn { get; set; }
    [ObservableProperty] public partial string? ContractNote { get; set; }
    [ObservableProperty] public partial string? PriceNote { get; set; }
    [ObservableProperty] public partial decimal? DepositReceived { get; set; }
    [ObservableProperty] public partial EnumOption<PaymentMethod>? DepositMethod { get; set; }
    [ObservableProperty] public partial decimal LastElectricity { get; set; }
    [ObservableProperty] public partial decimal LastWater { get; set; }
    [ObservableProperty] public partial decimal? ElectricityReading { get; set; }
    [ObservableProperty] public partial decimal? WaterReading { get; set; }
    [ObservableProperty] public partial int Capacity { get; set; } = 1;
    [ObservableProperty] public partial string? ReservationText { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }

    public bool HasExistingContracts => ExistingContracts.Count > 0;
    public bool IsCreateNew => Mode == ContractMode.CreateNew;
    public bool IsUseExisting => Mode == ContractMode.UseExisting;
    public bool IsNoContract => Mode == ContractMode.None;
    public decimal DepositRequired => Mode switch
    {
        ContractMode.CreateNew => Deposit ?? 0,
        ContractMode.UseExisting => SelectedContract?.Deposit ?? 0,
        _ => SelectedRoom?.Deposit ?? 0
    };
    public decimal DepositShortfall => Math.Max(0, DepositRequired - (DepositReceived ?? 0));
    public int OccupantCount => 1 + CoResidents.Count;
    public string ContractSummary => Mode switch
    {
        ContractMode.CreateNew => StartDate is { } s && EndDate is { } e
            ? $"Hợp đồng mới {DurationMonths} tháng · {DateFormats.Date(DateOnly.FromDateTime(s))} – {DateFormats.Date(DateOnly.FromDateTime(e))} · {Money.Format(MonthlyRent ?? 0)}/tháng"
            : "Hợp đồng mới",
        ContractMode.UseExisting => SelectedContract?.Display ?? "Chưa chọn hợp đồng",
        _ => "Chưa ký hợp đồng — sẽ hiển thị cảnh báo “thiếu hợp đồng”"
    };

    protected override bool IsWizardDerived(string propertyName) => propertyName is nameof(IsCreateNew) or nameof(IsUseExisting) or nameof(IsNoContract)
        or nameof(DepositRequired) or nameof(DepositShortfall) or nameof(OccupantCount) or nameof(ContractSummary) or nameof(PriceNote)
        or nameof(LastElectricity) or nameof(LastWater) or nameof(Capacity) or nameof(ReservationText) or nameof(HasExistingContracts);

    protected override async Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        if (isBack) return;
        StopTracking();
        _loading = true;
        State = ViewState.Loading;
        await Task.Yield();
        var args = parameter switch
        {
            int roomId => new CheckInArgs(roomId),
            TenantCheckInArgs t => new CheckInArgs(null, t.TenantId),
            CheckInArgs a => a,
            _ => new CheckInArgs()
        };
        Tenants.Clear();
        foreach (var t in _stays.GetTenantOptions().Where(t => t.Selectable)) Tenants.Add(t);
        Rooms.Clear();
        var rooms = _stays.GetRoomOptions();
        foreach (var r in rooms.Where(r => r.Selectable)) Rooms.Add(r);
        UnavailableRooms = rooms.Count(r => !r.Selectable);
        OnPropertyChanged(nameof(UnavailableRooms));

        var today = _clock.Today.ToDateTime(TimeOnly.MinValue);
        CheckInDate = today;
        SignedOn = today;
        DepositMethod = Methods.First(m => m.Value == PaymentMethod.BankTransfer);
        _loading = false;
        SelectedTenant = Tenants.FirstOrDefault(t => t.Id == args.TenantId);
        SelectedRoom = Rooms.FirstOrDefault(r => r.Id == args.RoomId);
        if (args.RoomId is { } rid && SelectedRoom is null)
        {
            var blocked = rooms.FirstOrDefault(r => r.Id == rid);
            if (blocked is not null) Toast.Warning($"Không nhận khách vào phòng {blocked.Code}", blocked.BlockReason);
        }
        if (SelectedTenant is not null) CurrentStep = SelectedRoom is null ? 1 : 2;
        else if (SelectedRoom is not null) CurrentStep = 0;
        State = ViewState.Loaded;
        StartTracking();
    }

    partial void OnSelectedTenantChanged(TenantOption? value)
    {
        if (!_loading) LoadExistingContracts();
        OnPropertyChanged(nameof(ContractSummary));
    }

    partial void OnSelectedRoomChanged(RoomOption? value)
    {
        if (_loading) return;
        Assets.Clear();
        QuantityFees.Clear();
        if (value is null) return;
        var handover = _stays.GetRoomHandover(value.Id, _clock.Today);
        LastElectricity = handover.LastElectricity;
        LastWater = handover.LastWater;
        ElectricityReading = handover.LastElectricity;
        WaterReading = handover.LastWater;
        Capacity = handover.Capacity;
        ReservationText = value.ReservationText;
        foreach (var a in handover.Assets) Assets.Add(AssetCheckRow.From(a));
        foreach (var f in handover.QuantityFees) QuantityFees.Add(new FeeQuantityRow(f) { Quantity = f.DefaultQuantity });
        var d = handover.Defaults;
        MonthlyRent = d.MonthlyRent;
        Deposit = d.Deposit;
        ServiceFee = d.ServiceFee;
        PaymentDay = d.PaymentDay;
        ElectricityPrice = d.ElectricityPrice;
        WaterPrice = d.WaterPrice;
        PriceNote = d.PriceNote;
        DepositReceived = d.Deposit;
        LoadExistingContracts();
        OnPropertyChanged(nameof(ContractSummary));
    }

    private void LoadExistingContracts()
    {
        ExistingContracts.Clear();
        if (SelectedTenant is null || SelectedRoom is null) return;
        foreach (var c in _stays.GetDraftContracts(SelectedTenant.Id, SelectedRoom.Id)) ExistingContracts.Add(c);
        SelectedContract = ExistingContracts.FirstOrDefault();
        OnPropertyChanged(nameof(HasExistingContracts));
        if (SelectedContract is not null) Mode = ContractMode.UseExisting;
    }

    partial void OnCheckInDateChanged(DateTime? value)
    {
        if (value is not null) StartDate = value;
    }

    partial void OnStartDateChanged(DateTime? value) => RecalculateEnd();
    partial void OnDurationMonthsChanged(int value) => RecalculateEnd();

    private void RecalculateEnd()
    {
        if (StartDate is { } s && DurationMonths is >= 1 and <= 60)
            EndDate = ContractRules.EndDate(DateOnly.FromDateTime(s), DurationMonths).ToDateTime(TimeOnly.MinValue);
        OnPropertyChanged(nameof(ContractSummary));
    }

    partial void OnModeChanged(ContractMode value)
    {
        foreach (var name in new[] { nameof(IsCreateNew), nameof(IsUseExisting), nameof(IsNoContract), nameof(DepositRequired), nameof(DepositShortfall), nameof(ContractSummary) })
            OnPropertyChanged(name);
        if (value == ContractMode.UseExisting && SelectedContract is { } c) DepositReceived ??= c.Deposit;
    }

    partial void OnSelectedContractChanged(DraftContractOption? value)
    {
        OnPropertyChanged(nameof(DepositRequired));
        OnPropertyChanged(nameof(DepositShortfall));
        OnPropertyChanged(nameof(ContractSummary));
    }

    partial void OnDepositChanged(decimal? value)
    {
        OnPropertyChanged(nameof(DepositRequired));
        OnPropertyChanged(nameof(DepositShortfall));
    }

    partial void OnDepositReceivedChanged(decimal? value) => OnPropertyChanged(nameof(DepositShortfall));
    partial void OnMonthlyRentChanged(decimal? value) => OnPropertyChanged(nameof(ContractSummary));

    private void OnRowsChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null) foreach (INotifyPropertyChanged item in e.NewItems) item.PropertyChanged += OnRowChanged;
        if (e.OldItems is not null) foreach (INotifyPropertyChanged item in e.OldItems) item.PropertyChanged -= OnRowChanged;
        OnPropertyChanged(nameof(OccupantCount));
        MarkDirty();
    }

    private void OnRowChanged(object? sender, PropertyChangedEventArgs e) => MarkDirty();

    [RelayCommand] private void SetMode(string? mode) { if (Enum.TryParse<ContractMode>(mode, out var m)) Mode = m; }
    [RelayCommand] private void SetDuration(int months) => DurationMonths = months;
    [RelayCommand] private void AddCoResident() => CoResidents.Add(new CoResidentRow());
    [RelayCommand] private void RemoveCoResident(CoResidentRow? row) { if (row is not null) CoResidents.Remove(row); }
    [RelayCommand] private Task CreateTenantAsync() => Navigation.NavigateAsync(PageKey.TenantEditor);

    protected override async Task OnStepEnteredAsync(int index)
    {
        if (index == 3 && DepositReceived is null) DepositReceived = DepositRequired;
        await Task.CompletedTask;
    }

    protected override bool ValidateStep(int index)
    {
        switch (index)
        {
            case 0:
                SetError(nameof(SelectedTenant), SelectedTenant is null ? "Vui lòng chọn khách thuê." : null);
                break;
            case 1:
                SetError(nameof(SelectedRoom), SelectedRoom is null ? "Vui lòng chọn phòng." : null);
                break;
            case 2:
                var today = _clock.Today;
                SetError(nameof(CheckInDate), CheckInDate is null ? "Vui lòng chọn ngày nhận phòng."
                    : DateOnly.FromDateTime(CheckInDate.Value) > today.AddDays(30) ? "Ngày nhận phòng tối đa 30 ngày tới."
                    : DateOnly.FromDateTime(CheckInDate.Value) < today.AddDays(-60) ? "Ngày nhận phòng quá xa trong quá khứ (tối đa 60 ngày)." : null);
                if (Mode == ContractMode.CreateNew)
                {
                    SetError(nameof(StartDate), StartDate is null ? "Vui lòng chọn ngày bắt đầu." : null);
                    SetError(nameof(EndDate), EndDate is null ? "Vui lòng chọn ngày kết thúc."
                        : StartDate is { } s && EndDate <= s ? "Ngày kết thúc phải sau ngày bắt đầu." : null);
                    SetError(nameof(DurationMonths), Validators.Range(DurationMonths, 1, 60, "thời hạn (tháng)"));
                    SetError(nameof(MonthlyRent), Validators.Positive(MonthlyRent, "giá thuê"));
                    SetError(nameof(Deposit), Validators.NonNegative(Deposit, "tiền cọc"));
                    SetError(nameof(ServiceFee), Validators.NonNegative(ServiceFee, "phí dịch vụ"));
                    SetError(nameof(PaymentDay), Validators.Range(PaymentDay, 1, 28, "ngày thanh toán"));
                    if (FixUtilityPrices)
                    {
                        SetError(nameof(ElectricityPrice), Validators.Positive(ElectricityPrice, "giá điện"));
                        SetError(nameof(WaterPrice), Validators.Positive(WaterPrice, "giá nước"));
                    }
                    SetError(nameof(SignedOn), SignedOn is { } so && DateOnly.FromDateTime(so) > today ? "Ngày ký không được ở tương lai." : null);
                }
                else if (Mode == ContractMode.UseExisting)
                    SetError(nameof(SelectedContract), SelectedContract is null ? "Chọn hợp đồng có sẵn hoặc lập hợp đồng mới." : null);
                break;
            case 3:
                SetError(nameof(DepositReceived), Validators.NonNegative(DepositReceived, "tiền cọc nhận"));
                SetError(nameof(DepositMethod), (DepositReceived ?? 0) > 0 && DepositMethod is null ? "Chọn hình thức nhận tiền." : null);
                break;
            case 4:
                SetError(nameof(ElectricityReading), ElectricityReading is null ? "Vui lòng nhập chỉ số điện."
                    : ElectricityReading < LastElectricity ? $"Không nhỏ hơn chỉ số gần nhất ({Money.FormatNumber(LastElectricity)})." : null);
                SetError(nameof(WaterReading), WaterReading is null ? "Vui lòng nhập chỉ số nước."
                    : WaterReading < LastWater ? $"Không nhỏ hơn chỉ số gần nhất ({Money.FormatNumber(LastWater)})." : null);
                break;
            case 5:
                SetError(nameof(Assets), Assets.Any(a => !a.Present && string.IsNullOrWhiteSpace(a.Note)) ? "Tài sản thiếu cần ghi chú." : null);
                break;
            case 6:
                SetError(nameof(CoResidents), OccupantCount > Capacity ? $"Phòng tối đa {Capacity} người (đang khai {OccupantCount})."
                    : CoResidents.Any(c => string.IsNullOrWhiteSpace(c.FullName) || string.IsNullOrWhiteSpace(c.Relationship)) ? "Người ở cùng: nhập đủ họ tên và quan hệ." : null);
                SetError(nameof(QuantityFees), QuantityFees.Any(f => f.Quantity is < 0) ? "Số lượng không được âm." : null);
                break;
        }
        return !HasErrors;
    }

    protected override async Task<OperationResult> SubmitAsync(CancellationToken ct)
    {
        var checkIn = DateOnly.FromDateTime(CheckInDate!.Value);
        ContractTermsInput? terms = Mode == ContractMode.CreateNew
            ? new ContractTermsInput(DateOnly.FromDateTime(StartDate!.Value), DurationMonths, DateOnly.FromDateTime(EndDate!.Value), MonthlyRent ?? 0, Deposit ?? 0,
                ServiceFee ?? 0, FixUtilityPrices, ElectricityPrice ?? 0, WaterPrice ?? 0, PaymentDay, ContractNote)
            : null;
        var input = new CheckInInput(SelectedTenant!.Id, SelectedRoom!.Id, checkIn, Mode, SelectedContract?.Id, terms,
            SignedOn is { } s ? DateOnly.FromDateTime(s) : null, DepositReceived ?? 0, DepositMethod?.Value ?? PaymentMethod.Cash,
            ElectricityReading ?? 0, WaterReading ?? 0, Assets.Select(a => a.ToItem()).ToList(),
            CoResidents.Select(c => new CoResidentInput(c.FullName, c.Phone, c.IdNumber, c.Relationship ?? string.Empty, checkIn)).ToList(),
            QuantityFees.Where(f => f.Quantity > 0).ToDictionary(f => f.Key, f => f.Quantity ?? 0), Note);
        return await _stays.CheckInAsync(input, ct);
    }

    protected override Task OnSavedAsync(OperationResult result) =>
        SelectedRoom is { } room ? Navigation.NavigateAsync(PageKey.RoomDetail, room.Id, replace: true) : base.OnSavedAsync(result);
}
