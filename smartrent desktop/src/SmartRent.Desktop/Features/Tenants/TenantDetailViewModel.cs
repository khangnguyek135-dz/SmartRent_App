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
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Tenants;

/// <summary>
/// Chi tiết khách thuê: hồ sơ (thông tin nhạy cảm che mặc định, xem đầy đủ có ghi nhật ký), lưu trú hiện tại và người ở cùng,
/// lịch sử thuê, hợp đồng, hóa đơn, giao dịch, ticket. Gán/đổi phòng đi qua Nhận phòng/Chuyển phòng — không sửa trực tiếp.
/// </summary>
public sealed partial class TenantDetailViewModel : PageViewModel, ITransientPage, IRecipient<DataChangedMessage>
{
    private readonly ITenantService _tenants;
    private readonly IRoomService _rooms;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IUserContext _user;
    private readonly IClock _clock;
    private int _id;
    private bool _reveal;

    public TenantDetailViewModel(ITenantService tenants, IRoomService rooms, INavigationService navigation, IDialogService dialogs, IToastService toast,
        IUserContext user, IClock clock, ILogger<TenantDetailViewModel> logger)
    {
        _tenants = tenants;
        _rooms = rooms;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _user = user;
        _clock = clock;
        Logger = logger;
        Title = "Chi tiết khách thuê";
        WeakReferenceMessenger.Default.Register(this);
    }

    [ObservableProperty] public partial TenantDetail? Detail { get; set; }
    [ObservableProperty] public partial int SelectedTab { get; set; }
    [ObservableProperty] public partial IReadOnlyList<CoResident> CoResidents { get; set; } = [];

