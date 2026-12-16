using System.Collections.ObjectModel;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Forms;
using SmartRent.Desktop.Services;

namespace SmartRent.Desktop.Features.Invoices;

public sealed partial class AllocationRowViewModel(InvoiceRow invoice) : ObservableObject
{
    public InvoiceRow Invoice { get; } = invoice;
    [ObservableProperty] public partial decimal? Amount { get; set; }
    public bool IsOver => Amount > Invoice.Outstanding;
}

/// <summary>
/// Ghi nhận thu tiền: chọn khách → hóa đơn còn nợ → số tiền (tự phân bổ hóa đơn đến hạn trước, hoặc phân bổ tay cho nhiều hóa đơn).
/// Khóa chống ghi trùng sinh một lần cho mỗi lần mở hộp thoại — bấm “Ghi nhận” nhiều lần không tạo nhiều giao dịch;
/// giao dịch giống giao dịch gần đây (cùng khách, số tiền, tham chiếu trong 24 giờ) phải xác nhận thêm.
/// </summary>
public sealed partial class RecordPaymentDialogViewModel : DialogViewModel
{
    private readonly IPaymentService _payments;
    private readonly IDialogService _dialogs;
    private readonly IClock _clock;
    private readonly int? _focusInvoiceId;
    private readonly string _idempotencyKey = $"pay-{Guid.NewGuid():N}";
    private bool _syncing;

    public RecordPaymentDialogViewModel(IPaymentService payments, IDialogService dialogs, IClock clock, int? tenantId = null, int? invoiceId = null)
    {
        _payments = payments;
        _dialogs = dialogs;
        _clock = clock;
        _focusInvoiceId = invoiceId;
        Title = "Ghi nhận thu tiền";
        Subtitle = "Ghi nhận tiền đã thực nhận — trạng thái hóa đơn tự cập nhật theo giao dịch";
        FixedTenant = tenantId is not null;
        foreach (var p in payments.GetPayers()) Payers.Add(p);
        ReceivedDate = clock.Now.Date;
        Method = Methods.First(m => m.Value == PaymentMethod.BankTransfer);
        SelectedPayer = Payers.FirstOrDefault(p => p.Id == tenantId);
    }

    public override DialogSize Size => DialogSize.Large;
    public ObservableCollection<LookupItem> Payers { get; } = [];
    public ObservableCollection<AllocationRowViewModel> Allocations { get; } = [];
    public IReadOnlyList<EnumOption<PaymentMethod>> Methods => EnumOptions.CashMethods;
    public bool FixedTenant { get; }
    public int? CreatedPaymentId { get; private set; }
    public string? ResultMessage { get; private set; }

    [ObservableProperty] public partial LookupItem? SelectedPayer { get; set; }
    [ObservableProperty] public partial decimal? Amount { get; set; }
    [ObservableProperty] public partial bool AutoAllocate { get; set; } = true;
    [ObservableProperty] public partial EnumOption<PaymentMethod>? Method { get; set; }
    [ObservableProperty] public partial DateTime? ReceivedDate { get; set; }
    [ObservableProperty] public partial string? Reference { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }
    [ObservableProperty] public partial bool IsLoadingInvoices { get; set; }

    public decimal TotalOutstanding => Allocations.Sum(a => a.Invoice.Outstanding);
    public decimal Allocated => Allocations.Sum(a => a.Amount ?? 0);
    public decimal Remaining => TotalOutstanding - (Amount ?? 0);
    public bool NeedsReference => Method?.Value == PaymentMethod.BankTransfer;

    partial void OnSelectedPayerChanged(LookupItem? value) => _ = LoadInvoicesAsync();
    partial void OnMethodChanged(EnumOption<PaymentMethod>? value) => OnPropertyChanged(nameof(NeedsReference));

    partial void OnAmountChanged(decimal? value)
    {
        if (!_syncing && AutoAllocate) Distribute();
        RaiseTotals();
    }

    partial void OnAutoAllocateChanged(bool value)
    {
        if (value) Distribute();
    }

