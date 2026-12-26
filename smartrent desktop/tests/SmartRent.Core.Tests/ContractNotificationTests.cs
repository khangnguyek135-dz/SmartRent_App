using Microsoft.Extensions.DependencyInjection;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Tests;

/// <summary>Chặn gia hạn/ký sai và vòng đời của thông báo nhắc việc.</summary>
public class ContractNotificationTests
{
    private static readonly DateTime Now = new(2026, 10, 15, 10, 30, 0);
    private static DateOnly Today => DateOnly.FromDateTime(Now);

    private static async Task<ServiceProvider> LoginAsync(UserRole role = UserRole.Owner)
    {
        var sp = DemoDataConsistencyTests.Build(Now);
        var auth = sp.GetRequiredService<IAuthService>();
        Assert.True((await auth.LoginAsync(auth.GetDemoAccounts().First(a => a.Role == role).Email, DemoSeeder.DemoPassword)).Success);
        return sp;
    }

    private static Contract StayingContract(IDataContext data) => data.Contracts.GetById(
        data.Occupancies.Find(o => o.IsActive && o.ContractId != null).Select(o => o.ContractId!.Value)
            .First(id => data.Contracts.GetById(id)!.Status == ContractStatus.Active))!;

    private static Contract Copy(Contract c, DateOnly start, ContractStatus status, int? tenantId = null) => new()
    {
        Code = "HDT-TEST", TenantId = tenantId ?? c.TenantId, RoomId = c.RoomId, PropertyId = c.PropertyId, Status = status, CreatedAt = Now,
        Versions = [new() { VersionNo = 1, EffectiveFrom = start, StartDate = start, EndDate = ContractRules.EndDate(start, 12), DurationMonths = 12, MonthlyRent = 4_000_000 }]
    };

    [Fact]
    public async Task Renewal_is_blocked_when_the_room_is_already_promised_to_someone_else()
    {
        using var sp = await LoginAsync();
        var data = sp.GetRequiredService<IDataContext>();
        var contracts = sp.GetRequiredService<IContractService>();
        var current = StayingContract(data);
        Assert.True((await contracts.GetDetailAsync(current.Id))!.CanRenew);
        var other = data.Tenants.Find(t => t.Id != current.TenantId).First();
        data.Contracts.Add(Copy(current, current.EndDate.AddDays(1), ContractStatus.Active, other.Id));

        var result = await contracts.RenewAsync(current.Id, new RenewalInput(6, 4_000_000, null));
        Assert.False(result.Success);
        Assert.Contains("HDT-TEST", result.ErrorSummary);
        var detail = (await contracts.GetDetailAsync(current.Id))!;
        Assert.False(detail.CanRenew);
        Assert.NotNull(detail.RenewBlockReason);
    }

    [Fact]
    public async Task Renewal_is_blocked_after_the_tenant_moved_out()
    {
        using var sp = await LoginAsync();
        var data = sp.GetRequiredService<IDataContext>();
        var current = StayingContract(data);
        var stay = data.Occupancies.Find(o => o.ContractId == current.Id && o.IsActive).Single();
        current.OccupancyId = stay.Id;
        stay.Status = OccupancyStatus.Ended;
        stay.CheckOutDate = Today;
        Assert.False((await sp.GetRequiredService<IContractService>().RenewAsync(current.Id, new RenewalInput(6, 4_000_000, null))).Success);
    }

    [Fact]
    public async Task Draft_whose_term_has_passed_cannot_be_signed()
    {
        using var sp = await LoginAsync();
        var data = sp.GetRequiredService<IDataContext>();
        var draft = data.Contracts.Add(Copy(StayingContract(data), Today.AddYears(-2), ContractStatus.Draft));
        var contracts = sp.GetRequiredService<IContractService>();
        Assert.False((await contracts.ActivateAsync(draft.Id, Today)).Success);
        Assert.NotNull((await contracts.GetDetailAsync(draft.Id))!.ActivateBlockReason);
    }

    [Fact]
    public async Task Only_roles_with_permission_can_change_contracts()
    {
        using var sp = await LoginAsync(UserRole.Accountant);
        var data = sp.GetRequiredService<IDataContext>();
        var current = StayingContract(data);
        Assert.False(sp.GetRequiredService<IUserContext>().Can(Permission.ManageContracts));
        var detail = (await sp.GetRequiredService<IContractService>().GetDetailAsync(current.Id))!;
        Assert.False(detail.CanRenew || detail.CanAmend || detail.CanTerminate || detail.CanEditDraft);
        Assert.False((await sp.GetRequiredService<IContractService>().TerminateAsync(current.Id, Today, "Không có quyền")).Success);
    }

    [Fact]
    public async Task Notification_outside_the_managers_properties_is_untouched()
    {
        using var sp = await LoginAsync(UserRole.Manager);
        var data = sp.GetRequiredService<IDataContext>();
        var user = sp.GetRequiredService<IUserContext>();
        var foreign = data.Properties.Find(p => !user.CanAccessProperty(p.Id)).First();
        var n = data.Notifications.Add(new Notification { Title = "Cơ sở khác", CreatedAt = Now, PropertyId = foreign.Id });
        var service = sp.GetRequiredService<INotificationService>();
        await service.MarkReadAsync(n.Id);
        await service.MarkHandledAsync(n.Id);
        await service.MarkAllReadAsync();
        Assert.False(n.IsRead || n.IsHandled);
        Assert.Equal(0, service.GetUnreadCount());
    }

    [Fact]
    public async Task Alert_closes_when_solved_and_reopens_only_if_the_system_closed_it()
    {
        using var sp = await LoginAsync();
        var data = sp.GetRequiredService<IDataContext>();
        var service = sp.GetRequiredService<INotificationService>();
        await service.RefreshAsync();
        var alert = data.Notifications.Find(n => n.Type == NotificationType.ContractExpiring && !n.IsHandled).First();
        var version = data.Contracts.GetById(alert.TargetId!.Value)!.Current;
        var end = version.EndDate;

        version.EndDate = Today.AddYears(1);
        await service.RefreshAsync();
        Assert.True(alert.IsHandled);

        version.EndDate = end;
        await service.RefreshAsync();
        Assert.False(alert.IsHandled || alert.IsRead);

        await service.MarkHandledAsync(alert.Id);
        await service.RefreshAsync();
        Assert.True(alert.IsHandled);
        Assert.Equal(sp.GetRequiredService<IUserContext>().ActorName, alert.HandledBy);
    }
}
