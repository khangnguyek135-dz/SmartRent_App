using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Invoices;

public sealed record PeriodOption(BillingMonth? Period, string Label);

/// <summary>
/// Hóa đơn &amp; công nợ: danh sách (pill trạng thái = KPI, lọc cơ sở/kỳ, tìm kiếm, sắp xếp, phân trang trên toàn tập) và
/// bảng công nợ theo khách/phòng/cơ sở có tuổi nợ. Trạng thái suy ra từ giao dịch — không có nút “đánh dấu đã thu”.
/// </summary>
public sealed partial class InvoicesViewModel : ListPageViewModel<InvoiceRow>
{
    private readonly IInvoiceService _invoices;
    private readonly IPaymentService _payments;
    private readonly ILookupService _lookup;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IUserContext _user;
    private readonly IClock _clock;
    private bool _suppress;

    public InvoicesViewModel(IInvoiceService invoices, IPaymentService payments, ILookupService lookup, INavigationService navigation, IDialogService dialogs,
        IToastService toast, IUserContext user, IClock clock, ILogger<InvoicesViewModel> logger)
    {
        _invoices = invoices;
        _payments = payments;
        _lookup = lookup;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _user = user;
        _clock = clock;
        Logger = logger;
        Title = "Hóa đơn & Công nợ";
        Periods = [new PeriodOption(null, "Tất cả kỳ"), .. BillingMonth.Range(BillingMonth.FromDate(clock.Today).AddMonths(-11), BillingMonth.FromDate(clock.Today)).Reverse().Select(m => new PeriodOption(m, m.Label))];
        SelectedPeriodOption = Periods[0];
    }

    public ObservableCollection<LookupItem> Properties { get; } = [];
    public IReadOnlyList<PeriodOption> Periods { get; }
    public ObservableCollection<DebtRow> Debt { get; } = [];
    public bool CanRecordPayment => _user.Can(Permission.RecordPayments);

    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial PeriodOption SelectedPeriodOption { get; set; }
    private BillingMonth? SelectedPeriod => SelectedPeriodOption?.Period;
    [ObservableProperty] public partial string Filter { get; set; } = "all";
    [ObservableProperty] public partial InvoiceCounts? Counts { get; set; }
    [ObservableProperty] public partial int SelectedTab { get; set; }
    /// <summary>tenant · room · property</summary>
    [ObservableProperty] public partial string DebtGroup { get; set; } = "tenant";
    [ObservableProperty] public partial decimal DebtTotal { get; set; }

    protected override EntityKind[] WatchedKinds => [EntityKind.Invoice, EntityKind.Payment, EntityKind.Deposit];
    protected override bool HasActiveFilters => base.HasActiveFilters || SelectedProperty?.Id > 0 || SelectedPeriod is not null || Filter != "all";

