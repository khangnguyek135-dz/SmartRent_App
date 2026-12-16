using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Forms;
using SmartRent.Desktop.Features.Properties;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Rooms;

/// <summary>Danh sách phòng dạng bảng: pill trạng thái kèm số lượng, lọc cơ sở/tầng/loại, tìm kiếm, sắp xếp, phân trang.</summary>
public sealed partial class RoomsViewModel : ListPageViewModel<RoomListItem>
{
    private readonly IRoomService _rooms;
    private readonly ILookupService _lookup;
    private readonly INavigationService _navigation;
    private readonly IDrawerService _drawer;
    private readonly RoomQuickViewFactory _quick;
    private readonly IUserContext _user;
    private bool _suppress;

    public RoomsViewModel(IRoomService rooms, ILookupService lookup, INavigationService navigation, IDrawerService drawer, RoomQuickViewFactory quick,
        IUserContext user, ILogger<RoomsViewModel> logger)
    {
        _rooms = rooms;
        _lookup = lookup;
        _navigation = navigation;
        _drawer = drawer;
        _quick = quick;
        _user = user;
        Logger = logger;
        Title = "Danh sách phòng";
        Types = [new EnumOption<RoomType>(RoomType.Other, "Tất cả loại phòng"), .. EnumOptions.RoomTypes];
        SelectedType = Types[0];
    }

    public ObservableCollection<LookupItem> Properties { get; } = [];
    public ObservableCollection<LookupItem> Floors { get; } = [];
    public IReadOnlyList<EnumOption<RoomType>> Types { get; }
    public bool CanManage => _user.Can(Permission.ManageRooms);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPropertySelected))]
    public partial LookupItem? SelectedProperty { get; set; }

    public bool HasPropertySelected => SelectedProperty?.Id > 0;
    [ObservableProperty] public partial LookupItem? SelectedFloor { get; set; }
    [ObservableProperty] public partial EnumOption<RoomType>? SelectedType { get; set; }
    /// <summary>"all" · Available · Occupied · Maintenance · Hidden · reserved</summary>
    [ObservableProperty] public partial string StatusFilter { get; set; } = "all";
    [ObservableProperty] public partial RoomStatusCounts? Counts { get; set; }

    protected override EntityKind[] WatchedKinds => [EntityKind.Room, EntityKind.Occupancy, EntityKind.Invoice, EntityKind.Payment, EntityKind.Property, EntityKind.Contract];

    protected override bool HasActiveFilters => base.HasActiveFilters || SelectedProperty?.Id > 0 || SelectedFloor?.Id > 0
                                                || SelectedType != Types[0] || StatusFilter != "all";

    private bool _filterTypeIsAll => SelectedType is null || ReferenceEquals(SelectedType, Types[0]);

    partial void OnSelectedPropertyChanged(LookupItem? value)
    {
        if (_suppress) return;
        LoadFloors();
        FilterChanged();
    }

    partial void OnSelectedFloorChanged(LookupItem? value)
    {
        if (!_suppress) FilterChanged();
    }

    partial void OnSelectedTypeChanged(EnumOption<RoomType>? value)
    {
        if (!_suppress) FilterChanged();
    }

    partial void OnStatusFilterChanged(string value)
    {
        if (!_suppress) FilterChanged();
    }

    private void LoadFloors()
    {
        _suppress = true;
        Floors.Clear();
        Floors.Add(new LookupItem(0, "Tất cả tầng"));
        if (SelectedProperty?.Id is > 0 and var pid)
            foreach (var f in _rooms.GetFloors(pid)) Floors.Add(f);
        SelectedFloor = Floors[0];
        _suppress = false;
    }

    protected override void ApplyParameter(object? parameter, bool isBack)
    {
        if (Properties.Count == 0)
        {
            Properties.Add(new LookupItem(0, "Tất cả cơ sở"));
            foreach (var p in _lookup.GetProperties()) Properties.Add(p);
            _suppress = true;
            SelectedProperty = Properties[0];
            _suppress = false;
            LoadFloors();
        }
        if (isBack || parameter is null) return;
        _suppress = true;
        switch (parameter)
        {
            case RoomListArgs args:
                SelectedProperty = Properties.FirstOrDefault(p => p.Id == (args.PropertyId ?? 0)) ?? Properties[0];
                StatusFilter = args.ReservedOnly ? "reserved" : args.Status?.ToString() ?? "all";
                break;
            case string filter:
                StatusFilter = filter switch
                {
                    "occupied" => nameof(RoomStatus.Occupied),
                    "available" => nameof(RoomStatus.Available),
                    "maintenance" => nameof(RoomStatus.Maintenance),
                    "hidden" => nameof(RoomStatus.Hidden),
                    "reserved" => "reserved",
                    _ => "all"
                };
                break;
        }
        _suppress = false;
        LoadFloors();
        Paging.Reset();
    }

    protected override void ResetFilters()
    {
        _suppress = true;
        SelectedProperty = Properties.FirstOrDefault();
        SelectedType = Types[0];
        StatusFilter = "all";
        _suppress = false;
        LoadFloors();
    }

    protected override Task<PagedResult<RoomListItem>> QueryAsync(CancellationToken ct)
    {
        RoomStatus? status = Enum.TryParse<RoomStatus>(StatusFilter, out var s) ? s : null;
        return _rooms.GetListAsync(new RoomQuery(
            SearchText,
            SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null,
            SelectedFloor?.Id is > 0 ? SelectedFloor.Id : null,
            _filterTypeIsAll ? null : SelectedType!.Value,
            status,
            StatusFilter == "reserved",
            Paging.PageIndex, Paging.PageSize, SortBy, SortDescending), ct);
    }

    protected override async Task OnLoadedAsync(CancellationToken ct) =>
        Counts = await _rooms.GetStatusCountsAsync(SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null, ct);

    [RelayCommand] private void SetStatus(string? status) => StatusFilter = status ?? "all";
    [RelayCommand] private Task CreateAsync() => _navigation.NavigateAsync(PageKey.RoomEditor, new RoomEditorArgs(null, SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null, SelectedFloor?.Id is > 0 ? SelectedFloor.Id : null));
    [RelayCommand] private Task OpenAsync(RoomListItem? item) => item is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.RoomDetail, item.Id);
    [RelayCommand] private Task EditAsync(RoomListItem? item) => item is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.RoomEditor, new RoomEditorArgs(item.Id));
    [RelayCommand] private Task OpenMapAsync() => _navigation.NavigateAsync(PageKey.RoomMap, SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null);
    [RelayCommand] private Task QuickViewAsync(RoomListItem? item) => item is null ? Task.CompletedTask : _drawer.OpenAsync(_quick.Create(item.Id));
}
