using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Domain;

/// <summary>Đơn giá đã được xác định nguồn cho một phòng tại một kỳ.</summary>
public sealed record ResolvedPrices(
    decimal MonthlyRent, string RentSource,
    decimal ElectricityPrice, decimal WaterPrice, string UtilitySource,
    decimal ServiceFee, string ServiceSource,
    decimal InternetFee, decimal GarbageFee, decimal ManagementFee,
    IReadOnlyList<FeeDefinition> ExtraFees, string FeeSource);

public sealed record MeterUsage(decimal Previous, decimal Current, decimal Carried = 0, string? Note = null)
{
    public decimal Consumption => Math.Max(0, Current - Previous) + Carried;
}

/// <summary>Khoản giảm giá/phụ thu nhập tay khi xem trước hóa đơn.</summary>
public sealed record ManualCharge(InvoiceItemKind Kind, string Description, decimal Amount);

public sealed record BillingInput(
    BillingMonth Period,
    ResolvedPrices Prices,
    DateOnly OccupancyStart,
    DateOnly? OccupancyEnd,
    MeterUsage? Electricity,
    MeterUsage? Water,
    int OccupantCount,
    IReadOnlyDictionary<string, decimal>? FeeQuantities = null,
    IReadOnlySet<string>? ChargedOneTimeFeeKeys = null,
    bool Prorate = true,
    IReadOnlyList<ManualCharge>? ManualCharges = null);

public sealed class BillingResult
{
    public List<InvoiceItem> Items { get; } = [];
    public List<string> Notes { get; } = [];
    public int BilledDays { get; init; }
    public int DaysInMonth { get; init; }
    public bool IsProrated => BilledDays < DaysInMonth;
    public decimal Total => Math.Max(0, Items.Sum(i => i.Amount));
    public decimal AmountOf(InvoiceItemKind kind) => Items.Where(i => i.Kind == kind).Sum(i => i.Amount);
}

