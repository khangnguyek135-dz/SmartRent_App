using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Features.Rooms;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Properties;

/// <summary>Chi tiết cơ sở với 6 tab: Tổng quan, Tầng &amp; Phòng, Bảng giá, Khách thuê, Tài chính, Bảo trì.</summary>
public sealed partial class PropertyDetailViewModel : PageViewModel, ITransientPage, IRecipient<DataChangedMessage>
{
    private readonly IPropertyService _properties;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IUserContext _user;
    private readonly IClock _clock;
    private int _id;

    public PropertyDetailViewModel(IPropertyService properties, INavigationService navigation, IDialogService dialogs, IToastService toast,
        IUserContext user, IClock clock, ILogger<PropertyDetailViewModel> logger)
    {
        _properties = properties;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _user = user;
        _clock = clock;
        Logger = logger;
        Title = "Chi tiết cơ sở";
        WeakReferenceMessenger.Default.Register(this);
    }

    [ObservableProperty] public partial PropertyDetail? Detail { get; set; }
    [ObservableProperty] public partial int SelectedTab { get; set; }

    public bool CanManage => _user.Can(Permission.ManageProperties);
    public bool CanManageRooms => _user.Can(Permission.ManageRooms);
    public bool IsActive => Detail?.Property.Status == PropertyStatus.Active;
    public bool IsInactive => Detail?.Property.Status == PropertyStatus.Inactive;
    public bool IsArchived => Detail?.Property.Status == PropertyStatus.Archived;
    public string OccupancyText => Detail is null ? string.Empty : Money.Percent(Detail.OccupancyRate);
    public decimal FinanceRevenue => Detail?.Finance.Sum(f => f.Revenue) ?? 0;
    public decimal FinanceExpenses => Detail?.Finance.Sum(f => f.Expenses) ?? 0;

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        if (parameter is int id) _id = id;
        return ReloadAsync();
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        var detail = await _properties.GetDetailAsync(_id, ct);
        ct.ThrowIfCancellationRequested();
        if (detail is null)
        {
            ErrorMessage = "Không tìm thấy cơ sở hoặc cơ sở nằm ngoài phạm vi được phân quyền.";
            State = ViewState.Error;
            return;
        }
        Detail = detail;
        Title = detail.Property.Name;
        Subtitle = detail.Property.FullAddress;
        foreach (var name in new[] { nameof(IsActive), nameof(IsInactive), nameof(IsArchived), nameof(OccupancyText), nameof(FinanceRevenue), nameof(FinanceExpenses) })
            OnPropertyChanged(name);
        State = ViewState.Loaded;
    }

    public void Receive(DataChangedMessage message)
    {
        if (HasLoadedOnce && ReferenceEquals(_navigation.Current, this) && message.Affects(EntityKind.Property, EntityKind.Room, EntityKind.Floor, EntityKind.Occupancy))
            _ = ReloadAsync();
    }

    [RelayCommand] private Task EditAsync() => _navigation.NavigateAsync(PageKey.PropertyEditor, _id);
    [RelayCommand] private Task AddRoomAsync(FloorItem? floor) => _navigation.NavigateAsync(PageKey.RoomEditor, new RoomEditorArgs(null, _id, floor?.Id is > 0 ? floor.Id : null));
    [RelayCommand] private Task OpenRoomAsync(RoomChip? room) => room is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.RoomDetail, room.Id);
    [RelayCommand] private Task OpenRoomListAsync() => _navigation.NavigateAsync(PageKey.Rooms, new RoomListArgs(_id));
    [RelayCommand] private Task OpenRoomMapAsync() => _navigation.NavigateAsync(PageKey.RoomMap, _id);
    [RelayCommand] private Task OpenTenantAsync(TenantChip? tenant) => tenant is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.TenantDetail, tenant.TenantId);
    [RelayCommand] private Task OpenTicketAsync(TicketItem? ticket) => ticket is null ? Task.CompletedTask : _navigation.NavigateAsync(PageKey.TicketDetail, ticket.TicketId);
    [RelayCommand] private Task OpenActivityAsync(ActivityItem? item) => item?.Target is null ? Task.CompletedTask : _navigation.NavigateAsync(item.Target);

    [RelayCommand]
    private async Task AddFloorAsync()
    {
        var next = (Detail?.Floors.Where(f => f.Id > 0).Select(f => f.Level).DefaultIfEmpty(0).Max() ?? 0) + 1;
        var message = await _dialogs.ShowAsync<string>(new FloorDialogViewModel(_properties, _id, null, next));
        if (message is not null) _toast.Success(message);
    }

    [RelayCommand]
    private async Task EditFloorAsync(FloorItem? floor)
    {
        if (floor is null || floor.Id <= 0) return;
        var message = await _dialogs.ShowAsync<string>(new FloorDialogViewModel(_properties, _id, floor, floor.Level));
        if (message is not null) _toast.Success(message);
    }

    [RelayCommand]
    private async Task DeleteFloorAsync(FloorItem? floor)
    {
        if (floor is null || floor.Id <= 0) return;
        if (floor.RoomCount > 0)
        {
            await _dialogs.AlertAsync("Không thể xóa tầng", $"{floor.Name} đang có {floor.RoomCount} phòng. Chuyển phòng sang tầng khác (sửa phòng) trước khi xóa.", DialogTone.Warning);
            return;
        }
        if (!await _dialogs.ConfirmAsync("Xóa tầng", $"Xóa “{floor.Name}” khỏi {Detail?.Property.Name}?", "Xóa tầng", DialogTone.Danger)) return;
        var result = await _properties.DeleteFloorAsync(floor.Id);
        if (result.Success) _toast.Success(result.Message ?? "Đã xóa tầng");
        else _toast.Error("Không xóa được", result.ErrorSummary);
    }

    [RelayCommand]
    private async Task AddTariffAsync()
    {
        if (Detail is null) return;
        var message = await _dialogs.ShowAsync<string>(new TariffDialogViewModel(_properties, _id, Detail.Property.Name, Detail.CurrentTariff, _clock.Today));
        if (message is null) return;
        _toast.Success(message, "Hóa đơn đã phát hành giữ nguyên số tiền; kỳ tính tiền từ ngày hiệu lực dùng giá mới.");
        SelectedTab = 2;
    }

    [RelayCommand]
    private async Task CancelTariffAsync(TariffItem? tariff)
    {
        if (tariff is null) return;
        var answer = await _dialogs.ConfirmWithReasonAsync("Hủy bảng giá đã lên lịch",
            $"Bảng giá hiệu lực từ {DateFormats.Date(tariff.EffectiveFrom)} sẽ không được áp dụng.", "Hủy bảng giá", DialogTone.Warning);
        if (!answer.Confirmed) return;
        var result = await _properties.CancelTariffAsync(tariff.Id, answer.Reason!);
        if (result.Success) _toast.Success(result.Message ?? "Đã hủy bảng giá");
        else _toast.Error("Không hủy được", result.ErrorSummary);
    }

    [RelayCommand]
    private async Task ChangeStatusAsync(string? target)
    {
        if (Detail is null || !Enum.TryParse<PropertyStatus>(target, out var status)) return;
        if (status == PropertyStatus.Archived && !Detail.CanArchive)
        {
            await _dialogs.AlertAsync("Chưa thể lưu trữ", Detail.ArchiveBlockReason ?? "Cơ sở còn dữ liệu đang hoạt động.", DialogTone.Warning);
            return;
        }
        OperationResult result;
        if (status == PropertyStatus.Active)
        {
            if (!await _dialogs.ConfirmAsync("Kích hoạt lại cơ sở", $"Cho phép {Detail.Property.Name} nhận khách và vận hành trở lại?", "Kích hoạt")) return;
            result = await _properties.ChangeStatusAsync(_id, status, string.Empty);
        }
        else
        {
            var message = status == PropertyStatus.Inactive
                ? "Cơ sở ngừng nhận khách mới. Khách đang ở và hóa đơn vẫn được quản lý bình thường."
                : "Cơ sở được lưu trữ (ẩn khỏi danh sách mặc định). Dữ liệu lịch sử được giữ nguyên, không xóa.";
            var answer = await _dialogs.ConfirmWithReasonAsync(status == PropertyStatus.Inactive ? "Ngừng hoạt động cơ sở" : "Lưu trữ cơ sở", message,
                status == PropertyStatus.Inactive ? "Ngừng hoạt động" : "Lưu trữ", DialogTone.Warning);
            if (!answer.Confirmed) return;
            result = await _properties.ChangeStatusAsync(_id, status, answer.Reason!);
        }
        if (result.Success) _toast.Success(result.Message ?? "Đã cập nhật trạng thái");
        else _toast.Error("Không đổi được trạng thái", result.ErrorSummary);
    }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (Detail is null) return;
        if (!Detail.CanDelete)
        {
            await _dialogs.AlertAsync("Không thể xóa cơ sở", Detail.DeleteBlockReason ?? "Cơ sở đã có dữ liệu liên quan.", DialogTone.Warning,
                "Xóa chỉ dành cho cơ sở tạo nhầm, chưa có phòng/dữ liệu. Với cơ sở đã vận hành, dùng “Ngừng hoạt động” hoặc “Lưu trữ”.");
            return;
        }
        if (!await _dialogs.ConfirmAsync("Xóa cơ sở", $"Xóa vĩnh viễn “{Detail.Property.Name}” (chưa có phòng/dữ liệu)?", "Xóa cơ sở", DialogTone.Danger)) return;
        var result = await _properties.DeleteAsync(_id);
        if (!result.Success)
        {
            _toast.Error("Không xóa được", result.ErrorSummary);
            return;
        }
        _toast.Success(result.Message ?? "Đã xóa cơ sở");
        await _navigation.NavigateAsync(PageKey.Properties, root: true);
    }

    public override void Dispose()
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        base.Dispose();
    }
}
