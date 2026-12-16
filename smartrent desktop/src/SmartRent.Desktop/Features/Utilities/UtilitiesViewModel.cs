using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Utilities;

/// <summary>Một dòng bảng nhập chỉ số: chỉ số mới điện/nước sửa trực tiếp, lượng tiêu thụ tính ngay, đánh dấu thay đổi chưa lưu.</summary>
public sealed partial class UtilityRowViewModel : ObservableObject
{
    public UtilityRowViewModel(UtilityRow row)
    {
        Row = row;
        ElecCurrent = row.Electricity?.Current;
        WaterCurrent = row.Water?.Current;
    }

    public UtilityRow Row { get; }
    public bool HasElectricity => Row.Electricity is not null;
    public bool HasWater => Row.Water is not null;
    public bool IsLocked => Row.Electricity?.Locked == true || Row.Water?.Locked == true || Row.PeriodLocked;
    public string? LockReason => Row.Electricity?.LockReason ?? Row.Water?.LockReason ?? (Row.PeriodLocked ? "Kỳ đã chốt" : null);
    public bool IsAnomaly => Row.Electricity?.IsAnomaly == true || Row.Water?.IsAnomaly == true;

    public string StatusLabel => Row.Status switch
    {
        "missing" => "Chưa nhập", "entered" => "Nháp", "confirmed" => "Đã xác nhận", "invoiced" => "Đã lập hóa đơn", _ => Row.Status
    };

    public StatusTone StatusTone => Row.Status switch
    {
        "missing" => StatusTone.Danger, "entered" => StatusTone.Warning, "confirmed" => StatusTone.Success, _ => StatusTone.Info
    };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ElecConsumption), nameof(IsDirty), nameof(ElecInvalid), nameof(ElecChanged))]
    public partial decimal? ElecCurrent { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(WaterConsumption), nameof(IsDirty), nameof(WaterInvalid), nameof(WaterChanged))]
    public partial decimal? WaterCurrent { get; set; }

    public decimal? ElecConsumption => ElecCurrent is { } c && Row.Electricity is { } m ? c - m.Previous : null;
    public decimal? WaterConsumption => WaterCurrent is { } c && Row.Water is { } m ? c - m.Previous : null;
    public bool ElecInvalid => ElecConsumption < 0;
    public bool WaterInvalid => WaterConsumption < 0;
    public bool ElecChanged => HasElectricity && ElecCurrent is not null && ElecCurrent != Row.Electricity!.Current;
    public bool WaterChanged => HasWater && WaterCurrent is not null && WaterCurrent != Row.Water!.Current;
    public bool IsDirty => ElecChanged || WaterChanged;
    /// <summary>Đang sửa chỉ số đã xác nhận (cần lý do).</summary>
    public bool EditsConfirmed => (ElecChanged && Row.Electricity!.Status == ReadingStatus.Confirmed) || (WaterChanged && Row.Water!.Status == ReadingStatus.Confirmed);
}

/// <summary>
/// Điện nước theo kỳ: bảng nhập chỉ số hàng loạt (Tab/Enter chuyển ô), cảnh báo bất thường so với trung bình 3 kỳ, xác nhận, chốt/mở kỳ,
/// danh sách công tơ và thay công tơ. Chỉ số đã vào hóa đơn phát hành hoặc kỳ đã chốt thì khóa.
/// </summary>
public sealed partial class UtilitiesViewModel : PageViewModel, IRecipient<DataChangedMessage>
{
    private readonly IUtilityService _utilities;
    private readonly ILookupService _lookup;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IUserContext _user;
    private readonly IClock _clock;
    private readonly Debouncer _debouncer = new(TimeSpan.FromMilliseconds(300));
    private List<UtilityRowViewModel> _all = [];
    private bool _active;
    private bool _suppress;

    public UtilitiesViewModel(IUtilityService utilities, ILookupService lookup, INavigationService navigation, IDialogService dialogs, IToastService toast,
        IUserContext user, IClock clock, ILogger<UtilitiesViewModel> logger)
    {
        _utilities = utilities;
        _lookup = lookup;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _user = user;
        _clock = clock;
        Logger = logger;
        Title = "Điện nước";
        Period = BillingMonth.FromDate(clock.Today);
        WeakReferenceMessenger.Default.Register(this);
    }

    public ObservableCollection<LookupItem> Properties { get; } = [];
    public ObservableCollection<UtilityRowViewModel> Rows { get; } = [];
    public ObservableCollection<MeterListItem> Meters { get; } = [];
    public bool CanEdit => _user.Can(Permission.ManageUtilities);
    public bool CanLock => _user.Can(Permission.LockBillingPeriod);
    public int MaxYear => _clock.Today.Year;

