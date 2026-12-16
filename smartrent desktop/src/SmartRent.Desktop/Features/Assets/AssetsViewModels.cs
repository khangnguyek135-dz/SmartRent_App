using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Components.Forms;
using SmartRent.Desktop.Features.Tickets;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Assets;

public sealed record CategoryOption(AssetCategory? Value, string Label);

/// <summary>Tài sản theo cơ sở/phòng: KPI = bộ lọc (trong phòng, khu vực chung, cần xử lý, đến hạn bảo trì, sắp hết bảo hành, đã thanh lý).</summary>
public sealed partial class AssetsViewModel : ListPageViewModel<AssetRow>
{
    private readonly IAssetService _assets;
    private readonly ILookupService _lookup;
    private readonly IOccupancyService _occupancy;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IUserContext _user;
    private readonly IClock _clock;
    private bool _suppress;

    public AssetsViewModel(IAssetService assets, ILookupService lookup, IOccupancyService occupancy, INavigationService navigation, IDialogService dialogs, IToastService toast,
        IUserContext user, IClock clock, ILogger<AssetsViewModel> logger)
    {
        _assets = assets;
        _lookup = lookup;
        _occupancy = occupancy;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _user = user;
        _clock = clock;
        Logger = logger;
        Title = "Tài sản";
        SelectedCategory = Categories[0];
    }

    public ObservableCollection<LookupItem> Properties { get; } = [];
    public IReadOnlyList<CategoryOption> Categories { get; } =
        [new(null, "Mọi loại tài sản"), .. Enum.GetValues<AssetCategory>().Select(c => new CategoryOption(c, Labels.Of(c)))];
    public bool CanManage => _user.Can(Permission.ManageAssets);

    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial CategoryOption SelectedCategory { get; set; }
    [ObservableProperty] public partial string Filter { get; set; } = "all";
    [ObservableProperty] public partial AssetCounts? Counts { get; set; }

    protected override EntityKind[] WatchedKinds => [EntityKind.Asset];
    protected override bool HasActiveFilters => base.HasActiveFilters || SelectedProperty?.Id > 0 || SelectedCategory.Value is not null || Filter != "all";

    partial void OnSelectedPropertyChanged(LookupItem? value) { if (!_suppress) FilterChanged(); }
    partial void OnSelectedCategoryChanged(CategoryOption value) { if (!_suppress) FilterChanged(); }
    partial void OnFilterChanged(string value) { if (!_suppress) FilterChanged(); }

    protected override void ApplyParameter(object? parameter, bool isBack)
    {
        if (Properties.Count == 0)
        {
            _suppress = true;
            Properties.Add(new LookupItem(0, "Tất cả cơ sở"));
            foreach (var p in _lookup.GetProperties()) Properties.Add(p);
            SelectedProperty = Properties[0];
            _suppress = false;
        }
        if (isBack || parameter is not string filter) return;
        _suppress = true;
        Filter = filter switch { "maintenance" or "due" => "maintenance-due", "repair" => "attention", _ => filter };
        _suppress = false;
        Paging.Reset();
    }

    protected override void ResetFilters()
    {
        _suppress = true;
        SelectedProperty = Properties.FirstOrDefault();
        SelectedCategory = Categories[0];
        Filter = "all";
        _suppress = false;
    }

    protected override Task<PagedResult<AssetRow>> QueryAsync(CancellationToken ct) =>
        _assets.GetListAsync(new AssetQuery(SearchText, SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null, null, SelectedCategory.Value, Filter,
            Paging.PageIndex, Paging.PageSize, SortBy, SortDescending), ct);

    protected override async Task OnLoadedAsync(CancellationToken ct) => Counts = await _assets.GetCountsAsync(SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null, ct);

