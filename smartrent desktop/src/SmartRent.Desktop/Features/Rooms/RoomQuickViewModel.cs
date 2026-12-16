using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;

namespace SmartRent.Desktop.Features.Rooms;

/// <summary>Drawer xem nhanh phòng (từ bảng hoặc sơ đồ): trạng thái, người ở, hợp đồng, công nợ và thao tác nhanh.</summary>
public sealed partial class RoomQuickViewModel(int roomId, IRoomService rooms, INavigationService navigation, IDialogService dialogs,
    IToastService toast, IUserContext user, IClock clock) : DrawerViewModel
{
    public override double Width => 460;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Room), nameof(IsOccupied), nameof(CanReserve), nameof(CanCheckIn), nameof(CoverSource), nameof(PriceSourceText), nameof(CanChangeStatus))]
    public partial RoomDetail? Detail { get; set; }

    public Core.Models.Room? Room => Detail?.Room;
    public bool IsOccupied => Room?.Status == RoomStatus.Occupied;
    public bool CanManage => user.Can(Permission.ManageRooms);
    public bool CanReserve => CanManage && Room is { Status: RoomStatus.Available } && Detail?.Reservation is null;
    public bool CanCheckIn => user.Can(Permission.ManageOccupancy) && Room is { Status: RoomStatus.Available };
    /// <summary>Phòng đang có người: trạng thái do Nhận/Trả phòng quản lý nên ẩn thao tác đổi trạng thái.</summary>
    public bool CanChangeStatus => CanManage && Room is not null && Room.Status != RoomStatus.Occupied;
    public string CoverSource => Room?.Images.FirstOrDefault(i => i.IsCover)?.Source ?? Room?.Images.FirstOrDefault()?.Source ?? $"demo:{roomId % 6 + 1}";
    public string PriceSourceText => Detail is null ? string.Empty : Detail.Room.InheritTariff ? "Theo bảng giá cơ sở" : "Giá riêng của phòng";
    public string? StayText => Detail?.CurrentOccupancy is { } o ? $"Ở từ {DateFormats.Date(o.CheckInDate)} · {o.StayDays(clock.Today)} ngày · {o.OccupantCount} người" : null;

    public override async Task LoadAsync()
    {
        Detail = await rooms.GetDetailAsync(roomId);
        if (Detail is null)
        {
            Title = "Không tìm thấy phòng";
            Subtitle = "Phòng đã bị xóa hoặc nằm ngoài phạm vi được phân quyền.";
            return;
        }
        Title = Detail.Room.DisplayName;
        Subtitle = $"{Detail.Property.Name}{(Detail.Floor is null ? "" : " · " + Detail.Floor.Name)} · {Labels.Of(Detail.Room.Type)} · {Detail.Room.Area:0.#} m²";
        OnPropertyChanged(nameof(StayText));
    }

    [RelayCommand]
    private async Task OpenDetailAsync()
    {
        Close();
        await navigation.NavigateAsync(PageKey.RoomDetail, roomId);
    }

    [RelayCommand]
    private async Task EditAsync()
    {
        Close();
        await navigation.NavigateAsync(PageKey.RoomEditor, new RoomEditorArgs(roomId));
    }

    [RelayCommand]
    private async Task OpenTenantAsync()
    {
        if (Detail?.CurrentOccupancy is not { } o) return;
        Close();
        await navigation.NavigateAsync(PageKey.TenantDetail, o.TenantId);
    }

    [RelayCommand]
    private async Task OpenContractAsync()
    {
        if (Detail?.CurrentContract is not { } c) return;
        Close();
        await navigation.NavigateAsync(PageKey.ContractDetail, c.Id);
    }

    [RelayCommand]
    private async Task CheckInAsync()
    {
        Close();
        await navigation.NavigateAsync(PageKey.CheckIn, roomId);
    }

    [RelayCommand]
    private async Task ReserveAsync()
    {
        if (Detail is null) return;
        var created = await dialogs.ShowAsync<bool>(new ReservationDialogViewModel(rooms, Detail.Room.Id, Detail.Room.DisplayName, clock.Today));
        if (created) await LoadAsync();
    }

    [RelayCommand]
    private async Task ChangeStatusAsync()
    {
        if (Detail is null) return;
        if (await RoomActions.ChangeStatusAsync(rooms, dialogs, toast, Detail.Room)) await LoadAsync();
    }
}

/// <summary>Tạo drawer xem nhanh phòng với các service của phiên hiện tại.</summary>
public sealed class RoomQuickViewFactory(IRoomService rooms, INavigationService navigation, IDialogService dialogs, IToastService toast, IUserContext user, IClock clock)
{
    public RoomQuickViewModel Create(int roomId) => new(roomId, rooms, navigation, dialogs, toast, user, clock);
}