    [ObservableProperty] public partial BillingMonth Period { get; set; }
    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial string SearchText { get; set; } = string.Empty;
    /// <summary>all · missing · entered · confirmed · invoiced · anomaly</summary>
    [ObservableProperty] public partial string Filter { get; set; } = "all";
    [ObservableProperty] public partial UtilityPeriodSummary? Summary { get; set; }
    [ObservableProperty] public partial int SelectedTab { get; set; }
    [ObservableProperty] public partial int DirtyCount { get; set; }

    public bool HasDirty => DirtyCount > 0;
    public bool IsFuturePeriod => Period > BillingMonth.FromDate(_clock.Today);
    public PeriodLockInfo? SelectedLock => SelectedProperty?.Id is > 0 ? Summary?.Locks.FirstOrDefault(l => l.PropertyId == SelectedProperty.Id) : null;

    partial void OnDirtyCountChanged(int value) => OnPropertyChanged(nameof(HasDirty));

    partial void OnPeriodChanged(BillingMonth value)
    {
        OnPropertyChanged(nameof(IsFuturePeriod));
        if (!_suppress && HasLoadedOnce) _ = ChangeScopeAsync();
    }

    partial void OnSelectedPropertyChanged(LookupItem? value)
    {
        OnPropertyChanged(nameof(SelectedLock));
        if (!_suppress && HasLoadedOnce) _ = ChangeScopeAsync();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();
    partial void OnFilterChanged(string value) => ApplyFilter();

    /// <summary>Đổi kỳ/cơ sở khi còn thay đổi chưa lưu → hỏi trước.</summary>
    private async Task ChangeScopeAsync()
    {
        if (HasDirty && !await CanNavigateAwayAsync()) return;
        await ReloadAsync();
    }

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        _active = true;
        if (Properties.Count == 0)
        {
            Properties.Add(new LookupItem(0, "Tất cả cơ sở"));
            foreach (var p in _lookup.GetProperties()) Properties.Add(p);
            _suppress = true;
            SelectedProperty = Properties[0];
            _suppress = false;
        }
        if (!isBack && parameter is string filter) Filter = filter;
        if (!isBack && parameter is int roomId) SearchText = _all.FirstOrDefault(r => r.Row.RoomId == roomId)?.Row.RoomCode ?? string.Empty;
        return ReloadAsync();
    }

    public override void OnNavigatedFrom()
    {
        _active = false;
        base.OnNavigatedFrom();
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        var pid = SelectedProperty?.Id is > 0 ? SelectedProperty.Id : (int?)null;
        var rows = await _utilities.GetPeriodAsync(Period, pid, null, ct);
        Summary = await _utilities.GetSummaryAsync(Period, pid, ct);
        var meters = await _utilities.GetMetersAsync(pid, null, ct);
        ct.ThrowIfCancellationRequested();
        foreach (var old in _all) old.PropertyChanged -= OnRowChanged;
        _all = rows.Select(r => new UtilityRowViewModel(r)).ToList();
        foreach (var row in _all) row.PropertyChanged += OnRowChanged;
        DirtyCount = 0;
        Meters.Clear();
        foreach (var m in meters) Meters.Add(m);
        Subtitle = $"{Period.Label} · {rows.Count} phòng có người ở";
        OnPropertyChanged(nameof(SelectedLock));
        ApplyFilter();
        State = rows.Count == 0 ? ViewState.Empty : ViewState.Loaded;
    }

