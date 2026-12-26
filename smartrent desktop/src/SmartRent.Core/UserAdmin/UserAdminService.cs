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
public sealed class UserAdminService(IDataContext data, UserSession userContext, IClock clock) : RentalServiceBase(data, userContext, clock), IUserAdminService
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

    private static readonly string[] Palette = ["#2563EB", "#7C3AED", "#0891B2", "#16A34A", "#F59E0B", "#DB2777"];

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
        if (Data is ISelectionQueries sql)
        {
            if (!User.Can(Permission.ManageUsers)) return [];
            var matches = await sql.StaffAsync(search, role, status, ct);
            return matches.Select(ToRow).ToList();
        }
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
            return new UserCounts(Data.Users.Count, Data.Users.CountWhere(u => u.Status == UserStatus.Active),
                Data.Users.CountWhere(u => u.Status == UserStatus.Locked), Data.Users.CountWhere(u => u.Status == UserStatus.Invited));
        });
    }

    private ValidationBag Validate(UserInput input, int? existingId)
    {
        var errors = new ValidationBag();
        if (Validators.Text(input.FullName, "họ tên", 80) is { } n) errors.Add(nameof(input.FullName), n);
        if (string.IsNullOrWhiteSpace(input.Email) || !MailAddress.TryCreate(input.Email.Trim(), out _)) errors.Add(nameof(input.Email), "Email không hợp lệ.");
        else if (Data.Users.Exists(u => u.Id != existingId && (u.Email ?? "").ToUpper() == input.Email.Trim().ToUpper()))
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
        var id = Data.Write(() =>
        {
            var user = Data.Users.Add(new AppUser
            {
                FullName = input.FullName.Trim(), Email = input.Email.Trim().ToLowerInvariant(), Phone = input.Phone.Trim(), Title = input.Title.Trim(), Role = input.Role,
                Status = UserStatus.Invited, AllowedPropertyIds = ScopeFor(input), CreatedAt = Now, AvatarHex = Palette[Data.Users.Count % Palette.Length]
            });
            Audit("Mời nhân viên", EntityKind.User, user.Id, user.FullName, $"{StatusMapper.Map(user.Role).Label} · {ScopeText(user)}");
            return user.Id;
        }, EntityKind.User);
        return OperationResult<int>.Ok(id, "Đã tạo lời mời (mô phỏng — chưa gửi email thật). Kích hoạt tài khoản thủ công khi nhân viên sẵn sàng.");
    }

    public async Task<OperationResult<int>> CreateAsync(UserInput input, string password, string confirmPassword, CancellationToken ct = default)
    {
        if (Require(Permission.ManageUsers) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct);
        if (GrantBlock(input.Role) is { } block) return OperationResult<int>.Fail("Role", block);
        var errors = Validate(input, null);
        foreach (var error in new ValidationBag().NewPassword(password, confirmPassword).Errors) errors.Add(error.Field, error.Message);
        if (errors.HasErrors) return OperationResult<int>.Fail(errors.Errors);
        var id = Data.Write(() =>
        {
            var user = new AppUser
            {
                FullName = input.FullName.Trim(), Email = input.Email.Trim().ToLowerInvariant(), Phone = input.Phone.Trim(), Title = input.Title.Trim(), Role = input.Role,
                Status = UserStatus.Active, AllowedPropertyIds = ScopeFor(input), CreatedAt = Now, AvatarHex = Palette[Data.Users.Count % Palette.Length]
            };
            Passwords.Set(user, password, Now);
            Data.Users.Add(user);
            Audit("Tạo tài khoản", EntityKind.User, user.Id, user.FullName, $"{StatusMapper.Map(user.Role).Label} · {ScopeText(user)}");
            return user.Id;
        }, EntityKind.User);
        return OperationResult<int>.Ok(id, $"Đã tạo tài khoản {input.Email.Trim().ToLowerInvariant()}, đăng nhập được ngay.");
    }

    /// <summary>Lý do người đang đăng nhập không cấp được một vai trò (null = được).</summary>
    private string? GrantBlock(UserRole role) => role switch
    {
        UserRole.Owner => "Chỉ có một Chủ sở hữu, không gán thêm.",
        UserRole.Admin when User.Role != UserRole.Owner => "Chỉ Chủ sở hữu gán được chức vụ Quản trị viên.",
        _ when User.Role is not (UserRole.Owner or UserRole.Admin) => "Chỉ Chủ sở hữu hoặc Quản trị viên gán được chức vụ.",
        _ => null
    };

    public async Task<OperationResult> AssignRoleAsync(int id, UserRole role, IReadOnlyList<int> propertyIds, CancellationToken ct = default)
    {
        if (Require(Permission.ManageUsers) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var user = Data.Users.GetById(id);
        if (user is null) return OperationResult.Fail("Không tìm thấy nhân viên.");
        if (user.Role == UserRole.Owner) return OperationResult.Fail("Role", "Không đổi chức vụ của Chủ sở hữu.");
        if (User.CurrentUser?.Id == id) return OperationResult.Fail("Role", "Không tự đổi chức vụ của chính mình.");
        if (user.Role == UserRole.Admin && User.Role != UserRole.Owner) return OperationResult.Fail("Role", "Chỉ Chủ sở hữu đổi được chức vụ của Quản trị viên.");
        if (GrantBlock(role) is { } block) return OperationResult.Fail("Role", block);
        var scope = role == UserRole.Admin ? [] : propertyIds.Distinct().ToList();
        if (role is UserRole.Manager or UserRole.Staff && scope.Count == 0) return OperationResult.Fail("AllowedPropertyIds", "Chọn ít nhất một cơ sở phụ trách.");
        if (scope.Any(p => Data.Properties.GetById(p) is null)) return OperationResult.Fail("AllowedPropertyIds", "Có cơ sở không tồn tại.");
        var label = StatusMapper.Map(role).Label;
        var before = $"{StatusMapper.Map(user.Role).Label} · {ScopeText(user)}";
        var approved = user.Status == UserStatus.Invited && !string.IsNullOrEmpty(user.PasswordHash);
        Data.Write(() =>
        {
            // Chức danh đang trùng tên chức vụ cũ thì đổi theo, chức danh tự đặt thì giữ.
            if (string.IsNullOrWhiteSpace(user.Title) || user.Title == StatusMapper.Map(user.Role).Label) user.Title = label;
            user.Role = role;
            user.AllowedPropertyIds = scope;
            if (approved) user.Status = UserStatus.Active;
            var after = $"{label} · {ScopeText(user)}";
            Audit("Gán chức vụ", EntityKind.User, id, user.FullName, $"{before} → {after}", null, null, before, after);
        }, EntityKind.User);
        return OperationResult.Ok($"{user.FullName}: {label}." + (approved ? " Tài khoản đã được kích hoạt." : ""));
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
        if (status == UserStatus.Active && user.Status == UserStatus.Invited && User.Role is not (UserRole.Owner or UserRole.Admin))
            return OperationResult.Fail("Chỉ Admin hoặc Chủ sở hữu mới được duyệt tài khoản.");
        if (status == UserStatus.Active && user.Role == UserRole.Admin && User.Role != UserRole.Owner)
            return OperationResult.Fail("Chỉ Chủ sở hữu duyệt hoặc mở khóa được Quản trị viên.");
        // Danh sách cơ sở trống nghĩa là xem được mọi cơ sở, nên phải gán trước khi cho đăng nhập.
        if (status == UserStatus.Active && user.Role is UserRole.Manager or UserRole.Staff && user.AllowedPropertyIds.Count == 0)
            return OperationResult.Fail("AllowedPropertyIds", "Gán ít nhất một cơ sở trước khi duyệt tài khoản này.");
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

    public async Task<OperationResult> ResetPasswordAsync(int id, string password, string confirmPassword, CancellationToken ct = default)
    {
        if (Require(Permission.ManageUsers) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.5);
        var user = Data.Users.GetById(id);
        if (user is null) return OperationResult.Fail("Không tìm thấy nhân viên.");
        if (User.CurrentUser?.Id == id) return OperationResult.Fail("Vào Cài đặt, mục Đổi mật khẩu để đổi mật khẩu của chính mình.");
        if (user.Role is UserRole.Owner or UserRole.Admin && User.Role != UserRole.Owner)
            return OperationResult.Fail("Chỉ Chủ sở hữu đặt lại được mật khẩu của Quản trị viên.");
        var errors = new ValidationBag().NewPassword(password, confirmPassword);
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);
        Data.Write(() =>
        {
            Passwords.Set(user, password, Now);
            Audit("Đặt lại mật khẩu", EntityKind.User, id, user.FullName, "Đặt mật khẩu mới cho nhân viên");
        }, EntityKind.User);
        return OperationResult.Ok($"Đã đặt mật khẩu mới cho {user.FullName}. Hãy báo mật khẩu này cho nhân viên.");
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