/// <summary>
/// Công thức tính tiền DUY NHẤT của ứng dụng (dùng cho xem trước, phát hành và seed dữ liệu).
/// <code>
/// Điện tiêu thụ = max(0, mới − cũ) + chuyển từ công tơ cũ
/// Tiền điện     = làm tròn(tiêu thụ × đơn giá)
/// Phí tháng     = đơn giá × (số ngày ở / số ngày của kỳ) nếu bật tính theo ngày
/// Phí một lần   = chỉ thu nếu chưa có hóa đơn hợp lệ nào của đợt thuê chứa phí đó
/// Tổng          = max(0, Σ khoản)
/// </code>
/// </summary>
public static class BillingCalculator
{
    public static BillingResult Calculate(BillingInput input)
    {
        var period = input.Period;
        var daysInMonth = period.DaysInMonth;
        var from = input.OccupancyStart > period.FirstDay ? input.OccupancyStart : period.FirstDay;
        var to = input.OccupancyEnd is { } end && end < period.LastDay ? end : period.LastDay;
        var billedDays = Math.Max(0, to.DayNumber - from.DayNumber + 1);
        if (!input.Prorate && billedDays > 0) billedDays = daysInMonth;

        var result = new BillingResult { BilledDays = billedDays, DaysInMonth = daysInMonth };
        if (billedDays == 0)
        {
            result.Notes.Add("Đợt thuê không có ngày nào thuộc kỳ này.");
            return result;
        }

        var prices = input.Prices;
        var prorated = billedDays < daysInMonth;
        var daysNote = prorated ? $"{billedDays}/{daysInMonth} ngày" : null;

        decimal Monthly(decimal price) => prorated ? Money.Round(price * billedDays / daysInMonth) : Money.Round(price);
        decimal Qty() => prorated ? Math.Round((decimal)billedDays / daysInMonth, 4) : 1m;

        // 1. Tiền thuê
        result.Items.Add(new InvoiceItem
        {
            Kind = InvoiceItemKind.Rent,
            Description = prorated ? $"Tiền thuê phòng ({daysNote})" : "Tiền thuê phòng",
            Quantity = Qty(),
            Unit = "tháng",
            UnitPrice = prices.MonthlyRent,
            Amount = Monthly(prices.MonthlyRent),
            PriceSource = prices.RentSource
        });

        // 2. Điện & nước
        AddMeter(result, InvoiceItemKind.Electricity, "Tiền điện", "kWh", input.Electricity, prices.ElectricityPrice, prices.UtilitySource);
        AddMeter(result, InvoiceItemKind.Water, "Tiền nước", "m³", input.Water, prices.WaterPrice, prices.UtilitySource);

        // 3. Phí cố định hàng tháng
        AddMonthlyFee(result, InvoiceItemKind.Service, "Phí dịch vụ", prices.ServiceFee, prices.ServiceSource);
        AddMonthlyFee(result, InvoiceItemKind.Internet, "Phí internet", prices.InternetFee, prices.FeeSource);
        AddMonthlyFee(result, InvoiceItemKind.Garbage, "Phí rác", prices.GarbageFee, prices.FeeSource);
        AddMonthlyFee(result, InvoiceItemKind.Management, "Phí quản lý", prices.ManagementFee, prices.FeeSource);

        void AddMonthlyFee(BillingResult r, InvoiceItemKind kind, string name, decimal price, string source)
        {
            if (price <= 0) return;
            r.Items.Add(new InvoiceItem
            {
                Kind = kind,
                Description = prorated ? $"{name} ({daysNote})" : name,
                Quantity = Qty(),
                Unit = "tháng",
                UnitPrice = price,
                Amount = Monthly(price),
                PriceSource = source
            });
        }

        // 4. Phí khác
        foreach (var fee in input.Prices.ExtraFees.Where(f => f.Amount > 0))
        {
            var quantity = fee.Basis switch
            {
                FeeBasis.PerPerson => Math.Max(1, input.OccupantCount),
                FeeBasis.PerQuantity => input.FeeQuantities is not null && input.FeeQuantities.TryGetValue(fee.Key, out var q) ? q : fee.DefaultQuantity,
                _ => 1m
            };
            if (quantity <= 0) continue;

            if (fee.Cycle == FeeCycle.OneTime)
            {
                if (input.ChargedOneTimeFeeKeys?.Contains(fee.Key) == true)
                {
                    result.Notes.Add($"“{fee.Name}” là phí một lần, đã thu ở kỳ trước — không thu lại.");
                    continue;
                }
                result.Items.Add(new InvoiceItem
                {
                    Kind = InvoiceItemKind.OneTimeFee,
                    Description = $"{fee.Name} (một lần)",
                    Quantity = quantity,
                    Unit = UnitFor(fee),
                    UnitPrice = fee.Amount,
                    Amount = Money.Round(fee.Amount * quantity),
                    PriceSource = prices.FeeSource,
                    SourceFeeKey = fee.Key
                });
                continue;
            }

            var monthlyAmount = Money.Round(fee.Amount * quantity);
            result.Items.Add(new InvoiceItem
            {
                Kind = InvoiceItemKind.ExtraFee,
                Description = prorated ? $"{fee.Name} ({daysNote})" : fee.Name,
                Quantity = quantity,
                Unit = UnitFor(fee),
                UnitPrice = fee.Amount,
                Amount = prorated ? Money.Round(monthlyAmount * billedDays / daysInMonth) : monthlyAmount,
                PriceSource = prices.FeeSource,
                SourceFeeKey = fee.Key
            });
        }

        // 5. Phụ thu / giảm giá nhập tay
        foreach (var charge in input.ManualCharges ?? [])
        {
            if (charge.Amount == 0) continue;
            var amount = charge.Kind == InvoiceItemKind.Discount ? -Math.Abs(charge.Amount) : Math.Abs(charge.Amount);
            result.Items.Add(new InvoiceItem
            {
                Kind = charge.Kind,
                Description = string.IsNullOrWhiteSpace(charge.Description) ? Labels.Of(charge.Kind) : charge.Description,
                Quantity = 1,
                Unit = "lần",
                UnitPrice = amount,
                Amount = Money.Round(amount),
                PriceSource = "Nhập tay khi lập hóa đơn"
            });
        }

        if (input.Electricity is null) result.Notes.Add("Chưa có chỉ số điện của kỳ — tiền điện chưa được tính.");
        if (input.Water is null) result.Notes.Add("Chưa có chỉ số nước của kỳ — tiền nước chưa được tính.");
        return result;
    }

