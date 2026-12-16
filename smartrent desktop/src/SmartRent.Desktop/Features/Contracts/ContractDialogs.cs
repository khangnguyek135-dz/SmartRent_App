using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;
using SmartRent.Desktop.Features.Stays;
using SmartRent.Desktop.Services;

namespace SmartRent.Desktop.Features.Contracts;

/// <summary>Nền hộp thoại thao tác hợp đồng: gọi service, hiển thị lỗi theo trường hoặc lỗi chung, đóng khi thành công.</summary>
public abstract partial class ContractActionDialog : DialogViewModel
{
    protected ContractActionDialog(IContractService contracts, Contract contract, string title, string subtitle)
    {
        Contracts = contracts;
        Contract = contract;
        Title = title;
        Subtitle = subtitle;
    }

    protected IContractService Contracts { get; }
    public Contract Contract { get; }
    public ContractVersion Current => Contract.Current;

    [ObservableProperty] public partial string? GeneralError { get; set; }
    public string? ResultMessage { get; private set; }

    protected abstract bool ValidateInput();
    protected abstract Task<OperationResult> ExecuteAsync();

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        if (!ValidateInput()) return;
        IsBusy = true;
        try
        {
            var result = await ExecuteAsync();
            if (!result.Success)
            {
                GeneralError = ApplyErrors(result) ?? FirstError;
                return;
            }
            ResultMessage = result.Message;
            Close(true);
        }
        finally
        {
            IsBusy = false;
        }
    }
}

public sealed partial class ActivateContractDialogViewModel(IContractService contracts, Contract contract, DateOnly today)
    : ContractActionDialog(contracts, contract, "Ký & kích hoạt hợp đồng", $"{contract.Code} · kích hoạt không tự gán phòng — gán phòng qua Nhận phòng")
{
    public override DialogSize Size => DialogSize.Small;
    [ObservableProperty] public partial DateTime? SignedOn { get; set; } = today.ToDateTime(TimeOnly.MinValue);

    protected override bool ValidateInput()
    {
        SetError(nameof(SignedOn), SignedOn is null ? "Vui lòng chọn ngày ký." : DateOnly.FromDateTime(SignedOn.Value) > today ? "Ngày ký không được ở tương lai." : null);
        return !HasErrors;
    }

    protected override Task<OperationResult> ExecuteAsync() => Contracts.ActivateAsync(Contract.Id, DateOnly.FromDateTime(SignedOn!.Value));
}

public sealed partial class RenewContractDialogViewModel : ContractActionDialog
{
    public RenewContractDialogViewModel(IContractService contracts, Contract contract)
        : base(contracts, contract, "Gia hạn hợp đồng", $"{contract.Code} · tạo phiên bản mới nối tiếp, không ghi đè phiên bản cũ")
    {
        MonthlyRent = contract.Current.MonthlyRent;
        Recalculate();
    }

    public IReadOnlyList<int> Durations => DurationPresets.Months;
    public DateOnly NewStart => Contract.EndDate.AddDays(1);
    [ObservableProperty] public partial int DurationMonths { get; set; } = 12;
    [ObservableProperty] public partial decimal? MonthlyRent { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial string? Preview { get; set; }

    partial void OnDurationMonthsChanged(int value) => Recalculate();
    partial void OnMonthlyRentChanged(decimal? value) => Recalculate();

    private void Recalculate() => Preview = DurationMonths is >= 1 and <= 60
        ? $"Phiên bản v{Contract.Versions.Count + 1}: {DateFormats.Date(NewStart)} → {DateFormats.Date(ContractRules.EndDate(NewStart, DurationMonths))} · {Money.Format(MonthlyRent ?? 0)}/tháng"
        : null;

    [RelayCommand] private void SetDuration(int months) => DurationMonths = months;

    protected override bool ValidateInput()
    {
        SetError(nameof(DurationMonths), Validators.Range(DurationMonths, 1, 60, "thời hạn gia hạn"));
        SetError(nameof(MonthlyRent), Validators.Positive(MonthlyRent, "giá thuê"));
        return !HasErrors;
    }

    protected override Task<OperationResult> ExecuteAsync() => Contracts.RenewAsync(Contract.Id, new RenewalInput(DurationMonths, MonthlyRent ?? 0, Note));
}

public sealed partial class AmendContractDialogViewModel : ContractActionDialog
{
    private readonly DateOnly _today;

    public AmendContractDialogViewModel(IContractService contracts, Contract contract, DateOnly today)
        : base(contracts, contract, "Lập phụ lục hợp đồng", $"{contract.Code} · thay đổi phí, đơn giá, ngày thanh toán từ một ngày (không hồi tố)")
    {
        _today = today;
        var minimum = new[] { today, contract.Versions.Max(v => v.EffectiveFrom) }.Max();
        EffectiveFrom = minimum.ToDateTime(TimeOnly.MinValue);
        ServiceFee = contract.Current.ServiceFee;
        FixUtilityPrices = contract.Current.FixUtilityPrices;
        ElectricityPrice = contract.Current.FixUtilityPrices ? contract.Current.ElectricityPrice : null;
        WaterPrice = contract.Current.FixUtilityPrices ? contract.Current.WaterPrice : null;
        PaymentDay = contract.Current.PaymentDay;
    }

