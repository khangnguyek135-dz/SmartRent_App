using Microsoft.Extensions.DependencyInjection;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Tests;

public class PropertyManagementTests
{
    private static readonly DateTime Now = new(2026, 10, 15, 10, 30, 0);
    private static DateOnly Today => DateOnly.FromDateTime(Now);

    private static async Task<ServiceProvider> OwnerAsync(string email = "owner@smartrent.test")
    {
        var sp = DemoDataConsistencyTests.Build(Now);
        Assert.True((await sp.GetRequiredService<IAuthService>().LoginAsync(email, DemoSeeder.DemoPassword)).Success);
        return sp;
    }

    private static TariffInput Tariff(DateOnly from, decimal electricity = 4_200) =>
        new(from, electricity, 26_000, 150_000, 100_000, 30_000, 0, 5, [], "Test");

    private static RoomInput NewRoom(int propertyId, string? code, RoomStatus status = RoomStatus.Available, decimal rent = 3_500_000) =>
        new(propertyId, null, code, null, RoomType.Studio, 25, 2, null, rent, rent, true, null, [], [], [], null, null, [], status,
            status == RoomStatus.Available ? null : "Lý do", 0, 0, null);

    [Fact]
    public async Task Create_property_creates_floors_and_initial_tariff_and_appears_in_dashboard_scope()
    {
        using var sp = await OwnerAsync();
        var properties = sp.GetRequiredService<IPropertyService>();
        var result = await properties.CreateAsync(new PropertyInput("MOON", "SmartRent Moon", "1 Đường A", "Phường B", "TP. Hồ Chí Minh", null, null, null, Today, "#2563EB"),
            Tariff(Today), 3);
        Assert.True(result.Success, result.ErrorSummary);
        var detail = await properties.GetDetailAsync(result.Value);
        Assert.NotNull(detail);
        Assert.Equal(3, detail.Floors.Count);
        Assert.Equal(TariffState.Active, detail.CurrentTariff!.State);

        var dashboard = await sp.GetRequiredService<IDashboardService>().GetAsync(new DashboardFilter(null, PeriodMode.Month, new BillingMonth(2026, 10), 2026, Today, Today));
        Assert.Equal(5, dashboard.PropertyCount);
    }

