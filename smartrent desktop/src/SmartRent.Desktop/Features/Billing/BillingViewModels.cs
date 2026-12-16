using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Components.Forms;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Billing;

public sealed record BillingRoomArgs(int OccupancyId, BillingMonth Period);

public sealed partial class BillingRowViewModel(BillingRow row) : ObservableObject
{
    public BillingRow Row { get; } = row;
    public bool CanSelect => Row.State == "ready";
    [ObservableProperty] public partial bool IsSelected { get; set; }

    public string StateLabel => Row.State switch
    {
        "missing-readings" => "Thiếu chỉ số", "ready" => "Sẵn sàng phát hành", "issued" => "Đã phát hành", "paid" => "Đã thanh toán", _ => Row.State
    };

    public StatusTone StateTone => Row.State switch
    {
        "missing-readings" => StatusTone.Danger, "ready" => StatusTone.Primary, "issued" => StatusTone.Warning, "paid" => StatusTone.Success, _ => StatusTone.Neutral
    };
}

/// <summary>
/// Tính tiền theo kỳ: danh sách lưu trú cần lập hóa đơn, trạng thái chỉ số/hóa đơn, tổng dự kiến; phát hành hàng loạt các phòng sẵn sàng.
/// KPI cùng định nghĩa với bộ lọc (thiếu chỉ số / sẵn sàng / đã phát hành / đã thanh toán).
/// </summary>
public sealed partial class BillingViewModel : PageViewModel, IRecipient<DataChangedMessage>
{
    private readonly IBillingService _billing;
    private readonly ILookupService _lookup;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IUserContext _user;
    private readonly IClock _clock;
    private readonly Debouncer _debouncer = new(TimeSpan.FromMilliseconds(300));
    private List<BillingRowViewModel> _all = [];
    private bool _active;
    private bool _suppress;

    public BillingViewModel(IBillingService billing, ILookupService lookup, INavigationService navigation, IDialogService dialogs, IToastService toast, IUserContext user,
        IClock clock, ILogger<BillingViewModel> logger)
    {
        _billing = billing;
        _lookup = lookup;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _user = user;
        _clock = clock;
        Logger = logger;
        Title = "Tính tiền phòng";
        Period = BillingMonth.FromDate(clock.Today);
        WeakReferenceMessenger.Default.Register(this);
    }

    public ObservableCollection<LookupItem> Properties { get; } = [];
    public ObservableCollection<BillingRowViewModel> Rows { get; } = [];
    public bool CanIssue => _user.Can(Permission.ManageBilling);
    public int MaxYear => _clock.Today.Year;

    [ObservableProperty] public partial BillingMonth Period { get; set; }
    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial string SearchText { get; set; } = string.Empty;
    [ObservableProperty] public partial string Filter { get; set; } = "all";
    [ObservableProperty] public partial BillingSummary? Summary { get; set; }
    [ObservableProperty] public partial int SelectedCount { get; set; }