    partial void OnSelectedPropertyChanged(LookupItem? value) { if (!_suppress) FilterChanged(); }
    partial void OnSelectedPeriodOptionChanged(PeriodOption value) { if (!_suppress) FilterChanged(); }
    partial void OnFilterChanged(string value) { if (!_suppress) FilterChanged(); }
    partial void OnDebtGroupChanged(string value) { if (HasLoadedOnce) _ = LoadDebtAsync(CancellationToken.None); }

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
        if (isBack || parameter is null) return;
        _suppress = true;
        switch (parameter)
        {
            case string filter:
                Filter = filter switch { "overdue" => "Overdue", "unpaid" => "unpaid", "pending" => "Pending", "debt" => "unpaid", _ => filter };
                if (filter == "debt") SelectedTab = 1;
                break;
            case BillingMonth period:
                SelectedPeriodOption = Periods.FirstOrDefault(p => p.Period == period) ?? Periods[0];
                break;
        }
        _suppress = false;
        Paging.Reset();
    }

    protected override void ResetFilters()
    {
        _suppress = true;
        SelectedProperty = Properties.FirstOrDefault();
        SelectedPeriodOption = Periods[0];
        Filter = "all";
        _suppress = false;
    }

    protected override Task<PagedResult<InvoiceRow>> QueryAsync(CancellationToken ct) =>
        _invoices.GetListAsync(new InvoiceQuery(SearchText, SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null, Filter, SelectedPeriod, null,
            Paging.PageIndex, Paging.PageSize, SortBy, SortDescending), ct);

    protected override async Task OnLoadedAsync(CancellationToken ct)
    {
        Counts = await _invoices.GetCountsAsync(SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null, SelectedPeriod, ct);
        await LoadDebtAsync(ct);
    }

    private async Task LoadDebtAsync(CancellationToken ct)
    {
        var rows = await _invoices.GetDebtAsync(DebtGroup, SelectedProperty?.Id is > 0 ? SelectedProperty.Id : null, ct);
        Debt.Clear();
        foreach (var r in rows) Debt.Add(r);
        DebtTotal = rows.Sum(r => r.Outstanding);
    }

    [RelayCommand] private void SetFilter(string? filter) => Filter = filter ?? "all";
    [RelayCommand] private Task OpenAsync(InvoiceRow? row) => row is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.InvoiceDetail, row.Id);
    [RelayCommand] private Task OpenBillingAsync() => _navigation.NavigateAsync(PageKey.Billing);

    [RelayCommand]
    private Task OpenDebtAsync(DebtRow? row) => row switch
    {
        { TenantId: { } tid } => _navigation.NavigateAsync(PageKey.TenantDetail, tid),
        { RoomId: { } rid } => _navigation.NavigateAsync(PageKey.RoomDetail, rid),
        { PropertyId: { } pid } => _navigation.NavigateAsync(PageKey.PropertyDetail, pid),
        _ => Task.CompletedTask
    };

    [RelayCommand]
    private async Task RecordPaymentAsync(object? target)
    {
        var (tenantId, invoiceId) = target switch
        {
            InvoiceRow r => ((int?)r.TenantId, (int?)r.Id),
            DebtRow { TenantId: { } t } => (t, null),
            _ => (null, null)
        };
        var dialog = new RecordPaymentDialogViewModel(_payments, _dialogs, _clock, tenantId, invoiceId);
        if (await _dialogs.ShowAsync<bool>(dialog)) _toast.Success(dialog.ResultMessage ?? "Đã ghi nhận thanh toán");
    }
}

/// <summary>
/// Chi tiết hóa đơn: các khoản (bất biến) + điều chỉnh có lý do, giao dịch đã phân bổ, nhật ký; ghi nhận thanh toán, điều chỉnh, hủy có lý do,
/// nhắc thanh toán (mô phỏng), xem trước bản in.
/// </summary>
public sealed partial class InvoiceDetailViewModel : PageViewModel, ITransientPage, IRecipient<DataChangedMessage>
{
    private readonly IInvoiceService _invoices;
    private readonly IPaymentService _payments;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IClock _clock;
    private int _id;

    public InvoiceDetailViewModel(IInvoiceService invoices, IPaymentService payments, INavigationService navigation, IDialogService dialogs, IToastService toast, IClock clock,
        ILogger<InvoiceDetailViewModel> logger)
    {
        _invoices = invoices;
        _payments = payments;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _clock = clock;
        Logger = logger;
        Title = "Chi tiết hóa đơn";
        WeakReferenceMessenger.Default.Register(this);
    }

    [ObservableProperty] public partial InvoiceDetail? Detail { get; set; }

