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
/// Nhân viên &amp; phân quyền demo: mời (không gửi email thật), sửa vai trò/phạm vi cơ sở, khóa/mở khóa, ma trận quyền theo vai trò.
/// Chỉ mô phỏng phía frontend — backend tương lai phải kiểm tra lại quyền ở mọi request.
/// </summary>
public sealed class DemoUserAdminService(IDataContext data, DemoUserContext userContext, IClock clock) : DemoServiceBase(data, userContext, clock), IUserAdminService
{
    private static readonly Dictionary<Permission, string> Groups = new()
    {
        [Permission.ViewDashboard] = "Tổng quan",
        [Permission.ViewProperties] = "Cơ sở & phòng", [Permission.ManageProperties] = "Cơ sở & phòng", [Permission.ViewRooms] = "Cơ sở & phòng", [Permission.ManageRooms] = "Cơ sở & phòng",
        [Permission.ViewTenants] = "Khách thuê & hợp đồng", [Permission.ManageTenants] = "Khách thuê & hợp đồng", [Permission.ViewSensitiveTenantData] = "Khách thuê & hợp đồng",
        [Permission.ViewContracts] = "Khách thuê & hợp đồng", [Permission.ManageContracts] = "Khách thuê & hợp đồng", [Permission.ManageOccupancy] = "Khách thuê & hợp đồng",
        [Permission.ViewUtilities] = "Điện nước & tính tiền", [Permission.ManageUtilities] = "Điện nước & tính tiền", [Permission.LockBillingPeriod] = "Điện nước & tính tiền",
        [Permission.ManageBilling] = "Điện nước & tính tiền",
        [Permission.ViewInvoices] = "Hóa đơn & thanh toán", [Permission.AdjustInvoices] = "Hóa đơn & thanh toán", [Permission.CancelInvoices] = "Hóa đơn & thanh toán",
        [Permission.RecordPayments] = "Hóa đơn & thanh toán", [Permission.VoidPayments] = "Hóa đơn & thanh toán", [Permission.ManageDeposits] = "Hóa đơn & thanh toán",
        [Permission.ViewFinance] = "Thu chi & báo cáo", [Permission.ManageFinance] = "Thu chi & báo cáo", [Permission.ViewReports] = "Thu chi & báo cáo", [Permission.ExportData] = "Thu chi & báo cáo",
        [Permission.ViewTickets] = "Vận hành", [Permission.ManageTickets] = "Vận hành", [Permission.ViewAssets] = "Vận hành", [Permission.ManageAssets] = "Vận hành",
        [Permission.ViewNotifications] = "Vận hành",
        [Permission.ManageUsers] = "Hệ thống", [Permission.ViewAuditLog] = "Hệ thống", [Permission.ManageSettings] = "Hệ thống",
        [Permission.UseAiAssistant] = "Hệ thống", [Permission.ManageWebsiteIntegration] = "Hệ thống"
    };

    /// <summary>Quyền không cho tự gỡ khỏi vai trò đang đăng nhập (tránh tự khóa mình khỏi màn hình quản trị).</summary>
    private static readonly Permission[] SelfLockout = [Permission.ManageUsers, Permission.ManageSettings];

    private string ScopeText(AppUser u)
    {
        if (u.HasFullScope) return "Toàn bộ cơ sở";
        var names = u.AllowedPropertyIds.Select(id => Data.Properties.GetById(id)?.Name.Replace("SmartRent ", "")).OfType<string>().ToList();
        return names.Count == 0 ? "Chưa gán cơ sở" : string.Join(", ", names);
    }

    private UserRow ToRow(AppUser u) => new(u.Id, u.FullName, u.Email, u.Phone, u.Title, u.Role, u.Status, u.AllowedPropertyIds.ToList(), ScopeText(u),
        u.LastLoginAt, u.CreatedAt, u.AvatarHex, User.CurrentUser?.Id == u.Id);

