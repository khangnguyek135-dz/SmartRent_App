using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Components.Forms;
using SmartRent.Desktop.Components.Media;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Tenants;

public sealed partial class VehicleRow : ObservableObject
{
    [ObservableProperty] public partial string Plate { get; set; } = string.Empty;
}

/// <summary>
/// Hồ sơ khách thuê (tạo/sửa). Tạo hồ sơ KHÔNG gán phòng và KHÔNG tạo hợp đồng — gán phòng đi qua Nhận phòng.
/// Thông tin giấy tờ là dữ liệu nhạy cảm: chỉ người có quyền quản lý khách thuê mới mở được form đầy đủ.
/// </summary>
public sealed partial class TenantEditorViewModel : FormPageViewModel
{
    private readonly ITenantService _tenants;
    private readonly IClock _clock;
    private int? _id;

    public TenantEditorViewModel(ITenantService tenants, IClock clock, INavigationService navigation, IDialogService dialogs, IToastService toast)
        : base(navigation, dialogs, toast)
    {
        _tenants = tenants;
        _clock = clock;
        Title = "Thêm khách thuê";
        foreach (var collection in new INotifyCollectionChanged[] { Vehicles, IdFront, IdBack }) collection.CollectionChanged += OnCollectionChanged;
    }

    public IReadOnlyList<EnumOption<Gender>> Genders => EnumOptions.Genders;
    public IReadOnlyList<EnumOption<IdDocumentType>> IdTypes => EnumOptions.IdTypes;
    public IReadOnlyList<string> Provinces => VietnamProvinces.All;
    public ObservableCollection<VehicleRow> Vehicles { get; } = [];
    public ObservableCollection<ImageItem> IdFront { get; } = [];
    public ObservableCollection<ImageItem> IdBack { get; } = [];

    [ObservableProperty] public partial string FullName { get; set; } = string.Empty;
    [ObservableProperty] public partial string Phone { get; set; } = string.Empty;
    [ObservableProperty] public partial string? Email { get; set; }
    [ObservableProperty] public partial DateTime? DateOfBirth { get; set; }
    [ObservableProperty] public partial EnumOption<Gender>? Gender { get; set; }
    [ObservableProperty] public partial string? Occupation { get; set; }
    [ObservableProperty] public partial EnumOption<IdDocumentType>? IdType { get; set; }
    [ObservableProperty] public partial string? IdNumber { get; set; }
    [ObservableProperty] public partial DateTime? IdIssuedOn { get; set; }
    [ObservableProperty] public partial string? IdIssuedPlace { get; set; }
    [ObservableProperty] public partial string? PermanentAddress { get; set; }
    [ObservableProperty] public partial string? ContactAddress { get; set; }
    [ObservableProperty] public partial string? EmergencyContactName { get; set; }
    [ObservableProperty] public partial string? EmergencyContactPhone { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial string? Code { get; set; }

    public override string SaveText => IsEditMode ? "Lưu hồ sơ" : "Tạo hồ sơ";

    protected override async Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        if (isBack) return;
        StopTracking();
        State = ViewState.Loading;
        _id = parameter as int?;
        IsEditMode = _id is not null;
        if (_id is { } id)
        {
            var tenant = await _tenants.GetForEditAsync(id);
            if (tenant is null)
            {
                ErrorMessage = "Không tìm thấy khách thuê hoặc vai trò hiện tại không có quyền sửa hồ sơ.";
                State = ViewState.Error;
                return;
            }
            Fill(tenant);
        }
        else
        {
            Title = "Thêm khách thuê";
            Gender = Genders.FirstOrDefault();
            IdType = IdTypes.FirstOrDefault(i => i.Value == IdDocumentType.Cccd);
        }
        State = ViewState.Loaded;
        StartTracking();
    }

