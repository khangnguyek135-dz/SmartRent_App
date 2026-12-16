using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Features.Properties;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Rooms;

/// <summary>
/// Sơ đồ phòng theo cơ sở và tầng: màu theo trạng thái sử dụng; giữ chỗ, nợ quá hạn, hợp đồng sắp hết hạn là lớp
/// thông tin riêng (không làm đổi trạng thái phòng). Bấm phòng mở drawer xem nhanh.
/// </summary>
public sealed partial class RoomMapViewModel : PageViewModel, IRecipient<DataChangedMessage>
{
    private readonly IRoomService _rooms;
    private readonly ILookupService _lookup;
    private readonly INavigationService _navigation;
    private readonly IDrawerService _drawer;
    private readonly RoomQuickViewFactory _quick;
    private readonly IUserContext _user;
    private bool _active;

    public RoomMapViewModel(IRoomService rooms, ILookupService lookup, INavigationService navigation, IDrawerService drawer, RoomQuickViewFactory quick, IUserContext user,
        ILogger<RoomMapViewModel> logger)
    {
        _rooms = rooms;
        _lookup = lookup;
        _navigation = navigation;
        _drawer = drawer;
        _quick = quick;
        _user = user;
        Logger = logger;
        Title = "Sơ đồ phòng";
        WeakReferenceMessenger.Default.Register(this);
    }

    public ObservableCollection<LookupItem> Properties { get; } = [];

    public bool CanManage => _user.Can(Permission.ManageRooms);

    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial RoomMapData? Map { get; set; }
    /// <summary>Làm mờ phòng không khớp bộ lọc trạng thái (all/Available/Occupied/Maintenance/Hidden/reserved/attention).</summary>
    [ObservableProperty] public partial string Highlight { get; set; } = "all";

    partial void OnSelectedPropertyChanged(LookupItem? value)
    {
        if (HasLoadedOnce) _ = ReloadAsync();
    }

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        _active = true;
        if (Properties.Count == 0)
            foreach (var p in _lookup.GetProperties()) Properties.Add(p);
        if (!isBack && parameter is int id) SelectedProperty = Properties.FirstOrDefault(p => p.Id == id);
        SelectedProperty ??= Properties.FirstOrDefault();
        return ReloadAsync();
    }

    public override void OnNavigatedFrom()
    {
        _active = false;
        base.OnNavigatedFrom();
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        if (SelectedProperty is null)
        {
            State = ViewState.Empty;
            return;
        }
        Map = await _rooms.GetMapAsync(SelectedProperty.Id, ct);
        Subtitle = Map is null ? null : $"{Map.PropertyName} · {Map.Counts.All} phòng";
        State = Map is null ? ViewState.Error : Map.Counts.All == 0 ? ViewState.Empty : ViewState.Loaded;
        if (Map is null) ErrorMessage = "Không tải được sơ đồ phòng.";
    }

    public void Receive(DataChangedMessage message)
    {
        if (_active && HasLoadedOnce && message.Affects(EntityKind.Room, EntityKind.Occupancy, EntityKind.Invoice, EntityKind.Payment, EntityKind.Floor))
            _ = ReloadAsync();
    }

    [RelayCommand] private Task OpenRoomAsync(RoomListItem? room) => room is null ? Task.CompletedTask : _drawer.OpenAsync(_quick.Create(room.Id));
    [RelayCommand] private Task OpenListAsync() => _navigation.NavigateAsync(PageKey.Rooms, new RoomListArgs(SelectedProperty?.Id));
    [RelayCommand] private Task AddRoomAsync() => _navigation.NavigateAsync(PageKey.RoomEditor, new RoomEditorArgs(null, SelectedProperty?.Id));
    [RelayCommand] private void SetHighlight(string? value) => Highlight = value ?? "all";

    public override void Dispose()
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        base.Dispose();
    }
}