    [RelayCommand] private void SetFilter(string? filter) => Filter = filter ?? "all";
    [RelayCommand] private Task OpenAsync(AssetRow? row) => row is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.AssetDetail, row.Id);

    [RelayCommand]
    private async Task NewAssetAsync()
    {
        var dialog = new AssetEditorDialogViewModel(_assets, _lookup, _occupancy, _clock.Today, null, SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null);
        if (!await _dialogs.ShowAsync<bool>(dialog) || dialog.CreatedId is not { } id) return;
        _toast.Success("Đã thêm tài sản");
        await _navigation.NavigateAsync(PageKey.AssetDetail, id);
    }
}

/// <summary>Chi tiết tài sản: thông tin, lịch bảo trì/bảo hành, lịch sử (mua, bàn giao, kiểm kê, bảo trì, di chuyển, thanh lý), ticket liên quan.</summary>
public sealed partial class AssetDetailViewModel : PageViewModel, ITransientPage, IRecipient<DataChangedMessage>
{
    private readonly IAssetService _assets;
    private readonly ITicketService _tickets;
    private readonly ILookupService _lookup;
    private readonly IOccupancyService _occupancy;
    private readonly ITenantService _tenants;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IClock _clock;
    private int _id;

    public AssetDetailViewModel(IAssetService assets, ITicketService tickets, ILookupService lookup, IOccupancyService occupancy, ITenantService tenants,
        INavigationService navigation, IDialogService dialogs, IToastService toast, IClock clock, ILogger<AssetDetailViewModel> logger)
    {
        _assets = assets;
        _tickets = tickets;
        _lookup = lookup;
        _occupancy = occupancy;
        _tenants = tenants;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _clock = clock;
        Logger = logger;
        Title = "Chi tiết tài sản";
        WeakReferenceMessenger.Default.Register(this);
    }

    [ObservableProperty] public partial AssetDetail? Detail { get; set; }
    public bool IsDisposed => Detail?.Asset.Condition == AssetCondition.Disposed;
    public bool CanAct => Detail?.CanManage == true && !IsDisposed;
    public string AgeText => Detail is null ? string.Empty : Age(Detail.Asset.PurchaseDate, _clock.Today);

    public string WarrantyText => Detail?.Asset.WarrantyUntil is not { } w ? "Không có"
        : w < _clock.Today ? $"Hết hạn {DateFormats.Date(w)}"
        : $"Đến {DateFormats.Date(w)} (còn {w.DayNumber - _clock.Today.DayNumber} ngày)";

    public string MaintenanceText => Detail?.Asset is not { } a ? string.Empty
        : a.MaintenanceIntervalMonths == 0 ? "Không định kỳ"
        : a.NextMaintenanceDate is not { } d ? "—"
        : d < _clock.Today ? $"Quá hạn từ {DateFormats.Date(d)} · mỗi {a.MaintenanceIntervalMonths} tháng"
        : $"{DateFormats.Date(d)} · mỗi {a.MaintenanceIntervalMonths} tháng";

