using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Components.Media;
using SmartRent.Desktop.Features.Stays;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Contracts;

/// <summary>
/// Lập/sửa hợp đồng NHÁP: khách, phòng, thời hạn (3/6/12/24 tháng hoặc tùy chỉnh; kết thúc = bắt đầu + N tháng − 1 ngày, xử lý cuối tháng),
/// giá thuê/cọc/phí (gợi ý từ giá niêm yết và bảng giá đang hiệu lực), điều khoản, ảnh hợp đồng.
/// Lưu nháp không tạo công nợ và không gán phòng; ký/kích hoạt là bước riêng.
/// </summary>
public sealed partial class ContractEditorViewModel : FormPageViewModel
{
    private readonly IContractService _contracts;
    private readonly IOccupancyService _stays;
    private readonly IClock _clock;
    private int? _id;
    private bool _loading;

    public ContractEditorViewModel(IContractService contracts, IOccupancyService stays, IClock clock, INavigationService navigation, IDialogService dialogs, IToastService toast)
        : base(navigation, dialogs, toast)
    {
        _contracts = contracts;
        _stays = stays;
        _clock = clock;
        Title = "Lập hợp đồng";
        Files.CollectionChanged += (_, _) => MarkDirty();
    }

    public ObservableCollection<TenantOption> Tenants { get; } = [];
    public ObservableCollection<RoomOption> Rooms { get; } = [];
    public ObservableCollection<ImageItem> Files { get; } = [];
    public IReadOnlyList<int> Durations => DurationPresets.Months;
    public override string SaveText => IsEditMode ? "Lưu hợp đồng nháp" : "Lưu nháp";

    [ObservableProperty] public partial TenantOption? SelectedTenant { get; set; }
    [ObservableProperty] public partial RoomOption? SelectedRoom { get; set; }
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
    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial string? TermsText { get; set; }
    [ObservableProperty] public partial string? PriceNote { get; set; }
    [ObservableProperty] public partial string? RoomWarning { get; set; }
    [ObservableProperty] public partial string? Code { get; set; }

    public string DurationText => StartDate is { } s && EndDate is { } e
        ? $"{DateFormats.Date(DateOnly.FromDateTime(s))} → {DateFormats.Date(DateOnly.FromDateTime(e))} ({(e - s).Days + 1} ngày)"
        : "—";

    protected override bool IsDerivedProperty(string propertyName) => propertyName is nameof(PriceNote) or nameof(RoomWarning) or nameof(DurationText) or nameof(Code);

    protected override async Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        if (isBack) return;
        StopTracking();
        _loading = true;
        State = ViewState.Loading;
        var args = parameter as ContractEditorArgs ?? new ContractEditorArgs(parameter as int?);
        _id = args.ContractId;
        IsEditMode = _id is not null;
        Tenants.Clear();
        foreach (var t in _stays.GetTenantOptions()) Tenants.Add(t);
        Rooms.Clear();
        foreach (var r in _stays.GetRoomOptions()) Rooms.Add(r);