    private static void AddMeter(BillingResult result, InvoiceItemKind kind, string name, string unit, MeterUsage? usage, decimal price, string source)
    {
        if (usage is null) return;
        var consumption = usage.Consumption;
        var detail = $"Chỉ số {Money.FormatNumber(usage.Previous)} → {Money.FormatNumber(usage.Current)}";
        if (usage.Carried > 0) detail += $" (+{Money.FormatNumber(usage.Carried)} {unit} từ công tơ cũ)";
        result.Items.Add(new InvoiceItem
        {
            Kind = kind,
            Description = name,
            Quantity = consumption,
            Unit = unit,
            UnitPrice = price,
            Amount = Money.Round(consumption * price),
            Detail = detail,
            PriceSource = source
        });
    }

    private static string UnitFor(FeeDefinition fee) => fee.Basis switch
    {
        FeeBasis.PerPerson => "người",
        FeeBasis.PerQuantity => string.IsNullOrWhiteSpace(fee.Unit) || fee.Unit == "tháng" ? "đơn vị" : fee.Unit,
        _ => fee.Cycle == FeeCycle.OneTime ? "lần" : "tháng"
    };
}

/// <summary>Xác định nguồn đơn giá: hợp đồng → giá riêng phòng → bảng giá cơ sở hiệu lực tại kỳ.</summary>
public static class TariffResolver
{
    public static PropertyTariff? EffectiveTariff(IEnumerable<PropertyTariff> tariffs, DateOnly date) =>
        tariffs.Where(t => !t.IsCancelled && t.EffectiveFrom <= date)
               .OrderByDescending(t => t.EffectiveFrom)
               .ThenByDescending(t => t.Id)
               .FirstOrDefault();

    public static ResolvedPrices Resolve(Room room, PropertyTariff? propertyTariff, ContractVersion? terms, string? contractCode)
    {
        var tariffSource = propertyTariff is null
            ? "Chưa có bảng giá cơ sở"
            : $"Bảng giá cơ sở từ {DateFormats.Date(propertyTariff.EffectiveFrom)}";
        var useRoomPrices = !room.InheritTariff && room.CustomTariff is not null;
        var basePrices = useRoomPrices ? room.CustomTariff! : propertyTariff?.Prices ?? new TariffSet();
        var baseSource = useRoomPrices ? $"Giá riêng phòng {room.Code}" : tariffSource;
        var contractSource = contractCode is null ? null : $"Hợp đồng {contractCode} (v{terms?.VersionNo})";

        var rent = terms?.MonthlyRent ?? room.MonthlyRent;
        var rentSource = terms is not null ? contractSource! : $"Giá niêm yết phòng {room.Code}";

        var fixUtility = terms is { FixUtilityPrices: true };
        var electricity = fixUtility ? terms!.ElectricityPrice : basePrices.ElectricityPrice;
        var water = fixUtility ? terms!.WaterPrice : basePrices.WaterPrice;
        var utilitySource = fixUtility ? $"{contractSource} — đơn giá cố định" : baseSource;

        var service = terms?.ServiceFee ?? basePrices.ServiceFee;
        var serviceSource = terms is not null ? contractSource! : baseSource;

        return new ResolvedPrices(
            rent, rentSource,
            electricity, water, utilitySource,
            service, serviceSource,
            basePrices.InternetFee, basePrices.GarbageFee, basePrices.ManagementFee,
            basePrices.ExtraFees, baseSource);
    }
}