    private static string Age(DateOnly from, DateOnly today)
    {
        var months = (today.Year - from.Year) * 12 + today.Month - from.Month;
        return months < 12 ? $"{Math.Max(0, months)} tháng" : $"{months / 12} năm {months % 12} tháng";
    }

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        if (parameter is int id) _id = id;
        return ReloadAsync();
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        var detail = await _assets.GetDetailAsync(_id, ct);
        ct.ThrowIfCancellationRequested();
        if (detail is null)
        {
            ErrorMessage = "Không tìm thấy tài sản hoặc ngoài phạm vi được phân quyền.";
            State = ViewState.Error;
            return;
        }
        Detail = detail;
        Title = detail.Asset.Name;
        Subtitle = $"{detail.Asset.Code} · {(detail.Row.RoomCode is { } r ? $"phòng {r}" : "khu vực chung")} · {detail.Row.PropertyName}";
        foreach (var name in new[] { nameof(IsDisposed), nameof(CanAct), nameof(AgeText), nameof(WarrantyText), nameof(MaintenanceText) }) OnPropertyChanged(name);
        State = ViewState.Loaded;
    }

    public void Receive(DataChangedMessage message)
    {
        if (HasLoadedOnce && ReferenceEquals(_navigation.Current, this) && message.Affects(EntityKind.Asset, EntityKind.Ticket)) _ = ReloadAsync();
    }

    private async Task<bool> ShowAndReloadAsync(DialogViewModel dialog, string success)
    {
        if (!await _dialogs.ShowAsync<bool>(dialog)) return false;
        _toast.Success(success, (dialog as IHasResultMessage)?.ResultMessage);
        await ReloadAsync();
        return true;
    }

    [RelayCommand] private Task EditAsync() => Detail is null ? Task.CompletedTask : ShowAndReloadAsync(new AssetEditorDialogViewModel(_assets, _lookup, _occupancy, _clock.Today, Detail.Asset, null), "Đã cập nhật tài sản");
    [RelayCommand] private Task MaintenanceAsync() => Detail is null ? Task.CompletedTask : ShowAndReloadAsync(new AssetMaintenanceDialogViewModel(_assets, Detail.Asset, _clock.Today), "Đã ghi bảo trì");
    [RelayCommand] private Task ConditionAsync() => Detail is null ? Task.CompletedTask : ShowAndReloadAsync(new AssetConditionDialogViewModel(_assets, Detail.Asset), "Đã cập nhật tình trạng");
    [RelayCommand] private Task MoveAsync() => Detail is null ? Task.CompletedTask : ShowAndReloadAsync(new AssetMoveDialogViewModel(_assets, _lookup, _occupancy, Detail.Asset), "Đã di chuyển tài sản");

    [RelayCommand]
    private async Task DisposeAssetAsync()
    {
        if (Detail is null) return;
        var confirm = await _dialogs.ConfirmWithReasonAsync($"Thanh lý {Detail.Asset.Name}", "Tài sản chuyển sang Đã thanh lý, không còn tính vào danh sách đang dùng và lịch bảo trì.",
            "Thanh lý", DialogTone.Danger, "Hồ sơ và lịch sử được giữ lại (không xóa).", "Ví dụ: hỏng không sửa được, đã bán thanh lý");
        if (!confirm.Confirmed) return;
        var result = await _assets.DisposeAsync(_id, confirm.Reason!);
        if (result.Success) _toast.Success(result.Message ?? "Đã thanh lý");
        else _toast.Error("Không thanh lý được", result.Message ?? result.ErrorSummary);
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task ReportIssueAsync()
    {
        if (Detail is null) return;
        var dialog = new TicketEditorDialogViewModel(_tickets, _lookup, _occupancy, _tenants, null, Detail.Asset.PropertyId);
        dialog.Prefill($"{Detail.Asset.Name} cần sửa chữa", $"Tài sản {Detail.Asset.Code} ({Detail.Asset.Name}) — mô tả tình trạng: ", Detail.Asset.RoomId);
        if (!await _dialogs.ShowAsync<bool>(dialog) || dialog.CreatedId is not { } id) return;
        _toast.Success("Đã tạo ticket");
        await _navigation.NavigateAsync(PageKey.TicketDetail, id);
    }

    [RelayCommand] private Task OpenRoomAsync() => Detail?.Asset.RoomId is { } id ? _navigation.NavigateAsync(PageKey.RoomDetail, id) : Task.CompletedTask;
    [RelayCommand] private Task OpenPropertyAsync() => Detail is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.PropertyDetail, Detail.Asset.PropertyId);
    [RelayCommand] private Task OpenTicketAsync(TicketItem? t) => t is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.TicketDetail, t.TicketId);

    public override void Dispose()
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        base.Dispose();
    }
}

public interface IHasResultMessage
{
    string? ResultMessage { get; }
}

