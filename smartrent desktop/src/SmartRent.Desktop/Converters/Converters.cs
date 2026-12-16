using System.Collections;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using Wpf.Ui.Controls;

namespace SmartRent.Desktop.Converters;

/// <summary>true → Visible. Parameter "invert" đảo ngược.</summary>
public sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var flag = value is true;
        if (parameter is "invert") flag = !flag;
        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var visible = value is Visibility.Visible;
        return parameter is "invert" ? !visible : visible;
    }
}

public sealed class InverseBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value is not true;
}

/// <summary>null/chuỗi rỗng → Collapsed. Parameter "invert" đảo ngược.</summary>
public sealed class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var hasValue = value is not null && (value is not string s || !string.IsNullOrWhiteSpace(s));
        if (parameter is "invert") hasValue = !hasValue;
        return hasValue ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Số/collection > 0 → Visible. Parameter "invert" đảo ngược.</summary>
public sealed class CountToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var count = value switch
        {
            int i => i,
            decimal d => d == 0 ? 0 : 1,
            ICollection c => c.Count,
            IEnumerable e => e.Cast<object>().Any() ? 1 : 0,
            _ => 0
        };
        var visible = count > 0;
        if (parameter is "invert") visible = !visible;
        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>So sánh giá trị với ConverterParameter (dùng cho RadioButton ↔ enum).</summary>
public sealed class EqualsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null || parameter is null) return false;
        if (value.GetType().IsEnum && parameter is string name) return string.Equals(value.ToString(), name, StringComparison.Ordinal);
        return Equals(value, parameter) || string.Equals(value.ToString(), parameter.ToString(), StringComparison.Ordinal);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not true || parameter is null) return Binding.DoNothing;
        if (targetType.IsEnum && parameter is string name) return Enum.Parse(targetType, name);
        var underlying = Nullable.GetUnderlyingType(targetType);
        if (underlying?.IsEnum == true && parameter is string n) return Enum.Parse(underlying, n);
        return parameter;
    }
}

/// <summary>Visible khi value == parameter.</summary>
public sealed class EqualsToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var invert = parameter is string p && p.StartsWith('!');
        var target = invert ? ((string)parameter!)[1..] : parameter?.ToString();
        var equal = value is not null && string.Equals(value.ToString(), target, StringComparison.Ordinal);
        return equal ^ invert ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>decimal → "1.234.000 ₫". Parameter: "plain" (không ký hiệu), "compact", "signed".</summary>
public sealed class MoneyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is null) return "—";
        var amount = value switch { decimal d => d, int i => i, long l => l, double db => (decimal)db, _ => 0m };
        return parameter switch
        {
            "plain" => Money.FormatNumber(amount),
            "compact" => Money.Compact(amount),
            "signed" => Money.FormatSigned(amount),
            _ => Money.Format(amount)
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        Money.TryParse(value as string) ?? 0m;
}

/// <summary>Tỷ lệ 0..1 → "72%".</summary>
public sealed class PercentConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var ratio = value switch { decimal d => d, double db => (decimal)db, _ => 0m };
        var decimals = parameter is string s && int.TryParse(s, out var n) ? n : 0;
        return Money.Percent(ratio, decimals);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Tỷ lệ 0..1 → double 0..100 (ProgressBar).</summary>
public sealed class RatioToPercentValueConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value switch { decimal d => (double)(d * 100), double db => db * 100, _ => 0d };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>DateOnly/DateTime → dd/MM/yyyy (parameter "time" kèm giờ, "relative" thời gian tương đối, "open": null → “nay” cho khoảng chưa kết thúc).</summary>
public sealed class DateConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => (value, parameter) switch
    {
        (null, "open") => "nay",
        (null, "period") => "Tất cả kỳ",
        (BillingMonth pm, "period") => pm.Label,
        (null, _) => "—",
        (DateOnly d, _) => DateFormats.Date(d),
        (DateTime dt, "time") => DateFormats.DateTime(dt),
        (DateTime dt, "relative") => DateFormats.Relative(dt, DateTime.Now),
        (DateTime dt, "hour") => DateFormats.Time(dt),
        (DateTime dt, _) => DateFormats.Date(dt),
        (BillingMonth m, "label") => m.Label,
        (BillingMonth m, _) => m.ToString(),
        _ => value.ToString() ?? "—"
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>DateOnly ↔ DateTime? cho DatePicker.</summary>
public sealed class DateOnlyToDateTimeConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is DateOnly d ? d.ToDateTime(TimeOnly.MinValue) : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is DateTime dt ? DateOnly.FromDateTime(dt) : (Nullable.GetUnderlyingType(targetType) is not null ? null : Binding.DoNothing);
}

/// <summary>Chuỗi hex "#RRGGBB" → SolidColorBrush (đóng băng để tối ưu).</summary>
public sealed class HexToBrushConverter : IValueConverter
{
    private static readonly Dictionary<string, SolidColorBrush> Cache = [];

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string hex || string.IsNullOrWhiteSpace(hex)) return Brushes.Transparent;
        var key = parameter is string alpha ? hex + alpha : hex;
        if (Cache.TryGetValue(key, out var cached)) return cached;
        try
        {
            var color = (Color)ColorConverter.ConvertFromString(hex);
            if (parameter is string a && byte.TryParse(a, out var opacity)) color.A = opacity;
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            Cache[key] = brush;
            return brush;
        }
        catch (FormatException)
        {
            return Brushes.Gray;
        }
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

