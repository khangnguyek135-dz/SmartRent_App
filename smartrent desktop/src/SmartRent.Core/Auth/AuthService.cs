using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace SmartRent.Core.Services;

public sealed class AuthService(IDataContext data, UserSession userContext, IClock clock, IMailService mail) : IAuthService
{
    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    private static bool ValidFullName(string value) =>
        value.Trim().Length is >= 2 and <= 100 && value.Trim().All(c => char.IsLetter(c) || char.IsWhiteSpace(c));

    private static bool ValidPhone(string value)
    {
        var digits = new string(value.Where(char.IsDigit).ToArray());
        return digits.Length == 10 && digits[0] == '0';
    }

    public IReadOnlyList<DemoAccount> GetDemoAccounts() =>
        (data is IPageRepository sql ? sql.LoginChoices() : data.Users.Find(u => u.Status == UserStatus.Active))
            .GroupBy(u => u.Role).Select(g => g.First())
            .OrderBy(u => u.Role)
            .Select(u => new DemoAccount(u.Email, u.FullName, u.Role, u.Title,
                u.HasFullScope ? "Toàn bộ cơ sở" : string.Join(", ", u.AllowedPropertyIds.Select(id => data.Properties.GetById(id)?.Name.Replace("SmartRent ", "") ?? "?")),
                u.AvatarHex, Passwords.IsDefault(u)))
            .ToList();

    public async Task<OperationResult<AppUser>> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        if (data is not IPageRepository) await Task.Delay(650, ct);
        var errors = new ValidationBag()
            .Require(!string.IsNullOrWhiteSpace(email), "Email", "Vui lòng nhập email.")
            .Require(!string.IsNullOrWhiteSpace(password), "Password", "Vui lòng nhập mật khẩu.");
        if (!string.IsNullOrWhiteSpace(email) && Validators.Email(email) is { } emailError) errors.Add("Email", emailError);
        if (errors.HasErrors) return OperationResult<AppUser>.Fail(errors.Errors);

        var user = (await data.Users.FindAsync(u => (u.Email ?? "").ToUpper() == email.Trim().ToUpper(), ct)).FirstOrDefault();
        if (user is null)
            return OperationResult<AppUser>.Fail("Email hoặc mật khẩu không đúng.");
        if (user.LockedUntil > clock.Now)
            return OperationResult<AppUser>.Fail($"Tài khoản đang bị khóa đến {user.LockedUntil:HH:mm dd/MM/yyyy}.");
        if (!Passwords.Matches(user, password))
        {
            data.Write(() =>
            {
                // Hết hạn khóa thì đếm lại từ đầu.
                user.FailedLoginAttempts = user.LockedUntil is null ? user.FailedLoginAttempts + 1 : 1;
                user.LockedUntil = null;
                if (user.FailedLoginAttempts >= 5) user.LockedUntil = clock.Now.AddMinutes(15);
            }, EntityKind.User);
            return OperationResult<AppUser>.Fail(user.LockedUntil > clock.Now ? "Tài khoản bị khóa 15 phút do nhập sai quá nhiều lần." : "Email hoặc mật khẩu không đúng.");
        }
        if (user.Status == UserStatus.Locked)
            return OperationResult<AppUser>.Fail("Tài khoản đã bị khóa. Liên hệ Chủ sở hữu hoặc Quản trị viên.");
        if (user.Status == UserStatus.Invited)
            return OperationResult<AppUser>.Fail("Tài khoản đang chờ Chủ sở hữu hoặc Quản trị viên duyệt.");

