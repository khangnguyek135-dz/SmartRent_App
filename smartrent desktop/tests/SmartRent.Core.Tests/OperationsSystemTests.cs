using Microsoft.Extensions.DependencyInjection;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Tests;

/// <summary>Ticket, tài sản, nhân viên & phân quyền, cài đặt, kết nối website (Phase 5).</summary>
public class OperationsSystemTests
{
    private static readonly DateTime Now = new(2026, 10, 15, 10, 30, 0);
    private static DateOnly Today => DateOnly.FromDateTime(Now);

    private static async Task<ServiceProvider> LoginAsync(string email = "owner@smartrent.test")
    {
        var sp = DemoDataConsistencyTests.Build(Now);
        Assert.True((await sp.GetRequiredService<IAuthService>().LoginAsync(email, DemoSeeder.DemoPassword)).Success);
        return sp;
    }

    private static IDataContext Data(ServiceProvider sp) => sp.GetRequiredService<IDataContext>();

    private static TicketInput NewTicket(IDataContext data, string title = "Máy lạnh không hoạt động", int? assignee = null)
    {
        var room = data.Rooms.GetAll().First(r => r.Status == RoomStatus.Occupied);
        return new TicketInput(title, "Khách báo máy lạnh chạy nhưng không mát, có tiếng kêu lạ.", TicketCategory.Appliance, TicketPriority.High, room.PropertyId, room.Id, null, assignee, 300_000);
    }

    [Fact]
    public async Task Ticket_counts_match_filters()
    {
        using var sp = await LoginAsync();
        var tickets = sp.GetRequiredService<ITicketService>();
        var counts = await tickets.GetCountsAsync(null);
        foreach (var (filter, expected) in new[] { ("open", counts.Open), ("New", counts.New), ("InProgress", counts.InProgress), ("breached", counts.Breached),
                     ("unassigned", counts.Unassigned), ("Closed", counts.Closed), ("all", counts.All) })
            Assert.Equal(expected, (await tickets.GetListAsync(new TicketQuery(Filter: filter, PageSize: 200))).TotalCount);
    }

    [Fact]
    public async Task Ticket_workflow_requires_assignee_note_and_follows_matrix()
    {
        using var sp = await LoginAsync();
        var tickets = sp.GetRequiredService<ITicketService>();
        var created = await tickets.CreateAsync(NewTicket(Data(sp)));
        Assert.True(created.Success, created.Message);
        var id = created.Value;

        Assert.False((await tickets.ChangeStatusAsync(id, TicketStatus.InProgress, null)).Success); // chưa phân công
        Assert.False((await tickets.ChangeStatusAsync(id, TicketStatus.Closed, null)).Success);     // không có trong ma trận
        var staff = tickets.GetAssignees(Data(sp).Tickets.GetById(id)!.PropertyId).First();
        Assert.True((await tickets.AssignAsync(id, staff.Id)).Success);
        Assert.Equal(TicketStatus.Acknowledged, Data(sp).Tickets.GetById(id)!.Status);
        Assert.True((await tickets.ChangeStatusAsync(id, TicketStatus.InProgress, null)).Success);
        Assert.False((await tickets.ChangeStatusAsync(id, TicketStatus.Resolved, " ")).Success); // thiếu ghi chú xử lý
        Assert.True((await tickets.ChangeStatusAsync(id, TicketStatus.Resolved, "Vệ sinh dàn lạnh, nạp gas")).Success);
        Assert.True((await tickets.ChangeStatusAsync(id, TicketStatus.Closed, null)).Success);

        Assert.False((await tickets.ReopenAsync(id, "x")).Success);
        Assert.True((await tickets.ReopenAsync(id, "Khách báo lỗi tái diễn")).Success);
        var ticket = Data(sp).Tickets.GetById(id)!;
        Assert.Equal(TicketStatus.InProgress, ticket.Status);
        Assert.Equal(1, ticket.ReopenCount);
        Assert.True(ticket.SlaDueAt > Now);
    }

