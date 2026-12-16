using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using SmartRent.Core.Common;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Components.Forms;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Properties;

/// <summary>
/// Form thêm/sửa cơ sở. Khi thêm: tạo luôn các tầng và bảng giá ban đầu.
/// Khi sửa: đơn giá KHÔNG sửa trực tiếp — thêm bảng giá mới có ngày hiệu lực ở tab Bảng giá (giữ nguyên hóa đơn lịch sử).
/// </summary>
public sealed partial class PropertyEditorViewModel : FormPageViewModel
{
    private readonly IPropertyService _properties;
    private readonly ILookupService _lookup;
    private readonly IClock _clock;
    private int? _id;

    public static IReadOnlyList<string> AccentColors { get; } = ["#2563EB", "#7C3AED", "#0891B2", "#16A34A", "#F59E0B", "#DC2626", "#DB2777", "#475569"];

    public PropertyEditorViewModel(IPropertyService properties, ILookupService lookup, IClock clock, INavigationService navigation, IDialogService dialogs, IToastService toast)
        : base(navigation, dialogs, toast)
    {
        _properties = properties;
        _lookup = lookup;
        _clock = clock;
        Title = "Thêm cơ sở";
        Fees.CollectionChanged += OnFeesChanged;
    }

    public IReadOnlyList<string> Provinces => VietnamProvinces.All;
    public ObservableCollection<LookupItem> Staff { get; } = [];
    public ObservableCollection<FeeRow> Fees { get; } = [];

    [ObservableProperty] public partial string Code { get; set; } = string.Empty;
    [ObservableProperty] public partial string Name { get; set; } = string.Empty;
    [ObservableProperty] public partial string AddressLine { get; set; } = string.Empty;
    [ObservableProperty] public partial string Ward { get; set; } = string.Empty;
    [ObservableProperty] public partial string? Province { get; set; }
    [ObservableProperty] public partial string? Description { get; set; }
    [ObservableProperty] public partial string? Hotline { get; set; }
    [ObservableProperty] public partial LookupItem? Manager { get; set; }
    [ObservableProperty] public partial DateTime? OpenedOn { get; set; }
    [ObservableProperty] public partial string AccentHex { get; set; } = "#2563EB";
    [ObservableProperty] public partial int FloorCount { get; set; } = 3;

    [ObservableProperty] public partial decimal? ElectricityPrice { get; set; } = 4_000;
    [ObservableProperty] public partial decimal? WaterPrice { get; set; } = 25_000;
    [ObservableProperty] public partial decimal? ServiceFee { get; set; } = 0;
    [ObservableProperty] public partial decimal? InternetFee { get; set; } = 0;
    [ObservableProperty] public partial decimal? GarbageFee { get; set; } = 0;
    [ObservableProperty] public partial decimal? ManagementFee { get; set; } = 0;
    [ObservableProperty] public partial int InvoiceDay { get; set; } = 5;
    [ObservableProperty] public partial string? TariffNote { get; set; }
    [ObservableProperty] public partial string? FeesError { get; set; }

    public string AddressPreview => string.Join(", ", new[] { AddressLine, Ward, Province }.Where(s => !string.IsNullOrWhiteSpace(s)));

    protected override bool IsDerivedProperty(string propertyName) => propertyName is nameof(AddressPreview) or nameof(FeesError);

    partial void OnAddressLineChanged(string value) => OnPropertyChanged(nameof(AddressPreview));
    partial void OnWardChanged(string value) => OnPropertyChanged(nameof(AddressPreview));
    partial void OnProvinceChanged(string? value) => OnPropertyChanged(nameof(AddressPreview));

    protected override async Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        if (isBack) return;
        StopTracking();
        State = ViewState.Loading;
        Staff.Clear();
        foreach (var s in _lookup.GetStaff()) Staff.Add(s);
        _id = parameter as int?;
        IsEditMode = _id is not null;

