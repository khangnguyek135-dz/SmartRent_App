using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Components.Forms;
using SmartRent.Desktop.Components.Media;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Rooms;

public sealed partial class AmenityToggle(AmenityOption option) : ObservableObject
{
    public AmenityOption Option { get; } = option;
    public string Name => Option.Name;
    public string Icon => Option.Icon;
    [ObservableProperty] public partial bool IsChecked { get; set; }
}

public sealed record AmenityGroupView(AmenityGroup Group, string Title, IReadOnlyList<AmenityToggle> Items);

public sealed partial class CustomAmenityRow : ObservableObject
{
    [ObservableProperty] public partial string Name { get; set; } = string.Empty;
    [ObservableProperty] public partial AmenityGroup Group { get; set; } = AmenityGroup.Other;
}

public sealed partial class InfoNoteRow : ObservableObject
{
    [ObservableProperty] public partial string Text { get; set; } = string.Empty;
}

/// <summary>
/// Form thêm/sửa phòng theo 5 khối của website (cơ sở · thông tin · giá &amp; trạng thái · tiện nghi · ảnh) cộng chỉ số công tơ ban đầu.
/// Sửa lỗi website: khi sửa, KHÔNG cho đổi cơ sở (website cho chọn nhưng không lưu); “Đang thuê” chỉ đặt qua Nhận phòng;
/// đổi giá niêm yết phải ghi lý do và không làm thay đổi hợp đồng/hóa đơn đã có.
/// </summary>
public sealed partial class RoomEditorViewModel : FormPageViewModel
{
    private readonly IRoomService _rooms;
    private readonly IPropertyService _properties;
    private readonly ILookupService _lookup;
    private readonly IClock _clock;
    private int? _id;
    private string? _lastSuggestion;
    private decimal _originalRent;
    private decimal _originalDeposit;
    private bool _loading;

    public RoomEditorViewModel(IRoomService rooms, IPropertyService properties, ILookupService lookup, IClock clock,
        INavigationService navigation, IDialogService dialogs, IToastService toast) : base(navigation, dialogs, toast)
    {
        _rooms = rooms;
        _properties = properties;
        _lookup = lookup;
        _clock = clock;
        Title = "Thêm phòng";
        AmenityGroups = [.. new[] { AmenityGroup.Furniture, AmenityGroup.Utility, AmenityGroup.Rule }
            .Select(g => new AmenityGroupView(g, Labels.Of(g), AmenityCatalog.All.Where(a => a.Group == g).Select(a => new AmenityToggle(a)).ToList()))];
        foreach (var toggle in AmenityGroups.SelectMany(g => g.Items)) toggle.PropertyChanged += OnChildChanged;
        foreach (var collection in new INotifyCollectionChanged[] { Fees, CustomAmenities, InfoNotes, Images }) collection.CollectionChanged += OnCollectionChanged;
    }

    public ObservableCollection<LookupItem> Properties { get; } = [];
    public ObservableCollection<LookupItem> Floors { get; } = [];
    public IReadOnlyList<EnumOption<RoomType>> Types => EnumOptions.RoomTypes;
    public IReadOnlyList<EnumOption<RoomStatus>> Statuses => EnumOptions.EditableRoomStatuses;
    public IReadOnlyList<EnumOption<AmenityGroup>> CustomGroups => EnumOptions.AmenityGroups;
    public IReadOnlyList<AmenityGroupView> AmenityGroups { get; }
    public ObservableCollection<FeeRow> Fees { get; } = [];
    public ObservableCollection<CustomAmenityRow> CustomAmenities { get; } = [];
    public ObservableCollection<InfoNoteRow> InfoNotes { get; } = [];
    public ObservableCollection<ImageItem> Images { get; } = [];