    [Fact]
    public async Task Priority_change_recomputes_sla_from_report_time()
    {
        using var sp = await LoginAsync();
        var tickets = sp.GetRequiredService<ITicketService>();
        var input = NewTicket(Data(sp));
        var id = (await tickets.CreateAsync(input)).Value;
        var reported = Data(sp).Tickets.GetById(id)!.ReportedAt;
        Assert.True((await tickets.UpdateAsync(id, input with { Priority = TicketPriority.Urgent })).Success);
        Assert.Equal(reported + SlaRules.For(TicketPriority.Urgent), Data(sp).Tickets.GetById(id)!.SlaDueAt);
    }

    [Fact]
    public async Task Ticket_cost_creates_exactly_one_linked_expense_and_void_unlinks()
    {
        using var sp = await LoginAsync();
        var tickets = sp.GetRequiredService<ITicketService>();
        var id = (await tickets.CreateAsync(NewTicket(Data(sp)))).Value;
        var first = await tickets.RecordCostAsync(id, new TicketCostInput(450_000, Today, PaymentMethod.Cash, "Thợ điện lạnh", null));
        Assert.True(first.Success, first.Message);
        Assert.False((await tickets.RecordCostAsync(id, new TicketCostInput(450_000, Today, PaymentMethod.Cash, null, null))).Success);

        var entry = Data(sp).CashEntries.GetById(first.Value)!;
        Assert.Equal(id, entry.TicketId);
        Assert.Equal(CashDirection.Expense, entry.Direction);
        Assert.Equal(450_000, Data(sp).Tickets.GetById(id)!.ActualCost);

        Assert.True((await sp.GetRequiredService<IFinanceService>().VoidEntryAsync(entry.Id, "Ghi nhầm số tiền")).Success);
        Assert.Null(Data(sp).Tickets.GetById(id)!.CashEntryId);
        Assert.True((await tickets.RecordCostAsync(id, new TicketCostInput(400_000, Today, PaymentMethod.Cash, null, null))).Success);
    }

    [Fact]
    public async Task Staff_cannot_record_ticket_cost_or_see_other_properties()
    {
        using var sp = await LoginAsync("staff@smartrent.test");
        var tickets = sp.GetRequiredService<ITicketService>();
        var all = await tickets.GetListAsync(new TicketQuery(Filter: "all", PageSize: 200));
        var scope = sp.GetRequiredService<IUserContext>().ScopedPropertyIds!;
        Assert.All(all.Items, t => Assert.Contains(t.PropertyId!.Value, scope));
        var any = all.Items.First();
        Assert.False((await tickets.RecordCostAsync(any.Id, new TicketCostInput(100_000, Today, PaymentMethod.Cash, null, null))).Success);
    }

    [Fact]
    public async Task Asset_maintenance_moves_next_date_and_dispose_keeps_history()
    {
        using var sp = await LoginAsync();
        var assets = sp.GetRequiredService<IAssetService>();
        var asset = Data(sp).Assets.GetAll().First(a => a.MaintenanceIntervalMonths > 0 && a.Condition != AssetCondition.Disposed);
        var historyBefore = asset.History.Count;
        var entriesBefore = Data(sp).CashEntries.GetAll().Count;
        var result = await assets.RecordMaintenanceAsync(asset.Id, new AssetMaintenanceInput(Today, "Vệ sinh định kỳ", AssetCondition.Good, 200_000, RecordExpense: true));
        Assert.True(result.Success, result.Message);
        Assert.Equal(Today.AddMonths(asset.MaintenanceIntervalMonths), asset.NextMaintenanceDate);
        Assert.Equal(entriesBefore + 1, Data(sp).CashEntries.GetAll().Count);

        Assert.False((await assets.DisposeAsync(asset.Id, "hỏng")).Success);
        Assert.True((await assets.DisposeAsync(asset.Id, "Hỏng không sửa được")).Success);
        Assert.Equal(AssetCondition.Disposed, asset.Condition);
        Assert.Equal(historyBefore + 2, asset.History.Count);
        Assert.NotNull(Data(sp).Assets.GetById(asset.Id));
        Assert.False((await assets.RecordMaintenanceAsync(asset.Id, new AssetMaintenanceInput(Today, "x", AssetCondition.Good, null, false))).Success);
    }