        if (_id is { } id)
        {
            var detail = await _properties.GetDetailAsync(id);
            if (detail is null)
            {
                ErrorMessage = "Không tìm thấy cơ sở hoặc ngoài phạm vi được phân quyền.";
                State = ViewState.Error;
                return;
            }
            var p = detail.Property;
            Title = $"Sửa {p.Name}";
            Code = p.Code;
            Name = p.Name;
            AddressLine = p.AddressLine;
            Ward = p.Ward;
            Province = p.Province;
            Description = p.Description;
            Hotline = p.HotlinePhone;
            Manager = Staff.FirstOrDefault(s => s.Id == p.ManagerUserId);
            OpenedOn = p.OpenedOn?.ToDateTime(TimeOnly.MinValue);
            AccentHex = p.AccentHex;
        }
        else
        {
            Title = "Thêm cơ sở";
            OpenedOn = _clock.Now.Date;
        }
        State = ViewState.Loaded;
        StartTracking();
    }

    private void OnFeesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.NewItems is not null) foreach (FeeRow row in e.NewItems) row.PropertyChanged += OnFeeRowChanged;
        if (e.OldItems is not null) foreach (FeeRow row in e.OldItems) row.PropertyChanged -= OnFeeRowChanged;
        MarkDirty();
    }

    private void OnFeeRowChanged(object? sender, PropertyChangedEventArgs e) => MarkDirty();

    protected override bool Validate()
    {
        if (!IsEditMode)
        {
            var code = Code.Trim();
            SetError(nameof(Code), string.IsNullOrEmpty(code) ? "Vui lòng nhập mã cơ sở."
                : code.Length > 12 || !code.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') ? "Mã cơ sở gồm tối đa 12 chữ/số không dấu." : null);
            SetError(nameof(FloorCount), Validators.Range(FloorCount, 1, 60, "số tầng"));
            SetError(nameof(ElectricityPrice), Validators.NonNegative(ElectricityPrice, "giá điện"));
            SetError(nameof(WaterPrice), Validators.NonNegative(WaterPrice, "giá nước"));
            SetError(nameof(InvoiceDay), Validators.Range(InvoiceDay, 1, 28, "ngày lập hóa đơn"));
            var badFee = Fees.FirstOrDefault(f => string.IsNullOrWhiteSpace(f.Name) || f.Amount is null or <= 0);
            FeesError = badFee is null ? null : string.IsNullOrWhiteSpace(badFee.Name) ? "Có dòng phí khác chưa nhập tên." : $"Phí “{badFee.Name}”: số tiền phải lớn hơn 0.";
            SetError("ExtraFees", FeesError);
        }
        SetError(nameof(Name), Validators.Text(Name, "tên cơ sở", 160));
        SetError(nameof(AddressLine), Validators.Text(AddressLine, "số nhà, tên đường", 200));
        SetError(nameof(Ward), Validators.Text(Ward, "phường/xã", 120));
        SetError(nameof(Province), string.IsNullOrWhiteSpace(Province) ? "Vui lòng chọn tỉnh/thành phố." : null);
        SetError(nameof(Hotline), Validators.Phone(Hotline, required: false));
        return !HasErrors;
    }

    private PropertyInput BuildInput() => new(Code, Name, AddressLine, Ward, Province ?? string.Empty, Description, Hotline, Manager?.Id,
        OpenedOn is { } d ? DateOnly.FromDateTime(d) : null, AccentHex);

    protected override Task<OperationResult> SubmitAsync(CancellationToken ct)
    {
        if (_id is { } id) return _properties.UpdateAsync(id, BuildInput(), ct);
        return CreateAsync(ct);
    }

    private async Task<OperationResult> CreateAsync(CancellationToken ct)
    {
        var tariff = new TariffInput(DateOnly.FromDateTime(_clock.Now), ElectricityPrice ?? 0, WaterPrice ?? 0, ServiceFee ?? 0, InternetFee ?? 0,
            GarbageFee ?? 0, ManagementFee ?? 0, InvoiceDay, Fees.Select(f => f.ToDefinition()).ToList(), TariffNote ?? "Bảng giá ban đầu");
        var result = await _properties.CreateAsync(BuildInput(), tariff, FloorCount, ct);
        if (result.Success) _id = result.Value;
        return result;
    }

    protected override async Task OnSavedAsync(OperationResult result)
    {
        if (!IsEditMode && _id is { } id)
        {
            // Sau khi tạo: mở trang chi tiết thay cho form (không quay lại form trống).
            await Navigation.NavigateAsync(PageKey.PropertyDetail, id, replace: true);
            return;
        }
        await base.OnSavedAsync(result);
    }
}
