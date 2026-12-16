using System.Collections;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Desktop.Components.Common;

namespace SmartRent.Desktop.ViewModels;

/// <summary>
/// Nền ViewModel có kho lỗi theo trường (INotifyDataErrorInfo) để hiển thị lỗi ngay tại ô nhập.
/// Lỗi đến từ kiểm tra phía client (<see cref="SetError"/>) hoặc từ service (<see cref="ApplyErrors"/>),
/// giống cách backend tương lai trả lỗi theo trường.
/// </summary>
public abstract class ViewModelBase : ObservableObject, INotifyDataErrorInfo
{
    private readonly Dictionary<string, List<string>> _errors = [];

    public bool HasErrors => _errors.Count > 0;
    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    public IEnumerable GetErrors(string? propertyName) =>
        string.IsNullOrEmpty(propertyName)
            ? _errors.Values.SelectMany(e => e).ToList()
            : _errors.TryGetValue(propertyName, out var list) ? list : (IEnumerable)Array.Empty<string>();

    /// <summary>Lỗi đầu tiên (để hiển thị tóm tắt/toast).</summary>
    public string? FirstError => _errors.Values.SelectMany(e => e).FirstOrDefault();

    /// <summary>Tên trường lỗi đầu tiên (để đưa focus).</summary>
    public string? FirstErrorField => _errors.Keys.FirstOrDefault();

    protected void SetError(string propertyName, string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            if (_errors.Remove(propertyName)) RaiseErrorsChanged(propertyName);
            return;
        }
        _errors[propertyName] = [message];
        RaiseErrorsChanged(propertyName);
    }

    protected void ClearError(string propertyName) => SetError(propertyName, null);

    protected void ClearAllErrors()
    {
        var keys = _errors.Keys.ToList();
        _errors.Clear();
        foreach (var key in keys) RaiseErrorsChanged(key);
    }

    /// <summary>Gán lỗi theo trường từ kết quả service. Trả về thông điệp lỗi chung (nếu có).</summary>
    protected string? ApplyErrors(OperationResult result)
    {
        string? general = null;
        foreach (var error in result.Errors)
        {
            if (string.IsNullOrEmpty(error.Field)) general ??= error.Message;
            else SetError(error.Field, error.Message);
        }
        return general ?? result.Message;
    }

    private void RaiseErrorsChanged(string propertyName)
    {
        ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(propertyName));
        OnPropertyChanged(nameof(HasErrors));
        OnPropertyChanged(nameof(FirstError));
    }
}

/// <summary>
/// ViewModel của một trang trong shell. Vòng đời: ActivateAsync (điều hướng tới/quay lại) → OnNavigatedFrom.
/// Trang danh sách được giữ theo phiên để giữ nguyên bộ lọc khi quay lại.
/// </summary>
public abstract partial class PageViewModel : ViewModelBase, IDisposable
{
    private CancellationTokenSource? _loadCts;

    [ObservableProperty] public partial string Title { get; set; } = string.Empty;
    [ObservableProperty] public partial string? Subtitle { get; set; }
    [ObservableProperty] public partial ViewState State { get; set; } = ViewState.Loading;
    [ObservableProperty] public partial string? ErrorMessage { get; set; }
    /// <summary>Đang tải lại khi đã có dữ liệu (hiện thanh tiến độ mảnh thay vì skeleton).</summary>
    [ObservableProperty] public partial bool IsRefreshing { get; set; }

    protected ILogger? Logger { get; init; }

    /// <summary>Tham số điều hướng gần nhất.</summary>
    public object? Parameter { get; private set; }

    public bool HasLoadedOnce { get; private set; }

    public async Task ActivateAsync(object? parameter, bool isBack)
    {
        Parameter = parameter;
        try
        {
            await OnNavigatedToAsync(parameter, isBack);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger?.LogError(ex, "Lỗi khi mở trang {Page}", GetType().Name);
            ErrorMessage = ex.Message;
            State = ViewState.Error;
        }
    }

    protected virtual Task OnNavigatedToAsync(object? parameter, bool isBack) => ReloadAsync();

    public virtual void OnNavigatedFrom() => _loadCts?.Cancel();

    /// <summary>Cho phép rời trang? (form có thay đổi chưa lưu sẽ hỏi người dùng).</summary>
    public virtual Task<bool> CanNavigateAwayAsync() => Task.FromResult(true);

    protected virtual Task LoadAsync(CancellationToken ct) => Task.CompletedTask;

    [RelayCommand]
    public async Task ReloadAsync()
    {
        _loadCts?.Cancel();
        _loadCts = new CancellationTokenSource();
        var ct = _loadCts.Token;
        var silent = HasLoadedOnce && State is ViewState.Loaded or ViewState.NoResults or ViewState.Empty;
        if (silent) IsRefreshing = true;
        else State = ViewState.Loading;
        try
        {
            await LoadAsync(ct);
            HasLoadedOnce = true;
            if (State == ViewState.Loading) State = ViewState.Loaded;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // Bị thay bằng lần tải mới hơn.
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Không tải được dữ liệu trang {Page}", GetType().Name);
            ErrorMessage = $"{ex.Message}";
            State = ViewState.Error;
        }
        finally
        {
            if (!ct.IsCancellationRequested) IsRefreshing = false;
        }
    }

    public virtual void Dispose()
    {
        _loadCts?.Cancel();
        _loadCts?.Dispose();
        GC.SuppressFinalize(this);
    }
}

/// <summary>Đích breadcrumb.</summary>
public sealed record BreadcrumbItem(string Title, int StackIndex, bool IsCurrent)
{
    public bool IsClickable => StackIndex >= 0 && !IsCurrent;
    /// <summary>Mục đầu tiên (nhóm menu) không có dấu phân cách phía trước.</summary>
    public bool ShowSeparator => StackIndex >= 0;
}
