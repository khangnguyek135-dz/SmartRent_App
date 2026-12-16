using Microsoft.Extensions.DependencyInjection;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;

namespace SmartRent.Core.Tests;

/// <summary>Kiểm tra bộ dữ liệu demo nhất quán ở nhiều “ngày hôm nay” khác nhau.</summary>
public class DemoDataConsistencyTests
{
    internal static ServiceProvider Build(DateTime now)
    {
        var services = new ServiceCollection();
        services.AddSmartRentDemo();
        services.AddSingleton<IClock>(new FixedClock(now));
        var sp = services.BuildServiceProvider();
        sp.GetRequiredService<IDataContext>().Settings.General.SimulatedLatencyMs = 0;
        sp.GetRequiredService<DemoSeeder>().Seed();
        sp.GetRequiredService<IDataContext>().Settings.General.SimulatedLatencyMs = 0;
        return sp;
    }

    public static TheoryData<string> Days => new() { "2026-10-15T10:30:00", "2027-01-03T07:00:00", "2026-03-31T22:00:00", "2028-02-29T12:00:00" };

    [Theory]
    [MemberData(nameof(Days))]
    public void Seed_produces_expected_volume(string now)
    {
        using var sp = Build(DateTime.Parse(now));
        var store = sp.GetRequiredService<DemoDataStore>();
        Assert.Equal(4, store.Properties.Count);
        Assert.Equal(32, store.Rooms.Count);
        Assert.Equal(24, store.Tenants.Count);
        Assert.InRange(store.Invoices.Count, 150, 400);
        Assert.InRange(store.Tickets.Count, 10, 20);
    }

    [Theory]
    [MemberData(nameof(Days))]
    public void Room_status_matches_active_occupancies(string now)
    {
        using var sp = Build(DateTime.Parse(now));
        var store = sp.GetRequiredService<DemoDataStore>();
        foreach (var room in store.Rooms)
        {
            var active = store.Occupancies.Count(o => o.RoomId == room.Id && o.IsActive);
            Assert.True(active <= 1, $"Phòng {room.Code} có {active} đợt thuê đang hiệu lực");
            Assert.Equal(room.Status == RoomStatus.Occupied, active == 1);
        }
        // Một khách không ở hai phòng cùng lúc
        Assert.All(store.Occupancies.Where(o => o.IsActive).GroupBy(o => o.TenantId), g => Assert.Single(g));
    }

    [Theory]
    [MemberData(nameof(Days))]
    public void Invoices_are_unique_per_occupancy_and_period_and_never_overpaid(string now)
    {
        using var sp = Build(DateTime.Parse(now));
        var store = sp.GetRequiredService<DemoDataStore>();
        var ledger = new LedgerIndex(store.Payments);

        Assert.All(store.Invoices.Where(i => i.Status != InvoiceStatus.Cancelled).GroupBy(i => (i.OccupancyId, i.Period)), g => Assert.Single(g));
        Assert.All(store.Invoices, i => Assert.True(ledger.PaidFor(i.Id) <= i.Total, $"{i.Code} bị thu vượt"));
        Assert.All(store.Invoices.Where(i => i.Status == InvoiceStatus.Cancelled), i => Assert.Equal(0m, ledger.PaidFor(i.Id)));
        Assert.All(store.Invoices, i => Assert.True(i.IssueDate <= DateOnly.FromDateTime(DateTime.Parse(now))));
        Assert.All(store.Payments, p => Assert.Equal(p.Amount, p.Allocations.Sum(a => a.Amount)));
        Assert.All(store.Payments, p => Assert.True(p.ReceivedAt <= DateTime.Parse(now)));
    }

    [Theory]
    [MemberData(nameof(Days))]
    public void Deposit_balances_are_never_negative_and_closed_occupancies_are_settled(string now)
    {
        using var sp = Build(DateTime.Parse(now));
        var store = sp.GetRequiredService<DemoDataStore>();
        foreach (var occ in store.Occupancies)
        {
            var balance = store.Deposits.Where(d => d.OccupancyId == occ.Id).Sum(d => d.SignedAmount);
            Assert.True(balance >= 0);
            if (!occ.IsActive) Assert.Equal(0m, balance);
        }
    }

    [Theory]
    [MemberData(nameof(Days))]
    public void Readings_are_monotonic_per_meter(string now)
    {
        using var sp = Build(DateTime.Parse(now));
        var store = sp.GetRequiredService<DemoDataStore>();
        Assert.All(store.Readings, r => Assert.True(r.CurrentValue >= r.PreviousValue));
        Assert.All(store.Readings.GroupBy(r => (r.MeterId, r.Period)), g => Assert.Single(g));
        foreach (var meter in store.Readings.GroupBy(r => r.MeterId))
        {
            var ordered = meter.OrderBy(r => r.Period).ToList();
            for (var i = 1; i < ordered.Count; i++) Assert.Equal(ordered[i - 1].CurrentValue, ordered[i].PreviousValue);
        }
    }

    [Fact]
    public async Task Dashboard_kpis_match_ledger_definitions_and_role_scope()
    {
        var now = new DateTime(2026, 10, 15, 10, 30, 0);
        using var sp = Build(now);
        var auth = sp.GetRequiredService<IAuthService>();
        var dashboard = sp.GetRequiredService<IDashboardService>();
        var store = sp.GetRequiredService<DemoDataStore>();
        var period = new BillingMonth(2026, 10);
        var filter = new DashboardFilter(null, PeriodMode.Month, period, 2026, period.FirstDay, period.LastDay);

        Assert.True((await auth.LoginAsync("owner@smartrent.test", DemoSeeder.DemoPassword)).Success);
        var owner = await dashboard.GetAsync(filter);
        var ledger = new LedgerIndex(store.Payments);
        Assert.Equal(store.Invoices.Sum(ledger.Outstanding), owner.Outstanding);
        Assert.Equal(32, owner.RoomCount);
        Assert.Equal(20, owner.OccupiedRooms);
        Assert.True(owner.OverdueCount > 0);
        Assert.True(owner.ExpiringContracts > 0);
        Assert.Equal(1, owner.OccupanciesWithoutContract);

        await auth.LogoutAsync();
        Assert.True((await auth.LoginAsync("manager@smartrent.test", DemoSeeder.DemoPassword)).Success);
        var manager = await dashboard.GetAsync(filter);
        Assert.Equal(2, manager.PropertyCount);
        Assert.Equal(21, manager.RoomCount);
    }

    [Fact]
    public async Task Login_rejects_wrong_password_with_website_message()
    {
        using var sp = Build(new DateTime(2026, 10, 15, 9, 0, 0));
        var result = await sp.GetRequiredService<IAuthService>().LoginAsync("owner@smartrent.test", "sai-mat-khau");
        Assert.False(result.Success);
        Assert.Equal("Email hoặc mật khẩu không đúng.", result.ErrorSummary);
    }

    [Fact]
    public void Notifications_are_generated_without_duplicates()
    {
        using var sp = Build(new DateTime(2026, 10, 15, 10, 30, 0));
        var store = sp.GetRequiredService<DemoDataStore>();
        var first = store.Notifications.Count;
        Assert.True(first > 5);
        Services.NotificationGenerator.Refresh(sp.GetRequiredService<IDataContext>(), sp.GetRequiredService<IClock>());
        Assert.Equal(first, store.Notifications.Count);
        Assert.All(store.Notifications.GroupBy(n => n.DedupKey), g => Assert.Single(g));
    }
}
