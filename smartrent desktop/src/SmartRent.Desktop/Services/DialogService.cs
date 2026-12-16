using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Desktop.ViewModels;
using Wpf.Ui.Controls;

namespace SmartRent.Desktop.Services;

public enum DialogTone { Primary, Danger, Warning, Success }

public enum DialogSize { Small = 440, Medium = 560, Large = 760, ExtraLarge = 980 }

/// <summary>
/// Hộp thoại trong cửa sổ (overlay) — trạng thái: Open → Confirming → Completed / Cancelled.
/// View tương ứng được chọn qua DataTemplate theo kiểu ViewModel.
/// </summary>
public abstract partial class DialogViewModel : ViewModelBase
{
    private readonly TaskCompletionSource<object?> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    [ObservableProperty] public partial string Title { get; set; } = string.Empty;
    [ObservableProperty] public partial string? Subtitle { get; set; }
    [ObservableProperty] public partial bool IsBusy { get; set; }

    public virtual DialogSize Size => DialogSize.Medium;
    public double DialogWidth => (double)Size;
    public virtual bool ShowCloseButton => true;

    internal Task<object?> Completion => _completion.Task;
    internal event EventHandler? Closed;

    /// <summary>Có thể đóng bằng Esc/nút X/nền mờ? Không cho đóng khi đang xử lý.</summary>
    public virtual bool CanCancel => !IsBusy;

    protected void Close(object? result)
    {
        if (_completion.TrySetResult(result)) Closed?.Invoke(this, EventArgs.Empty);
    }

    [RelayCommand]
    public void Cancel()
    {
        if (CanCancel) Close(null);
    }
}

public sealed record ConfirmResult(bool Confirmed, string? Reason);

/// <summary>Xác nhận hành động — nêu rõ đối tượng và tác động; có thể yêu cầu nhập lý do.</summary>
public sealed partial class ConfirmDialogViewModel : DialogViewModel
{
    public required string Message { get; init; }
    public string? Detail { get; init; }
    public string ConfirmText { get; init; } = "Xác nhận";
    public string CancelText { get; init; } = "Hủy";
    public DialogTone Tone { get; init; } = DialogTone.Primary;
    public bool RequireReason { get; init; }
    public string ReasonLabel { get; init; } = "Lý do";
    public string? ReasonPlaceholder { get; init; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    public partial string? Reason { get; set; }

    public override DialogSize Size => DialogSize.Small;

    public SymbolRegular Icon => Tone switch
    {
        DialogTone.Danger => SymbolRegular.Delete24,
        DialogTone.Warning => SymbolRegular.Warning24,
        DialogTone.Success => SymbolRegular.CheckmarkCircle24,
        _ => SymbolRegular.QuestionCircle24
    };

    private bool CanConfirm() => !RequireReason || (Reason?.Trim().Length ?? 0) >= 5;

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm() => Close(new ConfirmResult(true, Reason?.Trim()));
}

public enum UnsavedChoice { Save, Discard, Stay }

public sealed partial class UnsavedChangesDialogViewModel : DialogViewModel
{
    public UnsavedChangesDialogViewModel()
    {
        Title = "Có thay đổi chưa lưu";
    }

    public string Message { get; init; } = "Bạn có thay đổi chưa lưu. Bạn muốn làm gì trước khi rời trang?";
    public bool CanSave { get; init; } = true;
    public override DialogSize Size => DialogSize.Small;

    [RelayCommand] private void Save() => Close(UnsavedChoice.Save);
    [RelayCommand] private void Discard() => Close(UnsavedChoice.Discard);
    [RelayCommand] private void Stay() => Close(UnsavedChoice.Stay);
}

public sealed partial class AlertDialogViewModel : DialogViewModel
{
    public required string Message { get; init; }
    public string? Detail { get; init; }
    public DialogTone Tone { get; init; } = DialogTone.Primary;
    public string ButtonText { get; init; } = "Đã hiểu";
    public override DialogSize Size => DialogSize.Small;

    public SymbolRegular Icon => Tone switch
    {
        DialogTone.Danger => SymbolRegular.ErrorCircle24,
        DialogTone.Warning => SymbolRegular.Warning24,
        DialogTone.Success => SymbolRegular.CheckmarkCircle24,
        _ => SymbolRegular.Info24
    };

    [RelayCommand] private void Ok() => Close(true);
}

public interface IDialogService
{
    ObservableCollection<DialogViewModel> OpenDialogs { get; }
    bool HasOpenDialog { get; }
    Task<TResult?> ShowAsync<TResult>(DialogViewModel dialog);
    Task<bool> ConfirmAsync(string title, string message, string confirmText = "Xác nhận", DialogTone tone = DialogTone.Primary, string? detail = null);
    Task<ConfirmResult> ConfirmWithReasonAsync(string title, string message, string confirmText, DialogTone tone = DialogTone.Danger, string? detail = null, string? placeholder = null);
    Task<UnsavedChoice> AskUnsavedChangesAsync(bool canSave = true);
    Task AlertAsync(string title, string message, DialogTone tone = DialogTone.Primary, string? detail = null);
    void CancelTop();
    void CloseAll();
}

public sealed partial class DialogService : ObservableObject, IDialogService
{
    public ObservableCollection<DialogViewModel> OpenDialogs { get; } = [];
    public bool HasOpenDialog => OpenDialogs.Count > 0;

    public async Task<TResult?> ShowAsync<TResult>(DialogViewModel dialog)
    {
        OpenDialogs.Add(dialog);
        OnPropertyChanged(nameof(HasOpenDialog));
        try
        {
            var result = await dialog.Completion;
            return result is TResult typed ? typed : default;
        }
        finally
        {
            OpenDialogs.Remove(dialog);
            OnPropertyChanged(nameof(HasOpenDialog));
        }
    }

    public async Task<bool> ConfirmAsync(string title, string message, string confirmText = "Xác nhận", DialogTone tone = DialogTone.Primary, string? detail = null)
    {
        var result = await ShowAsync<ConfirmResult>(new ConfirmDialogViewModel { Title = title, Message = message, ConfirmText = confirmText, Tone = tone, Detail = detail });
        return result?.Confirmed == true;
    }

    public async Task<ConfirmResult> ConfirmWithReasonAsync(string title, string message, string confirmText, DialogTone tone = DialogTone.Danger, string? detail = null, string? placeholder = null)
    {
        var result = await ShowAsync<ConfirmResult>(new ConfirmDialogViewModel
        {
            Title = title, Message = message, ConfirmText = confirmText, Tone = tone, Detail = detail,
            RequireReason = true, ReasonPlaceholder = placeholder ?? "Nhập lý do (tối thiểu 5 ký tự)…"
        });
        return result ?? new ConfirmResult(false, null);
    }

    public async Task<UnsavedChoice> AskUnsavedChangesAsync(bool canSave = true)
    {
        var result = await ShowAsync<UnsavedChoice?>(new UnsavedChangesDialogViewModel { CanSave = canSave });
        return result ?? UnsavedChoice.Stay;
    }

    public Task AlertAsync(string title, string message, DialogTone tone = DialogTone.Primary, string? detail = null) =>
        ShowAsync<bool>(new AlertDialogViewModel { Title = title, Message = message, Tone = tone, Detail = detail });

    public void CancelTop()
    {
        if (OpenDialogs.Count > 0) OpenDialogs[^1].Cancel();
    }

    public void CloseAll()
    {
        foreach (var dialog in OpenDialogs.ToList()) dialog.Cancel();
    }
}
