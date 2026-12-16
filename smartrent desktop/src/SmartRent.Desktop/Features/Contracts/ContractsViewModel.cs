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

namespace SmartRent.Desktop.Features.Contracts;

/// <summary>Tham số mở form hợp đồng: sửa nháp (ContractId) hoặc lập mới cho khách/phòng (từ dòng “thiếu hợp đồng”).</summary>
public sealed record ContractEditorArgs(int? ContractId = null, int? TenantId = null, int? RoomId = null, DateOnly? StartDate = null);

/// <summary>
/// Danh sách hợp đồng. Pill trạng thái = KPI (cùng định nghĩa, số = số dòng khi lọc). Nhóm “Thiếu hợp đồng” liệt kê khách đang ở chưa có
/// hợp đồng hiệu lực (giữ ý website: liệt kê khách được gán phòng) nhưng không cộng vào số hợp đồng.
/// </summary>
public sealed partial class ContractsViewModel : ListPageViewModel<ContractListItem>
{
    private readonly IContractService _contracts;
    private readonly ILookupService _lookup;
    private readonly INavigationService _navigation;
    private readonly IUserContext _user;
    private bool _suppress;

    public ContractsViewModel(IContractService contracts, ILookupService lookup, INavigationService navigation, IUserContext user, ILogger<ContractsViewModel> logger)
    {
        _contracts = contracts;
        _lookup = lookup;
        _navigation = navigation;
        _user = user;
        Logger = logger;
        Title = "Hợp đồng";
    }

    public ObservableCollection<LookupItem> Properties { get; } = [];
    public bool CanManage => _user.Can(Permission.ManageContracts);

    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial string Filter { get; set; } = "all";
    [ObservableProperty] public partial ContractCounts? Counts { get; set; }

    public bool IsMissingFilter => Filter == "missing";

    protected override EntityKind[] WatchedKinds => [EntityKind.Contract, EntityKind.Occupancy, EntityKind.Tenant];
    protected override bool HasActiveFilters => base.HasActiveFilters || SelectedProperty?.Id > 0 || Filter != "all";

    partial void OnSelectedPropertyChanged(LookupItem? value) { if (!_suppress) FilterChanged(); }

    partial void OnFilterChanged(string value)
    {
        OnPropertyChanged(nameof(IsMissingFilter));
        if (!_suppress) FilterChanged();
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
        }
        if (isBack || parameter is not string filter) return;
        _suppress = true;
        Filter = filter switch
        {
            "expiring" => nameof(ContractDisplayStatus.ExpiringSoon),
            "expired" => nameof(ContractDisplayStatus.Expired),
            "draft" => nameof(ContractDisplayStatus.Draft),
            _ => filter
        };
        OnPropertyChanged(nameof(IsMissingFilter));
        _suppress = false;
        Paging.Reset();
    }

    protected override void ResetFilters()
    {
        _suppress = true;
        SelectedProperty = Properties.FirstOrDefault();
        Filter = "all";
        _suppress = false;
        OnPropertyChanged(nameof(IsMissingFilter));
    }

    protected override Task<PagedResult<ContractListItem>> QueryAsync(CancellationToken ct) =>
        _contracts.GetListAsync(new ContractQuery(SearchText, SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null, Filter,
            Paging.PageIndex, Paging.PageSize, SortBy, SortDescending), ct);

    protected override async Task OnLoadedAsync(CancellationToken ct) =>
        Counts = await _contracts.GetCountsAsync(SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null, ct);

    [RelayCommand] private Task CreateAsync() => _navigation.NavigateAsync(PageKey.ContractEditor, new ContractEditorArgs());

    [RelayCommand]
    private Task OpenAsync(ContractListItem? item)
    {
        if (item is null) return Task.CompletedTask;
        if (item.ContractId is { } id) return _navigation.NavigateAsync(PageKey.ContractDetail, id);
        return CanManage
            ? _navigation.NavigateAsync(PageKey.ContractEditor, new ContractEditorArgs(null, item.TenantId, item.RoomId, item.StartDate))
            : _navigation.NavigateAsync(PageKey.TenantDetail, item.TenantId);
    }

    [RelayCommand] private Task OpenTenantAsync(ContractListItem? item) => item is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.TenantDetail, item.TenantId);
}