    [Fact]
    public async Task Asset_counts_match_filters_and_move_requires_new_location()
    {
        using var sp = await LoginAsync();
        var assets = sp.GetRequiredService<IAssetService>();
        var counts = await assets.GetCountsAsync(null);
        foreach (var (filter, expected) in new[] { ("all", counts.All), ("in-room", counts.InRooms), ("common", counts.Common), ("attention", counts.Attention),
                     ("maintenance-due", counts.MaintenanceDue), ("disposed", counts.Disposed) })
            Assert.Equal(expected, (await assets.GetListAsync(new AssetQuery(Filter: filter, PageSize: 200))).TotalCount);

        var a = Data(sp).Assets.GetAll().First(x => x.RoomId is not null);
        Assert.False((await assets.MoveAsync(a.Id, a.PropertyId, a.RoomId, "Chuyển")).Success);
        Assert.True((await assets.MoveAsync(a.Id, a.PropertyId, null, "Đưa về kho chung")).Success);
        Assert.Null(a.RoomId);
        Assert.Equal(AssetEventType.Moved, a.History[^1].Type);
    }

    [Fact]
    public async Task Users_cannot_lock_self_or_owner_and_invite_is_mock()
    {
        using var sp = await LoginAsync("admin@smartrent.test");
        var users = sp.GetRequiredService<IUserAdminService>();
        var data = Data(sp);
        var me = sp.GetRequiredService<IUserContext>().CurrentUser!;
        var owner = data.Users.GetAll().First(u => u.Role == UserRole.Owner);
        Assert.False((await users.SetStatusAsync(me.Id, UserStatus.Locked, "Thử khóa chính mình")).Success);
        Assert.False((await users.SetStatusAsync(owner.Id, UserStatus.Locked, "Thử khóa chủ sở hữu")).Success);

        var property = data.Properties.GetAll().First();
        var missingScope = await users.InviteAsync(new UserInput("Ngô Văn Tư", "tu.ngo@smartrent.test", "0900 000 777", "Nhân viên kỹ thuật", UserRole.Staff, []));
        Assert.False(missingScope.Success);
        var duplicate = await users.InviteAsync(new UserInput("Ngô Văn Tư", owner.Email, "0900 000 777", "Nhân viên kỹ thuật", UserRole.Staff, [property.Id]));
        Assert.False(duplicate.Success);
        var invited = await users.InviteAsync(new UserInput("Ngô Văn Tư", "tu.ngo@smartrent.test", "0900 000 777", "Nhân viên kỹ thuật", UserRole.Staff, [property.Id]));
        Assert.True(invited.Success, invited.Message);
        Assert.Equal(UserStatus.Invited, data.Users.GetById(invited.Value)!.Status);
        Assert.Contains("mô phỏng", invited.Message);
        Assert.True((await users.SetStatusAsync(invited.Value, UserStatus.Locked, "Nghỉ việc trước khi bắt đầu")).Success);
    }

    [Fact]
    public async Task Permission_matrix_changes_apply_immediately_and_owner_is_locked()
    {
        using var sp = await LoginAsync();
        var users = sp.GetRequiredService<IUserAdminService>();
        var data = Data(sp);
        Assert.False((await users.SetPermissionAsync(UserRole.Owner, Permission.ViewReports, false)).Success);
        Assert.False((await users.SetPermissionAsync(UserRole.Owner, Permission.ManageUsers, false)).Success);

        Assert.DoesNotContain(Permission.ManageFinance, data.RolePermissions[UserRole.Staff]);
        Assert.True((await users.SetPermissionAsync(UserRole.Staff, Permission.ManageFinance, true)).Success);
        Assert.Contains(Permission.ViewFinance, data.RolePermissions[UserRole.Staff]); // quyền xem đi kèm
        var row = users.GetPermissionMatrix().First(r => r.Permission == Permission.ManageFinance);
        Assert.True(row.Cells.First(c => c.Role == UserRole.Staff).Granted);
        Assert.True(row.Cells.First(c => c.Role == UserRole.Owner).Locked);

        Assert.True((await users.ResetPermissionsAsync()).Success);
        Assert.DoesNotContain(Permission.ManageFinance, data.RolePermissions[UserRole.Staff]);
    }

