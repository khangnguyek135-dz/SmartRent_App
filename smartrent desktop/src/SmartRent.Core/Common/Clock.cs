namespace SmartRent.Core.Common;

/// <summary>Nguồn thời gian được inject để test không phụ thuộc ngày thực tế.</summary>
public interface IClock
{
    DateTime Now { get; }
    DateOnly Today => DateOnly.FromDateTime(Now);
    BillingMonth CurrentPeriod => BillingMonth.FromDate(Today);
}

public sealed class SystemClock : IClock
{
    public DateTime Now => DateTime.Now;
}

public sealed class FixedClock(DateTime now) : IClock
{
    public DateTime Now { get; set; } = now;
}

public static class DateFormats
{
    public static string Date(DateOnly d) => d.ToString("dd/MM/yyyy");
    public static string Date(DateOnly? d) => d is null ? "—" : Date(d.Value);
    public static string Date(DateTime d) => d.ToString("dd/MM/yyyy");
    public static string DateTime(DateTime d) => d.ToString("dd/MM/yyyy HH:mm");
    public static string Time(DateTime d) => d.ToString("HH:mm");

    /// <summary>"vừa xong", "5 phút trước", "hôm qua", "3 ngày trước"...</summary>
    public static string Relative(DateTime value, DateTime now)
    {
        var diff = now - value;
        if (diff.TotalSeconds < 0) return DateTime(value);
        if (diff.TotalMinutes < 1) return "vừa xong";
        if (diff.TotalMinutes < 60) return $"{(int)diff.TotalMinutes} phút trước";
        if (diff.TotalHours < 24 && value.Date == now.Date) return $"{(int)diff.TotalHours} giờ trước";
        var days = (now.Date - value.Date).Days;
        return days switch
        {
            1 => $"hôm qua, {value:HH:mm}",
            < 7 => $"{days} ngày trước",
            _ => DateTime(value)
        };
    }

    public static int DaysBetween(DateOnly from, DateOnly to) => to.DayNumber - from.DayNumber;
}
