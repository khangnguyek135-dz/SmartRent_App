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
using SmartRent.Desktop.Components.Media;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Rooms;

/// <summary>Tiện ích hiển thị trong chi tiết phòng.</summary>
public sealed record AmenityChip(string Name, AmenityGroup Group, string Icon);

/// <summary>
/// Chi tiết phòng 8 tab: Tổng quan, Khách &amp; lưu trú, Hợp đồng, Điện nước, Hóa đơn, Tài sản, Bảo trì, Lịch sử giá.
/// Mọi số liệu lấy từ cùng kho dữ liệu với danh sách (không tính lại riêng).
/// </summary>
public sealed partial class RoomDetailViewModel : PageViewModel, ITransientPage, IRecipient<DataChangedMessage>
{
    private readonly IRoomService _rooms;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IUserContext _user;
    private readonly IClock _clock;
    private int _id;

    public RoomDetailViewModel(IRoomService rooms, INavigationService navigation, IDialogService dialogs, IToastService toast, IUserContext user, IClock clock,
        ILogger<RoomDetailViewModel> logger)
    {
        _rooms = rooms;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _user = user;
        _clock = clock;
        Logger = logger;
        Title = "Chi tiết phòng";
        WeakReferenceMessenger.Default.Register(this);
    }

    [ObservableProperty] public partial RoomDetail? Detail { get; set; }
    [ObservableProperty] public partial int SelectedTab { get; set; }
    [ObservableProperty] public partial IReadOnlyList<string> ImageSources { get; set; } = [];
    [ObservableProperty] public partial IReadOnlyList<AmenityChip> Amenities { get; set; } = [];
    [ObservableProperty] public partial IReadOnlyList<RoomPriceChange> PriceHistory { get; set; } = [];