    private void OnRowChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(UtilityRowViewModel.IsDirty)) DirtyCount = _all.Count(r => r.IsDirty);
    }

    private void ApplyFilter()
    {
        Rows.Clear();
        foreach (var r in _all.Where(r => Filter switch
                 {
                     "anomaly" => r.IsAnomaly,
                     "all" => true,
                     _ => r.Row.Status == Filter
                 })
                 .Where(r => TextSearch.Matches(SearchText, r.Row.RoomCode, r.Row.TenantName, r.Row.PropertyName)))
            Rows.Add(r);
        if (State is ViewState.Loaded or ViewState.NoResults)
            State = Rows.Count == 0 && _all.Count > 0 ? ViewState.NoResults : ViewState.Loaded;
    }

    public void Receive(DataChangedMessage message)
    {
        if (_active && HasLoadedOnce && !HasDirty && message.Affects(EntityKind.Reading, EntityKind.Meter, EntityKind.Invoice, EntityKind.Occupancy, EntityKind.BillingPeriod))
            _ = _debouncer.RunAsync(_ => ReloadAsync());
    }

    [RelayCommand] private void SetFilter(string? filter) => Filter = filter ?? "all";
    [RelayCommand] private void ClearFilters() { SearchText = string.Empty; Filter = "all"; }
    [RelayCommand] private void PreviousPeriod() => Period = Period.Previous;
    [RelayCommand] private void NextPeriod() { if (Period < BillingMonth.FromDate(_clock.Today)) Period = Period.Next; }
    [RelayCommand] private Task OpenBillingAsync() => _navigation.NavigateAsync(PageKey.Billing, Period);
    [RelayCommand] private Task OpenRoomAsync(UtilityRowViewModel? row) => row is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.RoomDetail, row.Row.RoomId);

    [RelayCommand]
    private void DiscardChanges()
    {
        foreach (var r in _all)
        {
            r.ElecCurrent = r.Row.Electricity?.Current;
            r.WaterCurrent = r.Row.Water?.Current;
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        await SaveChangesAsync();
    }

    private async Task<bool> SaveChangesAsync()
    {
        var dirty = _all.Where(r => r.IsDirty).ToList();
        if (dirty.Count == 0) return true;
        var invalid = dirty.FirstOrDefault(r => r.ElecInvalid || r.WaterInvalid);
        if (invalid is not null)
        {
            _toast.Warning("Chỉ số chưa hợp lệ", $"Phòng {invalid.Row.RoomCode}: chỉ số mới nhỏ hơn chỉ số cũ.");
            return false;
        }
        string? reason = null;
        if (dirty.Any(r => r.EditsConfirmed))
        {
            var confirm = await _dialogs.ConfirmWithReasonAsync("Sửa chỉ số đã xác nhận",
                $"Có {dirty.Count(r => r.EditsConfirmed)} phòng đang sửa chỉ số đã xác nhận. Lịch sử chỉnh sửa (giá trị cũ → mới, người sửa, lý do) được lưu lại.",
                "Lưu thay đổi", DialogTone.Warning, null, "Ví dụ: ghi nhầm chỉ số khi đọc công tơ");
            if (!confirm.Confirmed) return false;
            reason = confirm.Reason;
        }
        var entries = new List<ReadingEntry>();
        foreach (var r in dirty)
        {
            if (r.ElecChanged) entries.Add(new ReadingEntry(r.Row.RoomId, MeterKind.Electricity, r.ElecCurrent!.Value, null, reason));
            if (r.WaterChanged) entries.Add(new ReadingEntry(r.Row.RoomId, MeterKind.Water, r.WaterCurrent!.Value, null, reason));
        }
        var result = await _utilities.SaveReadingsAsync(Period, entries);
        if (!result.Success)
        {
            _toast.Error("Không lưu được chỉ số", result.Message ?? result.ErrorSummary);
            return false;
        }
        if (result.Value!.Problems.Count > 0) await _dialogs.AlertAsync("Một số chỉ số chưa lưu", string.Join("\n", result.Value.Problems), DialogTone.Warning);
        else _toast.Success(result.Message ?? "Đã lưu chỉ số", "Chỉ số ở trạng thái nháp — xác nhận trước khi chốt kỳ.");
        DirtyCount = 0;
        await ReloadAsync();
        return result.Value.Problems.Count == 0;
    }

    [RelayCommand]
    private async Task ConfirmAllAsync()
    {
        if (HasDirty && !await SaveChangesAsync()) return;
        var rooms = _all.Where(r => r.Row.Status == "entered").Select(r => r.Row.RoomId).ToList();
        if (rooms.Count == 0)
        {
            _toast.Info("Không có chỉ số nháp", "Tất cả chỉ số đã nhập đều đã được xác nhận.");
            return;
        }
        if (!await _dialogs.ConfirmAsync("Xác nhận chỉ số", $"Xác nhận chỉ số nháp của {rooms.Count} phòng kỳ {Period.Label}?", "Xác nhận",
                DialogTone.Primary, "Sau khi xác nhận, sửa chỉ số phải ghi lý do.")) return;
        var result = await _utilities.ConfirmReadingsAsync(Period, rooms);
        if (result.Success) _toast.Success(result.Message ?? "Đã xác nhận");
        else _toast.Error("Không xác nhận được", result.Message);
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task LockPeriodAsync()
    {
        if (SelectedProperty?.Id is not > 0)
        {
            _toast.Info("Chọn cơ sở", "Chốt kỳ áp dụng cho từng cơ sở.");
            return;
        }
        if (!await _dialogs.ConfirmAsync($"Chốt kỳ {Period.Label}", $"Chốt kỳ cho {SelectedProperty.Name}: khóa sửa chỉ số và phát hành hóa đơn của kỳ.",
                "Chốt kỳ", DialogTone.Warning, "Mở lại kỳ cần quyền chốt kỳ và phải ghi lý do.")) return;
        var result = await _utilities.LockPeriodAsync(SelectedProperty.Id, Period);
        if (result.Success) _toast.Success(result.Message ?? "Đã chốt kỳ");
        else await _dialogs.AlertAsync("Chưa thể chốt kỳ", result.Message ?? result.ErrorSummary, DialogTone.Warning);
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task UnlockPeriodAsync()
    {
        if (SelectedProperty?.Id is not > 0) return;
        var confirm = await _dialogs.ConfirmWithReasonAsync($"Mở lại kỳ {Period.Label}", $"Mở lại kỳ cho {SelectedProperty.Name}. Hóa đơn đã phát hành vẫn giữ nguyên.", "Mở lại kỳ",
            DialogTone.Warning, null, "Ví dụ: bổ sung chỉ số phòng còn thiếu");
        if (!confirm.Confirmed) return;
        var result = await _utilities.UnlockPeriodAsync(SelectedProperty.Id, Period, confirm.Reason!);
        if (result.Success) _toast.Success(result.Message ?? "Đã mở lại kỳ");
        else _toast.Error("Không mở lại được", result.Message);
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task ReplaceMeterAsync(object? target)
    {
        var (roomId, roomCode, kind, last) = target switch
        {
            MeterListItem m when m.Status == MeterStatus.Active => (m.RoomId, m.RoomCode, m.Kind, m.LastValue),
            _ => (0, "", MeterKind.Electricity, 0m)
        };
        if (roomId == 0) return;
        if (await _dialogs.ShowAsync<bool>(new ReplaceMeterDialogViewModel(_utilities, roomId, roomCode, kind, last, _clock.Today)))
        {
            _toast.Success("Đã thay công tơ", "Lượng tiêu thụ còn lại của công tơ cũ được cộng vào kỳ kế tiếp.");
            await ReloadAsync();
        }
    }

    public override async Task<bool> CanNavigateAwayAsync()
    {
        if (!HasDirty) return true;
        switch (await _dialogs.AskUnsavedChangesAsync())
        {
            case UnsavedChoice.Save: return await SaveChangesAsync();
            case UnsavedChoice.Discard:
                DiscardChanges();
                DirtyCount = 0;
                return true;
            default: return false;
        }
    }

    public override void Dispose()
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        _debouncer.Dispose();
        base.Dispose();
    }
}

/// <summary>Thay công tơ: chỉ số cuối công tơ cũ, số và chỉ số đầu công tơ mới, lý do — lịch sử công tơ cũ được giữ.</summary>
public sealed partial class ReplaceMeterDialogViewModel : DialogViewModel
{
    private readonly IUtilityService _utilities;
    private readonly int _roomId;
    private readonly DateOnly _today;

    public ReplaceMeterDialogViewModel(IUtilityService utilities, int roomId, string roomCode, MeterKind kind, decimal lastValue, DateOnly today)
    {
        _utilities = utilities;
        _roomId = roomId;
        _today = today;
        Kind = kind;
        LastValue = lastValue;
        Title = $"Thay công tơ {Core.Domain.Labels.Of(kind).ToLowerInvariant()}";
        Subtitle = $"Phòng {roomCode} · chỉ số gần nhất {Money.FormatNumber(lastValue)}";
        OldFinal = lastValue;
        Date = today.ToDateTime(TimeOnly.MinValue);
        NewInitial = 0;
    }

    public MeterKind Kind { get; }
    public decimal LastValue { get; }
    [ObservableProperty] public partial DateTime? Date { get; set; }
    [ObservableProperty] public partial decimal? OldFinal { get; set; }
    [ObservableProperty] public partial string NewSerial { get; set; } = string.Empty;
    [ObservableProperty] public partial decimal? NewInitial { get; set; }
    [ObservableProperty] public partial string? Reason { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        SetError(nameof(Date), Date is null ? "Vui lòng chọn ngày thay." : DateOnly.FromDateTime(Date.Value) > _today ? "Ngày thay không được ở tương lai." : null);
        SetError(nameof(OldFinal), OldFinal is null || OldFinal < LastValue ? $"Chỉ số cuối ≥ {Money.FormatNumber(LastValue)}." : null);
        SetError(nameof(NewSerial), Validators.Text(NewSerial, "số công tơ mới", 40));
        SetError(nameof(NewInitial), Validators.NonNegative(NewInitial, "chỉ số đầu"));
        SetError(nameof(Reason), Validators.Text(Reason, "lý do", 300));
        if (HasErrors) return;
        IsBusy = true;
        try
        {
            var result = await _utilities.ReplaceMeterAsync(new MeterReplacementInput(_roomId, Kind, DateOnly.FromDateTime(Date!.Value), OldFinal!.Value, NewSerial.Trim(), NewInitial ?? 0, Reason!.Trim()));
            if (!result.Success)
            {
                GeneralError = ApplyErrors(result) ?? FirstError;
                return;
            }
            Close(true);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