    private async Task LoadInvoicesAsync()
    {
        foreach (var a in Allocations) a.PropertyChanged -= OnAllocationChanged;
        Allocations.Clear();
        if (SelectedPayer is null) return;
        IsLoadingInvoices = true;
        try
        {
            var open = await _payments.GetOpenInvoicesAsync(SelectedPayer.Id);
            foreach (var invoice in open)
            {
                var row = new AllocationRowViewModel(invoice);
                row.PropertyChanged += OnAllocationChanged;
                Allocations.Add(row);
            }
            _syncing = true;
            Amount = _focusInvoiceId is { } focus && open.FirstOrDefault(i => i.Id == focus) is { } target ? target.Outstanding : open.Sum(i => i.Outstanding);
            _syncing = false;
            if (_focusInvoiceId is not null && Allocations.Count > 1)
            {
                AutoAllocate = false;
                foreach (var a in Allocations) a.Amount = a.Invoice.Id == _focusInvoiceId ? a.Invoice.Outstanding : null;
            }
            else Distribute();
            RaiseTotals();
        }
        finally
        {
            IsLoadingInvoices = false;
        }
    }

    private void OnAllocationChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(AllocationRowViewModel.Amount) || _syncing) return;
        AutoAllocate = false;
        _syncing = true;
        Amount = Allocated;
        _syncing = false;
        RaiseTotals();
    }

    /// <summary>Tự phân bổ: hóa đơn đến hạn sớm nhất trước.</summary>
    private void Distribute()
    {
        _syncing = true;
        var remaining = Amount ?? 0;
        foreach (var a in Allocations)
        {
            var take = Math.Min(remaining, a.Invoice.Outstanding);
            a.Amount = take > 0 ? take : null;
            remaining -= take;
        }
        _syncing = false;
        RaiseTotals();
    }

    private void RaiseTotals()
    {
        OnPropertyChanged(nameof(TotalOutstanding));
        OnPropertyChanged(nameof(Allocated));
        OnPropertyChanged(nameof(Remaining));
    }

    [RelayCommand] private void PayAll() { AutoAllocate = true; Amount = TotalOutstanding; }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        SetError(nameof(SelectedPayer), SelectedPayer is null ? "Vui lòng chọn khách thanh toán." : null);
        SetError(nameof(Amount), Validators.Positive(Amount, "số tiền") ?? (Amount > TotalOutstanding ? $"Vượt tổng công nợ ({Money.Format(TotalOutstanding)})." : null));
        SetError(nameof(ReceivedDate), ReceivedDate is null ? "Vui lòng chọn ngày nhận." : DateOnly.FromDateTime(ReceivedDate.Value) > _clock.Today ? "Ngày nhận không được ở tương lai." : null);
        SetError(nameof(Reference), NeedsReference && string.IsNullOrWhiteSpace(Reference) ? "Chuyển khoản cần mã tham chiếu để đối soát." : null);
        if (!AutoAllocate && Allocated != Amount) GeneralError = $"Tổng phân bổ ({Money.Format(Allocated)}) phải bằng số tiền thu.";
        if (Allocations.Any(a => a.IsOver)) GeneralError = "Có hóa đơn phân bổ vượt số còn nợ.";
        if (HasErrors || GeneralError is not null) return;
        await SubmitAsync(confirmDuplicate: false);
    }

    private async Task SubmitAsync(bool confirmDuplicate)
    {
        IsBusy = true;
        try
        {
            var receivedAt = DateOnly.FromDateTime(ReceivedDate!.Value) == _clock.Today ? _clock.Now : ReceivedDate.Value.Date.AddHours(12);
            var allocations = AutoAllocate ? [] : Allocations.Where(a => (a.Amount ?? 0) > 0).Select(a => new AllocationInput(a.Invoice.Id, a.Amount!.Value)).ToList();
            var result = await _payments.RecordAsync(new PaymentInput(SelectedPayer!.Id, Amount!.Value, Method?.Value ?? PaymentMethod.Cash, receivedAt, Reference, Note,
                allocations, _idempotencyKey, confirmDuplicate));
            if (!result.Success)
            {
                if (result.Errors.Any(e => e.Field == "possible-duplicate"))
                {
                    IsBusy = false;
                    var message = result.Errors.First(e => e.Field == "possible-duplicate").Message;
                    if (await _dialogs.ConfirmAsync("Có thể ghi trùng", message, "Vẫn ghi nhận", DialogTone.Warning, "Chỉ tiếp tục nếu chắc chắn đây là khoản thu khác."))
                        await SubmitAsync(confirmDuplicate: true);
                    return;
                }
                GeneralError = ApplyErrors(result) ?? FirstError;
                return;
            }
            CreatedPaymentId = result.Value;
            ResultMessage = result.Message;
            Close(true);
        }
        finally
        {
            IsBusy = false;
        }
    }
}

