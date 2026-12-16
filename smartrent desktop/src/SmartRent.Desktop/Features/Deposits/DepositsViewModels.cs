using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Components.Forms;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Deposits;

/// <summary>
/// Sổ tiền cọc — khoản giữ hộ, tách khỏi doanh thu: số dư theo đợt ở (thiếu cọc, chờ hoàn sau trả phòng), sổ giao dịch;
/// nhận cọc, hoàn cọc, cấn trừ vào công nợ (tạo giao dịch “cấn trừ cọc”, không phải tiền thu mới), hủy giao dịch có lý do.
/// </summary>
public sealed partial class DepositsViewModel : PageViewModel, IRecipient<DataChangedMessage>
{
    private readonly IDepositService _deposits;
    private readonly ILookupService _lookup;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IUserContext _user;
    private readonly Debouncer _debouncer = new(TimeSpan.FromMilliseconds(300));
    private bool _active;
    private bool _suppress;

    public DepositsViewModel(IDepositService deposits, ILookupService lookup, INavigationService navigation, IDialogService dialogs, IToastService toast, IUserContext user,
        ILogger<DepositsViewModel> logger)
    {
        _deposits = deposits;
        _lookup = lookup;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _user = user;
        Logger = logger;
        Title = "Sổ tiền cọc";
        WeakReferenceMessenger.Default.Register(this);
    }

    public ObservableCollection<LookupItem> Properties { get; } = [];
    public ObservableCollection<DepositBalance> Balances { get; } = [];
    public ObservableCollection<DepositRow> Ledger { get; } = [];
    public bool CanManage => _user.Can(Permission.ManageDeposits);

    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial string SearchText { get; set; } = string.Empty;
    /// <summary>held · shortfall · refund · all</summary>
    [ObservableProperty] public partial string Filter { get; set; } = "held";
    [ObservableProperty] public partial DepositTotals? Totals { get; set; }
    [ObservableProperty] public partial int SelectedTab { get; set; }

    partial void OnSelectedPropertyChanged(LookupItem? value) { if (!_suppress && HasLoadedOnce) _ = ReloadAsync(); }
    partial void OnFilterChanged(string value) { if (!_suppress && HasLoadedOnce) _ = ReloadAsync(); }
    partial void OnSearchTextChanged(string value) { if (HasLoadedOnce) _ = _debouncer.RunAsync(_ => ReloadAsync()); }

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
        if (!isBack && parameter is string filter)
        {
            _suppress = true;
            Filter = filter;
            _suppress = false;
        }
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
        var balances = await _deposits.GetBalancesAsync(new DepositQuery(SearchText, pid, Filter), ct);
        var ledger = await _deposits.GetLedgerAsync(null, pid, SearchText, ct);
        Totals = await _deposits.GetTotalsAsync(pid, ct);
        ct.ThrowIfCancellationRequested();
        Balances.Clear();
        foreach (var b in balances) Balances.Add(b);
        Ledger.Clear();
        foreach (var r in ledger) Ledger.Add(r);
        Subtitle = $"{balances.Count} đợt ở · {ledger.Count} giao dịch cọc";
        State = ViewState.Loaded;
    }

    public void Receive(DataChangedMessage message)
    {
        if (_active && HasLoadedOnce && message.Affects(EntityKind.Deposit, EntityKind.Occupancy, EntityKind.Payment)) _ = _debouncer.RunAsync(_ => ReloadAsync());
    }

    [RelayCommand] private void SetFilter(string? filter) { Filter = filter ?? "held"; SelectedTab = 0; }
    [RelayCommand] private Task OpenTenantAsync(DepositBalance? b) => b is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.TenantDetail, b.TenantId);
    [RelayCommand] private Task OpenLedgerTenantAsync(DepositRow? r) => r is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.TenantDetail, r.TenantId);

    [RelayCommand] private Task ReceiveDepositAsync(DepositBalance? b) => OpenDialogAsync(b, DepositDialogMode.Receive);
    [RelayCommand] private Task RefundAsync(DepositBalance? b) => OpenDialogAsync(b, DepositDialogMode.Refund);
    [RelayCommand] private Task OffsetAsync(DepositBalance? b) => OpenDialogAsync(b, DepositDialogMode.Offset);

    private async Task OpenDialogAsync(DepositBalance? balance, DepositDialogMode mode)
    {
        if (balance is null) return;
        var dialog = new DepositTxnDialogViewModel(_deposits, balance, mode);
        if (!await _dialogs.ShowAsync<bool>(dialog)) return;
        _toast.Success(dialog.ResultMessage ?? "Đã ghi nhận");
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task VoidAsync(DepositRow? row)
    {
        if (row is null || row.IsVoided) return;
        var confirm = await _dialogs.ConfirmWithReasonAsync($"Hủy giao dịch cọc {row.Code}",
            $"{Core.Domain.Labels.Of(row.Type)} {Money.Format(row.Amount)} của {row.TenantName} sẽ không còn tính vào số dư cọc.", "Hủy giao dịch", DialogTone.Danger,
            row.Type == DepositTxnType.Deduction ? "Giao dịch cấn trừ đi kèm cũng bị hủy — công nợ hóa đơn được khôi phục." : "Giữ lại chứng từ để đối soát; ghi nhật ký kèm lý do.",
            "Ví dụ: ghi nhầm số tiền");
        if (!confirm.Confirmed) return;
        var result = await _deposits.VoidAsync(row.Id, confirm.Reason!);
        if (result.Success) _toast.Success(result.Message ?? "Đã hủy giao dịch cọc");
        else _toast.Error("Không hủy được", result.Message);
        await ReloadAsync();
    }

    public override void Dispose()
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        _debouncer.Dispose();
        base.Dispose();
    }
}

