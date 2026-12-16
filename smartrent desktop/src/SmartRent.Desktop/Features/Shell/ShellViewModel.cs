using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;
using Wpf.Ui.Controls;
using NavigatedEventArgs = SmartRent.Desktop.Services.Navigation.NavigatedEventArgs;

namespace SmartRent.Desktop.Features.Shell;

public sealed partial class NavItemViewModel : ObservableObject
{
    public required PageKey Key { get; init; }
    public required string Title { get; init; }
    public required SymbolRegular Icon { get; init; }
    public bool IsChild { get; init; }
    public bool IsImplemented { get; init; }
    public ObservableCollection<NavItemViewModel> Children { get; } = [];
    public bool HasChildren => Children.Count > 0;

    [ObservableProperty] public partial bool IsSelected { get; set; }
    [ObservableProperty] public partial bool IsExpanded { get; set; }
    [ObservableProperty] public partial int Badge { get; set; }

    public string Tooltip => IsImplemented ? Title : $"{Title} — đang phát triển";
}

public sealed class NavGroupViewModel
{
    public required string Header { get; init; }
    public required ObservableCollection<NavItemViewModel> Items { get; init; }
}

/// <summary>Khung ứng dụng: sidebar nhóm (thu gọn được), topbar, breadcrumb, tìm kiếm toàn cục, badge.</summary>
public sealed partial class ShellViewModel : ObservableObject, IRecipient<DataChangedMessage>, IDisposable
{
    private readonly IBadgeService _badges;
    private readonly ISearchService _search;
    private readonly IUserContext _user;
    private readonly SessionService _session;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IThemeService _theme;
    private readonly UiPreferences _preferences;
    private readonly ILogger<ShellViewModel> _logger;
    private readonly Debouncer _searchDebouncer = new(TimeSpan.FromMilliseconds(320));
    private readonly Debouncer _badgeDebouncer = new(TimeSpan.FromMilliseconds(250));

    public ShellViewModel(
        INavigationService navigation,
        IBadgeService badges,
        ISearchService search,
        IUserContext user,
        SessionService session,
        IDialogService dialogs,
        IToastService toast,
        IThemeService theme,
        IDrawerService drawer,
        UiPreferences preferences,
        Features.Ai.AiChatViewModel aiChat,
        ILogger<ShellViewModel> logger)
    {
        Navigation = navigation;
        Drawer = drawer;
        AiChat = aiChat;
        _badges = badges;
        _search = search;
        _user = user;
        _session = session;
        _dialogs = dialogs;
        _toast = toast;
        _theme = theme;
        _preferences = preferences;
        _logger = logger;

        IsSidebarCollapsed = preferences.SidebarCollapsed;
        BuildMenu();
        Navigation.Navigated += OnNavigated;
        _theme.ThemeChanged += OnThemeChanged;
        _user.Changed += OnUserChanged;
        WeakReferenceMessenger.Default.Register(this);
    }

    public INavigationService Navigation { get; }
    public IDrawerService Drawer { get; }
    public ObservableCollection<NavGroupViewModel> MenuGroups { get; } = [];
    public ObservableCollection<SearchResult> SearchResults { get; } = [];

    public string UserName => _user.CurrentUser?.FullName ?? string.Empty;
    public string UserEmail => _user.CurrentUser?.Email ?? string.Empty;
    public string UserAvatarHex => _user.CurrentUser?.AvatarHex ?? "#2563EB";
    public string RoleLabel => _user.Role is { } r ? StatusMapper.Map(r).Label : string.Empty;
    public string ScopeLabel => _user.ScopedPropertyIds is null ? "Toàn bộ cơ sở" : $"{_user.ScopedPropertyIds.Count} cơ sở được phân công";
    public bool IsDarkTheme => _theme.IsDark;
    /// <summary>Phiên trò chuyện AI dùng chung giữa panel và trang AI.</summary>
    public Features.Ai.AiChatViewModel AiChat { get; }
    public bool CanUseAi => _user.Can(Permission.UseAiAssistant);

    [ObservableProperty] public partial bool IsSidebarCollapsed { get; set; }
    [ObservableProperty] public partial int UnreadNotifications { get; set; }
    [ObservableProperty] public partial bool IsAiPanelOpen { get; set; }
    [ObservableProperty] public partial bool IsUserMenuOpen { get; set; }
    [ObservableProperty] public partial string SearchText { get; set; } = string.Empty;
    [ObservableProperty] public partial bool IsSearchOpen { get; set; }
    [ObservableProperty] public partial bool IsSearching { get; set; }
    [ObservableProperty] public partial SearchResult? SelectedSearchResult { get; set; }

    /// <summary>Sidebar tự thu gọn khi cửa sổ hẹp (không ghi đè lựa chọn của người dùng).</summary>
    [ObservableProperty] public partial bool IsNarrowWindow { get; set; }

    public bool IsSidebarCompact => IsSidebarCollapsed || IsNarrowWindow;

    partial void OnIsSidebarCollapsedChanged(bool value)
    {
        _preferences.SidebarCollapsed = value;
        _preferences.Save();
        OnPropertyChanged(nameof(IsSidebarCompact));
    }