    public override DialogSize Size => DialogSize.Medium;
    [ObservableProperty] public partial DateTime? EffectiveFrom { get; set; }
    [ObservableProperty] public partial decimal? ServiceFee { get; set; }
    [ObservableProperty] public partial bool FixUtilityPrices { get; set; }
    [ObservableProperty] public partial decimal? ElectricityPrice { get; set; }
    [ObservableProperty] public partial decimal? WaterPrice { get; set; }
    [ObservableProperty] public partial int PaymentDay { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }

    protected override bool ValidateInput()
    {
        SetError(nameof(EffectiveFrom), EffectiveFrom is null ? "Vui lòng chọn ngày hiệu lực." : DateOnly.FromDateTime(EffectiveFrom.Value) < _today ? "Không áp dụng hồi tố." : null);
        SetError(nameof(ServiceFee), Validators.NonNegative(ServiceFee, "phí dịch vụ"));
        if (FixUtilityPrices)
        {
            SetError(nameof(ElectricityPrice), Validators.Positive(ElectricityPrice, "giá điện"));
            SetError(nameof(WaterPrice), Validators.Positive(WaterPrice, "giá nước"));
        }
        SetError(nameof(PaymentDay), Validators.Range(PaymentDay, 1, 28, "ngày thanh toán"));
        SetError(nameof(Note), Validators.Text(Note, "nội dung phụ lục", 500));
        return !HasErrors;
    }

    protected override Task<OperationResult> ExecuteAsync() => Contracts.AmendAsync(Contract.Id, new AmendmentInput(DateOnly.FromDateTime(EffectiveFrom!.Value),
        ServiceFee ?? 0, FixUtilityPrices, ElectricityPrice ?? 0, WaterPrice ?? 0, PaymentDay, Note!.Trim()));
}

public sealed partial class AdjustPriceDialogViewModel : ContractActionDialog
{
    private readonly DateOnly _today;

    public AdjustPriceDialogViewModel(IContractService contracts, Contract contract, DateOnly today)
        : base(contracts, contract, "Điều chỉnh giá thuê", $"{contract.Code} · áp dụng từ ngày hiệu lực; hóa đơn đã phát hành giữ nguyên")
    {
        _today = today;
        var nextPeriod = BillingMonth.FromDate(today).Next.FirstDay;
        var minimum = new[] { nextPeriod, contract.Versions.Max(v => v.EffectiveFrom) }.Max();
        EffectiveFrom = minimum.ToDateTime(TimeOnly.MinValue);
        NewRent = contract.Current.MonthlyRent;
    }

    public override DialogSize Size => DialogSize.Small;
    [ObservableProperty] public partial DateTime? EffectiveFrom { get; set; }
    [ObservableProperty] public partial decimal? NewRent { get; set; }
    [ObservableProperty] public partial string? Reason { get; set; }

    protected override bool ValidateInput()
    {
        SetError(nameof(EffectiveFrom), EffectiveFrom is null ? "Vui lòng chọn ngày hiệu lực." : DateOnly.FromDateTime(EffectiveFrom.Value) < _today ? "Không áp dụng hồi tố." : null);
        SetError(nameof(NewRent), Validators.Positive(NewRent, "giá thuê mới") ?? (NewRent == Contract.Current.MonthlyRent ? "Giá mới trùng giá hiện tại." : null));
        SetError(nameof(Reason), Validators.Text(Reason, "lý do điều chỉnh", 300) ?? (Reason!.Trim().Length < 5 ? "Lý do ít nhất 5 ký tự." : null));
        return !HasErrors;
    }

    protected override Task<OperationResult> ExecuteAsync() =>
        Contracts.AdjustPriceAsync(Contract.Id, DateOnly.FromDateTime(EffectiveFrom!.Value), NewRent ?? 0, Reason!.Trim());
}

public sealed partial class TerminateContractDialogViewModel : ContractActionDialog
{
    public TerminateContractDialogViewModel(IContractService contracts, Contract contract, DateOnly today, bool tenantStaying)
        : base(contracts, contract, "Thanh lý hợp đồng", $"{contract.Code} · kết thúc hiệu lực hợp đồng")
    {
        TenantStaying = tenantStaying;
        Date = today.ToDateTime(TimeOnly.MinValue);
    }

    public override DialogSize Size => DialogSize.Small;
    public bool TenantStaying { get; }
    [ObservableProperty] public partial DateTime? Date { get; set; }
    [ObservableProperty] public partial string? Reason { get; set; }

    protected override bool ValidateInput()
    {
        SetError(nameof(Date), Date is null ? "Vui lòng chọn ngày thanh lý." : DateOnly.FromDateTime(Date.Value) < Contract.StartDate ? "Không trước ngày bắt đầu hợp đồng." : null);
        SetError(nameof(Reason), Validators.Text(Reason, "lý do thanh lý", 300) ?? (Reason!.Trim().Length < 5 ? "Lý do ít nhất 5 ký tự." : null));
        return !HasErrors;
    }

    protected override Task<OperationResult> ExecuteAsync() => Contracts.TerminateAsync(Contract.Id, DateOnly.FromDateTime(Date!.Value), Reason!.Trim());
}
