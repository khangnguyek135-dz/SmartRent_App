using Microsoft.Extensions.DependencyInjection;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Tests;

/// <summary>Đăng ký, duyệt tài khoản, khóa tạm và đặt lại mật khẩu.</summary>
public class AccountTests
{
    private static readonly DateTime Now = new(2026, 10, 15, 10, 30, 0);
    private const string Password = "MatKhau2026";
    private const string Email = "moi@smartrent.test";

    private static Task<OperationResult<AppUser>> RegisterAsync(IServiceProvider sp, UserRole role, string email = Email) =>
        sp.GetRequiredService<IAuthService>().RegisterAsync("Nguyễn Văn Mới", email, "0901234567", role, "", Password, Password);

    private static async Task SignInAsync(IServiceProvider sp, UserRole role)
    {
        var auth = sp.GetRequiredService<IAuthService>();
        Assert.True((await auth.LoginAsync(auth.GetDemoAccounts().First(a => a.Role == role).Email, DemoSeeder.DemoPassword)).Success);
    }

    [Theory]
    [InlineData(UserRole.Admin)]
    [InlineData(UserRole.Manager)]
    [InlineData(UserRole.Accountant)]
    [InlineData(UserRole.Staff)]
    public async Task Every_registered_role_waits_for_approval(UserRole role)
    {
        using var sp = DemoDataConsistencyTests.Build(Now);
        var created = await RegisterAsync(sp, role);
        Assert.True(created.Success, created.ErrorSummary);
        Assert.Equal(UserStatus.Invited, created.Value!.Status);
        Assert.DoesNotContain(Password, created.Value.PasswordHash);

        var login = await sp.GetRequiredService<IAuthService>().LoginAsync(Email, Password);
        Assert.False(login.Success);
        Assert.Null(sp.GetRequiredService<IUserContext>().CurrentUser);
    }

    [Fact]
    public async Task Registration_rejects_owner_role_duplicate_and_missing_email()
    {
        using var sp = DemoDataConsistencyTests.Build(Now);
        Assert.False((await RegisterAsync(sp, UserRole.Owner)).Success);
        Assert.False((await RegisterAsync(sp, UserRole.Staff, "")).Success);
        Assert.False((await RegisterAsync(sp, UserRole.Staff, "OWNER@smartrent.test")).Success);
    }

    [Fact]
    public async Task Staff_cannot_be_activated_before_a_property_is_assigned()
    {
        using var sp = DemoDataConsistencyTests.Build(Now);
        var data = sp.GetRequiredService<IDataContext>();
        var id = (await RegisterAsync(sp, UserRole.Staff)).Value!.Id;
        await SignInAsync(sp, UserRole.Admin);
        var users = sp.GetRequiredService<IUserAdminService>();
        Assert.False((await users.SetStatusAsync(id, UserStatus.Active, null)).Success);
        // Khóa rồi mở khóa cũng không được bỏ qua bước gán cơ sở.
        Assert.True((await users.SetStatusAsync(id, UserStatus.Locked, "Kiểm tra")).Success);
        Assert.False((await users.SetStatusAsync(id, UserStatus.Active, null)).Success);

        var property = data.Properties.GetAll().First().Id;
        Assert.True((await users.UpdateAsync(id, new("Nguyễn Văn Mới", Email, "0901234567", "Nhân viên", UserRole.Staff, [property]))).Success);
        Assert.True((await users.SetStatusAsync(id, UserStatus.Active, null)).Success);

        Assert.True((await sp.GetRequiredService<IAuthService>().LoginAsync(Email, Password)).Success);
        var rooms = (await sp.GetRequiredService<IRoomService>().GetListAsync(new(PageSize: 200))).Items;
        Assert.NotEmpty(rooms);
        Assert.All(rooms, r => Assert.Equal(property, r.PropertyId));
    }

    [Fact]
    public async Task Only_the_owner_approves_an_administrator()
    {
        using var sp = DemoDataConsistencyTests.Build(Now);
        var id = (await RegisterAsync(sp, UserRole.Admin)).Value!.Id;
        var users = sp.GetRequiredService<IUserAdminService>();
        await SignInAsync(sp, UserRole.Admin);
        Assert.False((await users.SetStatusAsync(id, UserStatus.Active, null)).Success);
        await SignInAsync(sp, UserRole.Owner);
        Assert.True((await users.SetStatusAsync(id, UserStatus.Active, null)).Success);
        Assert.True((await sp.GetRequiredService<IAuthService>().LoginAsync(Email, Password)).Success);
    }

    [Fact]
    public async Task Five_wrong_passwords_lock_the_account_and_counting_restarts_afterwards()
    {
        using var sp = DemoDataConsistencyTests.Build(Now);
        var auth = sp.GetRequiredService<IAuthService>();
        var user = sp.GetRequiredService<IDataContext>().Users.GetAll().First(u => u.Role == UserRole.Manager);
        for (int i = 0; i < 5; i++) Assert.False((await auth.LoginAsync(user.Email, "sai")).Success);
        Assert.False((await auth.LoginAsync(user.Email, DemoSeeder.DemoPassword)).Success);

        user.LockedUntil = Now.AddMinutes(-1);
        await auth.LoginAsync(user.Email, "sai");
        Assert.Equal(1, user.FailedLoginAttempts);
        Assert.True((await auth.LoginAsync(user.Email, DemoSeeder.DemoPassword)).Success);
        Assert.Equal(0, user.FailedLoginAttempts);
    }

