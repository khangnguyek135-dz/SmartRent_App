using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Forms;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Tenants;

/// <summary>
/// Danh sách khách thuê: KPI cùng định nghĩa với bộ lọc (bấm KPI = lọc đúng tập đó), tìm kiếm/lọc/sắp xếp/phân trang phía service
/// trên toàn bộ dữ liệu — không lặp lỗi website lọc trên trang đã tải. “Đã thanh toán đến” khác “ngày hết hạn hợp đồng”.
/// </summary>
public sealed partial class TenantsViewModel : ListPageViewModel<TenantListItem>
{
    private readonly ITenantService _tenants;
    private readonly ILookupService _lookup;
    private readonly INavigationService _navigation;
    private readonly IUserContext _user;
    private readonly IClock _clock;
    private bool _suppress;

    public TenantsViewModel(ITenantService tenants, ILookupService lookup, INavigationService navigation, IUserContext user, IClock clock, ILogger<TenantsViewModel> logger)
    {
        _tenants = tenants;
        _lookup = lookup;
        _navigation = navigation;
        _user = user;
        _clock = clock;
        Logger = logger;
        Title = "Khách thuê";
        Verifications =
        [
            new EnumOption<VerificationStatus>(VerificationStatus.Unverified, "Mọi trạng thái hồ sơ"),
            .. Enum.GetValues<VerificationStatus>().Select(v => new EnumOption<VerificationStatus>(v, StatusMapper.Map(v).Label))
        ];
        SelectedVerification = Verifications[0];
    }

    public ObservableCollection<LookupItem> Properties { get; } = [];
    public IReadOnlyList<EnumOption<VerificationStatus>> Verifications { get; }
    public bool CanManage => _user.Can(Permission.ManageTenants);
    public DateOnly Today => _clock.Today;

    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial EnumOption<VerificationStatus>? SelectedVerification { get; set; }
    /// <summary>all · Staying · NeverAssigned · MovedOut · Archived</summary>
    [ObservableProperty] public partial string Residency { get; set; } = "all";
    [ObservableProperty] public partial bool DebtOnly { get; set; }
    /// <summary>Cùng định nghĩa KPI “Cần xác minh” (chưa xác minh, chờ duyệt hoặc bị từ chối).</summary>
    [ObservableProperty] public partial bool NeedsVerification { get; set; }
    [ObservableProperty] public partial TenantKpis? Kpis { get; set; }

    protected override EntityKind[] WatchedKinds => [EntityKind.Tenant, EntityKind.Occupancy, EntityKind.Contract, EntityKind.Invoice, EntityKind.Payment];

    private bool VerificationIsAll => SelectedVerification is null || ReferenceEquals(SelectedVerification, Verifications[0]);

    protected override bool HasActiveFilters => base.HasActiveFilters || SelectedProperty?.Id > 0 || !VerificationIsAll || Residency != "all" || DebtOnly || NeedsVerification;

    partial void OnSelectedPropertyChanged(LookupItem? value) { if (!_suppress) FilterChanged(); }
    partial void OnSelectedVerificationChanged(EnumOption<VerificationStatus>? value) { if (!_suppress) FilterChanged(); }
    partial void OnResidencyChanged(string value) { if (!_suppress) FilterChanged(); }
    partial void OnDebtOnlyChanged(bool value) { if (!_suppress) FilterChanged(); }
    partial void OnNeedsVerificationChanged(bool value) { if (!_suppress) FilterChanged(); }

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
        ResetFiltersCore();
        ApplyFilterKey(filter);
        _suppress = false;
        Paging.Reset();
    }

    /// <summary>Khóa bộ lọc dùng chung cho KPI, dashboard và tìm kiếm toàn cục.</summary>
    private void ApplyFilterKey(string? key)
    {
        switch (key)
        {
            case "staying": Residency = nameof(TenantResidency.Staying); break;
            case "never": Residency = nameof(TenantResidency.NeverAssigned); break;
            case "movedout": Residency = nameof(TenantResidency.MovedOut); break;
            case "debt": DebtOnly = true; break;
            case "unverified": NeedsVerification = true; break;
        }
    }

    private void ResetFiltersCore()
    {
        NeedsVerification = false;
        SelectedProperty = Properties.FirstOrDefault();
        SelectedVerification = Verifications[0];
        Residency = "all";
        DebtOnly = false;
    }

    protected override void ResetFilters()
    {
        _suppress = true;
        ResetFiltersCore();
        _suppress = false;
    }

    protected override Task<PagedResult<TenantListItem>> QueryAsync(CancellationToken ct) =>
        _tenants.GetListAsync(new TenantQuery(
            SearchText,
            SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null,
            Enum.TryParse<TenantResidency>(Residency, out var r) ? r : null,
            VerificationIsAll ? null : SelectedVerification!.Value,
            DebtOnly, Paging.PageIndex, Paging.PageSize, SortBy, SortDescending, NeedsVerification), ct);

    protected override async Task OnLoadedAsync(CancellationToken ct) =>
        Kpis = await _tenants.GetKpisAsync(SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null, ct);

    /// <summary>Bấm thẻ KPI: áp dụng đúng bộ lọc tương ứng với định nghĩa của KPI.</summary>
    [RelayCommand]
    private void ApplyKpi(string? kpi)
    {
        _suppress = true;
        var property = SelectedProperty;
        ResetFiltersCore();
        SelectedProperty = property;
        ApplyFilterKey(kpi);
        _suppress = false;
        FilterChanged();
    }

    [RelayCommand] private Task CreateAsync() => _navigation.NavigateAsync(PageKey.TenantEditor);
    [RelayCommand] private Task OpenAsync(TenantListItem? item) => item is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.TenantDetail, item.Id);
    [RelayCommand] private Task EditAsync(TenantListItem? item) => item is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.TenantEditor, item.Id);
    [RelayCommand] private Task OpenRoomAsync(TenantListItem? item) => item?.RoomId is { } id ? _navigation.NavigateAsync(PageKey.RoomDetail, id) : Task.CompletedTask;
}
