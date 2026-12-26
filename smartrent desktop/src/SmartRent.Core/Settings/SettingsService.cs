using System.Globalization;
using System.Net.Mail;
using System.Text.Json;
using System.Text.RegularExpressions;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Cài đặt workspace. Sửa trên bản sao, lưu từng nhóm có kiểm tra hợp lệ và ghi nhật ký.
/// Mật khẩu SMTP và việc gửi email thật nằm ở MailService. TestSmtpAsync ở đây chỉ kiểm tra định dạng.
/// </summary>
public sealed partial class SettingsService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), ISettingsService
{
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = false };

    public IReadOnlyList<string> TemplateVariables { get; } =
        ["TenKhach", "Phong", "MaHoaDon", "Ky", "TongTien", "SoTienConLai", "HanThanhToan", "MaHopDong", "NgayKetThuc", "MaGiaoDich", "SoTien", "ThoiGian", "TenDonVi", "HoTro"];

    private static T Clone<T>(T value) => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value, Json), Json)!;

    public AppSettings GetCopy() => Data.Read(() =>
    {
        var copy = Clone(Data.Settings);
        if (User.CurrentUser is { } user && copy.AppearanceByUser.TryGetValue(user.Id, out var preferences))
            copy.Appearance = preferences;
        copy.AppearanceByUser.Clear();
        return copy;
    });

    public static string LabelOf(SettingsSection s) => s switch
    {
        SettingsSection.General => "Chung",
        SettingsSection.Organization => "Thông tin đơn vị",
        SettingsSection.Billing => "Tính tiền & hóa đơn",
        SettingsSection.Smtp => "Email (SMTP)",
        SettingsSection.EmailTemplates => "Mẫu email",
        SettingsSection.Reminders => "Nhắc nhở tự động",
        SettingsSection.Support => "Hỗ trợ khách thuê",
        SettingsSection.Appearance => "Giao diện",
        SettingsSection.Notifications => "Thông báo",
        SettingsSection.Website => "Kết nối website",
        SettingsSection.Ai => "SmartRent AI",
        SettingsSection.Backup => "Sao lưu",
        _ => s.ToString()
    };

    [GeneratedRegex(@"^https?://[^\s/$.?#].[^\s]*$", RegexOptions.IgnoreCase)]
    private static partial Regex UrlRegex();

    [GeneratedRegex(@"^([01]\d|2[0-3]):[0-5]\d$")]
    private static partial Regex TimeRegex();

    [GeneratedRegex(@"\{(\w+)\}")]
    private static partial Regex VariableRegex();

    internal static bool IsEmail(string? s) => !string.IsNullOrWhiteSpace(s) && MailAddress.TryCreate(s.Trim(), out _);

    private static bool IsDayList(string? s, int max) =>
        !string.IsNullOrWhiteSpace(s) && s.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .All(p => int.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out var d) && d >= 0 && d <= max);

    internal static ValidationBag CheckSmtp(SmtpSettings m, bool enabled)
    {
        var e = new ValidationBag();
        if (m.Port is < 1 or > 65535) e.Add("Port", "Cổng 1–65535.");
        if (m.Encryption is not ("STARTTLS" or "SSL" or "NONE")) e.Add("Encryption", "Mã hóa không hợp lệ.");
        if (!enabled) return e;
        var host = m.Host?.Trim() ?? "";
        if (Uri.CheckHostName(host) == UriHostNameType.Unknown) e.Add("Host", "Nhập máy chủ SMTP hợp lệ, ví dụ smtp.gmail.com.");
        if (m.UseAuthentication && string.IsNullOrWhiteSpace(m.Username)) e.Add("Username", "Nhập tên đăng nhập SMTP.");
        if (!IsEmail(m.FromEmail)) e.Add("FromEmail", "Email gửi đi không hợp lệ.");
        if (m.Encryption == "NONE" && m.UseAuthentication && host is not ("localhost" or "127.0.0.1"))
            e.Add("Encryption", "Không gửi mật khẩu qua kết nối không mã hóa. Chọn STARTTLS hoặc SSL.");
        return e;
    }

    private ValidationBag Validate(SettingsSection section, AppSettings s)
    {
        var e = new ValidationBag();
        switch (section)
        {
            case SettingsSection.General:
                if (Validators.Text(s.General.WorkspaceName, "tên workspace", 80) is { } w) e.Add("WorkspaceName", w);
                if (s.General.SimulatedLatencyMs is < 0 or > 2000) e.Add("SimulatedLatencyMs", "Độ trễ mô phỏng 0–2000 ms.");
                break;
            case SettingsSection.Organization:
                if (Validators.Text(s.Organization.LegalName, "tên đơn vị", 150) is { } n) e.Add("LegalName", n);
                if (!string.IsNullOrWhiteSpace(s.Organization.Email) && !IsEmail(s.Organization.Email)) e.Add("Email", "Email không hợp lệ.");
                var idNumber = s.Organization.OwnerIdNumber ?? "";
                if (idNumber.Length > 0 && (idNumber.Length is not (9 or 12) || !idNumber.All(char.IsDigit))) e.Add("OwnerIdNumber", "Số CCCD gồm 12 chữ số (CMND cũ 9 số).");
                if (s.Organization.OwnerIdIssuedOn > Today) e.Add("OwnerIdIssuedOn", "Ngày cấp không được ở tương lai.");
                var tax = new string((s.Organization.TaxCode ?? "").Where(char.IsDigit).ToArray());
                if (!string.IsNullOrWhiteSpace(s.Organization.TaxCode) && tax.Length is not (10 or 13)) e.Add("TaxCode", "Mã số thuế 10 hoặc 13 chữ số.");
                if (!string.IsNullOrWhiteSpace(s.Organization.BankAccount) && !s.Organization.BankAccount.Replace(" ", "").All(char.IsDigit)) e.Add("BankAccount", "Số tài khoản chỉ gồm chữ số.");
                break;
            case SettingsSection.Billing:
                var b = s.Billing;
                if (b.DefaultInvoiceDay is < 1 or > 28) e.Add("DefaultInvoiceDay", "Ngày lập hóa đơn 1–28 (tránh tháng thiếu ngày).");
                if (b.DueDays is < 0 or > 60) e.Add("DueDays", "Hạn thanh toán 0–60 ngày.");
                if (b.ContractExpiringWarningDays is < 7 or > 120) e.Add("ContractExpiringWarningDays", "Cảnh báo hợp đồng 7–120 ngày.");
                if (b.DefaultElectricityPrice <= 0 || b.DefaultWaterPrice <= 0) e.Add("DefaultElectricityPrice", "Đơn giá mặc định phải lớn hơn 0.");
                if (b.AnomalyFactor is < 1.1m or > 5m) e.Add("AnomalyFactor", "Hệ số bất thường 1,1–5.");
                if (b.AnomalyMinElectricity is < 0 or > 1000 || b.AnomalyMinWater is < 0 or > 1000) e.Add("AnomalyMinElectricity", "Mức tối thiểu để cảnh báo 0–1.000.");
                if (string.IsNullOrWhiteSpace(b.InvoiceCodePrefix) || b.InvoiceCodePrefix.Length > 6 || !b.InvoiceCodePrefix.All(char.IsLetterOrDigit))
                    e.Add("InvoiceCodePrefix", "Tiền tố 1–6 ký tự chữ/số.");
                break;
            case SettingsSection.Smtp:
                return CheckSmtp(s.Smtp, s.Smtp.Enabled);
            case SettingsSection.EmailTemplates:
                foreach (var t in s.EmailTemplates)
                {
                    if (string.IsNullOrWhiteSpace(t.Subject) || string.IsNullOrWhiteSpace(t.Body)) e.Add($"Template:{t.Key}", $"Mẫu “{t.Name}” thiếu tiêu đề hoặc nội dung.");
                    var unknown = VariableRegex().Matches($"{t.Subject} {t.Body}").Select(x => x.Groups[1].Value).Where(v => !TemplateVariables.Contains(v)).Distinct().ToList();
                    if (unknown.Count > 0) e.Add($"Template:{t.Key}", $"Mẫu “{t.Name}” có biến không hỗ trợ: {string.Join(", ", unknown.Select(v => $"{{{v}}}"))}.");
                }
                break;
            case SettingsSection.Reminders:
                if (!IsDayList(s.Reminders.BeforeDueDays, 30)) e.Add("BeforeDueDays", "Danh sách ngày trước hạn dạng 7,3,1 (0–30).");
                if (!IsDayList(s.Reminders.AfterDueDays, 60)) e.Add("AfterDueDays", "Danh sách ngày sau hạn dạng 1,3,7 (0–60).");
                if (s.Reminders.ContractReminderDays is < 7 or > 120) e.Add("ContractReminderDays", "Nhắc hợp đồng 7–120 ngày.");
                if (!TimeRegex().IsMatch(s.Reminders.SendTime ?? "")) e.Add("SendTime", "Giờ gửi dạng HH:mm.");
                break;
            case SettingsSection.Support:
                if (!IsEmail(s.Support.SupportEmail)) e.Add("SupportEmail", "Email hỗ trợ không hợp lệ.");
                if (new string((s.Support.SupportPhone ?? "").Where(char.IsDigit).ToArray()).Length is < 9 or > 11) e.Add("SupportPhone", "Số điện thoại 9–11 chữ số.");
                break;
            case SettingsSection.Appearance:
                if (s.Appearance.Theme is not ("Light" or "Dark" or "System")) e.Add("Theme", "Chủ đề không hợp lệ.");
                if (s.Appearance.Language is not ("vi-VN" or "en-US")) e.Add("Language", "Ngôn ngữ không được hỗ trợ.");
                break;
            case SettingsSection.Website:
                foreach (var (key, url) in new[] { ("ExpectedBackendUrl", s.Website.ExpectedBackendUrl), ("TenantPortalUrl", s.Website.TenantPortalUrl), ("WebhookUrl", s.Website.WebhookUrl) })
                    if (!UrlRegex().IsMatch(url ?? "")) e.Add(key, "Địa chỉ phải bắt đầu bằng http:// hoặc https://.");
                break;
        }
        return e;
    }

    public async Task<OperationResult> SaveSectionAsync(SettingsSection section, AppSettings edited, CancellationToken ct = default)
    {
        var permission = section == SettingsSection.Website ? Permission.ManageWebsiteIntegration : Permission.ManageSettings;
        if (User.CurrentUser is not { } actor) return OperationResult.Fail("Bạn cần đăng nhập để lưu cài đặt.");
        if (section != SettingsSection.Appearance && Require(permission) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.6);
        var errors = Validate(section, edited);
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);
        Data.Write(() =>
        {
            var s = Data.Settings;
            switch (section)
            {
                case SettingsSection.General: s.General = Clone(edited.General); break;
                case SettingsSection.Organization: s.Organization = Clone(edited.Organization); break;
                case SettingsSection.Billing: s.Billing = Clone(edited.Billing); break;
                case SettingsSection.Smtp:
                    var smtp = Clone(edited.Smtp);
                    smtp.LastTestAt = s.Smtp.LastTestAt;
                    smtp.LastTestResult = s.Smtp.LastTestResult;
                    s.Smtp = smtp;
                    break;
                case SettingsSection.EmailTemplates: s.EmailTemplates = Clone(edited.EmailTemplates); break;
                case SettingsSection.Reminders: s.Reminders = Clone(edited.Reminders); break;
                case SettingsSection.Support: s.Support = Clone(edited.Support); break;
                case SettingsSection.Appearance: s.AppearanceByUser[actor.Id] = Clone(edited.Appearance); break;
                case SettingsSection.Notifications: s.Notifications = Clone(edited.Notifications); break;
                case SettingsSection.Website: s.Website = Clone(edited.Website); break;
                case SettingsSection.Ai: s.Ai = Clone(edited.Ai); break;
                case SettingsSection.Backup:
                    var backup = Clone(edited.Backup);
                    backup.LastBackupAt = s.Backup.LastBackupAt;
                    s.Backup = backup;
                    break;
            }
            Audit("Cập nhật cài đặt", EntityKind.Settings, null, LabelOf(section), $"Lưu nhóm “{LabelOf(section)}”");
        }, EntityKind.Settings);
        return OperationResult.Ok($"Đã lưu “{LabelOf(section)}”.");
    }

    public async Task<OperationResult> TestSmtpAsync(SmtpSettings smtp, string recipient, CancellationToken ct = default)
    {
        if (Require(Permission.ManageSettings) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 1.5);
        var copy = Clone(Data.Settings);
        copy.Smtp = Clone(smtp);
        copy.Smtp.Enabled = true;
        var errors = Validate(SettingsSection.Smtp, copy);
        if (!IsEmail(recipient)) errors.Add("Recipient", "Email nhận thử không hợp lệ.");
        var result = errors.HasErrors ? "Cấu hình chưa hợp lệ" : "Định dạng hợp lệ — chưa kết nối máy chủ (Demo Mode)";
        Data.Write(() =>
        {
            Data.Settings.Smtp.LastTestAt = Now;
            Data.Settings.Smtp.LastTestResult = result;
        }, EntityKind.Settings);
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);
        return OperationResult.Ok($"Cấu hình SMTP hợp lệ về định dạng. Demo Mode không kết nối {smtp.Host}:{smtp.Port} và KHÔNG gửi email tới {recipient.Trim()}.");
    }

    public string RenderTemplatePreview(string template)
    {
        var o = Data.Settings.Organization;
        var sample = new Dictionary<string, string>
        {
            ["TenKhach"] = "Nguyễn Văn An", ["Phong"] = "L101", ["MaHoaDon"] = "INV-202610-0001", ["Ky"] = "Tháng 10/2026",
            ["TongTien"] = Money.Format(5_875_500), ["SoTienConLai"] = Money.Format(2_000_000), ["HanThanhToan"] = DateFormats.Date(Today.AddDays(5)),
            ["MaHopDong"] = "HDT-202511-002", ["NgayKetThuc"] = DateFormats.Date(Today.AddDays(30)), ["MaGiaoDich"] = "PT-202610-0006",
            ["SoTien"] = Money.Format(3_000_000), ["ThoiGian"] = DateFormats.DateTime(Now),
            ["TenDonVi"] = string.IsNullOrWhiteSpace(o.LegalName) ? "SmartRent" : o.LegalName, ["HoTro"] = Data.Settings.Support.SupportPhone
        };
        return VariableRegex().Replace(template ?? string.Empty, m => sample.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value);
    }
}
