using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

public sealed class AuthService(IDataContext data, UserSession userContext, IClock clock) : IAuthService
{
    public IReadOnlyList<DemoAccount> GetDemoAccounts() =>
        (data is IPageRepository sql ? sql.LoginChoices() : data.Users.Find(u => u.Status == UserStatus.Active))
            .GroupBy(u => u.Role).Select(g => g.First())
            .OrderBy(u => u.Role)
            .Select(u => new DemoAccount(u.Email, u.FullName, u.Role, u.Title,
                u.HasFullScope ? "Toàn bộ cơ sở" : string.Join(", ", u.AllowedPropertyIds.Select(id => data.Properties.GetById(id)?.Name.Replace("SmartRent ", "") ?? "?")),
                u.AvatarHex))
            .ToList();

    public async Task<OperationResult<AppUser>> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        if (data is not IPageRepository) await Task.Delay(650, ct);
        var errors = new ValidationBag()
            .Require(!string.IsNullOrWhiteSpace(email), "Email", "Vui lòng nhập email.")
            .Require(!string.IsNullOrWhiteSpace(password), "Password", "Vui lòng nhập mật khẩu.");
        if (errors.HasErrors) return OperationResult<AppUser>.Fail(errors.Errors);

        var user = (await data.Users.FindAsync(u => (u.Email ?? "").ToUpper() == email.Trim().ToUpper(), ct)).FirstOrDefault();
        if (user is null || password != DemoSeeder.DemoPassword)
            return OperationResult<AppUser>.Fail("Email hoặc mật khẩu không đúng.");
        if (user.Status == UserStatus.Locked)
            return OperationResult<AppUser>.Fail("Tài khoản đã bị khóa trong workspace demo.");

        data.Write(() =>
        {
            user.LastLoginAt = clock.Now;
            data.Audit.Add(new AuditEntry
            {
                At = clock.Now, Actor = user.FullName, ActorRole = user.Role, Action = "Đăng nhập (demo)", EntityKind = EntityKind.User,
                EntityId = user.Id, EntityLabel = user.Email, Description = "Phiên đăng nhập mô phỏng trên SmartRent Desktop"
            });
        }, EntityKind.User);
        userContext.SetUser(user);
        return OperationResult<AppUser>.Ok(user);
    }

    public Task LogoutAsync()
    {
        userContext.SetUser(null);
        return Task.CompletedTask;
    }
}