    [Fact]
    public async Task Toggling_overdue_notifications_restores_active_alerts_without_duplicates()
    {
        using var sp = await LoginAsync();
        var settings = sp.GetRequiredService<ISettingsService>();
        var service = sp.GetRequiredService<INotificationService>();
        var copy = settings.GetCopy();
        var query = new NotificationQuery(Type: NotificationType.InvoiceOverdue, IncludeHandled: false);
        var before = await service.GetAsync(query);
        Assert.NotEmpty(before);
        copy.Notifications.InvoiceOverdue = false;
        Assert.True((await settings.SaveSectionAsync(SettingsSection.Notifications, copy)).Success);
        await service.RefreshAsync();
        Assert.Empty(await service.GetAsync(query));
        copy.Notifications.InvoiceOverdue = true;
        Assert.True((await settings.SaveSectionAsync(SettingsSection.Notifications, copy)).Success);
        await service.RefreshAsync();
        Assert.Equal(before.Select(n => n.Id).Order(), (await service.GetAsync(query)).Select(n => n.Id).Order());
    }

    [Fact]
    public async Task Appearance_is_validated_and_isolated_by_account()
    {
        using var sp = await LoginAsync("staff@smartrent.test");
        var settings = sp.GetRequiredService<ISettingsService>();
        var auth = sp.GetRequiredService<IAuthService>();
        var copy = settings.GetCopy();
        var initial = copy.Appearance.Language;
        copy.Appearance.Theme = "Dark";
        copy.Appearance.Language = "invalid";
        Assert.False((await settings.SaveSectionAsync(SettingsSection.Appearance, copy)).Success);
        copy.Appearance.Language = "en-US";
        Assert.True((await settings.SaveSectionAsync(SettingsSection.Appearance, copy)).Success);
        Assert.False((await settings.SaveSectionAsync(SettingsSection.Billing, copy)).Success);
        await auth.LogoutAsync();
        Assert.False((await settings.SaveSectionAsync(SettingsSection.Appearance, copy)).Success);
        Assert.True((await auth.LoginAsync("owner@smartrent.test", DemoSeeder.DemoPassword)).Success);
        Assert.Equal(initial, settings.GetCopy().Appearance.Language);
        Assert.Empty(settings.GetCopy().AppearanceByUser);
        await auth.LogoutAsync();
        Assert.True((await auth.LoginAsync("staff@smartrent.test", DemoSeeder.DemoPassword)).Success);
        Assert.Equal("en-US", settings.GetCopy().Appearance.Language);
        Assert.Equal("Dark", settings.GetCopy().Appearance.Theme);
    }

    [Fact]
    public async Task Settings_save_only_target_section_and_validate()
    {
        using var sp = await LoginAsync();
        var settings = sp.GetRequiredService<ISettingsService>();
        var copy = settings.GetCopy();
        copy.Billing.DefaultInvoiceDay = 31;
        copy.Organization.LegalName = "Đơn vị sửa nhưng chưa lưu";
        Assert.False((await settings.SaveSectionAsync(SettingsSection.Billing, copy)).Success);

        copy.Billing.DefaultInvoiceDay = 3;
        Assert.True((await settings.SaveSectionAsync(SettingsSection.Billing, copy)).Success);
        Assert.Equal(3, Data(sp).Settings.Billing.DefaultInvoiceDay);
        Assert.NotEqual("Đơn vị sửa nhưng chưa lưu", Data(sp).Settings.Organization.LegalName);

        copy.EmailTemplates[0].Body += " {BienLa}";
        Assert.False((await settings.SaveSectionAsync(SettingsSection.EmailTemplates, copy)).Success);
        Assert.Contains("Nguyễn Văn An", settings.RenderTemplatePreview("Chào {TenKhach}"));
    }

    [Fact]
    public async Task Smtp_test_and_website_connection_are_honest_simulations()
    {
        using var sp = await LoginAsync();
        var settings = sp.GetRequiredService<ISettingsService>();
        var smtp = settings.GetCopy().Smtp;
        smtp.Host = "smtp.example.test";
        smtp.Username = "demo";
        var test = await settings.TestSmtpAsync(smtp, "nhan@example.test");
        Assert.True(test.Success);
        Assert.Contains("KHÔNG gửi email", test.Message);

        var website = sp.GetRequiredService<IWebsiteIntegrationService>();
        var connect = await website.TestConnectionAsync();
        Assert.False(connect.Success);
        var status = await website.GetStatusAsync();
        Assert.False(status.Connected);
        Assert.NotEmpty(status.Log);
    }
}
