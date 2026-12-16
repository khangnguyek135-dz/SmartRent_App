using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;

namespace SmartRent.Desktop.ViewModels;

public enum WizardStepState { Upcoming, Current, Done, Error }

public sealed partial class WizardStep(int index, string title, string description) : ObservableObject
{
    public int Index { get; } = index;
    public int Number => Index + 1;
    public string Title { get; } = title;
    public string Description { get; } = description;
    [ObservableProperty] public partial WizardStepState State { get; set; }
}

/// <summary>
/// Nền cho quy trình nhiều bước (nhận/trả/chuyển phòng): kiểm tra từng bước trước khi sang bước sau, quay lại bước đã qua,
/// xác nhận ở bước cuối mới ghi dữ liệu (một thao tác nguyên tử ở service). Kế thừa cảnh báo thay đổi chưa lưu của form.
/// </summary>
public abstract partial class WizardPageViewModel : FormPageViewModel
{
    protected WizardPageViewModel(INavigationService navigation, IDialogService dialogs, IToastService toast) : base(navigation, dialogs, toast)
    {
    }

    public ObservableCollection<WizardStep> Steps { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFirstStep), nameof(IsLastStep), nameof(CurrentStepInfo), nameof(NextText))]
    public partial int CurrentStep { get; set; }

    public bool IsFirstStep => CurrentStep == 0;
    public bool IsLastStep => CurrentStep == Steps.Count - 1;
    public WizardStep? CurrentStepInfo => CurrentStep >= 0 && CurrentStep < Steps.Count ? Steps[CurrentStep] : null;
    public virtual string FinishText => "Xác nhận";
    public string NextText => IsLastStep ? FinishText : "Tiếp tục";

    protected override bool IsDerivedProperty(string propertyName) =>
        propertyName is nameof(CurrentStep) or nameof(IsFirstStep) or nameof(IsLastStep) or nameof(CurrentStepInfo) or nameof(NextText)
        || IsWizardDerived(propertyName);

    /// <summary>Thuộc tính hiển thị riêng của wizard con (không phải dữ liệu nhập).</summary>
    protected virtual bool IsWizardDerived(string propertyName) => false;

    protected void DefineSteps(params (string Title, string Description)[] steps)
    {
        Steps.Clear();
        for (var i = 0; i < steps.Length; i++) Steps.Add(new WizardStep(i, steps[i].Title, steps[i].Description));
        CurrentStep = 0;
        RefreshStepStates();
    }

    /// <summary>Kiểm tra một bước; gọi SetError cho trường lỗi. Trả true nếu hợp lệ.</summary>
    protected abstract bool ValidateStep(int index);

    /// <summary>Khi đến một bước (chuẩn bị dữ liệu, ví dụ tính bảng quyết toán).</summary>
    protected virtual Task OnStepEnteredAsync(int index) => Task.CompletedTask;

    partial void OnCurrentStepChanged(int value)
    {
        RefreshStepStates();
        _ = OnStepEnteredAsync(value);
    }

    private void RefreshStepStates()
    {
        foreach (var step in Steps)
            step.State = step.Index == CurrentStep ? WizardStepState.Current
                : step.Index < CurrentStep ? (step.State == WizardStepState.Error ? WizardStepState.Error : WizardStepState.Done)
                : WizardStepState.Upcoming;
    }

    protected override bool Validate()
    {
        for (var i = 0; i < Steps.Count; i++)
        {
            if (ValidateStep(i)) continue;
            Steps[i].State = WizardStepState.Error;
            if (CurrentStep != i) CurrentStep = i;
            return false;
        }
        return true;
    }

    [RelayCommand]
    private async Task NextAsync()
    {
        if (IsLastStep)
        {
            await SaveCommand.ExecuteAsync(null);
            return;
        }
        ClearAllErrors();
        if (!ValidateStep(CurrentStep))
        {
            Steps[CurrentStep].State = WizardStepState.Error;
            Toast.Warning("Thông tin chưa hợp lệ", FirstError);
            return;
        }
        Steps[CurrentStep].State = WizardStepState.Done;
        CurrentStep++;
    }

    [RelayCommand]
    private void Back()
    {
        if (CurrentStep > 0) CurrentStep--;
    }

    /// <summary>Chỉ nhảy tới bước đã qua (hoặc bước kế tiếp khi bước hiện tại hợp lệ).</summary>
    [RelayCommand]
    private void GoToStep(WizardStep? step)
    {
        if (step is null || step.Index == CurrentStep) return;
        if (step.Index < CurrentStep)
        {
            CurrentStep = step.Index;
            return;
        }
        for (var i = CurrentStep; i < step.Index; i++)
        {
            ClearAllErrors();
            if (!ValidateStep(i))
            {
                Steps[i].State = WizardStepState.Error;
                CurrentStep = i;
                Toast.Warning("Hoàn thành bước này trước", FirstError);
                return;
            }
        }
        CurrentStep = step.Index;
    }
}