    public async Task<IReadOnlyList<UserRow>> GetUsersAsync(string? search, UserRole? role, UserStatus? status, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() => Data.Users.GetAll()
            .Where(u => role is null || u.Role == role)
            .Where(u => status is null || u.Status == status)
            .Where(u => TextSearch.Matches(search, u.FullName, u.Email, u.Phone, u.Title))
            .OrderBy(u => u.Status == UserStatus.Locked).ThenBy(u => u.Role).ThenBy(u => u.FullName)
            .Select(ToRow).ToList());
    }

    public async Task<UserCounts> GetCountsAsync(CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.3);
        return Data.Read(() =>
        {
            var users = Data.Users.GetAll();
            return new UserCounts(users.Count, users.Count(u => u.Status == UserStatus.Active), users.Count(u => u.Status == UserStatus.Locked),
                users.Count(u => u.Status == UserStatus.Invited));
        });
    }

    private ValidationBag Validate(UserInput input, int? existingId)
    {
        var errors = new ValidationBag();
        if (Validators.Text(input.FullName, "họ tên", 80) is { } n) errors.Add(nameof(input.FullName), n);
        if (string.IsNullOrWhiteSpace(input.Email) || !MailAddress.TryCreate(input.Email.Trim(), out _)) errors.Add(nameof(input.Email), "Email không hợp lệ.");
        else if (Data.Users.Find(u => u.Id != existingId && string.Equals(u.Email, input.Email.Trim(), StringComparison.OrdinalIgnoreCase)).Count > 0)
            errors.Add(nameof(input.Email), "Email đã được dùng cho nhân viên khác.");
        var digits = new string((input.Phone ?? "").Where(char.IsDigit).ToArray());
        if (digits.Length is < 9 or > 11) errors.Add(nameof(input.Phone), "Số điện thoại 9–11 chữ số.");
        if (Validators.Text(input.Title, "chức danh", 60) is { } t) errors.Add(nameof(input.Title), t);
        if (input.Role is UserRole.Manager or UserRole.Staff && input.AllowedPropertyIds.Count == 0)
            errors.Add(nameof(input.AllowedPropertyIds), "Quản lý cơ sở / nhân viên phải được gán ít nhất một cơ sở.");
        if (input.AllowedPropertyIds.Any(id => Data.Properties.GetById(id) is null)) errors.Add(nameof(input.AllowedPropertyIds), "Có cơ sở không tồn tại.");
        return errors;
    }

    private static List<int> ScopeFor(UserInput input) => input.Role is UserRole.Owner or UserRole.Admin ? [] : input.AllowedPropertyIds.Distinct().ToList();

    public async Task<OperationResult<int>> InviteAsync(UserInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageUsers) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct);
        if (input.Role == UserRole.Owner) return OperationResult<int>.Fail("Role", "Workspace chỉ có một Chủ sở hữu — không mời thêm.");
        if (input.Role == UserRole.Admin && User.Role != UserRole.Owner) return OperationResult<int>.Fail("Role", "Chỉ Chủ sở hữu mời được Quản trị viên.");
        var errors = Validate(input, null);
        if (errors.HasErrors) return OperationResult<int>.Fail(errors.Errors);
        string[] palette = ["#2563EB", "#7C3AED", "#0891B2", "#16A34A", "#F59E0B", "#DB2777"];
        var id = Data.Write(() =>
        {
            var user = Data.Users.Add(new AppUser
            {
                FullName = input.FullName.Trim(), Email = input.Email.Trim().ToLowerInvariant(), Phone = input.Phone.Trim(), Title = input.Title.Trim(), Role = input.Role,
                Status = UserStatus.Invited, AllowedPropertyIds = ScopeFor(input), CreatedAt = Now, AvatarHex = palette[Data.Users.GetAll().Count % palette.Length]
            });
            Audit("Mời nhân viên", EntityKind.User, user.Id, user.FullName, $"{StatusMapper.Map(user.Role).Label} · {ScopeText(user)}");
            return user.Id;
        }, EntityKind.User);
        return OperationResult<int>.Ok(id, "Đã tạo lời mời (mô phỏng — chưa gửi email thật). Kích hoạt tài khoản thủ công khi nhân viên sẵn sàng.");
    }

    public async Task<OperationResult> UpdateAsync(int id, UserInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageUsers) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var user = Data.Users.GetById(id);
        if (user is null) return OperationResult.Fail("Không tìm thấy nhân viên.");
        if (user.Role == UserRole.Owner && User.Role != UserRole.Owner) return OperationResult.Fail("Chỉ Chủ sở hữu sửa được hồ sơ Chủ sở hữu.");
        if (user.Role == UserRole.Owner && input.Role != UserRole.Owner) return OperationResult.Fail("Role", "Không đổi vai trò của Chủ sở hữu.");
        if (user.Role != UserRole.Owner && input.Role == UserRole.Owner) return OperationResult.Fail("Role", "Không nâng lên Chủ sở hữu.");
        if (User.CurrentUser?.Id == id && input.Role != user.Role) return OperationResult.Fail("Role", "Không tự đổi vai trò của chính mình.");
        if (input.Role == UserRole.Admin && user.Role != UserRole.Admin && User.Role != UserRole.Owner) return OperationResult.Fail("Role", "Chỉ Chủ sở hữu cấp vai trò Quản trị viên.");
        var errors = Validate(input, id);
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);
        var before = $"{StatusMapper.Map(user.Role).Label} · {ScopeText(user)}";
        Data.Write(() =>
        {
            user.FullName = input.FullName.Trim();
            user.Email = input.Email.Trim().ToLowerInvariant();
            user.Phone = input.Phone.Trim();
            user.Title = input.Title.Trim();
            user.Role = input.Role;
            user.AllowedPropertyIds = ScopeFor(input);
            var after = $"{StatusMapper.Map(user.Role).Label} · {ScopeText(user)}";
            Audit("Sửa nhân viên", EntityKind.User, id, user.FullName, before == after ? "Cập nhật hồ sơ" : $"{before} → {after}", null, null, before, after);
        }, EntityKind.User);
        if (User.CurrentUser?.Id == id) userContext.RaiseChanged();
        return OperationResult.Ok("Đã cập nhật nhân viên.");
    }

    public async Task<OperationResult> SetStatusAsync(int id, UserStatus status, string? reason, CancellationToken ct = default)
    {
        if (Require(Permission.ManageUsers) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.5);
        var user = Data.Users.GetById(id);
        if (user is null) return OperationResult.Fail("Không tìm thấy nhân viên.");
        if (user.Status == status) return OperationResult.Ok("Không có thay đổi.");
        if (status == UserStatus.Invited) return OperationResult.Fail("Không chuyển về trạng thái “Đã mời”.");
        if (status == UserStatus.Locked)
        {
            if (User.CurrentUser?.Id == id) return OperationResult.Fail("Không tự khóa tài khoản của chính mình.");
            if (user.Role == UserRole.Owner) return OperationResult.Fail("Không khóa Chủ sở hữu.");
            if (user.Role == UserRole.Admin && User.Role != UserRole.Owner) return OperationResult.Fail("Chỉ Chủ sở hữu khóa được Quản trị viên.");
            if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return OperationResult.Fail("Reason", "Ghi lý do khóa (ít nhất 5 ký tự).");
        }
        var before = StatusMapper.Map(user.Status).Label;
        Data.Write(() =>
        {
            user.Status = status;
            Audit(status == UserStatus.Locked ? "Khóa tài khoản" : before == StatusMapper.Map(UserStatus.Invited).Label ? "Kích hoạt tài khoản" : "Mở khóa tài khoản",
                EntityKind.User, id, user.FullName, $"{before} → {StatusMapper.Map(status).Label}", null, reason, before, StatusMapper.Map(status).Label);
        }, EntityKind.User);
        return OperationResult.Ok(status == UserStatus.Locked ? "Đã khóa tài khoản — nhân viên không đăng nhập được." : "Tài khoản đã hoạt động.");
    }

    public IReadOnlyList<PermissionRow> GetPermissionMatrix() => Data.Read(() =>
        Enum.GetValues<Permission>().Select(p => new PermissionRow(p, Labels.Of(p), Groups.GetValueOrDefault(p, "Khác"),
            Enum.GetValues<UserRole>().Select(r => new PermissionCell(r, Data.RolePermissions.TryGetValue(r, out var set) && set.Contains(p), r == UserRole.Owner)).ToList()))
        .ToList());

    public async Task<OperationResult> SetPermissionAsync(UserRole role, Permission permission, bool granted, CancellationToken ct = default)
    {
        if (Require(Permission.ManageUsers) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.3);
        if (role == UserRole.Owner) return OperationResult.Fail("Quyền của Chủ sở hữu cố định (toàn quyền).");
        if (role == UserRole.Admin && User.Role != UserRole.Owner) return OperationResult.Fail("Chỉ Chủ sở hữu chỉnh quyền của Quản trị viên.");
        if (!granted && role == User.Role && SelfLockout.Contains(permission))
            return OperationResult.Fail($"Không tự gỡ quyền “{Labels.Of(permission)}” khỏi vai trò đang đăng nhập.");
        if (!Data.RolePermissions.TryGetValue(role, out var set)) Data.RolePermissions[role] = set = [];
        if (set.Contains(permission) == granted) return OperationResult.Ok("Không có thay đổi.");
        Data.Write(() =>
        {
            if (granted) set.Add(permission); else set.Remove(permission);
            // Quyền “quản lý” cần quyền “xem” tương ứng để có màn hình thao tác.
            if (granted && ViewFor(permission) is { } view) set.Add(view);
            Audit(granted ? "Cấp quyền" : "Gỡ quyền", EntityKind.User, null, StatusMapper.Map(role).Label, Labels.Of(permission));
        }, EntityKind.User, EntityKind.Settings);
        userContext.RaiseChanged();
        return OperationResult.Ok(granted ? "Đã cấp quyền." : "Đã gỡ quyền.");
    }

    private static Permission? ViewFor(Permission p) => p switch
    {
        Permission.ManageProperties => Permission.ViewProperties,
        Permission.ManageRooms => Permission.ViewRooms,
        Permission.ManageTenants or Permission.ViewSensitiveTenantData => Permission.ViewTenants,
        Permission.ManageContracts => Permission.ViewContracts,
        Permission.ManageUtilities or Permission.LockBillingPeriod => Permission.ViewUtilities,
        Permission.AdjustInvoices or Permission.CancelInvoices or Permission.RecordPayments or Permission.VoidPayments => Permission.ViewInvoices,
        Permission.ManageFinance => Permission.ViewFinance,
        Permission.ExportData => Permission.ViewReports,
        Permission.ManageTickets => Permission.ViewTickets,
        Permission.ManageAssets => Permission.ViewAssets,
        _ => null
    };

    public async Task<OperationResult> ResetPermissionsAsync(CancellationToken ct = default)
    {
        if (Require(Permission.ManageUsers) is { } denied) return denied;
        if (User.Role != UserRole.Owner) return OperationResult.Fail("Chỉ Chủ sở hữu khôi phục ma trận quyền mặc định.");
        await SimulateLatencyAsync(ct, 0.5);
        Data.Write(() =>
        {
            var defaults = PermissionMatrix.CreateDefaults();
            Data.RolePermissions.Clear();
            foreach (var (role, set) in defaults) Data.RolePermissions[role] = set;
            Audit("Khôi phục phân quyền mặc định", EntityKind.User, null, "Ma trận quyền", "Đặt lại quyền của mọi vai trò về mặc định");
        }, EntityKind.User, EntityKind.Settings);
        userContext.RaiseChanged();
        return OperationResult.Ok("Đã khôi phục phân quyền mặc định.");
    }
}

