namespace SmartRent.Core.Common;

/// <summary>
/// Kỳ tính tiền (tháng/năm). Là kiểu riêng, không dùng chung với ngày phát hành,
/// hạn thanh toán hay thời hạn hợp đồng.
/// </summary>
public readonly struct BillingMonth : IEquatable<BillingMonth>, IComparable<BillingMonth>
{
    public BillingMonth(int year, int month)
    {
        if (month is < 1 or > 12) throw new ArgumentOutOfRangeException(nameof(month), "Tháng phải từ 1 đến 12.");
        if (year is < 2000 or > 2100) throw new ArgumentOutOfRangeException(nameof(year), "Năm phải từ 2000 đến 2100.");
        Year = year;
        Month = month;
    }

    public int Year { get; }
    public int Month { get; }

    public static BillingMonth FromDate(DateOnly date) => new(date.Year, date.Month);
    public static BillingMonth FromDate(DateTime date) => new(date.Year, date.Month);
    public static BillingMonth FromIndex(int index) => new(index / 12, index % 12 + 1);

    /// <summary>Chỉ số tuyến tính để so sánh/đếm số tháng.</summary>
    public int Index => Year * 12 + Month - 1;
    public DateOnly FirstDay => new(Year, Month, 1);
    public DateOnly LastDay => FirstDay.AddMonths(1).AddDays(-1);
    public int DaysInMonth => DateTime.DaysInMonth(Year, Month);
    public BillingMonth Previous => AddMonths(-1);
    public BillingMonth Next => AddMonths(1);

    public BillingMonth AddMonths(int months) => FromIndex(Index + months);
    public bool Contains(DateOnly date) => date.Year == Year && date.Month == Month;
    public int MonthsUntil(BillingMonth other) => other.Index - Index;

    public string Label => $"Tháng {Month:00}/{Year}";
    public string ShortLabel => $"T{Month}/{Year % 100:00}";
    public override string ToString() => $"{Month:00}/{Year}";
    public string Key => $"{Year:0000}{Month:00}";

    public static IEnumerable<BillingMonth> Range(BillingMonth from, BillingMonth to)
    {
        for (var i = from.Index; i <= to.Index; i++) yield return FromIndex(i);
    }

    public bool Equals(BillingMonth other) => Year == other.Year && Month == other.Month;
    public override bool Equals(object? obj) => obj is BillingMonth other && Equals(other);
    public override int GetHashCode() => Index;
    public int CompareTo(BillingMonth other) => Index.CompareTo(other.Index);

    public static bool operator ==(BillingMonth a, BillingMonth b) => a.Equals(b);
    public static bool operator !=(BillingMonth a, BillingMonth b) => !a.Equals(b);
    public static bool operator <(BillingMonth a, BillingMonth b) => a.Index < b.Index;
    public static bool operator >(BillingMonth a, BillingMonth b) => a.Index > b.Index;
    public static bool operator <=(BillingMonth a, BillingMonth b) => a.Index <= b.Index;
    public static bool operator >=(BillingMonth a, BillingMonth b) => a.Index >= b.Index;
}