    [ObservableProperty] public partial LookupItem? SelectedProperty { get; set; }
    [ObservableProperty] public partial LookupItem? SelectedFloor { get; set; }
    [ObservableProperty] public partial string? PropertyAddress { get; set; }
    [ObservableProperty] public partial string Code { get; set; } = string.Empty;
    [ObservableProperty] public partial string? Name { get; set; }
    [ObservableProperty] public partial EnumOption<RoomType>? Type { get; set; }
    [ObservableProperty] public partial decimal? Area { get; set; }
    [ObservableProperty] public partial int Capacity { get; set; } = 2;
    [ObservableProperty] public partial string? Position { get; set; }
    [ObservableProperty] public partial decimal? MonthlyRent { get; set; } = 0;
    [ObservableProperty] public partial decimal? Deposit { get; set; } = 0;
    [ObservableProperty] public partial EnumOption<RoomStatus>? Status { get; set; }
    [ObservableProperty] public partial string? StatusNote { get; set; }
    [ObservableProperty] public partial bool IsOccupied { get; set; }
    [ObservableProperty] public partial string? OccupiedText { get; set; }
    [ObservableProperty] public partial string? PriceChangeReason { get; set; }
    [ObservableProperty] public partial bool InheritTariff { get; set; } = true;
    [ObservableProperty] public partial TariffItem? PropertyTariff { get; set; }
    [ObservableProperty] public partial decimal? CustomElectricity { get; set; }
    [ObservableProperty] public partial decimal? CustomWater { get; set; }
    [ObservableProperty] public partial decimal? CustomService { get; set; }
    [ObservableProperty] public partial decimal? CustomInternet { get; set; }
    [ObservableProperty] public partial decimal? CustomGarbage { get; set; }
    [ObservableProperty] public partial decimal? CustomManagement { get; set; }
    [ObservableProperty] public partial string? Description { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial decimal? InitialElectricity { get; set; } = 0;
    [ObservableProperty] public partial decimal? InitialWater { get; set; } = 0;
    [ObservableProperty] public partial string? CustomFeesError { get; set; }

    public bool ShowStatusNote => !IsOccupied && Status?.Value is RoomStatus.Maintenance or RoomStatus.Hidden;
    public bool PriceChanged => IsEditMode && ((MonthlyRent ?? 0) != _originalRent || (Deposit ?? 0) != _originalDeposit);
    public bool CanChooseProperty => !IsEditMode;
    public string CodeHelp => IsEditMode ? "Mã phòng duy nhất trong cơ sở." : "Để trống để hệ thống tự sinh mã theo tầng.";

    protected override bool IsDerivedProperty(string propertyName) => propertyName is nameof(PropertyAddress) or nameof(PropertyTariff) or nameof(ShowStatusNote)
        or nameof(PriceChanged) or nameof(CanChooseProperty) or nameof(CodeHelp) or nameof(CustomFeesError) or nameof(IsOccupied) or nameof(OccupiedText);

    partial void OnSelectedPropertyChanged(LookupItem? value)
    {
        if (_loading) return;
        LoadPropertyContext(value?.Id, null);
    }

    partial void OnSelectedFloorChanged(LookupItem? value)
    {
        if (_loading || IsEditMode || SelectedProperty is null) return;
        SuggestCode();
    }

    partial void OnStatusChanged(EnumOption<RoomStatus>? value) => OnPropertyChanged(nameof(ShowStatusNote));
    partial void OnMonthlyRentChanged(decimal? value) => OnPropertyChanged(nameof(PriceChanged));
    partial void OnDepositChanged(decimal? value) => OnPropertyChanged(nameof(PriceChanged));
    partial void OnInheritTariffChanged(bool value)
    {
        // Lần đầu tắt kế thừa: điền sẵn đơn giá cơ sở để người dùng chỉnh từ đó.
        if (!value && CustomElectricity is null && PropertyTariff is { } t) CopyPrices(t.Prices);
    }

    private void LoadPropertyContext(int? propertyId, int? floorId)
    {
        Floors.Clear();
        Floors.Add(new LookupItem(0, "Không chọn tầng"));
        PropertyTariff = null;
        PropertyAddress = null;
        if (propertyId is not { } pid) return;
        foreach (var f in _rooms.GetFloors(pid)) Floors.Add(f);
        SelectedFloor = Floors.FirstOrDefault(f => f.Id == floorId) ?? (Floors.Count > 1 && !IsEditMode ? Floors[1] : Floors[0]);
        PropertyTariff = _properties.GetEffectiveTariff(pid, _clock.Today);
        PropertyAddress = SelectedProperty?.Subtitle;
        if (!IsEditMode) SuggestCode();
    }

    private void SuggestCode()
    {
        if (SelectedProperty is null) return;
        var suggestion = _rooms.SuggestCode(SelectedProperty.Id, SelectedFloor?.Id is > 0 ? SelectedFloor.Id : null);
        if (string.IsNullOrWhiteSpace(Code) || Code == _lastSuggestion) Code = suggestion;
        _lastSuggestion = suggestion;
    }

    private void CopyPrices(TariffSet prices)
    {
        CustomElectricity = prices.ElectricityPrice;
        CustomWater = prices.WaterPrice;
        CustomService = prices.ServiceFee;
        CustomInternet = prices.InternetFee;
        CustomGarbage = prices.GarbageFee;
        CustomManagement = prices.ManagementFee;
        Fees.Clear();
        foreach (var fee in prices.ExtraFees) Fees.Add(FeeRow.From(fee));
    }

    protected override async Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        if (isBack) return;
        StopTracking();
        _loading = true;
        State = ViewState.Loading;
        var args = parameter as RoomEditorArgs ?? new RoomEditorArgs(parameter as int?);
        _id = args.RoomId;
        IsEditMode = _id is not null;
        OnPropertyChanged(nameof(CanChooseProperty));
        OnPropertyChanged(nameof(CodeHelp));
        Properties.Clear();
        foreach (var p in _lookup.GetProperties()) Properties.Add(p);

        if (_id is { } id)
        {
            var detail = await _rooms.GetDetailAsync(id);
            if (detail is null)
            {
                _loading = false;
                ErrorMessage = "Không tìm thấy phòng hoặc phòng nằm ngoài phạm vi được phân quyền.";
                State = ViewState.Error;
                return;
            }
            Fill(detail);
        }
        else
        {
            Title = "Thêm phòng";
            Type = Types.FirstOrDefault(t => t.Value == RoomType.Boarding) ?? Types[0];
            Status = Statuses[0];
            SelectedProperty = Properties.FirstOrDefault(p => p.Id == args.PropertyId) ?? (Properties.Count == 1 ? Properties[0] : null);
            _loading = false;
            LoadPropertyContext(SelectedProperty?.Id, args.FloorId);
        }
        _loading = false;
        State = ViewState.Loaded;
        StartTracking();
    }