public sealed partial class AssetEditorDialogViewModel : DialogViewModel
{
    private readonly IAssetService _assets;
    private readonly IOccupancyService _occupancy;
    private readonly Asset? _existing;
    private readonly DateOnly _today;
    private bool _loading;

    public AssetEditorDialogViewModel(IAssetService assets, ILookupService lookup, IOccupancyService occupancy, DateOnly today, Asset? existing, int? propertyId)
    {
        _assets = assets;
        _occupancy = occupancy;
        _existing = existing;
        _today = today;
        Title = existing is null ? "Thêm tài sản" : $"Sửa tài sản {existing.Code}";
        Subtitle = existing is null ? "Tài sản trong phòng được kiểm kê khi nhận/trả phòng." : "Đổi vị trí dùng thao tác Di chuyển (có ghi lịch sử).";
        foreach (var p in lookup.GetProperties()) PropertyOptions.Add(p);
        _loading = true;
        if (existing is not null)
        {
            Name = existing.Name;
            Category = Categories.First(c => c.Value == existing.Category);
            SelectedProperty = PropertyOptions.FirstOrDefault(p => p.Id == existing.PropertyId);
            LoadRooms();
            Room = RoomOptions.FirstOrDefault(r => r.Id == existing.RoomId);
            Brand = existing.Brand;
            SerialNumber = existing.SerialNumber;
            PurchaseDate = existing.PurchaseDate.ToDateTime(TimeOnly.MinValue);
            PurchaseValue = existing.PurchaseValue;
            Condition = Conditions.FirstOrDefault(c => c.Value == existing.Condition) ?? Conditions[0];
            WarrantyUntil = existing.WarrantyUntil?.ToDateTime(TimeOnly.MinValue);
            IntervalMonths = existing.MaintenanceIntervalMonths;
            Note = existing.Note;
        }
        else
        {
            Category = Categories.First(c => c.Value == AssetCategory.Furniture);
            SelectedProperty = PropertyOptions.FirstOrDefault(p => p.Id == propertyId) ?? PropertyOptions.FirstOrDefault();
            LoadRooms();
            PurchaseDate = today.ToDateTime(TimeOnly.MinValue);
            Condition = Conditions.First(c => c.Value == AssetCondition.New);
            IntervalMonths = 0;
        }
        _loading = false;
    }

    public override DialogSize Size => DialogSize.Large;
    public bool IsNew => _existing is null;
    public int? CreatedId { get; private set; }
    public IReadOnlyList<EnumOption<AssetCategory>> Categories => EnumOptions.AssetCategories;
    public IReadOnlyList<EnumOption<AssetCondition>> Conditions => EnumOptions.AssetConditions;
    public ObservableCollection<LookupItem> PropertyOptions { get; } = [];
    public ObservableCollection<RoomOption> RoomOptions { get; } = [];

    [ObservableProperty] public partial string Name { get; set; } = string.Empty;
    [ObservableProperty] public partial EnumOption<AssetCategory>? Category { get; set; }
    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial RoomOption? Room { get; set; }
    [ObservableProperty] public partial string? Brand { get; set; }
    [ObservableProperty] public partial string? SerialNumber { get; set; }
    [ObservableProperty] public partial DateTime? PurchaseDate { get; set; }
    [ObservableProperty] public partial decimal? PurchaseValue { get; set; }
    [ObservableProperty] public partial EnumOption<AssetCondition>? Condition { get; set; }
    [ObservableProperty] public partial DateTime? WarrantyUntil { get; set; }
    [ObservableProperty] public partial int IntervalMonths { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }

    partial void OnSelectedPropertyChanged(LookupItem? value)
    {
        if (_loading) return;
        LoadRooms();
        Room = null;
    }

    private void LoadRooms()
    {
        RoomOptions.Clear();
        if (SelectedProperty is not null) foreach (var r in _occupancy.GetRoomOptions(SelectedProperty.Id)) RoomOptions.Add(r);
    }

