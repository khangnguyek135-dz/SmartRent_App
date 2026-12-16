using System.Globalization;
using System.Text;

namespace SmartRent.Core.Common;

/// <summary>So khớp tìm kiếm không phân biệt hoa thường và dấu tiếng Việt.</summary>
public static class TextSearch
{
    public static string Normalize(string? text)
    {
        if (string.IsNullOrWhiteSpace(text)) return string.Empty;
        var decomposed = text.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(c == 'đ' ? 'd' : c);
        }
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    /// <summary>True nếu mọi từ trong truy vấn đều xuất hiện trong ít nhất một trường.</summary>
    public static bool Matches(string? query, params string?[] fields)
    {
        var q = Normalize(query);
        if (q.Length == 0) return true;
        var haystack = string.Join(" | ", fields.Where(f => !string.IsNullOrEmpty(f)).Select(Normalize));
        return q.Split(' ', StringSplitOptions.RemoveEmptyEntries).All(haystack.Contains);
    }

    public static string Initials(string? fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return "?";
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 1
            ? parts[0][..1].ToUpperInvariant()
            : $"{parts[^2][0]}{parts[^1][0]}".ToUpperInvariant();
    }

    /// <summary>Che bớt chuỗi nhạy cảm: 079201001234 → 0792•••••234.</summary>
    public static string Mask(string? value, int keepStart = 3, int keepEnd = 3)
    {
        if (string.IsNullOrEmpty(value)) return "—";
        if (value.Length <= keepStart + keepEnd) return new string('•', value.Length);
        return value[..keepStart] + new string('•', value.Length - keepStart - keepEnd) + value[^keepEnd..];
    }

    public static string MaskEmail(string? email)
    {
        if (string.IsNullOrEmpty(email)) return "—";
        var at = email.IndexOf('@');
        if (at <= 1) return Mask(email, 1, 0);
        return email[..1] + new string('•', Math.Max(2, at - 1)) + email[at..];
    }
}
