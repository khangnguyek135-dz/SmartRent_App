using Microsoft.Extensions.DependencyInjection;
using SmartRent.Core.Enums;
using SmartRent.Core.MockData;
using Xunit.Abstractions;

namespace SmartRent.Core.Tests;

/// <summary>In thống kê bộ seed (phục vụ tài liệu MOCK_DATA_SPEC.md).</summary>
public class SeedStatisticsTests(ITestOutputHelper output)
{
    [Fact]
    public void Print_seed_statistics()
    {
        using var sp = DemoDataConsistencyTests.Build(new DateTime(2026, 10, 15, 10, 30, 0));
        var s = sp.GetRequiredService<DemoDataStore>();
        output.WriteLine($"users={s.Users.Count} properties={s.Properties.Count} tariffs={s.Tariffs.Count} rooms={s.Rooms.Count} reservations={s.Reservations.Count}");
        output.WriteLine($"tenants={s.Tenants.Count} occupancies={s.Occupancies.Count} contracts={s.Contracts.Count} meters={s.Meters.Count} readings={s.Readings.Count}");
        output.WriteLine($"periods={s.BillingPeriods.Count} invoices={s.Invoices.Count} cancelled={s.Invoices.Count(i => i.Status == InvoiceStatus.Cancelled)} payments={s.Payments.Count} deposits={s.Deposits.Count}");
        output.WriteLine($"cash={s.CashEntries.Count} tickets={s.Tickets.Count} assets={s.Assets.Count} notifications={s.Notifications.Count} audit={s.AuditEntries.Count}");
        Assert.True(s.IsSeeded);
    }
}
