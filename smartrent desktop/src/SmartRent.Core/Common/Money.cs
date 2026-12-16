using System.Globalization;

namespace SmartRent.Core.Common;

/// <summary>
/// Quy chuẩn tiền VND: luôn dùng decimal, làm tròn đến đồng, định dạng kiểu Việt Nam.
/// </summary>
public static class Money
{
    public static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    public static decimal Round(decimal value) => Math.Round(value, 0, MidpointRounding.AwayFromZero);

    /// <summary>Ví dụ: 3.655.000 ₫</summary>
    public static string Format(decimal value) => $"{FormatNumber(value)} ₫";

    /// <summary>Ví dụ: 3.655.000</summary>
    public static string FormatNumber(decimal value) => Round(value).ToString("#,##0", Vietnamese);

    /// <summary>Ví dụ: +1.200.000 ₫ hoặc −300.000 ₫</summary>
    public static string FormatSigned(decimal value) =>
        value switch
        {
            > 0 => $"+{Format(value)}",
            < 0 => $"−{Format(-value)}",
            _ => Format(0)
        };

    /// <summary>Dạng rút gọn cho KPI/biểu đồ: 950 N, 12,5 Tr, 1,25 Tỷ.</summary>
    public static string Compact(decimal value)
    {
        var abs = Math.Abs(value);
        var sign = value < 0 ? "−" : string.Empty;
        return abs switch
        {
            >= 1_000_000_000m => $"{sign}{(abs / 1_000_000_000m).ToString("0.##", Vietnamese)} tỷ",
            >= 1_000_000m => $"{sign}{(abs / 1_000_000m).ToString("0.#", Vietnamese)} tr",
            >= 1_000m => $"{sign}{(abs / 1_000m).ToString("0.#", Vietnamese)} N",
            _ => $"{sign}{abs.ToString("0", Vietnamese)}"
        };
    }

    public static string Percent(decimal ratio, int decimals = 0) =>
        (ratio * 100m).ToString(decimals == 0 ? "0" : "0." + new string('0', decimals), Vietnamese) + "%";

    /// <summary>Đọc chuỗi người dùng nhập ("1.250.000", "1 250 000 ₫") thành số; null nếu không hợp lệ.</summary>
    public static decimal? TryParse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var digits = new string(text.Where(char.IsDigit).ToArray());
        if (digits.Length == 0 || digits.Length > 15) return null;
        var negative = text.TrimStart().StartsWith('-') || text.TrimStart().StartsWith('−');
        var value = decimal.Parse(digits, CultureInfo.InvariantCulture);
        return negative ? -value : value;
    }
}