    public bool CanManage => _user.Can(Permission.ManageRooms);
    public bool CanManageOccupancy => _user.Can(Permission.ManageOccupancy);
    public bool IsOccupied => Detail?.Room.Status == RoomStatus.Occupied;
    public bool IsAvailable => Detail?.Room.Status == RoomStatus.Available;
    public bool HasReservation => Detail?.Reservation is not null;
    public bool CanReserve => CanManage && IsAvailable && !HasReservation;
    public bool CanChangeStatus => CanManage && Detail is not null && !IsOccupied;
    public string PriceSourceText => Detail is null ? string.Empty : Detail.Room.InheritTariff ? "Theo bảng giá cơ sở đang hiệu lực" : "Giá riêng của phòng";
    public string? StayText => Detail?.CurrentOccupancy is { } o ? $"{o.StayDays(_clock.Today)} ngày · {o.OccupantCount}/{Detail.Room.Capacity} người" : null;
    public string? PaidThroughText => Detail?.CurrentOccupancy?.PaidThrough is { } d ? DateFormats.Date(d) : null;
    public decimal InvoicedTotal => Detail?.Invoices.Where(i => i.Status != InvoiceDisplayStatus.Cancelled).Sum(i => i.Total) ?? 0;

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        if (parameter is int id) _id = id;
        return ReloadAsync();
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        var detail = await _rooms.GetDetailAsync(_id, ct);
        ct.ThrowIfCancellationRequested();
        if (detail is null)
        {
            ErrorMessage = "Không tìm thấy phòng hoặc phòng nằm ngoài phạm vi được phân quyền.";
            State = ViewState.Error;
            return;
        }
        Detail = detail;
        var room = detail.Room;
        Title = room.DisplayName;
        Subtitle = $"{detail.Property.Name}{(detail.Floor is null ? "" : " · " + detail.Floor.Name)}";
        ImageSources = room.Images.OrderByDescending(i => i.IsCover).Select(i => i.Source).ToList();
        Amenities =
        [
            .. room.Amenities.Select(code => AmenityCatalog.All.FirstOrDefault(a => a.Code == code)).OfType<AmenityOption>().Select(a => new AmenityChip(a.Name, a.Group, a.Icon)),
            .. room.CustomAmenities.Select(a => new AmenityChip(a.Name, a.Group, "Star"))
        ];
        PriceHistory = room.PriceHistory.OrderByDescending(p => p.ChangedAt).ToList();
        foreach (var name in new[] { nameof(IsOccupied), nameof(IsAvailable), nameof(HasReservation), nameof(CanReserve), nameof(CanChangeStatus), nameof(PriceSourceText), nameof(StayText), nameof(PaidThroughText), nameof(InvoicedTotal) })
            OnPropertyChanged(name);
        State = ViewState.Loaded;
    }

    public void Receive(DataChangedMessage message)
    {
        if (HasLoadedOnce && ReferenceEquals(_navigation.Current, this)
            && message.Affects(EntityKind.Room, EntityKind.Occupancy, EntityKind.Contract, EntityKind.Invoice, EntityKind.Payment, EntityKind.Reading, EntityKind.Ticket, EntityKind.Asset))
            _ = ReloadAsync();
    }

    [RelayCommand] private Task EditAsync() => _navigation.NavigateAsync(PageKey.RoomEditor, new RoomEditorArgs(_id));
    [RelayCommand] private Task OpenPropertyAsync() => Detail is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.PropertyDetail, Detail.Property.Id);
    [RelayCommand] private Task CheckInAsync() => _navigation.NavigateAsync(PageKey.CheckIn, _id);
    [RelayCommand] private Task CheckOutAsync() => Detail?.CurrentOccupancy is { } o ? _navigation.NavigateAsync(PageKey.CheckOut, o.OccupancyId) : Task.CompletedTask;
    [RelayCommand] private Task OpenTenantAsync(object? item) => TenantIdOf(item) is { } id ? _navigation.NavigateAsync(PageKey.TenantDetail, id) : Task.CompletedTask;
    [RelayCommand] private Task OpenContractAsync(ContractSummary? c) => c is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.ContractDetail, c.Id);
    [RelayCommand] private Task OpenInvoiceAsync(InvoiceRow? i) => i is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.InvoiceDetail, i.Id);
    [RelayCommand] private Task OpenTicketAsync(TicketItem? t) => t is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.TicketDetail, t.TicketId);
    [RelayCommand] private Task OpenAssetAsync(AssetRow? a) => a is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.AssetDetail, a.Id);
    [RelayCommand] private Task OpenUtilitiesAsync() => _navigation.NavigateAsync(PageKey.Utilities, _id);

    private static int? TenantIdOf(object? item) => item switch
    {
        OccupancyHistoryItem h => h.TenantId,
        OccupancyInfo o => o.TenantId,
        ContractSummary c => c.TenantId,
        _ => null
    };

    [RelayCommand]
    private async Task ChangeStatusAsync()
    {
        if (Detail is not null && await RoomActions.ChangeStatusAsync(_rooms, _dialogs, _toast, Detail.Room)) await ReloadAsync();
    }

    [RelayCommand]
    private async Task ReserveAsync()
    {
        if (Detail is null) return;
        if (await _dialogs.ShowAsync<bool>(new ReservationDialogViewModel(_rooms, _id, Detail.Room.DisplayName, _clock.Today)))
        {
            _toast.Success("Đã giữ chỗ", "Phòng vẫn ở trạng thái “Còn trống” cho tới khi nhận phòng.");
            await ReloadAsync();
        }
    }

    [RelayCommand]
    private async Task CancelReservationAsync()
    {
        if (Detail?.Reservation is { } r && await RoomActions.CancelReservationAsync(_rooms, _dialogs, _toast, r)) await ReloadAsync();
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (Detail is null) return;
        if (!Detail.CanDelete)
        {
            await _dialogs.AlertAsync("Không thể xóa phòng", Detail.DeleteBlockReason ?? "Phòng đã có dữ liệu liên quan.", DialogTone.Warning,
                "Phòng đã phát sinh lưu trú, hợp đồng, hóa đơn hoặc chỉ số điện nước thì chỉ có thể chuyển sang “Tạm ẩn” để giữ lịch sử.");
            return;
        }
        if (!await _dialogs.ConfirmAsync("Xóa phòng", $"Xóa vĩnh viễn {Detail.Room.DisplayName} khỏi {Detail.Property.Name}?", "Xóa phòng", DialogTone.Danger,
                "Chỉ dùng cho phòng tạo nhầm. Thao tác được ghi nhật ký.")) return;
        var result = await _rooms.DeleteAsync(_id);
        if (!result.Success)
        {
            _toast.Error("Không xóa được phòng", result.Message);
            return;
        }
        _toast.Success(result.Message ?? "Đã xóa phòng");
        if (_navigation.CanGoBack) await _navigation.GoBackAsync();
        else await _navigation.NavigateAsync(PageKey.Rooms, root: true);
    }

    [RelayCommand]
    private Task ViewImageAsync(string? source)
    {
        var index = source is null ? 0 : Math.Max(0, ImageSources.ToList().IndexOf(source));
        return _dialogs.ShowAsync<object>(new ImageViewerDialogViewModel(ImageSources, index));
    }

    public override void Dispose()
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        base.Dispose();
    }
}