        data.Write(() =>
        {
            user.LastLoginAt = clock.Now;
            user.FailedLoginAttempts = 0;
            user.LockedUntil = null;
            data.Audit.Add(new AuditEntry
            {
                At = clock.Now, Actor = user.FullName, ActorRole = user.Role, Action = "Đăng nhập", EntityKind = EntityKind.User,
                EntityId = user.Id, EntityLabel = user.Email, Description = "Đăng nhập SmartRent Desktop"
            });
        }, EntityKind.User);
        userContext.SetUser(user);
        return OperationResult<AppUser>.Ok(user);
    }

    public async Task<OperationResult<AppUser>> RegisterAsync(string fullName, string email, string phone, UserRole role, string title, string password, string confirmPassword, CancellationToken ct = default)
    {
        var errors = new ValidationBag()
            .Require(ValidFullName(fullName), "FullName", "Họ tên chỉ gồm chữ cái và khoảng trắng, dài 2–100 ký tự.")
            .Require(Validators.Email(email, true) is null, "Email", "Email phải có dạng ten@mien.com.")
            .Require(ValidPhone(phone), "Phone", "Số điện thoại phải gồm đúng 10 chữ số và bắt đầu bằng 0.")
            .Require(role is UserRole.Admin or UserRole.Manager or UserRole.Accountant or UserRole.Staff, "Role", "Không tự đăng ký vai trò này.")
            .NewPassword(password, confirmPassword);
        if (errors.HasErrors) return OperationResult<AppUser>.Fail(errors.Errors);
        var normalized = NormalizeEmail(email);
        if (data.Users.Exists(u => u.Email.ToLower() == normalized)) return OperationResult<AppUser>.Fail("Email đã được đăng ký.");
        var defaultTitle = role == UserRole.Admin ? "Quản trị hệ thống" : role == UserRole.Manager ? "Quản lý cơ sở" : role == UserRole.Accountant ? "Kế toán" : "Nhân viên";
        var user = new AppUser { Id = 0, FullName = fullName.Trim(), Email = normalized, Phone = phone.Trim(), Title = string.IsNullOrWhiteSpace(title) ? defaultTitle : title.Trim(), Role = role, Status = UserStatus.Invited, PasswordHash = Passwords.Hash(password), PasswordChangedAt = clock.Now, AvatarHex = "#2563EB", CreatedAt = clock.Now };
        data.Write(() => { data.Users.Add(user); data.Audit.Add(new AuditEntry { At = clock.Now, Actor = user.FullName, ActorRole = user.Role, Action = "Đăng ký tài khoản", EntityKind = EntityKind.User, EntityId = user.Id, EntityLabel = user.Email, Description = "Tạo tài khoản mới, chờ duyệt" }); }, EntityKind.User);
        return OperationResult<AppUser>.Ok(user, "Đăng ký thành công. Tài khoản đang chờ Chủ sở hữu hoặc Quản trị viên duyệt.");
    }

    public async Task<OperationResult<string>> RequestPasswordResetAsync(string email, CancellationToken ct = default)
    {
        if (Validators.Email(email) is { } emailError) return OperationResult<string>.Fail("Email", emailError);
        var normalized = NormalizeEmail(email);
        var user = (await data.Users.FindAsync(u => u.Email.ToLower() == normalized, ct)).FirstOrDefault();
        if (user is null) return OperationResult<string>.Fail("Không tìm thấy email này.");
        var code = RandomNumberGenerator.GetInt32(100000, 999999).ToString();
        data.Write(() => { user.PasswordResetCode = code; user.PasswordResetExpiresAt = clock.Now.AddMinutes(10); }, EntityKind.User);
        if (!data.Settings.Smtp.Enabled) return OperationResult<string>.Ok(code, "Đã tạo mã đặt lại mật khẩu.");
        // Đã bật email thì mã chỉ đi qua hộp thư, người ngồi trước máy không đọc được trên màn hình.
        var sent = await mail.SendAsync(user.Email, "SmartRent: mã đặt lại mật khẩu",
            $"Chào {user.FullName},\n\nMã xác nhận của bạn là {code}. Mã có hiệu lực trong 10 phút.\n\nNếu bạn không yêu cầu đặt lại mật khẩu, hãy bỏ qua thư này.", ct);
        return sent.Success ? OperationResult<string>.Ok("", $"Đã gửi mã xác nhận tới {user.Email}.") : OperationResult<string>.Fail(sent.ErrorSummary);
    }

    public async Task<OperationResult> ResetPasswordAsync(string email, string code, string password, string confirmPassword, CancellationToken ct = default)
    {
        if (Validators.Email(email) is { } emailError) return OperationResult.Fail("Email", emailError);
        if (!Regex.IsMatch(code ?? string.Empty, "^\\d{6}$")) return OperationResult.Fail("Code", "Mã xác nhận phải gồm đúng 6 chữ số.");
        var errors = new ValidationBag().NewPassword(password, confirmPassword);
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);
        var normalized = NormalizeEmail(email);
        var user = (await data.Users.FindAsync(u => u.Email.ToLower() == normalized, ct)).FirstOrDefault();
        if (user is null || user.PasswordResetCode != code || user.PasswordResetExpiresAt < clock.Now) return OperationResult.Fail("Mã xác nhận không đúng hoặc đã hết hạn.");
        data.Write(() => Passwords.Set(user, password, clock.Now), EntityKind.User);
        return OperationResult.Ok("Đặt lại mật khẩu thành công.");
    }

    public async Task<OperationResult> ChangePasswordAsync(string current, string password, string confirmPassword, CancellationToken ct = default)
    {
        if (userContext.CurrentUser is not { } signedIn) return OperationResult.Fail("Bạn cần đăng nhập để đổi mật khẩu.");
        var user = (await data.Users.FindAsync(u => u.Id == signedIn.Id, ct)).FirstOrDefault();
        if (user is null) return OperationResult.Fail("Không tìm thấy tài khoản.");
        if (!Passwords.Matches(user, current)) return OperationResult.Fail("Current", "Mật khẩu hiện tại không đúng.");
        var errors = new ValidationBag().NewPassword(password, confirmPassword)
            .Require(password != current, "Password", "Mật khẩu mới phải khác mật khẩu hiện tại.");
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);
        data.Write(() =>
        {
            Passwords.Set(user, password, clock.Now);
            data.Audit.Add(new AuditEntry
            {
                At = clock.Now, Actor = user.FullName, ActorRole = user.Role, Action = "Đổi mật khẩu", EntityKind = EntityKind.User,
                EntityId = user.Id, EntityLabel = user.Email, Description = "Tự đổi mật khẩu đăng nhập"
            });
        }, EntityKind.User);
        // Phiên đang mở giữ bản sao riêng của tài khoản khi chạy với SQL Server.
        signedIn.PasswordHash = user.PasswordHash;
        signedIn.PasswordChangedAt = user.PasswordChangedAt;
        return OperationResult.Ok("Đã đổi mật khẩu. Lần đăng nhập sau dùng mật khẩu mới.");
    }

    public Task LogoutAsync()
    {
        userContext.SetUser(null);
        return Task.CompletedTask;
    }
}