/// <summary>
/// Cài đặt workspace demo (lưu trong bộ nhớ): sửa trên bản sao, lưu từng nhóm có kiểm tra hợp lệ và ghi nhật ký.
/// SMTP không lưu mật khẩu thật, “gửi thử” chỉ kiểm tra định dạng — không kết nối máy chủ.
/// </summary>
public sealed partial class DemoSettingsService(IDataContext data, IUserContext user, IClock clock) : DemoServiceBase(data, user, clock), ISettingsService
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

    private static bool IsEmail(string? s) => !string.IsNullOrWhiteSpace(s) && MailAddress.TryCreate(s.Trim(), out _);

    private static bool IsDayList(string? s, int max) =>
        !string.IsNullOrWhiteSpace(s) && s.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .All(p => int.TryParse(p, NumberStyles.None, CultureInfo.InvariantCulture, out var d) && d >= 0 && d <= max);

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
                if (string.IsNullOrWhiteSpace(b.InvoiceCodePrefix) || b.InvoiceCodePrefix.Length > 6 || !b.InvoiceCodePrefix.All(char.IsLetterOrDigit))
                    e.Add("InvoiceCodePrefix", "Tiền tố 1–6 ký tự chữ/số.");
                break;
            case SettingsSection.Smtp:
                var m = s.Smtp;
                if (m.Enabled)
                {
                    if (string.IsNullOrWhiteSpace(m.Host) || m.Host.Contains(' ')) e.Add("Host", "Nhập máy chủ SMTP hợp lệ.");
                    if (m.UseAuthentication && string.IsNullOrWhiteSpace(m.Username)) e.Add("Username", "Nhập tên đăng nhập SMTP.");
                }
                if (m.Port is < 1 or > 65535) e.Add("Port", "Cổng 1–65535.");
                if (m.Encryption is not ("STARTTLS" or "SSL" or "NONE")) e.Add("Encryption", "Mã hóa không hợp lệ.");
                if (!IsEmail(m.FromEmail)) e.Add("FromEmail", "Email gửi đi không hợp lệ.");
                break;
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

