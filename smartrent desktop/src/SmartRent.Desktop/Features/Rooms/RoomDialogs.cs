using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;
using SmartRent.Desktop.Components.Forms;
using SmartRent.Desktop.Services;

namespace SmartRent.Desktop.Features.Rooms;

/// <summary>
/// Giữ chỗ phòng trống. Giữ chỗ là lớp thông tin riêng: phòng vẫn “Còn trống” cho tới khi nhận phòng;
/// tiền giữ chỗ không phải doanh thu và không phải tiền cọc hợp đồng.
/// </summary>
public sealed partial class ReservationDialogViewModel : DialogViewModel
{
    private readonly IRoomService _rooms;
    private readonly int _roomId;

    public ReservationDialogViewModel(IRoomService rooms, int roomId, string roomName, DateOnly today)
    {
        _rooms = rooms;
        _roomId = roomId;
        Today = today;
        Title = "Giữ chỗ phòng";
        Subtitle = $"{roomName} · phòng vẫn hiển thị “Còn trống” kèm nhãn giữ chỗ";
        ExpectedMoveIn = today.AddDays(7).ToDateTime(TimeOnly.MinValue);
        HoldUntil = today.AddDays(5).ToDateTime(TimeOnly.MinValue);
    }

    public DateOnly Today { get; }
    public override DialogSize Size => DialogSize.Medium;

    [ObservableProperty] public partial string ContactName { get; set; } = string.Empty;
    [ObservableProperty] public partial string Phone { get; set; } = string.Empty;
    [ObservableProperty] public partial DateTime? ExpectedMoveIn { get; set; }
    [ObservableProperty] public partial DateTime? HoldUntil { get; set; }
    [ObservableProperty] public partial decimal? HoldAmount { get; set; } = 0;
    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        SetError(nameof(ContactName), Validators.Text(ContactName, "tên người giữ chỗ", 120));
        SetError(nameof(Phone), Validators.Phone(Phone, required: true));
        SetError(nameof(ExpectedMoveIn), ExpectedMoveIn is null ? "Vui lòng chọn ngày dự kiến vào ở."
            : DateOnly.FromDateTime(ExpectedMoveIn.Value) < Today ? "Ngày dự kiến vào ở không được ở quá khứ." : null);
        SetError(nameof(HoldUntil), HoldUntil is null ? "Vui lòng chọn hạn giữ chỗ."
            : DateOnly.FromDateTime(HoldUntil.Value) < Today ? "Hạn giữ chỗ không được ở quá khứ." : null);
        SetError(nameof(HoldAmount), Validators.NonNegative(HoldAmount, "tiền giữ chỗ"));
        if (HasErrors) return;

        IsBusy = true;
        try
        {
            var result = await _rooms.CreateReservationAsync(_roomId, new ReservationInput(ContactName.Trim(), Phone.Trim(),
                DateOnly.FromDateTime(ExpectedMoveIn!.Value), DateOnly.FromDateTime(HoldUntil!.Value), HoldAmount ?? 0, Note));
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

/// <summary>
/// Đổi trạng thái sử dụng phòng (Còn trống / Bảo trì / Tạm ẩn). “Đang thuê” chỉ được đặt qua nghiệp vụ nhận phòng,
/// nên không có trong danh sách lựa chọn.
/// </summary>
public sealed partial class RoomStatusDialogViewModel : DialogViewModel
{
    private readonly IRoomService _rooms;
    private readonly Room _room;

    public RoomStatusDialogViewModel(IRoomService rooms, Room room)
    {
        _rooms = rooms;
        _room = room;
        Title = "Đổi trạng thái phòng";
        Subtitle = $"{room.DisplayName} · hiện tại: {StatusMapper.Map(room.Status).Label}";
        Options = EnumOptions.EditableRoomStatuses.Where(o => o.Value != room.Status).ToList();
        Selected = Options.FirstOrDefault();
    }

    public override DialogSize Size => DialogSize.Small;
    public IReadOnlyList<EnumOption<RoomStatus>> Options { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NeedsNote), nameof(Hint))]
    public partial EnumOption<RoomStatus>? Selected { get; set; }

    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }

    public bool NeedsNote => Selected?.Value is RoomStatus.Maintenance or RoomStatus.Hidden;

    public string Hint => Selected?.Value switch
    {
        RoomStatus.Maintenance => "Phòng bảo trì không nhận khách mới; giữ chỗ hiện có (nếu có) vẫn được giữ.",
        RoomStatus.Hidden => "Phòng tạm ẩn không hiển thị trên sơ đồ cho khách và không tính vào phòng trống.",
        RoomStatus.Available => "Phòng sẵn sàng cho thuê và được tính vào số phòng trống.",
        _ => string.Empty
    };

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        if (Selected is null)
        {
            GeneralError = "Vui lòng chọn trạng thái mới.";
            return;
        }
        if (NeedsNote) SetError(nameof(Note), Validators.Text(Note, "lý do", 200));
        if (HasErrors) return;

        IsBusy = true;
        try
        {
            var result = await _rooms.ChangeStatusAsync(_room.Id, Selected.Value, Note?.Trim());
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

/// <summary>Thao tác dùng chung giữa bảng phòng, sơ đồ, drawer và trang chi tiết.</summary>
internal static class RoomActions
{
    public static async Task<bool> ChangeStatusAsync(IRoomService rooms, IDialogService dialogs, IToastService toast, Room room)
    {
        if (room.Status == RoomStatus.Occupied)
        {
            await dialogs.AlertAsync("Phòng đang có người ở",
                "Trạng thái “Đang thuê” do nghiệp vụ nhận/trả phòng quản lý. Để đổi trạng thái, hãy làm thủ tục trả phòng hoặc chuyển phòng trước.",
                DialogTone.Warning);
            return false;
        }
        var changed = await dialogs.ShowAsync<bool>(new RoomStatusDialogViewModel(rooms, room));
        if (changed) toast.Success("Đã cập nhật trạng thái phòng", room.DisplayName);
        return changed;
    }

    public static async Task<bool> CancelReservationAsync(IRoomService rooms, IDialogService dialogs, IToastService toast, Reservation reservation)
    {
        var confirm = await dialogs.ConfirmWithReasonAsync("Hủy giữ chỗ",
            $"Hủy giữ chỗ của {reservation.ContactName} ({reservation.Phone}).",
            "Hủy giữ chỗ", DialogTone.Danger,
            reservation.HoldAmount > 0 ? $"Tiền giữ chỗ {Money.Format(reservation.HoldAmount)} cần được hoàn hoặc xử lý riêng ở Thu chi." : null,
            "Ví dụ: khách đổi ý, không liên lạc được");
        if (!confirm.Confirmed) return false;
        var result = await rooms.CancelReservationAsync(reservation.Id, confirm.Reason!);
        if (result.Success) toast.Success(result.Message ?? "Đã hủy giữ chỗ");
        else toast.Error("Không hủy được giữ chỗ", result.Message);
        return result.Success;
    }
}