    [RelayCommand] private void ClearRoom() => Room = null;

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        SetError(nameof(Name), Validators.Text(Name, "tên tài sản", 120));
        SetError(nameof(SelectedProperty), SelectedProperty is null ? "Vui lòng chọn cơ sở." : null);
        SetError(nameof(PurchaseDate), PurchaseDate is null ? "Vui lòng chọn ngày mua." : DateOnly.FromDateTime(PurchaseDate.Value) > _today ? "Ngày mua không được ở tương lai." : null);
        if (HasErrors) return;
        IsBusy = true;
        try
        {
            var input = new AssetInput(Name.Trim(), Category!.Value, SelectedProperty!.Id, Room?.Id, Brand, SerialNumber, DateOnly.FromDateTime(PurchaseDate!.Value), PurchaseValue ?? 0,
                Condition?.Value ?? AssetCondition.Good, WarrantyUntil is { } w ? DateOnly.FromDateTime(w) : null, IntervalMonths, Note);
            OperationResult result;
            if (_existing is null)
            {
                var created = await _assets.CreateAsync(input);
                result = created;
                if (created.Success) CreatedId = created.Value;
            }
            else result = await _assets.UpdateAsync(_existing.Id, input);
            if (!result.Success)
            {
                GeneralError = MapErrors(result);
                return;
            }
            Close(true);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private string? MapErrors(OperationResult result)
    {
        string? general = null;
        foreach (var e in result.Errors)
        {
            var field = e.Field switch { "PropertyId" => nameof(SelectedProperty), "RoomId" => nameof(Room), "MaintenanceIntervalMonths" => nameof(IntervalMonths), _ => e.Field };
            if (string.IsNullOrEmpty(field)) general ??= e.Message; else SetError(field, e.Message);
        }
        return general ?? (result.Errors.Count == 0 ? result.Message : FirstError);
    }
}

public sealed partial class AssetMaintenanceDialogViewModel : DialogViewModel, IHasResultMessage
{
    private readonly IAssetService _assets;
    private readonly Asset _asset;
    private readonly DateOnly _today;

    public AssetMaintenanceDialogViewModel(IAssetService assets, Asset asset, DateOnly today)
    {
        _assets = assets;
        _asset = asset;
        _today = today;
        Title = "Ghi bảo trì";
        Subtitle = $"{asset.Code} · {asset.Name}";
        Date = today.ToDateTime(TimeOnly.MinValue);
        Description = asset.MaintenanceIntervalMonths > 0 ? "Bảo trì định kỳ" : string.Empty;
        ConditionAfter = Conditions.FirstOrDefault(c => c.Value == AssetCondition.Good) ?? Conditions[0];
    }

    public override DialogSize Size => DialogSize.Small;
    public IReadOnlyList<EnumOption<AssetCondition>> Conditions => EnumOptions.AssetConditions;
    public string? ResultMessage { get; private set; }
    public string NextText => _asset.MaintenanceIntervalMonths > 0 && Date is { } d
        ? $"Lần bảo trì kế tiếp: {DateFormats.Date(DateOnly.FromDateTime(d).AddMonths(_asset.MaintenanceIntervalMonths))}" : "Tài sản không có lịch bảo trì định kỳ.";

    [ObservableProperty] public partial DateTime? Date { get; set; }
    [ObservableProperty] public partial string Description { get; set; }
    [ObservableProperty] public partial EnumOption<AssetCondition>? ConditionAfter { get; set; }
    [ObservableProperty] public partial decimal? Cost { get; set; }
    [ObservableProperty] public partial bool RecordExpense { get; set; } = true;
    [ObservableProperty] public partial string? GeneralError { get; set; }