    private void Fill(RoomDetail detail)
    {
        var room = detail.Room;
        Title = $"Sửa {room.DisplayName}";
        SelectedProperty = Properties.FirstOrDefault(p => p.Id == room.PropertyId) ?? new LookupItem(room.PropertyId, detail.Property.Name, detail.Property.FullAddress);
        if (!Properties.Contains(SelectedProperty)) Properties.Add(SelectedProperty);
        LoadPropertyContext(room.PropertyId, room.FloorId);
        PropertyAddress = detail.Property.FullAddress;
        Code = room.Code;
        Name = room.Name;
        Type = Types.FirstOrDefault(t => t.Value == room.Type);
        Area = room.Area;
        Capacity = room.Capacity;
        Position = room.Position;
        MonthlyRent = _originalRent = room.MonthlyRent;
        Deposit = _originalDeposit = room.Deposit;
        IsOccupied = room.Status == RoomStatus.Occupied;
        OccupiedText = detail.CurrentOccupancy is { } o ? $"Đang thuê · {o.TenantName} từ {DateFormats.Date(o.CheckInDate)}. Trạng thái do Nhận/Trả phòng quản lý." : null;
        Status = Statuses.FirstOrDefault(s => s.Value == room.Status) ?? Statuses[0];
        StatusNote = room.StatusNote;
        InheritTariff = room.InheritTariff;
        if (room.CustomTariff is { } custom) CopyPrices(custom);
        foreach (var toggle in AmenityGroups.SelectMany(g => g.Items)) toggle.IsChecked = room.Amenities.Contains(toggle.Option.Code);
        CustomAmenities.Clear();
        foreach (var a in room.CustomAmenities) CustomAmenities.Add(new CustomAmenityRow { Name = a.Name, Group = a.Group });
        InfoNotes.Clear();
        foreach (var n in room.InfoNotes) InfoNotes.Add(new InfoNoteRow { Text = n });
        Images.Clear();
        foreach (var img in room.Images) Images.Add(new ImageItem { Source = img.Source, IsCover = img.IsCover, Caption = img.Caption });
        Description = room.Description;
        Note = room.Note;
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null) foreach (INotifyPropertyChanged item in e.NewItems) item.PropertyChanged += OnChildChanged;
        if (e.OldItems is not null) foreach (INotifyPropertyChanged item in e.OldItems) item.PropertyChanged -= OnChildChanged;
        MarkDirty();
    }

    private void OnChildChanged(object? sender, PropertyChangedEventArgs e) => MarkDirty();

    [RelayCommand] private void AddInfoNote() => InfoNotes.Add(new InfoNoteRow());
    [RelayCommand] private void RemoveInfoNote(InfoNoteRow? row) { if (row is not null) InfoNotes.Remove(row); }
    [RelayCommand] private void AddCustomAmenity() => CustomAmenities.Add(new CustomAmenityRow());
    [RelayCommand] private void RemoveCustomAmenity(CustomAmenityRow? row) { if (row is not null) CustomAmenities.Remove(row); }
    [RelayCommand] private void ResetCustomPrices() { if (PropertyTariff is { } t) CopyPrices(t.Prices); }

    protected override bool Validate()
    {
        SetError(nameof(SelectedProperty), SelectedProperty is null ? "Vui lòng chọn cơ sở." : null);
        var code = Code.Trim();
        SetError(nameof(Code), IsEditMode && code.Length == 0 ? "Vui lòng nhập mã phòng."
            : code.Length > 32 || code.Any(c => !(char.IsAsciiLetterOrDigit(c) || c is '-' or '.')) ? "Mã phòng tối đa 32 ký tự, gồm chữ/số không dấu, “-” hoặc “.”." : null);
        SetError(nameof(Name), Validators.Text(Name, "tên phòng", 200, required: false));
        SetError(nameof(Type), Type is null ? "Vui lòng chọn loại phòng." : null);
        SetError(nameof(Area), Area is null or <= 0 ? "Diện tích phải lớn hơn 0." : Area > 1000 ? "Diện tích không quá 1.000 m²." : null);
        SetError(nameof(Capacity), Validators.Range(Capacity, 1, 20, "sức chứa"));
        SetError(nameof(MonthlyRent), Validators.NonNegative(MonthlyRent, "giá thuê"));
        SetError(nameof(Deposit), Validators.NonNegative(Deposit, "tiền cọc"));
        if (ShowStatusNote) SetError(nameof(StatusNote), Validators.Text(StatusNote, "lý do bảo trì/tạm ẩn", 200));
        if (PriceChanged) SetError(nameof(PriceChangeReason), Validators.Text(PriceChangeReason, "lý do đổi giá", 300));
        if (!InheritTariff)
        {
            SetError(nameof(CustomElectricity), Validators.NonNegative(CustomElectricity, "giá điện"));
            SetError(nameof(CustomWater), Validators.NonNegative(CustomWater, "giá nước"));
            var bad = Fees.FirstOrDefault(f => string.IsNullOrWhiteSpace(f.Name) || f.Amount is null or <= 0);
            CustomFeesError = bad is null ? null : string.IsNullOrWhiteSpace(bad.Name) ? "Có dòng phí riêng chưa nhập tên." : $"Phí “{bad.Name}”: số tiền phải lớn hơn 0.";
            SetError("CustomFees", CustomFeesError);
        }
        else CustomFeesError = null;
        SetError("CustomAmenities", CustomAmenities.Any(a => string.IsNullOrWhiteSpace(a.Name)) ? "Tiện ích tự thêm: có dòng chưa nhập tên." : null);
        SetError("InfoNotes", InfoNotes.Any(n => n.Text.Trim().Length > 100) ? "Mỗi dòng thông tin bổ sung tối đa 100 ký tự." : null);
        if (!IsEditMode)
        {
            SetError(nameof(InitialElectricity), Validators.NonNegative(InitialElectricity, "chỉ số điện ban đầu"));
            SetError(nameof(InitialWater), Validators.NonNegative(InitialWater, "chỉ số nước ban đầu"));
        }
        return !HasErrors;
    }

    private RoomInput BuildInput()
    {
        TariffSet? custom = InheritTariff ? null : new TariffSet
        {
            ElectricityPrice = CustomElectricity ?? 0, WaterPrice = CustomWater ?? 0, ServiceFee = CustomService ?? 0,
            InternetFee = CustomInternet ?? 0, GarbageFee = CustomGarbage ?? 0, ManagementFee = CustomManagement ?? 0,
            ExtraFees = Fees.Select(f => f.ToDefinition()).ToList()
        };
        return new RoomInput(
            SelectedProperty!.Id, SelectedFloor?.Id is > 0 ? SelectedFloor.Id : null, Code, Name, Type!.Value, Area ?? 0, Capacity, Position,
            MonthlyRent ?? 0, Deposit ?? 0, InheritTariff, custom,
            AmenityGroups.SelectMany(g => g.Items).Where(a => a.IsChecked).Select(a => a.Option.Code).ToList(),
            CustomAmenities.Where(a => !string.IsNullOrWhiteSpace(a.Name)).Select(a => new CustomAmenity { Name = a.Name.Trim(), Group = a.Group }).ToList(),
            InfoNotes.Select(n => n.Text.Trim()).Where(t => t.Length > 0).ToList(),
            Description, Note,
            Images.Select(i => new RoomImage { Id = i.Id, Source = i.Source, IsCover = i.IsCover, Caption = i.Caption }).ToList(),
            IsOccupied ? RoomStatus.Occupied : Status?.Value ?? RoomStatus.Available, StatusNote,
            InitialElectricity ?? 0, InitialWater ?? 0, PriceChanged ? PriceChangeReason : null);
    }

    protected override async Task<OperationResult> SubmitAsync(CancellationToken ct)
    {
        if (_id is { } id) return await _rooms.UpdateAsync(id, BuildInput(), ct);
        var result = await _rooms.CreateAsync(BuildInput(), ct);
        if (result.Success) _id = result.Value;
        return result;
    }

    protected override async Task OnSavedAsync(OperationResult result)
    {
        if (!IsEditMode && _id is { } id)
        {
            await Navigation.NavigateAsync(PageKey.RoomDetail, id, replace: true);
            return;
        }
        await base.OnSavedAsync(result);
    }
}