    private void Fill(Tenant t)
    {
        Title = $"Sửa hồ sơ {t.FullName}";
        Code = t.Code;
        FullName = t.FullName;
        Phone = t.Phone;
        Email = t.Email;
        DateOfBirth = t.DateOfBirth?.ToDateTime(TimeOnly.MinValue);
        Gender = Genders.FirstOrDefault(g => g.Value == t.Gender);
        Occupation = t.Occupation;
        IdType = IdTypes.FirstOrDefault(i => i.Value == t.IdType);
        IdNumber = t.IdNumber;
        IdIssuedOn = t.IdIssuedOn?.ToDateTime(TimeOnly.MinValue);
        IdIssuedPlace = t.IdIssuedPlace;
        PermanentAddress = t.PermanentAddress;
        ContactAddress = t.ContactAddress;
        EmergencyContactName = t.EmergencyContactName;
        EmergencyContactPhone = t.EmergencyContactPhone;
        Note = t.Note;
        Vehicles.Clear();
        foreach (var v in t.Vehicles) Vehicles.Add(new VehicleRow { Plate = v });
        IdFront.Clear();
        if (!string.IsNullOrEmpty(t.IdFrontImage)) IdFront.Add(new ImageItem { Source = t.IdFrontImage, Caption = "Mặt trước (demo)" });
        IdBack.Clear();
        if (!string.IsNullOrEmpty(t.IdBackImage)) IdBack.Add(new ImageItem { Source = t.IdBackImage, Caption = "Mặt sau (demo)" });
    }

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null) foreach (INotifyPropertyChanged item in e.NewItems) item.PropertyChanged += OnChildChanged;
        if (e.OldItems is not null) foreach (INotifyPropertyChanged item in e.OldItems) item.PropertyChanged -= OnChildChanged;
        MarkDirty();
    }

    private void OnChildChanged(object? sender, PropertyChangedEventArgs e) => MarkDirty();

    [RelayCommand] private void AddVehicle() => Vehicles.Add(new VehicleRow());
    [RelayCommand] private void RemoveVehicle(VehicleRow? row) { if (row is not null) Vehicles.Remove(row); }
    [RelayCommand] private void CopyAddress() => ContactAddress = PermanentAddress;

    protected override bool Validate()
    {
        SetError(nameof(FullName), Validators.Text(FullName, "họ và tên", 120));
        SetError(nameof(Phone), Validators.Phone(Phone, required: true));
        SetError(nameof(Email), Validators.Email(Email, required: false));
        var today = _clock.Today;
        SetError(nameof(DateOfBirth), DateOfBirth is { } dob && (DateOnly.FromDateTime(dob) > today.AddYears(-15) || DateOnly.FromDateTime(dob) < today.AddYears(-100))
            ? "Ngày sinh không hợp lệ (khách thuê phải từ 15 tuổi)." : null);
        var number = IdNumber?.Trim() ?? string.Empty;
        SetError(nameof(IdNumber), IdType?.Value switch
        {
            IdDocumentType.Cccd when number.Length > 0 && (number.Length != 12 || !number.All(char.IsDigit)) => "Số CCCD gồm 12 chữ số.",
            IdDocumentType.Cmnd when number.Length > 0 && (number.Length is not (9 or 12) || !number.All(char.IsDigit)) => "Số CMND gồm 9 hoặc 12 chữ số.",
            _ => null
        });
        SetError(nameof(IdIssuedOn), IdIssuedOn is { } issued && DateOnly.FromDateTime(issued) > today ? "Ngày cấp không được ở tương lai." : null);
        SetError(nameof(EmergencyContactPhone), Validators.Phone(EmergencyContactPhone, required: false));
        SetError("Vehicles", Vehicles.Count(v => !string.IsNullOrWhiteSpace(v.Plate)) > 5 ? "Tối đa 5 phương tiện." : null);
        return !HasErrors;
    }

    private TenantInput BuildInput() => new(
        FullName, Phone, Email, DateOfBirth is { } d ? DateOnly.FromDateTime(d) : null, Gender?.Value ?? Core.Enums.Gender.Unspecified,
        IdType?.Value ?? IdDocumentType.None, IdNumber, IdIssuedOn is { } i ? DateOnly.FromDateTime(i) : null, IdIssuedPlace,
        PermanentAddress, ContactAddress, Occupation, EmergencyContactName, EmergencyContactPhone,
        IdFront.FirstOrDefault()?.Source, IdBack.FirstOrDefault()?.Source,
        Vehicles.Select(v => v.Plate.Trim().ToUpperInvariant()).Where(p => p.Length > 0).ToList(), Note);

    protected override async Task<OperationResult> SubmitAsync(CancellationToken ct)
    {
        if (_id is { } id) return await _tenants.UpdateAsync(id, BuildInput(), ct);
        var result = await _tenants.CreateAsync(BuildInput(), ct);
        if (result.Success) _id = result.Value;
        return result;
    }

    protected override async Task OnSavedAsync(OperationResult result)
    {
        if (!IsEditMode && _id is { } id)
        {
            await Navigation.NavigateAsync(PageKey.TenantDetail, id, replace: true);
            return;
        }
        await base.OnSavedAsync(result);
    }
}
