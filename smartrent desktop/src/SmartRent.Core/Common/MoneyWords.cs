using System.Text;

namespace SmartRent.Core.Common;

/// <summary>Đọc số tiền bằng chữ tiếng Việt để in trên hợp đồng, ví dụ 3.250.000 → “Ba triệu hai trăm năm mươi nghìn đồng”.</summary>
public static class MoneyWords
{
    private static readonly string[] Digits = ["không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín"];
    private static readonly string[] Units = ["", " nghìn", " triệu"];

    public static string Read(decimal amount)
    {
        var value = (long)Money.Round(Math.Abs(amount));
        var text = value == 0 ? Digits[0] : Number(value);
        return Validators.Capitalize((amount < 0 ? "âm " : "") + text) + " đồng";
    }

    private static string Number(long value)
    {
        // Từ một tỷ trở lên: đọc phần tỷ như một số riêng rồi đọc tiếp phần còn lại.
        if (value >= 1_000_000_000)
        {
            var rest = value % 1_000_000_000;
            return Number(value / 1_000_000_000) + " tỷ" + (rest == 0 ? "" : " " + Groups(rest, true));
        }
        return Groups(value, false);
    }

    private static string Groups(long value, bool continued)
    {
        var parts = new List<string>();
        for (var i = 2; i >= 0; i--)
        {
            var group = (int)(value / (long)Math.Pow(1000, i) % 1000);
            if (group == 0) continue;
            parts.Add(Group(group, continued || parts.Count > 0) + Units[i]);
        }
        return string.Join(" ", parts);
    }

    private static string Group(int value, bool full)
    {
        var (hundreds, tens, ones) = (value / 100, value / 10 % 10, value % 10);
        var text = new StringBuilder();
        if (hundreds > 0 || full) text.Append(Digits[hundreds]).Append(" trăm");
        void Add(string word) => text.Append(text.Length > 0 ? " " : "").Append(word);
        if (tens == 0 && ones > 0 && text.Length > 0) Add("lẻ");
        else if (tens == 1) Add("mười");
        else if (tens > 1) Add(Digits[tens] + " mươi");
        if (ones > 0) Add(ones switch { 1 when tens > 1 => "mốt", 5 when tens > 0 => "lăm", _ => Digits[ones] });
        return text.ToString();
    }
}