/// <summary>Điều chỉnh hóa đơn đã phát hành: tăng (phụ thu) hoặc giảm (giảm trừ) kèm nội dung và lý do — khoản gốc giữ nguyên.</summary>
public sealed partial class AdjustInvoiceDialogViewModel : DialogViewModel
{
    private readonly IInvoiceService _invoices;
    private readonly InvoiceRow _invoice;

    public AdjustInvoiceDialogViewModel(IInvoiceService invoices, InvoiceRow invoice)
    {
        _invoices = invoices;
        _invoice = invoice;
        Title = "Điều chỉnh hóa đơn";
        Subtitle = $"{invoice.Code} · tổng hiện tại {Money.Format(invoice.Total)} · đã thu {Money.Format(invoice.Paid)}";
    }

    public override DialogSize Size => DialogSize.Small;
    [ObservableProperty] public partial bool IsDecrease { get; set; } = true;
    [ObservableProperty] public partial decimal? Amount { get; set; }
    [ObservableProperty] public partial string? Description { get; set; }
    [ObservableProperty] public partial string? Reason { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }

    public string NewTotalText => Amount is { } a ? $"Tổng sau điều chỉnh: {Money.Format(Math.Max(0, _invoice.Total + (IsDecrease ? -a : a)))}" : string.Empty;
    partial void OnAmountChanged(decimal? value) => OnPropertyChanged(nameof(NewTotalText));
    partial void OnIsDecreaseChanged(bool value) => OnPropertyChanged(nameof(NewTotalText));

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        SetError(nameof(Amount), Validators.Positive(Amount, "số tiền"));
        SetError(nameof(Description), Validators.Text(Description, "nội dung", 200));
        SetError(nameof(Reason), Validators.Text(Reason, "lý do", 300) ?? (Reason!.Trim().Length < 5 ? "Lý do ít nhất 5 ký tự." : null));
        if (HasErrors) return;
        IsBusy = true;
        try
        {
            var result = await _invoices.AdjustAsync(_invoice.Id, IsDecrease ? -Amount!.Value : Amount!.Value, Description!, Reason!);
            if (!result.Success)
            {
                GeneralError = ApplyErrors(result) ?? FirstError;
                return;
            }
            Close(true);
        }
        finally
        {
            IsBusy = false;
        }
    }
}

/// <summary>Xem trước bản in hóa đơn (bố cục A5 đơn giản); in qua hộp thoại in của Windows.</summary>
public sealed partial class InvoicePrintDialogViewModel : DialogViewModel
{
    public InvoicePrintDialogViewModel(InvoiceDetail detail, InvoicePrintHeader header)
    {
        Detail = detail;
        Header = header;
        Title = $"Bản in hóa đơn {detail.Invoice.Code}";
        Subtitle = "Xem trước — in qua hộp thoại in của Windows";
    }

    public InvoiceDetail Detail { get; }
    public InvoicePrintHeader Header { get; }
    public override DialogSize Size => DialogSize.Large;
    public string AmountInWords => $"Tổng cộng: {Money.Format(Detail.Invoice.Total)}";
}