    [Fact]
    public async Task Reset_code_works_once_and_expires()
    {
        using var sp = DemoDataConsistencyTests.Build(Now);
        var auth = sp.GetRequiredService<IAuthService>();
        var user = sp.GetRequiredService<IDataContext>().Users.GetAll().First(u => u.Role == UserRole.Accountant);
        var code = (await auth.RequestPasswordResetAsync(user.Email)).Value!;
        Assert.False((await auth.ResetPasswordAsync(user.Email, code == "111111" ? "222222" : "111111", Password, Password)).Success);
        Assert.False((await auth.ResetPasswordAsync(user.Email, code, "yeu", "yeu")).Success);
        Assert.True((await auth.ResetPasswordAsync(user.Email, code, Password, Password)).Success);
        Assert.False((await auth.ResetPasswordAsync(user.Email, code, Password, Password)).Success);
        Assert.False((await auth.LoginAsync(user.Email, DemoSeeder.DemoPassword)).Success);
        Assert.True((await auth.LoginAsync(user.Email, Password)).Success);

        code = (await auth.RequestPasswordResetAsync(user.Email)).Value!;
        user.PasswordResetExpiresAt = Now.AddMinutes(-1);
        Assert.False((await auth.ResetPasswordAsync(user.Email, code, Password, Password)).Success);
    }

    [Fact]
    public async Task Signed_in_user_changes_own_password()
    {
        using var sp = DemoDataConsistencyTests.Build(Now);
        var auth = sp.GetRequiredService<IAuthService>();
        Assert.False((await auth.ChangePasswordAsync(DemoSeeder.DemoPassword, Password, Password)).Success);
        await SignInAsync(sp, UserRole.Admin);
        var email = sp.GetRequiredService<IUserContext>().CurrentUser!.Email;
        Assert.True(auth.GetDemoAccounts().First(a => a.Email == email).UsesDefaultPassword);

        Assert.False((await auth.ChangePasswordAsync("sai", Password, Password)).Success);
        Assert.False((await auth.ChangePasswordAsync(DemoSeeder.DemoPassword, "yeu", "yeu")).Success);
        Assert.False((await auth.ChangePasswordAsync(DemoSeeder.DemoPassword, Password, Password + "1")).Success);
        Assert.True((await auth.ChangePasswordAsync(DemoSeeder.DemoPassword, Password, Password)).Success);
        Assert.False((await auth.ChangePasswordAsync(Password, Password, Password)).Success);

        Assert.False(auth.GetDemoAccounts().First(a => a.Email == email).UsesDefaultPassword);
        Assert.Contains(sp.GetRequiredService<IDataContext>().Audit.GetAll(), a => a.Action == "Đổi mật khẩu" && a.EntityLabel == email);
        await auth.LogoutAsync();
        Assert.False((await auth.LoginAsync(email, DemoSeeder.DemoPassword)).Success);
        Assert.True((await auth.LoginAsync(email, Password)).Success);
    }

    [Fact]
    public async Task Administrator_resets_staff_but_only_the_owner_resets_an_administrator()
    {
        using var sp = DemoDataConsistencyTests.Build(Now);
        var auth = sp.GetRequiredService<IAuthService>();
        var users = sp.GetRequiredService<IUserAdminService>();
        AppUser Account(UserRole role) => sp.GetRequiredService<IDataContext>().Users.GetAll().First(u => u.Role == role);
        var other = (await RegisterAsync(sp, UserRole.Admin)).Value!.Id;
        var staff = Account(UserRole.Staff);
        for (int i = 0; i < 5; i++) await auth.LoginAsync(staff.Email, "sai");

        await SignInAsync(sp, UserRole.Manager);
        Assert.False((await users.ResetPasswordAsync(staff.Id, Password, Password)).Success);
        await SignInAsync(sp, UserRole.Admin);
        Assert.False((await users.ResetPasswordAsync(Account(UserRole.Owner).Id, Password, Password)).Success);
        Assert.False((await users.ResetPasswordAsync(other, Password, Password)).Success);
        Assert.False((await users.ResetPasswordAsync(Account(UserRole.Admin).Id, Password, Password)).Success);
        Assert.False((await users.ResetPasswordAsync(staff.Id, "yeu", "yeu")).Success);
        Assert.True((await users.ResetPasswordAsync(staff.Id, Password, Password)).Success);
        await SignInAsync(sp, UserRole.Owner);
        Assert.True((await users.ResetPasswordAsync(other, "MatKhauKhac1", "MatKhauKhac1")).Success);
        Assert.True((await auth.LoginAsync(staff.Email, Password)).Success); // Đặt lại cũng mở khóa do nhập sai.
    }
}
