using System.Text.RegularExpressions;

namespace SmartRent.Core.Common;

/// <summary>
/// Quy tắc kiểm tra dữ liệu dùng chung cho form (client) và service (mô phỏng server).
/// Mỗi hàm trả về thông điệp lỗi tiếng Việt hoặc null nếu hợp lệ.
/// </summary>
public static partial class Validators
{
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();

    public static string? Required(string? value, string label) =>
        string.IsNullOrWhiteSpace(value) ? $"Vui lòng nhập {label}." : null;

    public static string? Text(string? value, string label, int max, bool required = true)
    {
        if (string.IsNullOrWhiteSpace(value)) return required ? $"Vui lòng nhập {label}." : null;
        return value.Trim().Length > max ? $"{Capitalize(label)} tối đa {max} ký tự." : null;
    }

    public static string? Email(string? value, bool required = false)
    {
        if (string.IsNullOrWhiteSpace(value)) return required ? "Vui lòng nhập email." : null;
        return EmailRegex().IsMatch(value.Trim()) ? null : "Email không đúng định dạng.";
    }

    /// <summary>Số điện thoại: ít nhất 8 chữ số sau khi bỏ ký tự khác (giữ quy tắc website).</summary>
    public static string? Phone(string? value, bool required = true)
    {
        if (string.IsNullOrWhiteSpace(value)) return required ? "Vui lòng nhập số điện thoại." : null;
        var digits = value.Count(char.IsDigit);
        return digits is < 8 or > 15 ? "Số điện thoại phải có từ 8 đến 15 chữ số." : null;
    }

    public static string? Positive(decimal? value, string label) =>
        value is null or <= 0 ? $"{Capitalize(label)} phải lớn hơn 0." : null;

    public static string? NonNegative(decimal? value, string label) =>
        value is null ? $"Vui lòng nhập {label}." : value < 0 ? $"{Capitalize(label)} không được âm." : null;

    public static string? Range(int value, int min, int max, string label) =>
        value < min || value > max ? $"{Capitalize(label)} phải từ {min} đến {max}." : null;

    /// <summary>Công tơ điện nước chỉ ghi số nguyên, ví dụ 428.</summary>
    public static bool IsWhole(decimal value) => value == decimal.Truncate(value);

    public static string NormalizePhone(string value) => new(value.Where(char.IsDigit).ToArray());

    public static string Capitalize(string text) => string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0]) + text[1..];
}

/// <summary>34 tỉnh/thành phố sau sắp xếp đơn vị hành chính 2025 (dùng cho bộ chọn địa chỉ; phường/xã nhập tay).</summary>
public static class VietnamProvinces
{
    public static readonly IReadOnlyList<string> All =
    [
        "TP. Hà Nội", "TP. Hồ Chí Minh", "TP. Hải Phòng", "TP. Đà Nẵng", "TP. Cần Thơ", "TP. Huế",
        "An Giang", "Bắc Ninh", "Cà Mau", "Cao Bằng", "Đắk Lắk", "Điện Biên", "Đồng Nai", "Đồng Tháp",
        "Gia Lai", "Hà Tĩnh", "Hưng Yên", "Khánh Hòa", "Lai Châu", "Lâm Đồng", "Lạng Sơn", "Lào Cai",
        "Nghệ An", "Ninh Bình", "Phú Thọ", "Quảng Ngãi", "Quảng Ninh", "Quảng Trị", "Sơn La", "Tây Ninh",
        "Thái Nguyên", "Thanh Hóa", "Tuyên Quang", "Vĩnh Long"
    ];
}