public enum DepositDialogMode { Receive, Refund, Offset }

public sealed partial class DepositTxnDialogViewModel : DialogViewModel
{
    private readonly IDepositService _deposits;

    public DepositTxnDialogViewModel(IDepositService deposits, DepositBalance balance, DepositDialogMode mode)
    {
        _deposits = deposits;
        Balance = balance;
        Mode = mode;
        Method = Methods.First(m => m.Value == PaymentMethod.BankTransfer);
        (Title, ConfirmText, Amount) = mode switch
        {
            DepositDialogMode.Receive => ("Nhận tiền cọc", "Ghi nhận", balance.Summary.Shortfall > 0 ? balance.Summary.Shortfall : (decimal?)null),
            DepositDialogMode.Refund => ("Hoàn tiền cọc", "Hoàn cọc", balance.Summary.Held),
            _ => ("Cấn trừ cọc vào công nợ", "Cấn trừ", balance.Offsettable)
        };
        Subtitle = $"{balance.TenantName} · phòng {balance.RoomCode} · đang giữ {Money.Format(balance.Summary.Held)}";
    }

    public DepositBalance Balance { get; }
    public DepositDialogMode Mode { get; }
    public string ConfirmText { get; }
    public bool ShowMethod => Mode != DepositDialogMode.Offset;
    public bool IsOffset => Mode == DepositDialogMode.Offset;
    public IReadOnlyList<EnumOption<PaymentMethod>> Methods => EnumOptions.CashMethods;
    public string? ResultMessage { get; private set; }

    public string Explanation => Mode switch
    {
        DepositDialogMode.Receive => "Tiền cọc là khoản giữ hộ — không tính doanh thu, không làm giảm công nợ hóa đơn.",
        DepositDialogMode.Refund => "Hoàn cọc làm giảm số dư cọc đang giữ. Khách còn nợ thì nên cấn trừ trước hoặc ghi rõ lý do.",
        _ => $"Dùng cọc trừ công nợ của đợt ở ({Money.Format(Balance.Outstanding)}). Tạo giao dịch “cấn trừ cọc” phân bổ vào hóa đơn đến hạn trước — không phải tiền thu mới."
    };

    [ObservableProperty] public partial decimal? Amount { get; set; }
    [ObservableProperty] public partial EnumOption<PaymentMethod>? Method { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        SetError(nameof(Amount), Validators.Positive(Amount, "số tiền"));
        if (HasErrors) return;
        IsBusy = true;
        try
        {
            var result = Mode switch
            {
                DepositDialogMode.Receive => await _deposits.RecordAsync(Balance.OccupancyId, DepositTxnType.Received, Amount!.Value, Method?.Value ?? PaymentMethod.Cash, Note),
                DepositDialogMode.Refund => await _deposits.RecordAsync(Balance.OccupancyId, DepositTxnType.Refund, Amount!.Value, Method?.Value ?? PaymentMethod.Cash, Note),
                _ => await _deposits.OffsetToInvoicesAsync(Balance.OccupancyId, Amount!.Value, Note)
            };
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
