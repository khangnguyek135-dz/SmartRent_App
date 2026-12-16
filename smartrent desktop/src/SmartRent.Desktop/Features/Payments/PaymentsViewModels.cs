using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Features.Invoices;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Payments;

public sealed record RangeOption(string Key, string Label);

/// <summary>
/// Giao dịch thu: sổ các lần nhận tiền (độc lập với hóa đơn, phân bổ vào một hoặc nhiều hóa đơn). Tổng “thực thu” không gồm cấn trừ cọc
/// và giao dịch đã hủy. Không sửa giao dịch — sai thì hủy có lý do rồi ghi lại.
/// </summary>
public sealed partial class PaymentsViewModel : ListPageViewModel<PaymentRow>
{
    private readonly IPaymentService _payments;
    private readonly ILookupService _lookup;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IUserContext _user;
    private readonly IClock _clock;
    private bool _suppress;

    public PaymentsViewModel(IPaymentService payments, ILookupService lookup, INavigationService navigation, IDialogService dialogs, IToastService toast,
        IUserContext user, IClock clock, ILogger<PaymentsViewModel> logger)
    {
        _payments = payments;
        _lookup = lookup;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _user = user;
        _clock = clock;
        Logger = logger;
        Title = "Giao dịch thu";
        SelectedRange = Ranges[0];
    }

    public ObservableCollection<LookupItem> Properties { get; } = [];
    public IReadOnlyList<RangeOption> Ranges { get; } =
        [new("month", "Tháng này"), new("last-month", "Tháng trước"), new("30d", "30 ngày qua"), new("90d", "90 ngày qua"), new("all", "Mọi thời gian")];
    public bool CanRecord => _user.Can(Permission.RecordPayments);

    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial RangeOption SelectedRange { get; set; }
    [ObservableProperty] public partial string Filter { get; set; } = "all";
    [ObservableProperty] public partial PaymentTotals? Totals { get; set; }

    protected override EntityKind[] WatchedKinds => [EntityKind.Payment, EntityKind.Invoice];
    protected override bool HasActiveFilters => base.HasActiveFilters || SelectedProperty?.Id > 0 || SelectedRange.Key != "month" || Filter != "all";

    partial void OnSelectedPropertyChanged(LookupItem? value) { if (!_suppress) FilterChanged(); }
    partial void OnSelectedRangeChanged(RangeOption value) { if (!_suppress) FilterChanged(); }
    partial void OnFilterChanged(string value) { if (!_suppress) FilterChanged(); }

    private (DateOnly? From, DateOnly? To) Range()
    {
        var today = _clock.Today;
        var first = new DateOnly(today.Year, today.Month, 1);
        return SelectedRange.Key switch
        {
            "month" => (first, today),
            "last-month" => (first.AddMonths(-1), first.AddDays(-1)),
            "30d" => (today.AddDays(-29), today),
            "90d" => (today.AddDays(-89), today),
            _ => (null, null)
        };
    }

    public string RangeText
    {
        get
        {
            var (from, to) = Range();
            return from is null ? "Mọi thời gian" : $"{DateFormats.Date(from.Value)} – {DateFormats.Date(to!.Value)}";
        }
    }

    private PaymentQuery BuildQuery()
    {
        var (from, to) = Range();
        return new PaymentQuery(SearchText, SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null, Filter, null, from, to, Paging.PageIndex, Paging.PageSize, SortBy, SortDescending);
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
        Filter = filter;
        _suppress = false;
        Paging.Reset();
    }

    protected override void ResetFilters()
    {
        _suppress = true;
        SelectedProperty = Properties.FirstOrDefault();
        SelectedRange = Ranges[0];
        Filter = "all";
        _suppress = false;
    }

    protected override Task<PagedResult<PaymentRow>> QueryAsync(CancellationToken ct) => _payments.GetListAsync(BuildQuery(), ct);

    protected override async Task OnLoadedAsync(CancellationToken ct)
    {
        Totals = await _payments.GetTotalsAsync(BuildQuery() with { Filter = "all" }, ct);
        OnPropertyChanged(nameof(RangeText));
    }

    [RelayCommand] private void SetFilter(string? filter) => Filter = filter ?? "all";
    [RelayCommand] private Task OpenAsync(PaymentRow? row) => row is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.PaymentDetail, row.Id);

    [RelayCommand]
    private async Task RecordPaymentAsync()
    {
        var dialog = new RecordPaymentDialogViewModel(_payments, _dialogs, _clock);
        if (!await _dialogs.ShowAsync<bool>(dialog)) return;
        _toast.Success(dialog.ResultMessage ?? "Đã ghi nhận thanh toán");
        if (dialog.CreatedPaymentId is { } id) await _navigation.NavigateAsync(PageKey.PaymentDetail, id);
    }
}

/// <summary>Chi tiết giao dịch thu: phân bổ vào hóa đơn, người ghi nhận; hủy giao dịch có lý do (hóa đơn liên quan tự tính lại công nợ).</summary>
public sealed partial class PaymentDetailViewModel : PageViewModel, ITransientPage
{
    private readonly IPaymentService _payments;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private int _id;

    public PaymentDetailViewModel(IPaymentService payments, INavigationService navigation, IDialogService dialogs, IToastService toast, ILogger<PaymentDetailViewModel> logger)
    {
        _payments = payments;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        Logger = logger;
        Title = "Chi tiết giao dịch";
    }

    [ObservableProperty] public partial PaymentDetail? Detail { get; set; }
    public bool IsVoided => Detail?.Payment.Status == PaymentStatus.Voided;
    public bool IsOffset => Detail?.Payment.Method == PaymentMethod.DepositOffset;

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        if (parameter is int id) _id = id;
        return ReloadAsync();
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        var detail = await _payments.GetDetailAsync(_id, ct);
        ct.ThrowIfCancellationRequested();
        if (detail is null)
        {
            ErrorMessage = "Không tìm thấy giao dịch hoặc ngoài phạm vi được phân quyền.";
            State = ViewState.Error;
            return;
        }
        Detail = detail;
        Title = $"Giao dịch {detail.Payment.Code}";
        Subtitle = $"{detail.Row.TenantName} · {DateFormats.DateTime(detail.Payment.ReceivedAt)}";
        OnPropertyChanged(nameof(IsVoided));
        OnPropertyChanged(nameof(IsOffset));
        State = ViewState.Loaded;
    }

    [RelayCommand]
    private async Task VoidAsync()
    {
        if (Detail is null || !Detail.CanVoid) return;
        var confirm = await _dialogs.ConfirmWithReasonAsync($"Hủy giao dịch {Detail.Payment.Code}",
            $"Giao dịch {Money.Format(Detail.Payment.Amount)} sẽ không còn hợp lệ; các hóa đơn được phân bổ trở lại trạng thái còn nợ tương ứng.",
            "Hủy giao dịch", DialogTone.Danger, "Không xóa giao dịch — giữ lại để đối soát. Ghi nhật ký kèm lý do.", "Ví dụ: ghi nhầm khách, tiền chưa về tài khoản");
        if (!confirm.Confirmed) return;
        var result = await _payments.VoidAsync(_id, confirm.Reason!);
        if (result.Success) _toast.Success(result.Message ?? "Đã hủy giao dịch");
        else _toast.Error("Không hủy được", result.Message);
        await ReloadAsync();
    }

    [RelayCommand] private Task OpenTenantAsync() => Detail is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.TenantDetail, Detail.Payment.TenantId);
    [RelayCommand] private Task OpenInvoiceAsync(AllocationRow? row) => row is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.InvoiceDetail, row.Invoice.Id);
}
