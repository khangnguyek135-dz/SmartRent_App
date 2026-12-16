using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Properties;

public sealed partial class PropertyCardViewModel(PropertyListItem item) : ObservableObject
{
    public PropertyListItem Item { get; } = item;
    [ObservableProperty] public partial bool IsExpanded { get; set; }
    public bool HasScheduledTariff => Item.ScheduledTariff is not null;
    public string RoomsText => $"{Item.Rooms} phòng · {Item.FloorCount} tầng";
}

/// <summary>Danh sách cơ sở dạng card (giữ bố cục website), tìm kiếm và lọc trên toàn bộ dữ liệu.</summary>
public sealed partial class PropertiesViewModel : PageViewModel, IRecipient<DataChangedMessage>
{
    private readonly IPropertyService _properties;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IUserContext _user;
    private readonly Debouncer _debouncer = new(TimeSpan.FromMilliseconds(350));
    private bool _active;

    public PropertiesViewModel(IPropertyService properties, INavigationService navigation, IDialogService dialogs, IToastService toast, IUserContext user,
        ILogger<PropertiesViewModel> logger)
    {
        _properties = properties;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _user = user;
        Logger = logger;
        Title = "Cơ sở";
        WeakReferenceMessenger.Default.Register(this);
    }

    public ObservableCollection<PropertyCardViewModel> Items { get; } = [];
    public bool CanManage => _user.Can(Permission.ManageProperties);

    [ObservableProperty] public partial string SearchText { get; set; } = string.Empty;
    [ObservableProperty] public partial string Filter { get; set; } = "all";
    [ObservableProperty] public partial string Summary { get; set; } = string.Empty;

    partial void OnSearchTextChanged(string value) => ScheduleReload();
    partial void OnFilterChanged(string value) => ScheduleReload();

    private void ScheduleReload()
    {
        if (HasLoadedOnce) _ = _debouncer.RunAsync(_ => ReloadAsync());
    }

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        _active = true;
        if (!isBack && parameter is string filter) Filter = filter;
        return ReloadAsync();
    }

    public override void OnNavigatedFrom()
    {
        _active = false;
        base.OnNavigatedFrom();
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        var list = await _properties.GetListAsync(new PropertyQuery(SearchText, Filter), ct);
        ct.ThrowIfCancellationRequested();
        var expanded = Items.Where(i => i.IsExpanded).Select(i => i.Item.Id).ToHashSet();
        Items.Clear();
        foreach (var item in list) Items.Add(new PropertyCardViewModel(item) { IsExpanded = expanded.Contains(item.Id) });
        Summary = $"{list.Count} cơ sở · {list.Sum(p => p.Rooms)} phòng · {list.Sum(p => p.Available)} còn trống";
        var filtered = !string.IsNullOrWhiteSpace(SearchText) || Filter != "all";
        State = list.Count == 0 ? (filtered ? ViewState.NoResults : ViewState.Empty) : ViewState.Loaded;
    }

    public void Receive(DataChangedMessage message)
    {
        if (_active && HasLoadedOnce && message.Affects(EntityKind.Property, EntityKind.Room, EntityKind.Floor, EntityKind.Occupancy, EntityKind.Invoice))
            _ = _debouncer.RunAsync(_ => ReloadAsync());
    }

    [RelayCommand] private Task CreateAsync() => _navigation.NavigateAsync(PageKey.PropertyEditor);
    [RelayCommand] private Task OpenAsync(PropertyCardViewModel? card) => card is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.PropertyDetail, card.Item.Id);
    [RelayCommand] private Task EditAsync(PropertyCardViewModel? card) => card is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.PropertyEditor, card.Item.Id);
    [RelayCommand] private Task ManageRoomsAsync(PropertyCardViewModel? card) => card is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.Rooms, new RoomListArgs(card.Item.Id));
    [RelayCommand] private Task RoomMapAsync(PropertyCardViewModel? card) => card is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.RoomMap, card.Item.Id);
    [RelayCommand] private void ToggleExpand(PropertyCardViewModel? card) => card?.IsExpanded = !card.IsExpanded;

    [RelayCommand]
    private Task ClearFiltersAsync()
    {
        SearchText = string.Empty;
        Filter = "all";
        return ReloadAsync();
    }

    public override void Dispose()
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        _debouncer.Dispose();
        base.Dispose();
    }
}

/// <summary>Tham số mở danh sách phòng đã lọc sẵn.</summary>
public sealed record RoomListArgs(int? PropertyId = null, RoomStatus? Status = null, bool ReservedOnly = false);
