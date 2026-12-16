using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Services;

namespace SmartRent.Desktop.ViewModels;

/// <summary>
/// Nền cho trang danh sách: tìm kiếm có debounce (hủy truy vấn cũ), bộ lọc, sắp xếp, phân trang trên TOÀN tập dữ liệu,
/// phân biệt “chưa có dữ liệu” (Empty) với “lọc không có kết quả” (NoResults). ViewModel được giữ theo phiên nên
/// bộ lọc/trang/từ khóa còn nguyên khi quay lại; dữ liệu được tải lại để phản ánh thay đổi.
/// </summary>
public abstract partial class ListPageViewModel<TItem> : PageViewModel, IRecipient<DataChangedMessage>
{
    private readonly Debouncer _debouncer = new(TimeSpan.FromMilliseconds(350));
    private bool _isActive;

    protected ListPageViewModel()
    {
        Paging.Changed += (_, _) => _ = ReloadAsync();
        WeakReferenceMessenger.Default.Register(this);
    }

    public ObservableCollection<TItem> Items { get; } = [];
    public PagingState Paging { get; } = new();

    [ObservableProperty] public partial string SearchText { get; set; } = string.Empty;
    [ObservableProperty] public partial string? SortBy { get; set; }
    [ObservableProperty] public partial bool SortDescending { get; set; }
    [ObservableProperty] public partial TItem? SelectedItem { get; set; }

    /// <summary>Chuỗi sắp xếp hiện tại cho DataGridSortBehavior ("Code" hoặc "-Code").</summary>
    public string? CurrentSort => SortBy is null ? null : (SortDescending ? "-" : "") + SortBy;

    /// <summary>Các loại dữ liệu mà khi thay đổi, danh sách đang hiển thị cần tải lại.</summary>
    protected abstract EntityKind[] WatchedKinds { get; }

    /// <summary>Có bộ lọc/tìm kiếm nào đang áp dụng không (để chọn Empty hay NoResults).</summary>
    protected virtual bool HasActiveFilters => !string.IsNullOrWhiteSpace(SearchText);

    protected abstract Task<PagedResult<TItem>> QueryAsync(CancellationToken ct);

    /// <summary>Đặt lại bộ lọc riêng của trang (ngoài từ khóa).</summary>
    protected virtual void ResetFilters() { }

    partial void OnSearchTextChanged(string value) => FilterChanged();

    /// <summary>Gọi khi bộ lọc đổi: về trang 1 và tải lại sau debounce.</summary>
    protected void FilterChanged()
    {
        if (!HasLoadedOnce) return;
        Paging.Reset();
        _ = _debouncer.RunAsync(_ => ReloadAsync());
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        var result = await QueryAsync(ct);
        ct.ThrowIfCancellationRequested();
        Items.Clear();
        foreach (var item in result.Items) Items.Add(item);
        Paging.Update(result.TotalCount);
        if (Paging.PageIndex != result.PageIndex) Paging.PageIndex = result.PageIndex;
        State = result.TotalCount == 0 ? (HasActiveFilters ? ViewState.NoResults : ViewState.Empty) : ViewState.Loaded;
        await OnLoadedAsync(ct);
    }

    /// <summary>Tải dữ liệu phụ (KPI, đếm trạng thái) sau danh sách.</summary>
    protected virtual Task OnLoadedAsync(CancellationToken ct) => Task.CompletedTask;

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        _isActive = true;
        ApplyParameter(parameter, isBack);
        return ReloadAsync();
    }

    /// <summary>Áp dụng tham số điều hướng (ví dụ bộ lọc từ dashboard). Khi quay lại thì giữ bộ lọc cũ.</summary>
    protected virtual void ApplyParameter(object? parameter, bool isBack) { }

    public override void OnNavigatedFrom()
    {
        _isActive = false;
        base.OnNavigatedFrom();
    }

    [RelayCommand]
    private Task ClearFiltersAsync()
    {
        SearchText = string.Empty;
        ResetFilters();
        Paging.Reset();
        return ReloadAsync();
    }

    [RelayCommand]
    private Task SortAsync(string? column)
    {
        if (string.IsNullOrEmpty(column)) return Task.CompletedTask;
        var descending = column.StartsWith('-');
        SortBy = descending ? column[1..] : column;
        SortDescending = descending;
        OnPropertyChanged(nameof(CurrentSort));
        Paging.Reset();
        return ReloadAsync();
    }

    public void Receive(DataChangedMessage message)
    {
        if (_isActive && HasLoadedOnce && message.Affects(WatchedKinds))
            _ = _debouncer.RunAsync(_ => ReloadAsync());
    }

    public override void Dispose()
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        _debouncer.Dispose();
        base.Dispose();
    }
}
