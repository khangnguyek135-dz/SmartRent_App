using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Components.Media;
using SmartRent.Desktop.Features.Stays;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Contracts;

/// <summary>Dòng lịch sử phiên bản hợp đồng (so sánh với phiên bản trước).</summary>
public sealed record ContractVersionRow(ContractVersion Version, bool IsCurrent, string Changes)
{
    public int VersionNo => Version.VersionNo;
    public ContractVersionKind Kind => Version.Kind;
}

/// <summary>
/// Chi tiết hợp đồng: điều khoản đang áp dụng, lịch sử phiên bản (gia hạn/phụ lục/điều chỉnh giá), lưu trú &amp; cọc, hóa đơn, ảnh hợp đồng, nhật ký.
/// Mỗi thao tác là nghiệp vụ riêng có xác nhận — không có nút “xóa” đại diện cho mọi thứ (lỗi website).
/// </summary>
public sealed partial class ContractDetailViewModel : PageViewModel, ITransientPage, IRecipient<DataChangedMessage>
{
    private readonly IContractService _contracts;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IClock _clock;
    private int _id;

    public ContractDetailViewModel(IContractService contracts, INavigationService navigation, IDialogService dialogs, IToastService toast, IClock clock,
        ILogger<ContractDetailViewModel> logger)
    {
        _contracts = contracts;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _clock = clock;
        Logger = logger;
        Title = "Chi tiết hợp đồng";
        WeakReferenceMessenger.Default.Register(this);
        Files.CollectionChanged += (_, _) => { if (!_loadingFiles) FilesDirty = true; };
    }

    private bool _loadingFiles;

    [ObservableProperty] public partial ContractDetail? Detail { get; set; }
    [ObservableProperty] public partial int SelectedTab { get; set; }
    [ObservableProperty] public partial IReadOnlyList<ContractVersionRow> Versions { get; set; } = [];
    [ObservableProperty] public partial bool FilesDirty { get; set; }
    public ObservableCollection<ImageItem> Files { get; } = [];

    public Contract? Contract => Detail?.Contract;
    public bool IsDraft => Contract?.Status == ContractStatus.Draft;
    public bool TenantStaying => Detail?.Occupancy?.Status == OccupancyStatus.Active;
    public bool CanCheckIn => Detail is { Contract.Status: ContractStatus.Active or ContractStatus.Draft } && Detail.Occupancy is null;
    public string RemainingValue => Detail?.Summary.Status switch
    {
        null or ContractDisplayStatus.Terminated or ContractDisplayStatus.Draft => "—",
        _ => Math.Abs(Detail.Summary.DaysRemaining).ToString("N0")
    };