    public bool HasSelection => SelectedCount > 0;
    partial void OnSelectedCountChanged(int value) => OnPropertyChanged(nameof(HasSelection));
    partial void OnPeriodChanged(BillingMonth value) { if (!_suppress && HasLoadedOnce) _ = ReloadAsync(); }
    partial void OnSelectedPropertyChanged(LookupItem? value) { if (!_suppress && HasLoadedOnce) _ = ReloadAsync(); }
    partial void OnSearchTextChanged(string value) => ApplyFilter();
    partial void OnFilterChanged(string value) => ApplyFilter();

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        _active = true;
        if (Properties.Count == 0)
        {
            Properties.Add(new LookupItem(0, "Tất cả cơ sở"));
            foreach (var p in _lookup.GetProperties()) Properties.Add(p);
            _suppress = true;
            SelectedProperty = Properties[0];
            _suppress = false;
        }
        if (!isBack && parameter is BillingMonth period)
        {
            _suppress = true;
            Period = period;
            _suppress = false;
        }
        if (!isBack && parameter is string filter) Filter = filter;
        return ReloadAsync();
    }

    public override void OnNavigatedFrom()
    {
        _active = false;
        base.OnNavigatedFrom();
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        var pid = SelectedProperty?.Id is > 0 ? SelectedProperty.Id : (int?)null;
        var rows = await _billing.GetPeriodAsync(Period, pid, null, ct);
        Summary = await _billing.GetSummaryAsync(Period, pid, ct);
        ct.ThrowIfCancellationRequested();
        foreach (var old in _all) old.PropertyChanged -= OnRowChanged;
        _all = rows.Select(r => new BillingRowViewModel(r)).ToList();
        foreach (var row in _all) row.PropertyChanged += OnRowChanged;
        SelectedCount = 0;
        Subtitle = $"{Period.Label} · {rows.Count} lưu trú cần hóa đơn";
        ApplyFilter();
        State = rows.Count == 0 ? ViewState.Empty : Rows.Count == 0 ? ViewState.NoResults : ViewState.Loaded;
    }

    private void OnRowChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(BillingRowViewModel.IsSelected)) SelectedCount = _all.Count(r => r.IsSelected);
    }

    private void ApplyFilter()
    {
        Rows.Clear();
        foreach (var r in _all.Where(r => Filter == "all" || r.Row.State == Filter || (Filter == "issued" && r.Row.State == "paid"))
                     .Where(r => TextSearch.Matches(SearchText, r.Row.RoomCode, r.Row.TenantName, r.Row.PropertyName, r.Row.InvoiceCode)))
            Rows.Add(r);
        if (HasLoadedOnce && _all.Count > 0) State = Rows.Count == 0 ? ViewState.NoResults : ViewState.Loaded;
    }

    public void Receive(DataChangedMessage message)
    {
        if (_active && HasLoadedOnce && message.Affects(EntityKind.Invoice, EntityKind.Reading, EntityKind.Payment, EntityKind.Occupancy, EntityKind.BillingPeriod))
            _ = _debouncer.RunAsync(_ => ReloadAsync());
    }

    [RelayCommand] private void SetFilter(string? filter) => Filter = filter ?? "all";
    [RelayCommand] private void ClearFilters() { SearchText = string.Empty; Filter = "all"; }
    [RelayCommand] private void PreviousPeriod() => Period = Period.Previous;
    [RelayCommand] private void NextPeriod() { if (Period < BillingMonth.FromDate(_clock.Today)) Period = Period.Next; }
    [RelayCommand] private Task OpenUtilitiesAsync() => _navigation.NavigateAsync(PageKey.Utilities, "missing");

    [RelayCommand]
    private void SelectAllReady()
    {
        var ready = Rows.Where(r => r.CanSelect).ToList();
        var select = ready.Any(r => !r.IsSelected);
        foreach (var r in ready) r.IsSelected = select;
    }

    [RelayCommand]
    private Task OpenAsync(BillingRowViewModel? row)
    {
        if (row is null) return Task.CompletedTask;
        return row.Row.InvoiceId is { } id
            ? _navigation.NavigateAsync(PageKey.InvoiceDetail, id)
            : _navigation.NavigateAsync(PageKey.BillingRoom, new BillingRoomArgs(row.Row.OccupancyId, Period));
    }

    [RelayCommand] private Task PreviewAsync(BillingRowViewModel? row) => row is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.BillingRoom, new BillingRoomArgs(row.Row.OccupancyId, Period));

    [RelayCommand]
    private async Task IssueSelectedAsync()
    {
        var selected = _all.Where(r => r.IsSelected && r.CanSelect).ToList();
        if (selected.Count == 0) return;
        var total = selected.Sum(r => r.Row.EstimatedTotal);
        if (!await _dialogs.ConfirmAsync($"Phát hành {selected.Count} hóa đơn", $"Phát hành hóa đơn kỳ {Period.Label} cho {selected.Count} phòng, tổng dự kiến {Money.Format(total)}.",
                "Phát hành", DialogTone.Primary, "Hóa đơn phát hành là bản chụp bất biến — sai sót xử lý bằng điều chỉnh có lý do hoặc hủy & lập lại. Mỗi phòng – kỳ chỉ một hóa đơn.")) return;
        var issueDate = Period == BillingMonth.FromDate(_clock.Today) ? _clock.Today : Period.LastDay < _clock.Today ? Period.LastDay : _clock.Today;
        var result = await _billing.IssueBulkAsync(Period, selected.Select(r => r.Row.OccupancyId).ToList(), issueDate);
        if (!result.Success)
        {
            _toast.Error("Không phát hành được", result.Message ?? result.ErrorSummary);
            return;
        }
        if (result.Value!.Skipped.Count > 0) await _dialogs.AlertAsync("Một số phòng chưa phát hành", string.Join("\n", result.Value.Skipped), DialogTone.Warning);
        else _toast.Success(result.Message ?? "Đã phát hành");
        await ReloadAsync();
    }

    public override void Dispose()
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        _debouncer.Dispose();
        base.Dispose();
    }
}

public sealed partial class ManualChargeRow : ObservableObject
{
    [ObservableProperty] public partial bool IsDiscount { get; set; }
    [ObservableProperty] public partial string Description { get; set; } = string.Empty;
    [ObservableProperty] public partial decimal? Amount { get; set; }

    public ManualCharge? ToCharge() => (Amount ?? 0) <= 0 || string.IsNullOrWhiteSpace(Description) ? null
        : new ManualCharge(IsDiscount ? InvoiceItemKind.Discount : InvoiceItemKind.Surcharge, Description.Trim(), Amount!.Value);
}

/// <summary>
/// Xem trước và phát hành hóa đơn một phòng: từng khoản với nguồn đơn giá, chỉ số dùng tính, số ngày tính, phí một lần (không thu lặp),
/// phụ thu/giảm trừ nhập tay. Phát hành tạo bản chụp bất biến; bấm lặp không tạo hóa đơn trùng.
/// </summary>
public sealed partial class BillingRoomViewModel : PageViewModel, ITransientPage
{
    private readonly IBillingService _billing;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IClock _clock;
    private readonly Debouncer _debouncer = new(TimeSpan.FromMilliseconds(400));
    private BillingRoomArgs? _args;