public sealed class InitialsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => TextSearch.Initials(value as string);
    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Giá trị trạng thái bất kỳ → nhãn tiếng Việt (qua StatusMapper).</summary>
public sealed class StatusLabelConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        RoomType t => Labels.Of(t),
        FeeCycle c => Labels.Of(c),
        FeeBasis b => Labels.Of(b),
        Gender g => Labels.Of(g),
        IdDocumentType i => Labels.Of(i),
        AmenityGroup a => Labels.Of(a),
        DepositTxnType d => Labels.Of(d),
        AssetCategory ac => Labels.Of(ac),
        AssetEventType ae => Labels.Of(ae),
        MeterKind mk => Labels.Of(mk),
        ContractVersionKind cv => Labels.Of(cv),
        OccupancyEndReason er => er == OccupancyEndReason.Transfer ? "Chuyển phòng" : "Trả phòng",
        PaymentMethod m => Labels.Of(m),
        TicketCategory c => Labels.Of(c),
        NotificationType n => Labels.Of(n),
        EntityKind k => Labels.Of(k),
        _ => StatusMapper.MapAny(value).Label
    };

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>StatusTone/NotificationSeverity → brush (parameter: "fg" | "bg").</summary>
public sealed class ToneToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var tone = value switch
        {
            StatusTone t => t,
            NotificationSeverity.Critical => StatusTone.Danger,
            NotificationSeverity.Warning => StatusTone.Warning,
            NotificationSeverity.Success => StatusTone.Success,
            NotificationSeverity.Info => StatusTone.Info,
            _ => StatusInfoTone(value)
        };
        var part = parameter as string == "bg" ? "Soft" : parameter as string == "solid" ? "Solid" : "Text";
        var key = $"Brush.Tone.{tone}.{part}";
        return Application.Current.TryFindResource(key) as Brush ?? Brushes.Gray;
    }

    private static StatusTone StatusInfoTone(object? value) => value is null ? StatusTone.Neutral : StatusMapper.MapAny(value).Tone;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Chuỗi tên icon ("Receipt") → SymbolRegular (tự thêm hậu tố 24).</summary>
public sealed class SymbolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is SymbolRegular s) return s;
        if (value is EntityKind kind)
            return kind switch
            {
                EntityKind.Property => SymbolRegular.BuildingMultiple24,
                EntityKind.Room => SymbolRegular.DoorTag24,
                EntityKind.Tenant => SymbolRegular.Person24,
                EntityKind.Contract => SymbolRegular.DocumentText24,
                EntityKind.Invoice => SymbolRegular.ReceiptMoney24,
                EntityKind.Payment => SymbolRegular.Wallet24,
                EntityKind.Ticket => SymbolRegular.WrenchScrewdriver24,
                EntityKind.Asset => SymbolRegular.BoxMultiple24,
                _ => SymbolRegular.Search24
            };
        if (value is NotificationType n)
            return n switch
            {
                NotificationType.InvoiceOverdue => SymbolRegular.ReceiptMoney24,
                NotificationType.UnpaidTenant => SymbolRegular.MoneyDismiss24,
                NotificationType.ContractExpiring => SymbolRegular.DocumentText24,
                NotificationType.NewTicket => SymbolRegular.WrenchScrewdriver24,
                NotificationType.UrgentIssue => SymbolRegular.Warning24,
                NotificationType.PaymentReceived => SymbolRegular.Wallet24,
                NotificationType.MeterReadingMissing => SymbolRegular.Flash24,
                NotificationType.MaintenanceDue => SymbolRegular.CalendarClock24,
                _ => SymbolRegular.Info24
            };
        if (value is not string name || string.IsNullOrWhiteSpace(name)) return SymbolRegular.Circle24;
        if (Enum.TryParse<SymbolRegular>(name, out var exact)) return exact;
        return Enum.TryParse<SymbolRegular>(name + "24", out var sized) ? sized : SymbolRegular.Circle24;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Giá trị âm/dương → brush tăng/giảm.</summary>
public sealed class TrendToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var amount = value switch { decimal d => d, double db => (decimal)db, int i => i, _ => 0m };
        var invert = parameter is "invert";
        var positive = invert ? amount < 0 : amount > 0;
        var negative = invert ? amount > 0 : amount < 0;
        var key = positive ? "Brush.Tone.Success.Text" : negative ? "Brush.Tone.Danger.Text" : "Brush.TextSecondary";
        return Application.Current.TryFindResource(key) as Brush ?? Brushes.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

/// <summary>Nhiều bool → true nếu tất cả true.</summary>
public sealed class AllTrueMultiConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        var all = values.All(v => v is true);
        return targetType == typeof(Visibility) ? (all ? Visibility.Visible : Visibility.Collapsed) : all;
    }
    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}


/// <summary>true nếu mọi giá trị bằng nhau (so sánh chuỗi).</summary>
public sealed class AreEqualMultiConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture) =>
        values.Length > 1 && values.All(v => string.Equals(v?.ToString(), values[0]?.ToString(), StringComparison.OrdinalIgnoreCase));

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}