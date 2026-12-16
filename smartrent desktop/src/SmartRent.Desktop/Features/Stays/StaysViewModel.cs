using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Stays;

/// <summary>
/// Trung tâm Nhận / Trả phòng: số liệu lưu trú, lối vào ba quy trình (nhận, trả, chuyển phòng) và lịch sử lưu trú
/// (tìm kiếm, lọc đang ở/đã kết thúc/thiếu hợp đồng, sắp xếp, phân trang).
/// </summary>
public sealed partial class StaysViewModel : ListPageViewModel<OccupancyInfo>
{
    private readonly IOccupancyService _stays;
    private readonly ILookupService _lookup;
    private readonly INavigationService _navigation;
    private readonly IUserContext _user;
    private bool _suppress;

    public StaysViewModel(IOccupancyService stays, ILookupService lookup, INavigationService navigation, IUserContext user, ILogger<StaysViewModel> logger)
    {
        _stays = stays;
        _lookup = lookup;
        _navigation = navigation;
        _user = user;
        Logger = logger;
        Title = "Nhận / Trả phòng";
    }

    public ObservableCollection<LookupItem> Properties { get; } = [];
    public bool CanManage => _user.Can(Permission.ManageOccupancy);

    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    /// <summary>all · Active · Ended · missing</summary>
    [ObservableProperty] public partial string Filter { get; set; } = "Active";
    [ObservableProperty] public partial OccupancyCounts? Counts { get; set; }

    protected override EntityKind[] WatchedKinds => [EntityKind.Occupancy, EntityKind.Contract, EntityKind.Room, EntityKind.Invoice, EntityKind.Payment, EntityKind.Deposit];
    protected override bool HasActiveFilters => base.HasActiveFilters || SelectedProperty?.Id > 0 || Filter != "Active";

    partial void OnSelectedPropertyChanged(LookupItem? value) { if (!_suppress) FilterChanged(); }
    partial void OnFilterChanged(string value) { if (!_suppress) FilterChanged(); }

    protected override void ApplyParameter(object? parameter, bool isBack)
    {
        if (Properties.Count == 0)
        {
            Properties.Add(new LookupItem(0, "Tất cả cơ sở"));
            foreach (var p in _lookup.GetProperties()) Properties.Add(p);
            _suppress = true;
            SelectedProperty = Properties[0];
            _suppress = false;
        }
        if (isBack || parameter is not string filter) return;
        _suppress = true;
        Filter = filter;
        _suppress = false;
        Paging.Reset();
    }

    protected override void ResetFilters()
    {
        _suppress = true;
        SelectedProperty = Properties.FirstOrDefault();
        Filter = "Active";
        _suppress = false;
    }

    protected override Task<PagedResult<OccupancyInfo>> QueryAsync(CancellationToken ct) =>
        _stays.GetListAsync(new OccupancyQuery(SearchText, SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null,
            Filter switch { "Active" => OccupancyStatus.Active, "Ended" => OccupancyStatus.Ended, _ => null }, Filter == "missing",
            Paging.PageIndex, Paging.PageSize, SortBy, SortDescending), ct);

    protected override async Task OnLoadedAsync(CancellationToken ct) =>
        Counts = await _stays.GetCountsAsync(SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null, ct);

    [RelayCommand] private Task CheckInAsync() => _navigation.NavigateAsync(PageKey.CheckIn);
    [RelayCommand] private Task CheckOutAsync(OccupancyInfo? stay) => _navigation.NavigateAsync(PageKey.CheckOut, stay?.OccupancyId);
    [RelayCommand] private Task TransferAsync(OccupancyInfo? stay) => _navigation.NavigateAsync(PageKey.Transfer, stay?.OccupancyId);
    [RelayCommand] private Task OpenAsync(OccupancyInfo? stay) => stay is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.RoomDetail, stay.RoomId);
    [RelayCommand] private Task OpenTenantAsync(OccupancyInfo? stay) => stay is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.TenantDetail, stay.TenantId);
    [RelayCommand] private Task OpenContractAsync(OccupancyInfo? stay) => stay?.ContractId is { } id ? _navigation.NavigateAsync(PageKey.ContractDetail, id) : Task.CompletedTask;
    [RelayCommand] private void SetFilter(string? filter) => Filter = filter ?? "Active";
}