/// <summary>
/// Kết nối website — MÔ PHỎNG hoàn toàn: liệt kê endpoint dự kiến, dữ liệu sẽ đồng bộ khi có backend, nhật ký kiểm tra.
/// Không gọi mạng, không gọi API website.
/// </summary>
public sealed class DemoWebsiteIntegrationService(IDataContext data, IUserContext user, IClock clock) : DemoServiceBase(data, user, clock), IWebsiteIntegrationService
{
    private readonly List<IntegrationLogItem> _log = [];

    public async Task<WebsiteIntegrationStatus> GetStatusAsync(CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var w = Data.Settings.Website;
            var since = Today.AddDays(-30);
            var scope = ScopedPropertyIds();
            var endpoints = new List<IntegrationEndpoint>
            {
                new("Đăng nhập & phiên", "POST", "/api/auth/login", "Desktop → Server", "Chưa kết nối", "JWT/refresh token, lưu an toàn bằng DPAPI"),
                new("Hóa đơn", "GET/POST", "/api/invoices", "Hai chiều", w.SyncInvoices ? "Chờ backend" : "Tắt", "Phát hành, điều chỉnh, hủy có lý do"),
                new("Thanh toán", "POST", "/api/payments", "Hai chiều", w.SyncPayments ? "Chờ backend" : "Tắt", "Idempotency-Key chống ghi trùng"),
                new("Webhook thanh toán", "POST", Uri.TryCreate(w.WebhookUrl, UriKind.Absolute, out var hook) ? hook.AbsolutePath : w.WebhookUrl,
                    "Server → Desktop", "Chưa kết nối", "Cổng thanh toán báo kết quả — chưa tích hợp cổng thật"),
                new("Ticket từ cổng khách", "GET/POST", "/api/tickets", "Hai chiều", w.SyncTickets ? "Chờ backend" : "Tắt", "Khách gửi yêu cầu & nhận phản hồi"),
                new("Cổng khách thuê", "—", w.TenantPortalUrl, "Website", "Chưa kết nối", "Khách xem hóa đơn, thanh toán, gửi ticket")
            };
            var pending = new List<SyncPreviewItem>
            {
                new("Hóa đơn phát hành 30 ngày qua", Data.Invoices.Find(i => scope.Contains(i.PropertyId) && i.IssueDate >= since && i.Status == InvoiceStatus.Issued).Count, w.SyncInvoices ? "Sẽ đẩy lên cổng khách" : "Đồng bộ đang tắt"),
                new("Giao dịch thu 30 ngày qua", Data.Payments.Find(p => (p.PropertyId is null || scope.Contains(p.PropertyId.Value)) && DateOnly.FromDateTime(p.ReceivedAt) >= since).Count, w.SyncPayments ? "Sẽ đối soát với server" : "Đồng bộ đang tắt"),
                new("Ticket đang mở", Data.Tickets.Find(t => t.PropertyId is { } pid && scope.Contains(pid) && SlaRules.IsOpen(t.Status)).Count, w.SyncTickets ? "Sẽ đồng bộ hội thoại" : "Đồng bộ đang tắt")
            };
            return new WebsiteIntegrationStatus(false, "Demo Mode — dữ liệu chỉ nằm trong bộ nhớ máy này", w.ExpectedBackendUrl, w.TenantPortalUrl, w.WebhookUrl,
                endpoints, pending, _log.OrderByDescending(l => l.At).ToList());
        });
    }

    public async Task<OperationResult> TestConnectionAsync(CancellationToken ct = default)
    {
        if (Require(Permission.ManageWebsiteIntegration) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 2);
        var url = Data.Settings.Website.ExpectedBackendUrl;
        _log.Add(new IntegrationLogItem(Now, "Thông tin", $"Kiểm tra kết nối tới {url} — bỏ qua: Demo Mode không gọi mạng."));
        Audit("Kiểm tra kết nối website", EntityKind.Settings, null, "Kết nối website", "Mô phỏng — không gọi mạng");
        return OperationResult.Fail($"Chưa có backend để kết nối. Demo Mode không gọi {url} — khi có backend, thay service mô phỏng bằng service HTTP (xem FUTURE_BACKEND_INTEGRATION.md).");
    }
}