    public BillingRoomViewModel(IBillingService billing, INavigationService navigation, IDialogService dialogs, IToastService toast, IClock clock, ILogger<BillingRoomViewModel> logger)
    {
        _billing = billing;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _clock = clock;
        Logger = logger;
        Title = "Tính tiền phòng";
        Charges.CollectionChanged += (_, e) =>
        {
            if (e.NewItems is not null) foreach (ManualChargeRow r in e.NewItems) r.PropertyChanged += (_, _) => SchedulePreview();
            SchedulePreview();
        };
    }

    public ObservableCollection<ManualChargeRow> Charges { get; } = [];
    [ObservableProperty] public partial BillingPreview? Preview { get; set; }
    [ObservableProperty] public partial DateTime? IssueDate { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial bool IsIssuing { get; set; }

    public string? DueText => IssueDate is { } d && Preview is not null
        ? $"Hạn thanh toán: {DateFormats.Date(DateOnly.FromDateTime(d).AddDays(Preview.SuggestedDueDate.DayNumber - Preview.SuggestedIssueDate.DayNumber))}"
        : null;

    partial void OnIssueDateChanged(DateTime? value) => OnPropertyChanged(nameof(DueText));

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        if (parameter is BillingRoomArgs args) _args = args;
        return ReloadAsync();
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        if (_args is null)
        {
            State = ViewState.Error;
            ErrorMessage = "Thiếu thông tin lưu trú/kỳ.";
            return;
        }
        var preview = await _billing.PreviewAsync(_args.OccupancyId, _args.Period, CurrentCharges(), ct);
        ct.ThrowIfCancellationRequested();
        if (preview is null)
        {
            ErrorMessage = "Không tìm thấy lưu trú hoặc ngoài phạm vi được phân quyền.";
            State = ViewState.Error;
            return;
        }
        Preview = preview;
        Title = $"Tính tiền {preview.RoomCode} · {preview.Period.Label}";
        Subtitle = preview.TenantName;
        IssueDate ??= preview.SuggestedIssueDate.ToDateTime(TimeOnly.MinValue);
        OnPropertyChanged(nameof(DueText));
        State = ViewState.Loaded;
    }

    private List<ManualCharge> CurrentCharges() => Charges.Select(c => c.ToCharge()).OfType<ManualCharge>().ToList();

    private void SchedulePreview()
    {
        if (HasLoadedOnce) _ = _debouncer.RunAsync(_ => ReloadAsync());
    }

    [RelayCommand] private void AddSurcharge() => Charges.Add(new ManualChargeRow());
    [RelayCommand] private void AddDiscount() => Charges.Add(new ManualChargeRow { IsDiscount = true });
    [RelayCommand] private void RemoveCharge(ManualChargeRow? row) { if (row is not null) Charges.Remove(row); }
    [RelayCommand] private Task OpenInvoiceAsync() => Preview?.ExistingInvoice is { } i ? _navigation.NavigateAsync(PageKey.InvoiceDetail, i.Id) : Task.CompletedTask;
    [RelayCommand] private Task OpenUtilitiesAsync() => _navigation.NavigateAsync(PageKey.Utilities, "missing");

    [RelayCommand]
    private async Task IssueAsync()
    {
        if (Preview is null || _args is null || IsIssuing) return;
        if (Charges.Any(c => (c.Amount ?? 0) > 0 && string.IsNullOrWhiteSpace(c.Description)))
        {
            _toast.Warning("Thiếu nội dung", "Phụ thu/giảm trừ cần ghi nội dung.");
            return;
        }
        if (IssueDate is null || DateOnly.FromDateTime(IssueDate.Value) > _clock.Today)
        {
            _toast.Warning("Ngày phát hành không hợp lệ", "Ngày phát hành không được ở tương lai.");
            return;
        }
        if (!await _dialogs.ConfirmAsync("Phát hành hóa đơn", $"Phát hành hóa đơn kỳ {Preview.Period.Label} cho phòng {Preview.RoomCode}: {Money.Format(Preview.Total)}.",
                "Phát hành", DialogTone.Primary, "Sau khi phát hành, các khoản không sửa trực tiếp được — chỉ điều chỉnh có lý do.")) return;
        IsIssuing = true;
        try
        {
            var result = await _billing.IssueAsync(_args.OccupancyId, _args.Period, CurrentCharges(), DateOnly.FromDateTime(IssueDate.Value), Note);
            if (!result.Success)
            {
                _toast.Error("Không phát hành được", result.Message ?? result.ErrorSummary);
                await ReloadAsync();
                return;
            }
            _toast.Success(result.Message ?? "Đã phát hành hóa đơn");
            await _navigation.NavigateAsync(PageKey.InvoiceDetail, result.Value, replace: true);
        }
        finally
        {
            IsIssuing = false;
        }
    }

    public override void Dispose()
    {
        _debouncer.Dispose();
        base.Dispose();
    }
}
