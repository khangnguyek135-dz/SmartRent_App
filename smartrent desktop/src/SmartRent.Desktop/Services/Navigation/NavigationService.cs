using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Features.Common;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Services.Navigation;

public sealed class NavigatedEventArgs(PageKey key, PageViewModel page, bool isBack) : EventArgs
{
    public PageKey Key { get; } = key;
    public PageViewModel Page { get; } = page;
    public bool IsBack { get; } = isBack;
}

public interface INavigationService
{
    PageViewModel? Current { get; }
    PageKey? CurrentKey { get; }
    ObservableCollection<BreadcrumbItem> Breadcrumbs { get; }
    bool CanGoBack { get; }

    /// <param name="root">true khi điều hướng từ sidebar: xóa lịch sử quay lại.</param>
    /// <param name="replace">true: thay trang hiện tại (ví dụ form vừa lưu → trang chi tiết), không đưa vào lịch sử.</param>
    Task<bool> NavigateAsync(PageKey key, object? parameter = null, bool root = false, bool replace = false);
    Task<bool> NavigateAsync(NavigationTarget target);
    Task<bool> GoBackAsync();
    Task<bool> GoToBreadcrumbAsync(BreadcrumbItem item);
    event EventHandler<NavigatedEventArgs>? Navigated;
}

/// <summary>
/// Điều hướng ViewModel-first trong một MainWindow. Trang được lấy từ DI scope của phiên đăng nhập:
/// trang danh sách là Scoped (giữ bộ lọc), trang chi tiết là Transient. Có back stack và breadcrumb.
/// </summary>
public sealed partial class NavigationService(
    IServiceProvider services,
    IUserContext user,
    IToastService toast,
    ILogger<NavigationService> logger) : ObservableObject, INavigationService
{
    private sealed record Entry(PageKey Key, PageViewModel Page, object? Parameter);

    private readonly List<Entry> _stack = [];
    private bool _busy;

    [ObservableProperty] public partial PageViewModel? Current { get; private set; }
    [ObservableProperty] public partial PageKey? CurrentKey { get; private set; }

    public ObservableCollection<BreadcrumbItem> Breadcrumbs { get; } = [];
    public bool CanGoBack => _stack.Count > 0;

    public event EventHandler<NavigatedEventArgs>? Navigated;

    public Task<bool> NavigateAsync(NavigationTarget target)
    {
        var (key, parameter) = PageRegistry.Resolve(target);
        return NavigateAsync(key, parameter);
    }

    public async Task<bool> NavigateAsync(PageKey key, object? parameter = null, bool root = false, bool replace = false)
    {
        if (_busy) return false;
        var definition = PageRegistry.Get(key);
        if (definition.Permission is { } permission && !user.Can(permission))
        {
            toast.Warning("Không có quyền truy cập", $"Vai trò hiện tại không được mở “{definition.Title}” (phân quyền demo).");
            return false;
        }

        _busy = true;
        try
        {
            if (Current is not null && !await Current.CanNavigateAwayAsync()) return false;

            var page = Resolve(definition);
            var previous = Current;
            var leaving = new List<PageViewModel>();
            if (previous is not null)
            {
                previous.OnNavigatedFrom();
                if (root)
                {
                    leaving.AddRange(_stack.Select(e => e.Page));
                    leaving.Add(previous);
                    _stack.Clear();
                }
                else if (replace)
                {
                    leaving.Add(previous);
                }
                else if (!ReferenceEquals(previous, page))
                {
                    _stack.Add(new Entry(CurrentKey!.Value, previous, previous.Parameter));
                }
            }

            SetCurrent(key, page);
            foreach (var old in leaving) DisposeIfTransient(old, page);
            logger.LogDebug("Điều hướng tới {Page} ({Param})", key, parameter);
            Navigated?.Invoke(this, new NavigatedEventArgs(key, page, false));
            _ = page.ActivateAsync(parameter, isBack: false);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Không mở được trang {Page}", key);
            toast.Error("Không mở được trang", ex.Message);
            return false;
        }
        finally
        {
            _busy = false;
        }
    }

    public async Task<bool> GoBackAsync()
    {
        if (_busy || _stack.Count == 0) return false;
        return await PopToAsync(_stack.Count - 1);
    }

    public Task<bool> GoToBreadcrumbAsync(BreadcrumbItem item) =>
        item.IsClickable ? PopToAsync(item.StackIndex) : Task.FromResult(false);

    private async Task<bool> PopToAsync(int index)
    {
        if (index < 0 || index >= _stack.Count) return false;
        _busy = true;
        try
        {
            if (Current is not null && !await Current.CanNavigateAwayAsync()) return false;
            Current?.OnNavigatedFrom();
            var target = _stack[index];
            var leaving = _stack.Skip(index + 1).Select(e => e.Page).ToList();
            if (Current is not null) leaving.Add(Current);
            _stack.RemoveRange(index, _stack.Count - index);

            SetCurrent(target.Key, target.Page);
            foreach (var page in leaving) DisposeIfTransient(page, target.Page);
            Navigated?.Invoke(this, new NavigatedEventArgs(target.Key, target.Page, true));
            _ = target.Page.ActivateAsync(target.Parameter, isBack: true);
            return true;
        }
        finally
        {
            _busy = false;
        }
    }

    private PageViewModel Resolve(PageDefinition definition)
    {
        if (definition.ViewModelType is null) return new ComingSoonViewModel(definition);
        return definition.KeepAlive
            ? (PageViewModel)services.GetRequiredService(definition.ViewModelType)
            : (PageViewModel)ActivatorUtilities.CreateInstance(services, definition.ViewModelType);
    }

    private void SetCurrent(PageKey key, PageViewModel page)
    {
        if (Current is not null) Current.PropertyChanged -= OnCurrentPropertyChanged;
        Current = page;
        CurrentKey = key;
        page.PropertyChanged += OnCurrentPropertyChanged;
        OnPropertyChanged(nameof(CanGoBack));
        RebuildBreadcrumbs();
    }

    private void OnCurrentPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PageViewModel.Title)) RebuildBreadcrumbs();
    }

    private void RebuildBreadcrumbs()
    {
        Breadcrumbs.Clear();
        var rootKey = _stack.Count > 0 ? _stack[0].Key : CurrentKey;
        if (rootKey is { } k) Breadcrumbs.Add(new BreadcrumbItem(PageRegistry.Get(k).Group, -1, false));
        for (var i = 0; i < _stack.Count; i++) Breadcrumbs.Add(new BreadcrumbItem(_stack[i].Page.Title, i, false));
        if (Current is not null) Breadcrumbs.Add(new BreadcrumbItem(Current.Title, _stack.Count, true));
    }

    /// <summary>Trang chi tiết (transient) được giải phóng khi rời khỏi lịch sử; trang danh sách (scoped) được giữ lại.</summary>
    private void DisposeIfTransient(PageViewModel page, PageViewModel keep)
    {
        if (ReferenceEquals(page, keep) || ReferenceEquals(page, Current) || _stack.Any(e => ReferenceEquals(e.Page, page))) return;
        if (page is ITransientPage) page.Dispose();
    }
}

/// <summary>Đánh dấu trang Transient được giải phóng khi rời lịch sử điều hướng.</summary>
public interface ITransientPage;
