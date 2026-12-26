using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using SmartRent.Core.Common;

namespace SmartRent.Core.Services;

public sealed record Ward(string Code, string Name);

public sealed record Province(string Code, string Name, IReadOnlyList<Ward> Wards);

/// <summary>Địa chỉ tách thành số nhà và đường, phường/xã, tỉnh/thành phố.</summary>
public sealed record AddressParts(string Street, string Ward, string Province)
{
    public override string ToString() => string.Join(", ", new[] { Street, Ward, Province }.Where(s => !string.IsNullOrWhiteSpace(s)));
}

/// <summary>
/// Danh mục hành chính hai cấp (tỉnh, phường/xã) áp dụng từ 01/07/2025.
/// Lấy từ API AddressKit, dự phòng provinces.open-api.vn. Kết quả lưu trên máy để dùng khi mất mạng;
/// máy chưa từng tải thì dùng bản đi kèm ứng dụng. Chỉ tải danh mục về, không gửi địa chỉ nào ra ngoài.
/// </summary>
public sealed class AddressDirectory
{
    private const string Main = "https://production.cas.so/address-kit/latest/";
    private const string Backup = "https://provinces.open-api.vn/api/v2/?depth=2";
    private static readonly TimeSpan MaxAge = TimeSpan.FromDays(7);

    private sealed record Catalog(DateOnly Updated, IReadOnlyList<Province> Provinces);

    private readonly string? cacheFile;
    private readonly HttpMessageHandler? handler;
    private Catalog catalog;

    /// <param name="cacheFile">Tệp lưu danh mục đã tải; null thì chỉ dùng bản đi kèm (khi chạy kiểm tra).</param>
    public AddressDirectory(string? cacheFile = null, HttpMessageHandler? handler = null)
    {
        this.cacheFile = cacheFile;
        this.handler = handler;
        catalog = Embedded();
        if (ReadCache() is { } saved && saved.Updated >= catalog.Updated) catalog = saved;
    }

    public IReadOnlyList<Province> Provinces => catalog.Provinces;
    public DateOnly Updated => catalog.Updated;
    public int WardCount => catalog.Provinces.Sum(p => p.Wards.Count);
    /// <summary>Có danh mục mới được tải về.</summary>
    public event Action? Changed;

    private static Catalog Embedded()
    {
        using var stream = typeof(AddressDirectory).Assembly.GetManifestResourceStream("vn-address.json")!;
        return JsonSerializer.Deserialize<Catalog>(stream)!;
    }

    private Catalog? ReadCache()
    {
        try
        {
            if (cacheFile is null || !File.Exists(cacheFile)) return null;
            var saved = JsonSerializer.Deserialize<Catalog>(File.ReadAllText(cacheFile));
            return saved is { Provinces: not null } && IsComplete(saved.Provinces) ? saved : null;
        }
        // Tệp lưu hỏng thì bỏ qua, lần tải sau sẽ ghi lại.
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { return null; }
    }

    /// <summary>Danh mục thiếu quá nhiều nghĩa là API trả lỗi, không được thay bản đang dùng.</summary>
    private static bool IsComplete(IReadOnlyList<Province> list) =>
        list.Count >= 30 && list.Sum(p => p.Wards.Count) >= 2500 && list.All(p => p.Name.Length > 0 && p.Wards.Count > 0);

    /// <summary>Tải lại danh mục nếu bản trên máy đã cũ. Lỗi mạng thì giữ bản đang có.</summary>
    public async Task RefreshIfOldAsync(CancellationToken ct = default)
    {
        if (cacheFile is null || (File.Exists(cacheFile) && DateTime.Now - File.GetLastWriteTime(cacheFile) < MaxAge)) return;
        await RefreshAsync(ct);
    }