    partial void OnIsNarrowWindowChanged(bool value) => OnPropertyChanged(nameof(IsSidebarCompact));

    partial void OnSearchTextChanged(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Trim().Length < 2)
        {
            _searchDebouncer.Cancel();
            SearchResults.Clear();
            IsSearchOpen = false;
            return;
        }
        _ = _searchDebouncer.RunAsync(async ct =>
        {
            IsSearching = true;
            try
            {
                var results = await _search.SearchAsync(value, 12, ct);
                SearchResults.Clear();
                foreach (var r in results) SearchResults.Add(r);
                IsSearchOpen = true;
            }
            finally
            {
                IsSearching = false;
            }
        });
    }

    public async Task InitializeAsync()
    {
        RefreshBadges();
        await Navigation.NavigateAsync(PageKey.Dashboard, root: true);
    }

    private void BuildMenu()
    {
        NavItemViewModel Item(PageKey key, bool child = false)
        {
            var def = PageRegistry.Get(key);
            return new NavItemViewModel { Key = key, Title = def.Title, Icon = def.Icon, IsChild = child, IsImplemented = def.ViewModelType is not null };
        }

        bool Allowed(PageKey key) => PageRegistry.Get(key).Permission is not { } p || _user.Can(p);

        void Group(string header, params NavItemViewModel[] items)
        {
            var visible = items.Where(i => Allowed(i.Key)).ToList();
            if (visible.Count > 0) MenuGroups.Add(new NavGroupViewModel { Header = header, Items = new ObservableCollection<NavItemViewModel>(visible) });
        }

        var rooms = new NavItemViewModel { Key = PageKey.Rooms, Title = "Phòng", Icon = SymbolRegular.DoorTag24, IsImplemented = PageRegistry.Get(PageKey.Rooms).ViewModelType is not null };
        rooms.Children.Add(Item(PageKey.Rooms, true));
        rooms.Children.Add(Item(PageKey.RoomMap, true));

        var payments = new NavItemViewModel { Key = PageKey.Payments, Title = "Giao dịch & Tiền cọc", Icon = SymbolRegular.Wallet24, IsImplemented = PageRegistry.Get(PageKey.Payments).ViewModelType is not null };
        payments.Children.Add(new NavItemViewModel { Key = PageKey.Payments, Title = "Giao dịch thu", Icon = SymbolRegular.Wallet24, IsChild = true, IsImplemented = payments.IsImplemented });
        if (Allowed(PageKey.Deposits)) payments.Children.Add(Item(PageKey.Deposits, true));

        Group(NavGroups.Overview, Item(PageKey.Dashboard));
        Group(NavGroups.Operations, Item(PageKey.Properties), rooms, Item(PageKey.Tenants), Item(PageKey.Contracts), Item(PageKey.Occupancy), Item(PageKey.Tickets), Item(PageKey.Assets));
        Group(NavGroups.Finance, Item(PageKey.Utilities), Item(PageKey.Billing), Item(PageKey.Invoices), payments, Item(PageKey.Finance), Item(PageKey.Reports));
        Group(NavGroups.System, Item(PageKey.Notifications), Item(PageKey.Users), Item(PageKey.Ai), Item(PageKey.Website), Item(PageKey.Settings));
    }

    private IEnumerable<NavItemViewModel> AllItems() =>
        MenuGroups.SelectMany(g => g.Items).SelectMany(i => i.HasChildren ? i.Children.Prepend(i) : [i]);

    /// <summary>Ma trận quyền/vai trò thay đổi → dựng lại menu theo quyền mới, giữ mục đang chọn.</summary>
    private void OnUserChanged(object? sender, EventArgs e)
    {
        if (!_user.IsAuthenticated) return;
        void Rebuild()
        {
            MenuGroups.Clear();
            BuildMenu();
            if (Navigation.CurrentKey is { } key && Navigation.Current is { } page) OnNavigated(this, new NavigatedEventArgs(key, page, false));
            OnPropertyChanged(nameof(CanUseAi));
            RefreshBadges();
        }
        if (System.Windows.Application.Current?.Dispatcher is { } d && !d.CheckAccess()) d.Invoke(Rebuild); else Rebuild();
    }

    private void OnNavigated(object? sender, NavigatedEventArgs e)
    {
        var key = e.Key switch
        {
            PageKey.PropertyDetail or PageKey.PropertyEditor => PageKey.Properties,
            PageKey.RoomDetail or PageKey.RoomEditor => PageKey.Rooms,
            PageKey.TenantDetail or PageKey.TenantEditor => PageKey.Tenants,
            PageKey.ContractDetail or PageKey.ContractEditor => PageKey.Contracts,
            PageKey.CheckIn or PageKey.CheckOut or PageKey.Transfer => PageKey.Occupancy,
            PageKey.TicketDetail => PageKey.Tickets,
            PageKey.AssetDetail => PageKey.Assets,
            PageKey.BillingRoom => PageKey.Billing,
            PageKey.InvoiceDetail => PageKey.Invoices,
            PageKey.PaymentDetail => PageKey.Payments,
            _ => e.Key
        };
        foreach (var group in MenuGroups)
        foreach (var item in group.Items)
        {
            if (item.HasChildren)
            {
                var childSelected = false;
                foreach (var child in item.Children)
                {
                    child.IsSelected = child.Key == key;
                    childSelected |= child.IsSelected;
                }
                item.IsSelected = childSelected;
                if (childSelected) item.IsExpanded = true;
            }
            else
            {
                item.IsSelected = item.Key == key;
            }
        }
        IsSearchOpen = false;
        Drawer.Close();
    }

    [RelayCommand]
    private async Task NavigateAsync(NavItemViewModel? item)
    {
        if (item is null) return;
        if (item.HasChildren)
        {
            if (IsSidebarCompact)
            {
                await Navigation.NavigateAsync(item.Children[0].Key, root: true);
                return;
            }
            item.IsExpanded = !item.IsExpanded;
            return;
        }
        await Navigation.NavigateAsync(item.Key, root: true);
    }

    [RelayCommand]
    private void ToggleSidebar()
    {
        if (IsNarrowWindow && !IsSidebarCollapsed)
        {
            IsNarrowWindow = false;
            return;
        }
        IsSidebarCollapsed = !IsSidebarCollapsed;
    }

    [RelayCommand] private Task GoBackAsync() => Navigation.GoBackAsync();

    [RelayCommand] private Task OpenBreadcrumbAsync(BreadcrumbItem? item) => item is null ? Task.CompletedTask : Navigation.GoToBreadcrumbAsync(item);

    [RelayCommand] private void ToggleTheme() => _theme.Toggle();

    [RelayCommand] private void ToggleAiPanel() => IsAiPanelOpen = !IsAiPanelOpen;

    [RelayCommand] private Task OpenNotificationsAsync() => Navigation.NavigateAsync(PageKey.Notifications, root: true);

    [RelayCommand] private Task OpenAiPageAsync()
    {
        IsAiPanelOpen = false;
        return Navigation.NavigateAsync(PageKey.Ai, root: true);
    }

    [RelayCommand]
    private async Task OpenSearchResultAsync(SearchResult? result)
    {
        if (result is null) return;
        IsSearchOpen = false;
        SearchText = string.Empty;
        await Navigation.NavigateAsync(result.Target);
    }

    [RelayCommand]
    private void CloseSearch() => IsSearchOpen = false;

    [RelayCommand]
    private Task ShowHelpAsync() => _dialogs.AlertAsync(
        "Trợ giúp nhanh",
        "SmartRent Desktop đang chạy ở chế độ DEMO: dữ liệu giả lập trong bộ nhớ, reset khi khởi động lại; không kết nối backend, ngân hàng, email hay AI thật.",
        DialogTone.Primary,
        "Phím tắt:\n• Ctrl + K — tìm kiếm toàn cục\n• Alt + ← — quay lại\n• Ctrl + B — thu gọn/mở rộng sidebar\n• Ctrl + Shift + L — đổi giao diện sáng/tối\n• F5 — tải lại trang hiện tại\n• Esc — đóng hộp thoại/ô tìm kiếm");

    [RelayCommand]
    private async Task LogoutAsync()
    {
        IsUserMenuOpen = false;
        if (!await _dialogs.ConfirmAsync("Đăng xuất", "Kết thúc phiên demo hiện tại? Dữ liệu demo trong phiên chạy này vẫn được giữ cho tới khi đóng ứng dụng.", "Đăng xuất"))
            return;
        if (Navigation.Current is not null && !await Navigation.Current.CanNavigateAwayAsync()) return;
        await _session.LogoutAsync();
    }

    [RelayCommand]
    private Task RefreshCurrentAsync() => Navigation.Current?.ReloadAsync() ?? Task.CompletedTask;

    public void Receive(DataChangedMessage message)
    {
        if (message.Affects(EntityKind.Notification, EntityKind.Invoice, EntityKind.Payment, EntityKind.Ticket, EntityKind.Contract, EntityKind.Reading))
            _ = _badgeDebouncer.RunAsync(_ => { RefreshBadges(); return Task.CompletedTask; });
    }

    private void RefreshBadges()
    {
        try
        {
            var badges = _badges.GetBadges();
            UnreadNotifications = badges.UnreadNotifications;
            foreach (var item in AllItems())
            {
                item.Badge = item.Key switch
                {
                    PageKey.Notifications => badges.UnreadNotifications,
                    PageKey.Tickets => badges.NewTickets,
                    PageKey.Invoices => badges.OverdueInvoices,
                    PageKey.Utilities => badges.MissingReadings,
                    _ => 0
                };
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Không cập nhật được badge");
        }
    }

    private void OnThemeChanged(object? sender, EventArgs e) => OnPropertyChanged(nameof(IsDarkTheme));

    public void Dispose()
    {
        Navigation.Navigated -= OnNavigated;
        _user.Changed -= OnUserChanged;
        _theme.ThemeChanged -= OnThemeChanged;
        WeakReferenceMessenger.Default.UnregisterAll(this);
        _searchDebouncer.Dispose();
        _badgeDebouncer.Dispose();
    }
}
