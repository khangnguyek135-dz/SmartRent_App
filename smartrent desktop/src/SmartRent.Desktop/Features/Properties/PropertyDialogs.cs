using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Core.Common;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Forms;
using SmartRent.Desktop.Services;

namespace SmartRent.Desktop.Features.Properties;

/// <summary>
/// Hộp thoại thêm bảng giá mới có ngày hiệu lực (FLOW 09). Không sửa bảng giá cũ — hóa đơn đã lập giữ nguyên số tiền.
/// </summary>
public sealed partial class TariffDialogViewModel : DialogViewModel
{
    private readonly IPropertyService _properties;
    private readonly int _propertyId;

    public TariffDialogViewModel(IPropertyService properties, int propertyId, string propertyName, TariffItem? current, DateOnly today)
    {
        _properties = properties;
        _propertyId = propertyId;
        Title = "Thêm bảng giá mới";
        Subtitle = $"{propertyName} · áp dụng cho kỳ tính tiền từ ngày hiệu lực trở đi";
        Today = today;
        var nextMonth = BillingMonth.FromDate(today).Next.FirstDay;
        EffectiveFrom = nextMonth.ToDateTime(TimeOnly.MinValue);
        if (current is not null)
        {
            ElectricityPrice = current.Prices.ElectricityPrice;
            WaterPrice = current.Prices.WaterPrice;
            ServiceFee = current.Prices.ServiceFee;
            InternetFee = current.Prices.InternetFee;
            GarbageFee = current.Prices.GarbageFee;
            ManagementFee = current.Prices.ManagementFee;
            InvoiceDay = current.InvoiceDay;
            foreach (var fee in current.Prices.ExtraFees) Fees.Add(FeeRow.From(fee));
            CurrentSummary = $"Đang áp dụng từ {DateFormats.Date(current.EffectiveFrom)}: điện {Money.Format(current.Prices.ElectricityPrice)}/kWh · nước {Money.Format(current.Prices.WaterPrice)}/m³ · dịch vụ {Money.Format(current.Prices.ServiceFee)}";
        }
    }

    public override DialogSize Size => DialogSize.Large;
    public DateOnly Today { get; }
    public string? CurrentSummary { get; }
    public ObservableCollection<FeeRow> Fees { get; } = [];

    [ObservableProperty] public partial DateTime? EffectiveFrom { get; set; }
    [ObservableProperty] public partial decimal? ElectricityPrice { get; set; }
    [ObservableProperty] public partial decimal? WaterPrice { get; set; }
    [ObservableProperty] public partial decimal? ServiceFee { get; set; }
    [ObservableProperty] public partial decimal? InternetFee { get; set; }
    [ObservableProperty] public partial decimal? GarbageFee { get; set; }
    [ObservableProperty] public partial decimal? ManagementFee { get; set; }
    [ObservableProperty] public partial int InvoiceDay { get; set; } = 5;
    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        GeneralError = null;
        SetError(nameof(EffectiveFrom), EffectiveFrom is null ? "Vui lòng chọn ngày hiệu lực."
            : DateOnly.FromDateTime(EffectiveFrom.Value) < Today ? "Không áp dụng hồi tố: chọn từ hôm nay trở đi." : null);
        SetError(nameof(ElectricityPrice), Validators.NonNegative(ElectricityPrice, "giá điện"));
        SetError(nameof(WaterPrice), Validators.NonNegative(WaterPrice, "giá nước"));
        SetError(nameof(InvoiceDay), Validators.Range(InvoiceDay, 1, 28, "ngày lập hóa đơn"));
        SetError(nameof(Note), Validators.Text(Note, "lý do thay đổi", 300));
        if (HasErrors) return;

        IsBusy = true;
        try
        {
            var result = await _properties.AddTariffAsync(_propertyId, new TariffInput(DateOnly.FromDateTime(EffectiveFrom!.Value),
                ElectricityPrice ?? 0, WaterPrice ?? 0, ServiceFee ?? 0, InternetFee ?? 0, GarbageFee ?? 0, ManagementFee ?? 0, InvoiceDay,
                Fees.Select(f => f.ToDefinition()).ToList(), Note));
            if (!result.Success)
            {
                GeneralError = ApplyErrors(result) ?? FirstError;
                return;
            }
            Close(result.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }
}

/// <summary>Thêm/sửa tầng.</summary>
public sealed partial class FloorDialogViewModel : DialogViewModel
{
    private readonly IPropertyService _properties;
    private readonly int _propertyId;
    private readonly int? _floorId;

    public FloorDialogViewModel(IPropertyService properties, int propertyId, FloorItem? floor, int suggestedLevel)
    {
        _properties = properties;
        _propertyId = propertyId;
        _floorId = floor?.Id;
        Title = floor is null ? "Thêm tầng" : $"Sửa {floor.Name}";
        Name = floor?.Name ?? $"Tầng {suggestedLevel}";
        Level = floor?.Level ?? suggestedLevel;
        Note = floor?.Note;
    }

    public override DialogSize Size => DialogSize.Small;

    [ObservableProperty] public partial string Name { get; set; }
    [ObservableProperty] public partial int Level { get; set; }
    [ObservableProperty] public partial string? Note { get; set; }
    [ObservableProperty] public partial string? GeneralError { get; set; }

    [RelayCommand]
    private async Task SaveAsync()
    {
        ClearAllErrors();
        SetError(nameof(Name), Validators.Text(Name, "tên tầng", 60));
        if (HasErrors) return;
        IsBusy = true;
        try
        {
            OperationResult result = _floorId is { } id
                ? await _properties.UpdateFloorAsync(id, Name, Level, Note)
                : await _properties.AddFloorAsync(_propertyId, Name, Level);
            if (!result.Success)
            {
                GeneralError = ApplyErrors(result) ?? FirstError;
                return;
            }
            Close(result.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