    [Fact]
    public async Task Duplicate_property_code_and_missing_fields_are_reported_per_field()
    {
        using var sp = await OwnerAsync();
        var result = await sp.GetRequiredService<IPropertyService>().CreateAsync(new PropertyInput("LOTUS", "", "", "", "", null, null, null, null, ""), Tariff(Today), 2);
        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Field == nameof(PropertyInput.Code));
        Assert.Contains(result.Errors, e => e.Field == nameof(PropertyInput.Name));
        Assert.Contains(result.Errors, e => e.Field == nameof(PropertyInput.Province));
    }

    [Fact]
    public async Task New_tariff_cannot_be_backdated_and_only_scheduled_tariff_can_be_cancelled()
    {
        using var sp = await OwnerAsync();
        var properties = sp.GetRequiredService<IPropertyService>();
        var lotus = (await properties.GetListAsync(new PropertyQuery("Lotus"))).Single();

        var backdated = await properties.AddTariffAsync(lotus.Id, Tariff(Today.AddDays(-1)));
        Assert.False(backdated.Success);
        Assert.Contains(backdated.Errors, e => e.Field == "EffectiveFrom");

        var scheduled = await properties.AddTariffAsync(lotus.Id, Tariff(new BillingMonth(2026, 11).FirstDay, 4_500));
        Assert.True(scheduled.Success);
        var detail = await properties.GetDetailAsync(lotus.Id);
        Assert.Equal(4_000m, detail!.CurrentTariff!.Prices.ElectricityPrice);
        Assert.Contains(detail.Tariffs, t => t.State == TariffState.Scheduled && t.Prices.ElectricityPrice == 4_500);

        var activeId = detail.CurrentTariff.Id;
        Assert.False((await properties.CancelTariffAsync(activeId, "Thử hủy bảng giá đang dùng")).Success);
        Assert.True((await properties.CancelTariffAsync(scheduled.Value, "Đổi kế hoạch")).Success);
    }

    [Fact]
    public async Task Issued_invoices_keep_their_amounts_when_tariff_changes()
    {
        using var sp = await OwnerAsync();
        var store = sp.GetRequiredService<DemoDataStore>();
        var before = store.Invoices.ToDictionary(i => i.Id, i => i.Total);
        var properties = sp.GetRequiredService<IPropertyService>();
        var lotus = (await properties.GetListAsync(new PropertyQuery("Lotus"))).Single();
        Assert.True((await properties.AddTariffAsync(lotus.Id, Tariff(Today, 9_999))).Success);
        Assert.All(store.Invoices, i => Assert.Equal(before[i.Id], i.Total));
    }

    [Fact]
    public async Task Property_with_rooms_cannot_be_deleted_and_with_tenants_cannot_be_archived()
    {
        using var sp = await OwnerAsync();
        var properties = sp.GetRequiredService<IPropertyService>();
        var lotus = (await properties.GetListAsync(new PropertyQuery("Lotus"))).Single();
        Assert.False((await properties.DeleteAsync(lotus.Id)).Success);
        Assert.False((await properties.ChangeStatusAsync(lotus.Id, PropertyStatus.Archived, "Ngừng kinh doanh")).Success);
        Assert.True((await properties.ChangeStatusAsync(lotus.Id, PropertyStatus.Inactive, "Tạm ngừng nhận khách mới")).Success);
    }

    [Fact]
    public async Task Room_code_is_unique_per_property_and_occupied_status_cannot_be_set_by_form()
    {
        using var sp = await OwnerAsync();
        var rooms = sp.GetRequiredService<IRoomService>();
        var lotusId = sp.GetRequiredService<DemoDataStore>().Properties.First(p => p.Code == "LOTUS").Id;

        var duplicate = await rooms.CreateAsync(NewRoom(lotusId, "L101"));
        Assert.Contains(duplicate.Errors, e => e.Field == nameof(RoomInput.Code));

        var occupied = await rooms.CreateAsync(NewRoom(lotusId, "L999", RoomStatus.Occupied));
        Assert.Contains(occupied.Errors, e => e.Field == nameof(RoomInput.Status));

        var created = await rooms.CreateAsync(NewRoom(lotusId, null));
        Assert.True(created.Success, created.ErrorSummary);
        var counts = await rooms.GetStatusCountsAsync(lotusId);
        Assert.Equal(13, counts.All);
    }

    [Fact]
    public async Task Room_property_cannot_change_and_price_change_requires_reason_and_keeps_history()
    {
        using var sp = await OwnerAsync();
        var rooms = sp.GetRequiredService<IRoomService>();
        var store = sp.GetRequiredService<DemoDataStore>();
        var room = store.Rooms.First(r => r.Code == "L402");
        var other = store.Properties.First(p => p.Code == "RIVER").Id;

        var moved = await rooms.UpdateAsync(room.Id, NewRoom(other, room.Code) with { FloorId = room.FloorId });
        Assert.Contains(moved.Errors, e => e.Field == nameof(RoomInput.PropertyId));

        var noReason = await rooms.UpdateAsync(room.Id, NewRoom(room.PropertyId, room.Code, rent: 5_000_000) with { FloorId = room.FloorId });
        Assert.Contains(noReason.Errors, e => e.Field == nameof(RoomInput.PriceChangeReason));

        var ok = await rooms.UpdateAsync(room.Id, NewRoom(room.PropertyId, room.Code, rent: 5_000_000) with { FloorId = room.FloorId, PriceChangeReason = "Nâng cấp nội thất" });
        Assert.True(ok.Success, ok.ErrorSummary);
        Assert.Equal(5_000_000m, room.PriceHistory.Last().NewRent);
    }

    [Fact]
    public async Task Occupied_room_cannot_change_status_or_be_deleted()
    {
        using var sp = await OwnerAsync();
        var rooms = sp.GetRequiredService<IRoomService>();
        var occupied = sp.GetRequiredService<DemoDataStore>().Rooms.First(r => r.Status == RoomStatus.Occupied);
        Assert.False((await rooms.ChangeStatusAsync(occupied.Id, RoomStatus.Maintenance, "Sửa")).Success);
        Assert.False((await rooms.DeleteAsync(occupied.Id)).Success);
        var detail = await rooms.GetDetailAsync(occupied.Id);
        Assert.False(detail!.CanDelete);
        Assert.NotNull(detail.CurrentOccupancy);
    }

    [Fact]
    public async Task Reservation_does_not_change_room_status()
    {
        using var sp = await OwnerAsync();
        var rooms = sp.GetRequiredService<IRoomService>();
        var room = sp.GetRequiredService<DemoDataStore>().Rooms.First(r => r.Code == "R103");
        var result = await rooms.CreateReservationAsync(room.Id, new ReservationInput("Khách Demo", "0900 000 999", Today.AddDays(3), Today.AddDays(2), 500_000, null));
        Assert.True(result.Success, result.ErrorSummary);
        Assert.Equal(RoomStatus.Available, room.Status);
        Assert.False((await rooms.CreateReservationAsync(room.Id, new ReservationInput("Khách 2", "0900 000 998", Today, Today, 0, null))).Success);
    }

    [Fact]
    public async Task Tenant_duplicates_are_rejected_and_new_tenant_is_never_assigned_not_moved_out()
    {
        using var sp = await OwnerAsync();
        var tenants = sp.GetRequiredService<ITenantService>();
        var existing = sp.GetRequiredService<DemoDataStore>().Tenants[0];
        var dup = await tenants.CreateAsync(new TenantInput("Người Mới", existing.Phone, existing.Email, null, Gender.Male, IdDocumentType.None, null, null, null, null, null, null, null, null, null, null, [], null));
        Assert.Contains(dup.Errors, e => e.Field == nameof(TenantInput.Phone));
        Assert.Contains(dup.Errors, e => e.Field == nameof(TenantInput.Email));

        var created = await tenants.CreateAsync(new TenantInput("Người Mới", "0900 123 456", "nguoi.moi@mail.test", null, Gender.Female, IdDocumentType.Cccd, "099300123456",
            new DateOnly(2024, 1, 1), "Demo", null, null, null, null, null, null, null, [], null));
        Assert.True(created.Success, created.ErrorSummary);
        var detail = await tenants.GetDetailAsync(created.Value);
        Assert.Equal(TenantResidency.NeverAssigned, detail!.Residency);
    }

    [Fact]
    public async Task Sensitive_data_is_masked_by_default_and_reveal_is_audited()
    {
        using var sp = await OwnerAsync();
        var tenants = sp.GetRequiredService<ITenantService>();
        var store = sp.GetRequiredService<DemoDataStore>();
        var tenant = store.Tenants[0];
        var masked = await tenants.GetDetailAsync(tenant.Id);
        Assert.NotEqual(tenant.IdNumber, masked!.Tenant.IdNumber);
        Assert.Contains("•", masked.Tenant.IdNumber);
        var auditBefore = store.AuditEntries.Count;
        var full = await tenants.GetDetailAsync(tenant.Id, revealSensitive: true);
        Assert.Equal(tenant.IdNumber, full!.Tenant.IdNumber);
        Assert.Equal(auditBefore + 1, store.AuditEntries.Count);
    }

    [Fact]
    public async Task Staff_cannot_reveal_sensitive_data()
    {
        using var sp = await OwnerAsync("staff@smartrent.test");
        var tenants = sp.GetRequiredService<ITenantService>();
        var staying = (await tenants.GetListAsync(new TenantQuery(Residency: TenantResidency.Staying))).Items.First();
        var detail = await tenants.GetDetailAsync(staying.Id, revealSensitive: true);
        Assert.False(detail!.SensitiveVisible);
        Assert.False(detail.CanRevealSensitive);
    }

    [Fact]
    public async Task Co_resident_respects_room_capacity()
    {
        using var sp = await OwnerAsync();
        var tenants = sp.GetRequiredService<ITenantService>();
        var store = sp.GetRequiredService<DemoDataStore>();
        var occupancy = store.Occupancies.First(o => o.IsActive && store.Rooms.First(r => r.Id == o.RoomId).Code == "L202");
        // L202 sức chứa 4, đang có 1 + 2 người ở cùng
        Assert.True((await tenants.AddCoResidentAsync(occupancy.TenantId, new CoResidentInput("Người Thứ Tư", null, null, "Bạn", Today))).Success);
        var full = await tenants.AddCoResidentAsync(occupancy.TenantId, new CoResidentInput("Người Thứ Năm", null, null, "Bạn", Today));
        Assert.False(full.Success);
    }

    [Fact]
    public async Task Manager_only_sees_tenants_in_assigned_properties()
    {
        using var sp = await OwnerAsync("manager@smartrent.test");
        var list = await sp.GetRequiredService<ITenantService>().GetListAsync(new TenantQuery(PageSize: 200));
        Assert.All(list.Items.Where(t => t.PropertyName is not null), t => Assert.Contains(t.PropertyName!, new[] { "SmartRent Lotus Residence", "SmartRent Riverside" }));
    }

    [Fact]
    public async Task Tenant_kpis_match_the_lists_they_filter()
    {
        using var sp = await OwnerAsync();
        var tenants = sp.GetRequiredService<ITenantService>();
        var kpis = await tenants.GetKpisAsync(null);
        async Task<int> Count(TenantQuery q) => (await tenants.GetListAsync(q with { PageSize = 500 })).TotalCount;

        Assert.Equal(kpis.Total, await Count(new TenantQuery()));
        Assert.Equal(kpis.Staying, await Count(new TenantQuery(Residency: TenantResidency.Staying)));
        Assert.Equal(kpis.NeverAssigned, await Count(new TenantQuery(Residency: TenantResidency.NeverAssigned)));
        Assert.Equal(kpis.MovedOut, await Count(new TenantQuery(Residency: TenantResidency.MovedOut)));
        Assert.Equal(kpis.WithDebt, await Count(new TenantQuery(DebtOnly: true)));
        Assert.Equal(kpis.NeedsVerification, await Count(new TenantQuery(NeedsVerification: true)));
        Assert.True(kpis.NeedsVerification > 0);
    }

    [Fact]
    public async Task Room_status_counts_match_filtered_room_lists()
    {
        using var sp = await OwnerAsync();
        var rooms = sp.GetRequiredService<IRoomService>();
        var counts = await rooms.GetStatusCountsAsync(null);
        async Task<int> Count(RoomQuery q) => (await rooms.GetListAsync(q with { PageSize = 500 })).TotalCount;

        Assert.Equal(counts.All, await Count(new RoomQuery()));
        Assert.Equal(counts.Available, await Count(new RoomQuery(Status: RoomStatus.Available)));
        Assert.Equal(counts.Occupied, await Count(new RoomQuery(Status: RoomStatus.Occupied)));
        Assert.Equal(counts.Maintenance, await Count(new RoomQuery(Status: RoomStatus.Maintenance)));
        Assert.Equal(counts.Hidden, await Count(new RoomQuery(Status: RoomStatus.Hidden)));
        Assert.Equal(counts.Reserved, await Count(new RoomQuery(ReservedOnly: true)));
    }
}