    public Tenant? Tenant => Detail?.Tenant;
    public bool CanManage => _user.Can(Permission.ManageTenants);
    public bool CanManageOccupancy => _user.Can(Permission.ManageOccupancy);
    public bool IsStaying => Detail?.Residency == TenantResidency.Staying;
    public bool CanCheckIn => CanManageOccupancy && Detail?.Residency is TenantResidency.NeverAssigned or TenantResidency.MovedOut;
    public bool CanStayActions => CanManageOccupancy && IsStaying;
    public bool CanAddCoResident => CanManage && IsStaying;
    public bool IsArchived => Detail?.Residency == TenantResidency.Archived;
    public string? StayText => Detail?.Current is { } o ? $"{o.StayDays(_clock.Today)} ngày · {o.OccupantCount} người" : null;
    public int UnpaidInvoices => Detail?.Invoices.Count(i => i.Outstanding > 0) ?? 0;
    public string RevealText => Detail?.SensitiveVisible == true ? "Ẩn thông tin nhạy cảm" : "Xem đầy đủ";
    public DateOnly Today => _clock.Today;

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        if (parameter is int id) _id = id;
        // Rời trang rồi quay lại: luôn che lại thông tin nhạy cảm.
        _reveal = false;
        return ReloadAsync();
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        var detail = await _tenants.GetDetailAsync(_id, _reveal, ct);
        ct.ThrowIfCancellationRequested();
        if (detail is null)
        {
            ErrorMessage = "Không tìm thấy khách thuê hoặc hồ sơ nằm ngoài phạm vi được phân quyền.";
            State = ViewState.Error;
            return;
        }
        Detail = detail;
        Title = detail.Tenant.FullName;
        Subtitle = $"{detail.Tenant.Code} · {StatusMapper.Map(detail.Residency).Label}";
        CoResidents = detail.Current?.CoResidents.OrderBy(c => c.ToDate is not null).ThenBy(c => c.FromDate).ToList() ?? [];
        foreach (var name in new[] { nameof(Tenant), nameof(IsStaying), nameof(CanCheckIn), nameof(CanStayActions), nameof(CanAddCoResident), nameof(IsArchived), nameof(StayText), nameof(UnpaidInvoices), nameof(RevealText) })
            OnPropertyChanged(name);
        State = ViewState.Loaded;
    }

    public void Receive(DataChangedMessage message)
    {
        if (HasLoadedOnce && ReferenceEquals(_navigation.Current, this)
            && message.Affects(EntityKind.Tenant, EntityKind.Occupancy, EntityKind.Contract, EntityKind.Invoice, EntityKind.Payment, EntityKind.Ticket))
            _ = ReloadAsync();
    }

    [RelayCommand]
    private Task ToggleSensitiveAsync()
    {
        if (Detail is null || !Detail.CanRevealSensitive) return Task.CompletedTask;
        _reveal = !Detail.SensitiveVisible;
        if (_reveal) _toast.Info("Đã hiển thị thông tin nhạy cảm", "Lượt xem được ghi vào nhật ký hoạt động.");
        return ReloadAsync();
    }

    [RelayCommand] private Task EditAsync() => _navigation.NavigateAsync(PageKey.TenantEditor, _id);
    [RelayCommand] private Task OpenRoomAsync(object? item) => RoomIdOf(item) is { } id ? _navigation.NavigateAsync(PageKey.RoomDetail, id) : Task.CompletedTask;
    [RelayCommand] private Task OpenContractAsync(ContractSummary? c) => c is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.ContractDetail, c.Id);
    [RelayCommand] private Task OpenInvoiceAsync(InvoiceRow? i) => i is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.InvoiceDetail, i.Id);
    [RelayCommand] private Task OpenPaymentAsync(PaymentRow? p) => p is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.PaymentDetail, p.Id);
    [RelayCommand] private Task OpenTicketAsync(TicketItem? t) => t is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.TicketDetail, t.TicketId);
    [RelayCommand] private Task CheckInAsync() => _navigation.NavigateAsync(PageKey.CheckIn, new TenantCheckInArgs(_id));
    [RelayCommand] private Task TransferAsync() => Detail?.Current is { } o ? _navigation.NavigateAsync(PageKey.Transfer, o.OccupancyId) : Task.CompletedTask;
    [RelayCommand] private Task CheckOutAsync() => Detail?.Current is { } o ? _navigation.NavigateAsync(PageKey.CheckOut, o.OccupancyId) : Task.CompletedTask;

    private static int? RoomIdOf(object? item) => item switch
    {
        OccupancyHistoryItem h => h.RoomId,
        OccupancyInfo o => o.RoomId,
        _ => null
    };

    [RelayCommand]
    private async Task VerifyAsync()
    {
        if (Detail is null) return;
        if (await _dialogs.ShowAsync<bool>(new VerificationDialogViewModel(_tenants, _id, Detail.Tenant.FullName, Detail.Tenant.Verification)))
        {
            _toast.Success("Đã cập nhật xác minh hồ sơ");
            await ReloadAsync();
        }
    }

    [RelayCommand]
    private async Task AddCoResidentAsync()
    {
        if (Detail?.Current is not { } stay) return;
        var capacity = (await _rooms.GetDetailAsync(stay.RoomId))?.Room.Capacity ?? stay.OccupantCount;
        if (await _dialogs.ShowAsync<bool>(new CoResidentDialogViewModel(_tenants, _id, stay, capacity, _clock.Today)))
        {
            _toast.Success("Đã thêm người ở cùng", "Phí tính theo đầu người áp dụng theo số người ở trong kỳ.");
            await ReloadAsync();
        }
    }

    [RelayCommand]
    private async Task EndCoResidentAsync(CoResident? person)
    {
        if (person is null || Detail is null) return;
        if (!await _dialogs.ConfirmAsync("Ghi nhận người ở cùng rời đi", $"{person.FullName} rời phòng từ hôm nay ({DateFormats.Date(_clock.Today)}).",
                "Ghi nhận", DialogTone.Warning, "Lịch sử ở cùng được giữ lại; số người ở dùng để tính phí đầu người từ ngày này.")) return;
        var result = await _tenants.EndCoResidentAsync(_id, person.Id, _clock.Today);
        if (result.Success)
        {
            _toast.Success(result.Message ?? "Đã cập nhật người ở cùng");
            await ReloadAsync();
        }
        else _toast.Error("Không cập nhật được", result.Message);
    }

    [RelayCommand]
    private async Task ArchiveAsync()
    {
        if (Detail is null) return;
        if (!Detail.CanArchive)
        {
            await _dialogs.AlertAsync("Không thể lưu trữ hồ sơ", Detail.ArchiveBlockReason ?? "Hồ sơ đang có dữ liệu hiệu lực.", DialogTone.Warning);
            return;
        }
        var confirm = await _dialogs.ConfirmWithReasonAsync("Lưu trữ hồ sơ khách thuê", $"Lưu trữ hồ sơ {Detail.Tenant.FullName}. Hồ sơ không bị xóa, lịch sử thuê/hóa đơn được giữ nguyên.",
            "Lưu trữ", DialogTone.Warning, null, "Ví dụ: khách đã chuyển đi, không thuê lại");
        if (!confirm.Confirmed) return;
        var result = await _tenants.ArchiveAsync(_id, confirm.Reason!);
        if (result.Success)
        {
            _toast.Success(result.Message ?? "Đã lưu trữ hồ sơ");
            await ReloadAsync();
        }
        else _toast.Error("Không lưu trữ được", result.Message);
    }

    public override void Dispose()
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        base.Dispose();
    }
}

/// <summary>Tham số mở Nhận phòng cho một khách đã có hồ sơ.</summary>
public sealed record TenantCheckInArgs(int TenantId);
