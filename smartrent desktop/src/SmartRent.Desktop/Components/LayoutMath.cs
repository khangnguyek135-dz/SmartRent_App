using System.Globalization;
using System.Windows.Data;

namespace SmartRent.Desktop.Components;

/// <summary>Converter cộng/trừ kích thước (giới hạn hộp thoại theo kích thước cửa sổ).</summary>
public sealed class OffsetConverter(double offset) : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is double d ? Math.Max(0, d + offset) : double.PositiveInfinity;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
}

public static class LayoutMath
{
    public static IValueConverter MinusFortyEight { get; } = new OffsetConverter(-48);
    public static IValueConverter MinusEighty { get; } = new OffsetConverter(-80);
}