    public bool IsCancelled => Detail?.Invoice.Status == InvoiceStatus.Cancelled;
    public string DueCaption => Detail is null ? string.Empty
        : Detail.DaysOverdue > 0 ? $"Quá hạn {Detail.DaysOverdue} ngày"
        : Detail.Row.Outstanding == 0 ? "Đã tất toán"
        : $"Còn {Detail.Invoice.DueDate.DayNumber - _clock.Today.DayNumber} ngày";

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        if (parameter is int id) _id = id;
        return ReloadAsync();
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        var detail = await _invoices.GetDetailAsync(_id, ct);
        ct.ThrowIfCancellationRequested();
        if (detail is null)
        {
            ErrorMessage = "Không tìm thấy hóa đơn hoặc ngoài phạm vi được phân quyền.";
            State = ViewState.Error;
            return;
        }
        Detail = detail;
        Title = $"Hóa đơn {detail.Invoice.Code}";
        Subtitle = $"{detail.Row.Period.Label} · phòng {detail.Row.RoomCode} · {detail.Row.TenantName}";
        OnPropertyChanged(nameof(IsCancelled));
        OnPropertyChanged(nameof(DueCaption));
        State = ViewState.Loaded;
    }

    public void Receive(DataChangedMessage message)
    {
        if (HasLoadedOnce && ReferenceEquals(_navigation.Current, this) && message.Affects(EntityKind.Invoice, EntityKind.Payment, EntityKind.Deposit)) _ = ReloadAsync();
    }

    [RelayCommand]
    private async Task RecordPaymentAsync()
    {
        if (Detail is null) return;
        var dialog = new RecordPaymentDialogViewModel(_payments, _dialogs, _clock, Detail.Invoice.TenantId, Detail.Invoice.Id);
        if (await _dialogs.ShowAsync<bool>(dialog))
        {
            _toast.Success(dialog.ResultMessage ?? "Đã ghi nhận thanh toán");
            await ReloadAsync();
        }
    }

    [RelayCommand]
    private async Task AdjustAsync()
    {
        if (Detail is null) return;
        if (await _dialogs.ShowAsync<bool>(new AdjustInvoiceDialogViewModel(_invoices, Detail.Row)))
        {
            _toast.Success("Đã điều chỉnh hóa đơn", "Khoản gốc giữ nguyên; điều chỉnh được ghi kèm lý do.");
            await ReloadAsync();
        }
    }

    [RelayCommand]
    private async Task CancelInvoiceAsync()
    {
        if (Detail is null) return;
        if (!Detail.CanCancel)
        {
            await _dialogs.AlertAsync("Không thể hủy hóa đơn", Detail.CancelBlockReason ?? "Hóa đơn không hủy được.", DialogTone.Warning);
            return;
        }
        var confirm = await _dialogs.ConfirmWithReasonAsync($"Hủy hóa đơn {Detail.Invoice.Code}", "Hóa đơn chuyển sang Đã hủy và không còn tính vào công nợ/doanh thu.",
            "Hủy hóa đơn", DialogTone.Danger, "Thao tác ghi nhật ký kèm lý do. Hóa đơn quá hạn không bao giờ bị hệ thống tự hủy.", "Ví dụ: lập sai chỉ số, đã lập lại hóa đơn đúng");
        if (!confirm.Confirmed) return;
        var result = await _invoices.CancelAsync(_id, confirm.Reason!);
        if (result.Success) _toast.Success(result.Message ?? "Đã hủy hóa đơn");
        else _toast.Error("Không hủy được", result.Message);
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task RemindAsync()
    {
        var result = await _invoices.RemindAsync(_id);
        if (result.Success) _toast.Info("Đã ghi nhận nhắc thanh toán", result.Message);
        else _toast.Warning("Chưa nhắc được", result.Message);
        await ReloadAsync();
    }

    [RelayCommand]
    private Task PrintPreviewAsync() => Detail is null ? Task.CompletedTask : _dialogs.ShowAsync<object>(new InvoicePrintDialogViewModel(Detail, _invoices.GetPrintHeader()));

    [RelayCommand] private Task OpenTenantAsync() => Detail is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.TenantDetail, Detail.Invoice.TenantId);
    [RelayCommand] private Task OpenRoomAsync() => Detail is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.RoomDetail, Detail.Invoice.RoomId);
    [RelayCommand] private Task OpenContractAsync() => Detail?.Invoice.ContractId is { } id ? _navigation.NavigateAsync(PageKey.ContractDetail, id) : Task.CompletedTask;
    [RelayCommand] private Task OpenPaymentAsync(PaymentRow? row) => row is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.PaymentDetail, row.Id);

    public override void Dispose()
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        base.Dispose();
    }
}