        if (_id is { } id)
        {
            var detail = await _contracts.GetDetailAsync(id);
            if (detail is null || detail.Contract.Status != Core.Enums.ContractStatus.Draft)
            {
                _loading = false;
                ErrorMessage = detail is null ? "Không tìm thấy hợp đồng." : "Chỉ sửa trực tiếp được hợp đồng nháp. Hợp đồng đã ký thay đổi bằng gia hạn/phụ lục/điều chỉnh giá.";
                State = ViewState.Error;
                return;
            }
            var c = detail.Contract;
            var v = c.Original;
            Title = $"Sửa hợp đồng nháp {c.Code}";
            Code = c.Code;
            SelectedTenant = Tenants.FirstOrDefault(t => t.Id == c.TenantId);
            SelectedRoom = Rooms.FirstOrDefault(r => r.Id == c.RoomId);
            StartDate = v.StartDate.ToDateTime(TimeOnly.MinValue);
            DurationMonths = v.DurationMonths;
            EndDate = v.EndDate.ToDateTime(TimeOnly.MinValue);
            MonthlyRent = v.MonthlyRent;
            Deposit = v.Deposit;
            ServiceFee = v.ServiceFee;
            PaymentDay = v.PaymentDay;
            FixUtilityPrices = v.FixUtilityPrices;
            ElectricityPrice = v.FixUtilityPrices ? v.ElectricityPrice : null;
            WaterPrice = v.FixUtilityPrices ? v.WaterPrice : null;
            Note = v.Note;
            TermsText = c.Terms;
            Files.Clear();
            foreach (var f in c.Files) Files.Add(new ImageItem { Id = f.Id, Source = f.Source, Caption = f.FileName });
            _loading = false;
            UpdateRoomContext(applyDefaults: false);
        }
        else
        {
            Title = "Lập hợp đồng";
            TermsText = _contracts.DefaultTerms;
            StartDate = (args.StartDate ?? _clock.Today).ToDateTime(TimeOnly.MinValue);
            SelectedTenant = Tenants.FirstOrDefault(t => t.Id == args.TenantId);
            SelectedRoom = Rooms.FirstOrDefault(r => r.Id == args.RoomId);
            _loading = false;
            UpdateRoomContext(applyDefaults: true);
            RecalculateEnd();
        }
        State = ViewState.Loaded;
        StartTracking();
    }

    partial void OnSelectedRoomChanged(RoomOption? value)
    {
        if (!_loading) UpdateRoomContext(applyDefaults: true);
    }

    partial void OnSelectedTenantChanged(TenantOption? value)
    {
        if (!_loading) UpdateRoomContext(applyDefaults: false);
    }

    private void UpdateRoomContext(bool applyDefaults)
    {
        RoomWarning = null;
        if (SelectedRoom is not { } room) return;
        if (applyDefaults)
        {
            var d = _contracts.GetDefaults(room.Id, StartDate is { } s ? DateOnly.FromDateTime(s) : _clock.Today);
            MonthlyRent = d.MonthlyRent;
            Deposit = d.Deposit;
            ServiceFee = d.ServiceFee;
            PaymentDay = d.PaymentDay;
            ElectricityPrice = d.ElectricityPrice;
            WaterPrice = d.WaterPrice;
            PriceNote = d.PriceNote;
        }
        if (!room.Selectable && room.BlockReason is { } reason)
        {
            var occupiedBySelected = SelectedTenant is { } t && reason.Contains(t.FullName, StringComparison.OrdinalIgnoreCase);
            RoomWarning = occupiedBySelected ? null : $"Phòng {room.Code}: {reason}. Hợp đồng chỉ kích hoạt được khi phòng không có khách khác.";
        }
    }

    partial void OnStartDateChanged(DateTime? value) => RecalculateEnd();
    partial void OnDurationMonthsChanged(int value) => RecalculateEnd();
    partial void OnEndDateChanged(DateTime? value) => OnPropertyChanged(nameof(DurationText));

    private void RecalculateEnd()
    {
        if (_loading) return;
        if (StartDate is { } s && DurationMonths is >= 1 and <= 60)
            EndDate = ContractRules.EndDate(DateOnly.FromDateTime(s), DurationMonths).ToDateTime(TimeOnly.MinValue);
        OnPropertyChanged(nameof(DurationText));
    }

    [RelayCommand] private void SetDuration(int months) => DurationMonths = months;
    [RelayCommand] private void ResetTerms() => TermsText = _contracts.DefaultTerms;

    protected override bool Validate()
    {
        SetError(nameof(SelectedTenant), SelectedTenant is null ? "Vui lòng chọn khách thuê." : null);
        SetError(nameof(SelectedRoom), SelectedRoom is null ? "Vui lòng chọn phòng." : null);
        SetError(nameof(StartDate), StartDate is null ? "Vui lòng chọn ngày bắt đầu."
            : DateOnly.FromDateTime(StartDate.Value) > _clock.Today.AddYears(5) ? "Ngày bắt đầu không quá 5 năm kể từ hôm nay." : null);
        SetError(nameof(DurationMonths), Validators.Range(DurationMonths, 1, 60, "thời hạn (tháng)"));
        SetError(nameof(EndDate), EndDate is null ? "Vui lòng chọn ngày kết thúc." : StartDate is { } s && EndDate <= s ? "Ngày kết thúc phải sau ngày bắt đầu." : null);
        SetError(nameof(MonthlyRent), Validators.Positive(MonthlyRent, "giá thuê"));
        SetError(nameof(Deposit), Validators.NonNegative(Deposit, "tiền cọc"));
        SetError(nameof(ServiceFee), Validators.NonNegative(ServiceFee, "phí dịch vụ"));
        SetError(nameof(PaymentDay), Validators.Range(PaymentDay, 1, 28, "ngày thanh toán"));
        if (FixUtilityPrices)
        {
            SetError(nameof(ElectricityPrice), Validators.Positive(ElectricityPrice, "giá điện"));
            SetError(nameof(WaterPrice), Validators.Positive(WaterPrice, "giá nước"));
        }
        return !HasErrors;
    }

    private ContractDraftInput BuildInput() => new(SelectedTenant!.Id, SelectedRoom!.Id,
        new ContractTermsInput(DateOnly.FromDateTime(StartDate!.Value), DurationMonths, DateOnly.FromDateTime(EndDate!.Value), MonthlyRent ?? 0, Deposit ?? 0,
            ServiceFee ?? 0, FixUtilityPrices, ElectricityPrice ?? 0, WaterPrice ?? 0, PaymentDay, Note),
        TermsText, Files.Select(f => new ContractFile { Id = f.Id, FileName = f.DisplayName, Source = f.Source }).ToList());

    protected override async Task<OperationResult> SubmitAsync(CancellationToken ct)
    {
        if (_id is { } id) return await _contracts.UpdateDraftAsync(id, BuildInput(), ct);
        var result = await _contracts.CreateDraftAsync(BuildInput(), ct);
        if (result.Success) _id = result.Value;
        return result;
    }

    protected override async Task OnSavedAsync(OperationResult result)
    {
        if (!IsEditMode && _id is { } id)
        {
            await Navigation.NavigateAsync(PageKey.ContractDetail, id, replace: true);
            return;
        }
        await base.OnSavedAsync(result);
    }
}