    public string RemainingCaption => Detail?.Summary.Status switch
    {
        ContractDisplayStatus.Terminated => "Đã thanh lý",
        ContractDisplayStatus.Draft => "Chưa ký",
        _ when Detail?.Summary.DaysRemaining < 0 => "ngày đã quá hạn",
        _ => "ngày còn lại"
    };

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        if (parameter is int id) _id = id;
        return ReloadAsync();
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        var detail = await _contracts.GetDetailAsync(_id, ct);
        ct.ThrowIfCancellationRequested();
        if (detail is null)
        {
            ErrorMessage = "Không tìm thấy hợp đồng (có thể là nháp đã hủy) hoặc nằm ngoài phạm vi được phân quyền.";
            State = ViewState.Error;
            return;
        }
        Detail = detail;
        Title = $"Hợp đồng {detail.Contract.Code}";
        Subtitle = $"{detail.Summary.TenantName} · phòng {detail.Room.Code} · {detail.Property.Name}";
        var today = _clock.Today;
        var ordered = detail.Contract.Versions.OrderBy(v => v.VersionNo).ToList();
        Versions = ordered.Select((v, i) => new ContractVersionRow(v, ReferenceEquals(v, detail.CurrentTerms) || v.VersionNo == detail.CurrentTerms.VersionNo,
            i == 0 ? "Phiên bản gốc" : Describe(ordered[i - 1], v))).Reverse().ToList();
        _loadingFiles = true;
        Files.Clear();
        foreach (var f in detail.Contract.Files) Files.Add(new ImageItem { Id = f.Id, Source = f.Source, Caption = f.FileName });
        _loadingFiles = false;
        FilesDirty = false;
        foreach (var name in new[] { nameof(Contract), nameof(IsDraft), nameof(TenantStaying), nameof(CanCheckIn), nameof(RemainingValue), nameof(RemainingCaption) }) OnPropertyChanged(name);
        State = ViewState.Loaded;
    }

    private static string Describe(ContractVersion before, ContractVersion after)
    {
        var parts = new List<string>();
        if (after.EndDate != before.EndDate) parts.Add($"Kết thúc {DateFormats.Date(before.EndDate)} → {DateFormats.Date(after.EndDate)}");
        if (after.MonthlyRent != before.MonthlyRent) parts.Add($"Giá {Money.Format(before.MonthlyRent)} → {Money.Format(after.MonthlyRent)}");
        if (after.ServiceFee != before.ServiceFee) parts.Add($"Dịch vụ {Money.Format(before.ServiceFee)} → {Money.Format(after.ServiceFee)}");
        if (after.FixUtilityPrices != before.FixUtilityPrices || after.ElectricityPrice != before.ElectricityPrice || after.WaterPrice != before.WaterPrice)
            parts.Add(after.FixUtilityPrices ? $"Cố định điện {Money.Format(after.ElectricityPrice)}, nước {Money.Format(after.WaterPrice)}" : "Đơn giá điện nước theo bảng giá cơ sở");
        if (after.PaymentDay != before.PaymentDay) parts.Add($"Ngày thanh toán {before.PaymentDay} → {after.PaymentDay}");
        return parts.Count == 0 ? "Không đổi điều khoản giá/thời hạn" : string.Join(" · ", parts);
    }

    public void Receive(DataChangedMessage message)
    {
        if (HasLoadedOnce && ReferenceEquals(_navigation.Current, this) && message.Affects(EntityKind.Contract, EntityKind.Occupancy, EntityKind.Invoice, EntityKind.Payment, EntityKind.Deposit))
            _ = ReloadAsync();
    }

    private async Task RunDialogAsync(ContractActionDialog dialog)
    {
        if (await _dialogs.ShowAsync<bool>(dialog))
        {
            _toast.Success(dialog.ResultMessage ?? "Đã cập nhật hợp đồng");
            await ReloadAsync();
        }
    }

    [RelayCommand] private Task EditAsync() => _navigation.NavigateAsync(PageKey.ContractEditor, new ContractEditorArgs(_id));
    [RelayCommand] private Task ActivateAsync() => Contract is null ? Task.CompletedTask : RunDialogAsync(new ActivateContractDialogViewModel(_contracts, Contract, _clock.Today));
    [RelayCommand] private Task RenewAsync() => Contract is null ? Task.CompletedTask : RunDialogAsync(new RenewContractDialogViewModel(_contracts, Contract));
    [RelayCommand] private Task AmendAsync() => Contract is null ? Task.CompletedTask : RunDialogAsync(new AmendContractDialogViewModel(_contracts, Contract, _clock.Today));
    [RelayCommand] private Task AdjustPriceAsync() => Contract is null ? Task.CompletedTask : RunDialogAsync(new AdjustPriceDialogViewModel(_contracts, Contract, _clock.Today));
    [RelayCommand] private Task TerminateAsync() => Contract is null ? Task.CompletedTask : RunDialogAsync(new TerminateContractDialogViewModel(_contracts, Contract, _clock.Today, TenantStaying));
    [RelayCommand] private Task OpenTenantAsync() => Detail is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.TenantDetail, Detail.Contract.TenantId);
    [RelayCommand] private Task OpenRoomAsync() => Detail is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.RoomDetail, Detail.Room.Id);
    [RelayCommand] private Task OpenInvoiceAsync(InvoiceRow? row) => row is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.InvoiceDetail, row.Id);
    [RelayCommand] private Task OpenContractAsync(ContractSummary? c) => c is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.ContractDetail, c.Id);
    [RelayCommand] private Task CheckInAsync() => Detail is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.CheckIn, new CheckInArgs(Detail.Room.Id, Detail.Contract.TenantId));
    [RelayCommand] private Task CheckOutAsync() => Detail?.Occupancy is { } o ? _navigation.NavigateAsync(PageKey.CheckOut, o.OccupancyId) : Task.CompletedTask;

    [RelayCommand]
    private async Task CancelDraftAsync()
    {
        if (Contract is null) return;
        var confirm = await _dialogs.ConfirmWithReasonAsync("Hủy hợp đồng nháp", $"Xóa hợp đồng nháp {Contract.Code}. Chỉ dùng cho nháp lập nhầm — hợp đồng đã ký phải thanh lý để giữ lịch sử.",
            "Hủy nháp", DialogTone.Danger, null, "Ví dụ: khách không thuê nữa");
        if (!confirm.Confirmed) return;
        var result = await _contracts.CancelDraftAsync(_id, confirm.Reason!);
        if (!result.Success)
        {
            _toast.Error("Không hủy được", result.Message);
            return;
        }
        _toast.Success(result.Message ?? "Đã hủy hợp đồng nháp");
        if (_navigation.CanGoBack) await _navigation.GoBackAsync();
        else await _navigation.NavigateAsync(PageKey.Contracts, root: true);
    }

    [RelayCommand]
    private async Task SaveFilesAsync()
    {
        var result = await _contracts.SetFilesAsync(_id, Files.Select(f => new ContractFile { Id = f.Id, FileName = f.DisplayName, Source = f.Source }).ToList());
        if (result.Success)
        {
            _toast.Success(result.Message ?? "Đã lưu ảnh hợp đồng");
            FilesDirty = false;
        }
        else _toast.Error("Không lưu được", result.Message);
    }

    public override async Task<bool> CanNavigateAwayAsync()
    {
        if (!FilesDirty) return true;
        switch (await _dialogs.AskUnsavedChangesAsync())
        {
            case UnsavedChoice.Save:
                await SaveFilesAsync();
                return !FilesDirty;
            case UnsavedChoice.Discard:
                FilesDirty = false;
                return true;
            default:
                return false;
        }
    }

    public override void Dispose()
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        base.Dispose();
    }
}