    partial void OnDateChanged(DateTime? value) => OnPropertyChanged(nameof(NextText));

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        SetError(nameof(Date), Date is null ? "Vui lòng chọn ngày." : DateOnly.FromDateTime(Date.Value) > _today ? "Ngày không được ở tương lai." : null);
        SetError(nameof(Description), Validators.Text(Description, "nội dung", 300));
        if (HasErrors) return;
        IsBusy = true;
        try
        {
            var result = await _assets.RecordMaintenanceAsync(_asset.Id, new AssetMaintenanceInput(DateOnly.FromDateTime(Date!.Value), Description, ConditionAfter?.Value ?? AssetCondition.Good,
                Cost, RecordExpense && Cost > 0));
            if (!result.Success)
            {
                GeneralError = ApplyErrors(result) ?? FirstError;
                return;
            }
            ResultMessage = result.Message;
            Close(true);
        }
        finally
        {
            IsBusy = false;
        }
    }
}

public sealed partial class AssetConditionDialogViewModel : DialogViewModel
{
    private readonly IAssetService _assets;
    private readonly Asset _asset;

    public AssetConditionDialogViewModel(IAssetService assets, Asset asset)
    {
        _assets = assets;
        _asset = asset;
        Title = "Cập nhật tình trạng";
        Subtitle = $"{asset.Code} · {asset.Name}";
        Condition = Conditions.FirstOrDefault(c => c.Value == asset.Condition) ?? Conditions[0];
    }

    public override DialogSize Size => DialogSize.Small;
    public IReadOnlyList<EnumOption<AssetCondition>> Conditions => EnumOptions.AssetConditions;
    [ObservableProperty] public partial EnumOption<AssetCondition>? Condition { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }

    [RelayCommand]
    private async Task SaveAsync()
    {
        IsBusy = true;
        try
        {
            var result = await _assets.ChangeConditionAsync(_asset.Id, Condition?.Value ?? _asset.Condition, Note ?? string.Empty);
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

public sealed partial class AssetMoveDialogViewModel : DialogViewModel
{
    private readonly IAssetService _assets;
    private readonly IOccupancyService _occupancy;
    private readonly Asset _asset;
    private bool _loading;

    public AssetMoveDialogViewModel(IAssetService assets, ILookupService lookup, IOccupancyService occupancy, Asset asset)
    {
        _assets = assets;
        _occupancy = occupancy;
        _asset = asset;
        Title = "Di chuyển tài sản";
        Subtitle = $"{asset.Code} · {asset.Name}";
        foreach (var p in lookup.GetProperties()) PropertyOptions.Add(p);
        _loading = true;
        SelectedProperty = PropertyOptions.FirstOrDefault(p => p.Id == asset.PropertyId);
        LoadRooms();
        _loading = false;
    }

    public override DialogSize Size => DialogSize.Small;
    public ObservableCollection<LookupItem> PropertyOptions { get; } = [];
    public ObservableCollection<RoomOption> RoomOptions { get; } = [];
    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial RoomOption? Room { get; set; }
    [ObservableProperty] public partial bool ToCommonArea { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }

    partial void OnSelectedPropertyChanged(LookupItem? value)
    {
        if (_loading) return;
        LoadRooms();
        Room = null;
    }

    partial void OnToCommonAreaChanged(bool value) { if (value) Room = null; }

    private void LoadRooms()
    {
        RoomOptions.Clear();
        if (SelectedProperty is not null) foreach (var r in _occupancy.GetRoomOptions(SelectedProperty.Id).Where(r => r.Id != _asset.RoomId)) RoomOptions.Add(r);
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        SetError(nameof(SelectedProperty), SelectedProperty is null ? "Vui lòng chọn cơ sở." : null);
        SetError(nameof(Room), !ToCommonArea && Room is null ? "Chọn phòng đích hoặc chọn khu vực chung." : null);
        if (HasErrors) return;
        IsBusy = true;
        try
        {
            var result = await _assets.MoveAsync(_asset.Id, SelectedProperty!.Id, ToCommonArea ? null : Room?.Id, Note ?? string.Empty);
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