    public async Task<OperationResult> RefreshAsync(CancellationToken ct = default)
    {
        using var http = new HttpClient(handler ?? new HttpClientHandler(), handler is null) { Timeout = TimeSpan.FromSeconds(20) };
        foreach (var load in new Func<Task<IReadOnlyList<Province>>>[] { () => FromAddressKit(http, ct), () => FromOpenApi(http, ct) })
        {
            try
            {
                var list = await load();
                if (!IsComplete(list)) continue;
                catalog = new Catalog(DateOnly.FromDateTime(DateTime.Now), list);
                Save();
                Changed?.Invoke();
                return OperationResult.Ok($"Đã cập nhật {list.Count} tỉnh, thành phố và {WardCount:N0} phường, xã.");
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
            catch (Exception e) when (e is HttpRequestException or OperationCanceledException or JsonException or KeyNotFoundException or InvalidOperationException) { }
        }
        return OperationResult.Fail($"Chưa tải được danh mục mới, kiểm tra kết nối mạng. Đang dùng bản ngày {DateFormats.Date(Updated)}.");
    }

    private void Save()
    {
        if (cacheFile is null) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(cacheFile)!);
            File.WriteAllText(cacheFile, JsonSerializer.Serialize(catalog), Encoding.UTF8);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    private static async Task<IReadOnlyList<Province>> FromAddressKit(HttpClient http, CancellationToken ct)
    {
        using var provinces = JsonDocument.Parse(await http.GetStringAsync(Main + "provinces", ct));
        using var communes = JsonDocument.Parse(await http.GetStringAsync(Main + "communes", ct));
        var wards = communes.RootElement.GetProperty("communes").EnumerateArray()
            .ToLookup(w => w.GetProperty("provinceCode").GetString(), w => new Ward(w.GetProperty("code").GetString()!, Clean(w.GetProperty("name").GetString())));
        return provinces.RootElement.GetProperty("provinces").EnumerateArray()
            .Select(p => (Code: p.GetProperty("code").GetString()!, Name: Clean(p.GetProperty("name").GetString())))
            .Select(p => new Province(p.Code, p.Name, wards[p.Code].ToList())).ToList();
    }

    private static async Task<IReadOnlyList<Province>> FromOpenApi(HttpClient http, CancellationToken ct)
    {
        using var json = JsonDocument.Parse(await http.GetStringAsync(Backup, ct));
        return json.RootElement.EnumerateArray().Select(p => new Province(p.GetProperty("code").GetInt32().ToString("00"), Clean(p.GetProperty("name").GetString()),
            p.GetProperty("wards").EnumerateArray().Select(w => new Ward(w.GetProperty("code").GetInt32().ToString("00000"), Clean(w.GetProperty("name").GetString()))).ToList())).ToList();
    }

    // API đôi khi trả tên có xuống dòng hoặc dấu tổ hợp rời.
    private static string Clean(string? text) => Regex.Replace(text ?? "", @"\s+", " ").Trim().Normalize(NormalizationForm.FormC);

    // ───────────── Tra cứu ─────────────

    private static readonly Regex Level = new(@"^(thành phố|tỉnh|tp\.?|phường|xã|đặc khu|p\.|x\.)\s*", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public Province? FindProvince(string? name) => Find(Provinces, p => p.Name, name);

    public static Ward? FindWard(Province? province, string? name) => province is null ? null : Find(province.Wards, w => w.Name, name);

    /// <summary>Khớp đúng tên trước, rồi tới tên bỏ “Phường/Xã/TP.”, cuối cùng là bỏ dấu; có nhiều kết quả thì coi như không khớp.</summary>
    private static T? Find<T>(IReadOnlyList<T> source, Func<T, string> nameOf, string? text) where T : class
    {
        var wanted = Clean(text);
        if (wanted.Length == 0) return null;
        foreach (var key in new Func<string, string>[] { s => s.ToLowerInvariant(), s => Level.Replace(s, "").ToLowerInvariant(), s => TextSearch.Normalize(s), s => TextSearch.Normalize(Level.Replace(s, "")) })
        {
            var target = key(wanted);
            var found = source.Where(x => key(nameOf(x)) == target).Take(2).ToList();
            if (found.Count == 1) return found[0];
        }
        return null;
    }

    /// <summary>
    /// Tách địa chỉ đã lưu. Phần nào không có trong danh mục (địa chỉ trước sáp nhập) được giữ nguyên ở ô số nhà, đường
    /// để người dùng chọn lại, không tự đoán phường mới.
    /// </summary>
    public AddressParts Split(string? address)
    {
        var parts = (address ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();
        if (parts.Count == 0 || FindProvince(parts[^1]) is not { } province) return new(string.Join(", ", parts), "", "");
        parts.RemoveAt(parts.Count - 1);
        var ward = parts.Count > 0 ? FindWard(province, parts[^1]) : null;
        if (ward is not null) parts.RemoveAt(parts.Count - 1);
        return new(string.Join(", ", parts), ward?.Name ?? "", province.Name);
    }
}
