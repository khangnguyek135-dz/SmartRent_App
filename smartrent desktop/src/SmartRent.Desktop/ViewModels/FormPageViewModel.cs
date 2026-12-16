using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Core.Common;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;

namespace SmartRent.Desktop.ViewModels;

/// <summary>Trạng thái form: Clean → Dirty → Validating → Saving → Saved / ValidationError / Error.</summary>
public enum FormState { Clean, Dirty, Validating, Saving, Saved, ValidationError, Error }

/// <summary>
/// Nền cho trang form tạo/sửa: theo dõi thay đổi chưa lưu, kiểm tra hợp lệ phía client, lỗi theo trường từ service,
/// chống lưu lặp khi đang xử lý, hỏi Lưu / Bỏ thay đổi / Ở lại khi rời trang.
/// </summary>
public abstract partial class FormPageViewModel : PageViewModel, ITransientPage
{
    private static readonly HashSet<string> UntrackedProperties =
    [
        nameof(Title), nameof(Subtitle), nameof(State), nameof(ErrorMessage), nameof(IsRefreshing), nameof(FormState), nameof(IsDirty),
        nameof(IsSaving), nameof(HasErrors), nameof(FirstError), nameof(IsEditMode), nameof(SaveText), nameof(StatusText)
    ];

    private bool _tracking;
    private bool _allowLeave;

    protected FormPageViewModel(INavigationService navigation, IDialogService dialogs, IToastService toast)
    {
        Navigation = navigation;
        Dialogs = dialogs;
        Toast = toast;
    }

    protected INavigationService Navigation { get; }
    protected IDialogService Dialogs { get; }
    protected IToastService Toast { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsDirty), nameof(IsSaving), nameof(StatusText))]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial FormState FormState { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(SaveText))]
    public partial bool IsEditMode { get; set; }

    public bool IsDirty => FormState is FormState.Dirty or FormState.ValidationError or FormState.Error;
    public bool IsSaving => FormState == FormState.Saving;
    public virtual string SaveText => IsEditMode ? "Lưu thay đổi" : "Tạo mới";

    public string StatusText => FormState switch
    {
        FormState.Dirty => "Có thay đổi chưa lưu",
        FormState.Saving => "Đang lưu…",
        FormState.Saved => "Đã lưu",
        FormState.ValidationError => "Vui lòng kiểm tra các trường được đánh dấu",
        FormState.Error => "Lưu không thành công",
        _ => string.Empty
    };

    /// <summary>Bật theo dõi thay đổi sau khi đã nạp dữ liệu vào form.</summary>
    protected void StartTracking()
    {
        ClearAllErrors();
        FormState = FormState.Clean;
        _tracking = true;
    }

    protected void StopTracking() => _tracking = false;

    /// <summary>Đánh dấu có thay đổi (gọi thủ công khi danh sách con thay đổi).</summary>
    protected void MarkDirty()
    {
        if (_tracking && FormState is FormState.Clean or FormState.Saved) FormState = FormState.Dirty;
    }

    protected override void OnPropertyChanged(PropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        if (_tracking && e.PropertyName is { } name && !UntrackedProperties.Contains(name) && !IsDerivedProperty(name))
        {
            MarkDirty();
            if (HasErrors) ClearError(name);
        }
    }

    /// <summary>Thuộc tính tính toán/hiển thị không phải dữ liệu người dùng nhập.</summary>
    protected virtual bool IsDerivedProperty(string propertyName) => false;

    /// <summary>Kiểm tra hợp lệ phía client; gọi SetError cho từng trường. Trả true nếu hợp lệ.</summary>
    protected abstract bool Validate();

    /// <summary>Gửi dữ liệu tới service. Lỗi theo trường trong kết quả sẽ hiển thị tại ô nhập.</summary>
    protected abstract Task<OperationResult> SubmitAsync(CancellationToken ct);

    /// <summary>Sau khi lưu thành công (mặc định quay lại trang trước).</summary>
    protected virtual Task OnSavedAsync(OperationResult result) => Navigation.CanGoBack ? Navigation.GoBackAsync() : Task.CompletedTask;

    private bool CanSave() => FormState is not FormState.Saving;

    [RelayCommand(CanExecute = nameof(CanSave))]
    public Task<bool> SaveAsync() => SaveInternalAsync(navigateAfter: true);

    private async Task<bool> SaveInternalAsync(bool navigateAfter)
    {
        ClearAllErrors();
        FormState = FormState.Validating;
        if (!Validate())
        {
            FormState = FormState.ValidationError;
            Toast.Warning("Thông tin chưa hợp lệ", FirstError);
            return false;
        }

        FormState = FormState.Saving;
        try
        {
            var result = await SubmitAsync(CancellationToken.None);
            if (!result.Success)
            {
                var general = ApplyErrors(result);
                FormState = HasErrors ? FormState.ValidationError : FormState.Error;
                Toast.Error("Không lưu được", general ?? FirstError);
                return false;
            }
            FormState = FormState.Saved;
            _allowLeave = true;
            Toast.Success(result.Message ?? "Đã lưu");
            if (navigateAfter) await OnSavedAsync(result);
            return true;
        }
        catch (Exception ex)
        {
            FormState = FormState.Error;
            Toast.Error("Không lưu được", ex.Message);
            return false;
        }
    }

    [RelayCommand]
    private Task CancelAsync() => Navigation.CanGoBack ? Navigation.GoBackAsync() : Task.CompletedTask;

    public override async Task<bool> CanNavigateAwayAsync()
    {
        if (_allowLeave || !IsDirty) return true;
        switch (await Dialogs.AskUnsavedChangesAsync())
        {
            case UnsavedChoice.Discard:
                _allowLeave = true;
                return true;
            case UnsavedChoice.Save:
                // Lưu rồi tiếp tục đúng điều hướng người dùng đã chọn (không tự quay lại).
                return await SaveInternalAsync(navigateAfter: false);
            default:
                return false;
        }
    }
}
