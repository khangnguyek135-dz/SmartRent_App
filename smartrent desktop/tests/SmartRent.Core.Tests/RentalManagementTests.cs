using Microsoft.Extensions.DependencyInjection;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Tests;

/// <summary>Hợp đồng có phiên bản và nghiệp vụ nhận / trả / chuyển phòng (Phase 3).</summary>
public class RentalManagementTests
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

    private static ContractTermsInput Terms(DateOnly start, int months = 12, decimal rent = 4_000_000, decimal deposit = 4_000_000) =>
        new(start, months, ContractRules.EndDate(start, months), rent, deposit, 150_000, false, 0, 0, 5, null);

    private static (Tenant Tenant, Room Room) FreeTenantAndRoom(IDataContext data)
    {
        var occupied = data.Occupancies.Find(o => o.IsActive);
        var tenant = data.Tenants.Find(t => !t.IsArchived && occupied.All(o => o.TenantId != t.Id)
                                            && data.Contracts.Find(c => c.TenantId == t.Id && c.Status == ContractStatus.Draft).Count == 0).First();
        var room = data.Rooms.Find(r => r.Status == RoomStatus.Available && occupied.All(o => o.RoomId != r.Id)
                                        && data.Properties.GetById(r.PropertyId)!.Status == PropertyStatus.Active).First();
        return (tenant, room);
    }

    private static CheckInInput CheckIn(IDataContext data, ServiceProvider sp, Tenant tenant, Room room, ContractMode mode = ContractMode.CreateNew, decimal deposit = 3_000_000)
    {
        var handover = sp.GetRequiredService<IOccupancyService>().GetRoomHandover(room.Id, Today);
        return new CheckInInput(tenant.Id, room.Id, Today, mode, null, mode == ContractMode.CreateNew ? Terms(Today, rent: room.MonthlyRent, deposit: room.Deposit) : null,
            Today, deposit, PaymentMethod.BankTransfer, handover.LastElectricity, handover.LastWater, handover.Assets, [], new Dictionary<string, decimal>(), null);
    }

    [Fact]
    public async Task Contract_counts_match_filtered_lists()
    {
        using var sp = await LoginAsync();
        var contracts = sp.GetRequiredService<IContractService>();
        var counts = await contracts.GetCountsAsync(null);
        async Task<int> Count(string filter) => (await contracts.GetListAsync(new ContractQuery(Filter: filter, PageSize: 500))).TotalCount;
        Assert.Equal(counts.All, await Count("all"));
        Assert.Equal(counts.Draft, await Count("Draft"));
        Assert.Equal(counts.Active, await Count("Active"));
        Assert.Equal(counts.ExpiringSoon, await Count("ExpiringSoon"));
        Assert.Equal(counts.Expired, await Count("Expired"));
        Assert.Equal(counts.Terminated, await Count("Terminated"));
        Assert.Equal(counts.Missing, await Count("missing"));
        Assert.Equal(counts.All, counts.Draft + counts.Active + counts.ExpiringSoon + counts.Expired + counts.Terminated);
    }

    [Fact]
    public async Task Signing_a_contract_does_not_assign_the_room()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var (tenant, room) = FreeTenantAndRoom(data);
        var contracts = sp.GetRequiredService<IContractService>();
        var invoicesBefore = data.Invoices.Count;

        var draft = await contracts.CreateDraftAsync(new ContractDraftInput(tenant.Id, room.Id, Terms(Today.AddDays(3)), null, []));
        Assert.True(draft.Success, draft.Message);
        var activated = await contracts.ActivateAsync(draft.Value, Today);
        Assert.True(activated.Success, activated.Message);

        Assert.Equal(RoomStatus.Available, data.Rooms.GetById(room.Id)!.Status);
        Assert.Empty(data.Occupancies.Find(o => o.TenantId == tenant.Id && o.IsActive));
        Assert.Equal(invoicesBefore, data.Invoices.Count);
    }

    [Fact]
    public async Task Draft_for_room_occupied_by_someone_else_is_rejected()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var (tenant, _) = FreeTenantAndRoom(data);
        var occupied = data.Occupancies.Find(o => o.IsActive).First();
        var result = await sp.GetRequiredService<IContractService>().CreateDraftAsync(new ContractDraftInput(tenant.Id, occupied.RoomId, Terms(Today), null, []));
        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Field == "RoomId");
    }

    [Fact]
    public async Task Renewal_adds_a_version_and_keeps_history_and_invoices()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var contract = data.Contracts.Find(c => c.Status == ContractStatus.Active && c.EndDate > Today).First();
        var versions = contract.Versions.Count;
        var oldEnd = contract.EndDate;
        var originalRent = contract.Original.MonthlyRent;
        var invoiceTotals = data.Invoices.Find(i => i.ContractId == contract.Id).ToDictionary(i => i.Id, i => i.Total);

        var result = await sp.GetRequiredService<IContractService>().RenewAsync(contract.Id, new RenewalInput(6, originalRent + 200_000, "Gia hạn 6 tháng"));
        Assert.True(result.Success, result.Message);
        Assert.Equal(versions + 1, contract.Versions.Count);
        Assert.Equal(ContractVersionKind.Renewal, contract.Current.Kind);
        Assert.Equal(oldEnd.AddDays(1), contract.Current.StartDate);
        Assert.Equal(ContractRules.EndDate(oldEnd.AddDays(1), 6), contract.EndDate);
        Assert.Equal(originalRent, contract.Original.MonthlyRent);
        Assert.All(invoiceTotals, kv => Assert.Equal(kv.Value, data.Invoices.GetById(kv.Key)!.Total));
    }

    [Fact]
    public async Task Price_adjustment_cannot_be_retroactive_and_applies_from_effective_date()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var contracts = sp.GetRequiredService<IContractService>();
        var contract = data.Contracts.Find(c => c.Status == ContractStatus.Active && c.EndDate > Today.AddMonths(2)).First();
        var current = contract.VersionAt(Today).MonthlyRent;

        var retro = await contracts.AdjustPriceAsync(contract.Id, Today.AddDays(-1), current + 100_000, "Tăng giá điện");
        Assert.False(retro.Success);

        var effective = BillingMonth.FromDate(Today).Next.FirstDay;
        var ok = await contracts.AdjustPriceAsync(contract.Id, effective, current + 100_000, "Điều chỉnh theo thỏa thuận");
        Assert.True(ok.Success, ok.Message);
        Assert.Equal(current, contract.VersionAt(Today).MonthlyRent);
        Assert.Equal(current + 100_000, contract.VersionAt(effective).MonthlyRent);
    }

    [Fact]
    public async Task Terminating_a_contract_is_not_a_checkout()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var stay = data.Occupancies.Find(o => o.IsActive && o.ContractId is not null && data.Contracts.GetById(o.ContractId.Value)!.Status == ContractStatus.Active).First();
        var result = await sp.GetRequiredService<IContractService>().TerminateAsync(stay.ContractId!.Value, Today, "Khách xin thanh lý sớm");
        Assert.True(result.Success, result.Message);
        Assert.True(stay.IsActive);
        Assert.Equal(RoomStatus.Occupied, data.Rooms.GetById(stay.RoomId)!.Status);
        Assert.Equal(ContractStatus.Terminated, data.Contracts.GetById(stay.ContractId!.Value)!.Status);

        // Khách vẫn ở mà không còn hợp đồng hiệu lực → xuất hiện ở nhóm “thiếu hợp đồng”.
        var missing = await sp.GetRequiredService<IContractService>().GetListAsync(new ContractQuery(Filter: "missing", PageSize: 500));
        Assert.Contains(missing.Items, i => i.OccupancyId == stay.Id);
    }

    [Fact]
    public async Task Only_drafts_can_be_cancelled()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var contracts = sp.GetRequiredService<IContractService>();
        var active = data.Contracts.Find(c => c.Status == ContractStatus.Active).First();
        Assert.False((await contracts.CancelDraftAsync(active.Id, "Lập nhầm hợp đồng")).Success);
        var draft = data.Contracts.Find(c => c.Status == ContractStatus.Draft).First();
        Assert.True((await contracts.CancelDraftAsync(draft.Id, "Khách không thuê nữa")).Success);
        Assert.Null(data.Contracts.GetById(draft.Id));
    }

    [Fact]
    public async Task Check_in_updates_room_contract_deposit_and_blocks_double_assignment()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var occupancy = sp.GetRequiredService<IOccupancyService>();
        var (tenant, room) = FreeTenantAndRoom(data);

        var result = await occupancy.CheckInAsync(CheckIn(data, sp, tenant, room));
        Assert.True(result.Success, result.Message);
        var stay = data.Occupancies.GetById(result.Value)!;
        Assert.True(stay.IsActive);
        Assert.Equal(RoomStatus.Occupied, data.Rooms.GetById(room.Id)!.Status);
        var contract = data.Contracts.GetById(stay.ContractId!.Value)!;
        Assert.Equal(ContractStatus.Active, contract.Status);
        Assert.Equal(stay.Id, contract.OccupancyId);
        var deposit = Assert.Single(data.Deposits.Find(d => d.OccupancyId == stay.Id));
        Assert.Equal(DepositTxnType.Received, deposit.Type);
        Assert.Empty(data.Payments.Find(p => p.TenantId == tenant.Id && p.RecordedAt >= Now.AddMinutes(-1)));

        // Phòng đã có người → không nhận thêm khách chính.
        var other = data.Tenants.Find(t => t.Id != tenant.Id && !t.IsArchived && data.Occupancies.Find(o => o.IsActive && o.TenantId == t.Id).Count == 0).First();
        var second = await occupancy.CheckInAsync(CheckIn(data, sp, other, room));
        Assert.False(second.Success);
        Assert.Contains(second.Errors, e => e.Field == "RoomId");
    }

    [Fact]
    public async Task Check_in_rejects_meter_reading_below_last_value()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var (tenant, room) = FreeTenantAndRoom(data);
        var input = CheckIn(data, sp, tenant, room);
        var result = await sp.GetRequiredService<IOccupancyService>().CheckInAsync(input with { ElectricityReading = input.ElectricityReading - 1 });
        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Field == "ElectricityReading");
    }

    [Fact]
    public async Task Check_in_without_contract_is_flagged_as_missing_contract()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var (tenant, room) = FreeTenantAndRoom(data);
        var result = await sp.GetRequiredService<IOccupancyService>().CheckInAsync(CheckIn(data, sp, tenant, room, ContractMode.None, 0));
        Assert.True(result.Success, result.Message);
        var missing = await sp.GetRequiredService<IContractService>().GetListAsync(new ContractQuery(Filter: "missing", PageSize: 500));
        Assert.Contains(missing.Items, i => i.OccupancyId == result.Value);
    }

    [Fact]
    public async Task Check_out_settles_deposit_ends_stay_and_frees_room()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var service = sp.GetRequiredService<IOccupancyService>();
        var stay = data.Occupancies.Find(o => o.IsActive && o.ContractId is not null).First();
        var context = (await service.GetCheckOutContextAsync(stay.Id))!;
        var input = new CheckOutInput(stay.Id, Today, context.Handover.LastElectricity + 40, context.Handover.LastWater + 3, context.Handover.Assets,
            [new ChargeLine { Description = "Vệ sinh phòng", Amount = 200_000 }], OffsetDeposit: true, RefundNow: true, PaymentMethod.BankTransfer,
            TerminateContract: true, RoomStatus.Available, null, null);
        var preview = service.PreviewCheckOut(input);

        var result = await service.CheckOutAsync(input);
        Assert.True(result.Success, result.Message);
        Assert.False(stay.IsActive);
        Assert.Equal(OccupancyEndReason.CheckOut, stay.EndReason);
        Assert.Equal(RoomStatus.Available, data.Rooms.GetById(stay.RoomId)!.Status);
        Assert.Equal(ContractStatus.Terminated, data.Contracts.GetById(stay.ContractId!.Value)!.Status);

        var settlement = Assert.Single(data.Invoices.Find(i => i.OccupancyId == stay.Id && i.IsSettlement));
        Assert.Equal(preview.FinalInvoiceTotal, settlement.Total);
        Assert.Contains(settlement.Items, i => i.Kind == InvoiceItemKind.Surcharge && i.Amount == 200_000);

        // Cọc: cấn trừ là giao dịch “cấn trừ cọc” (không phải tiền thu mới), số dư cọc về 0.
        var held = data.Deposits.Find(d => d.OccupancyId == stay.Id).Sum(d => d.SignedAmount);
        Assert.Equal(0, held);
        if (preview.Offset > 0)
            Assert.Contains(data.Payments.Find(p => p.TenantId == stay.TenantId), p => p.Method == PaymentMethod.DepositOffset && p.Amount == preview.Offset && !p.IsCashInflow);
        var ledger = new LedgerIndex(data.Payments.GetAll());
        Assert.Equal(preview.RemainingDebt, data.Invoices.Find(i => i.OccupancyId == stay.Id).Sum(ledger.Outstanding));

        // Chỉ số chốt khi trả phòng là “chỉ số cũ” cho người ở sau.
        var handover = service.GetRoomHandover(stay.RoomId, Today);
        Assert.Equal(input.ElectricityReading, handover.LastElectricity);
        Assert.Equal(input.WaterReading, handover.LastWater);
    }

    [Fact]
    public async Task Transfer_moves_deposit_and_issues_new_contract()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var service = sp.GetRequiredService<IOccupancyService>();
        var stay = data.Occupancies.Find(o => o.IsActive && o.ContractId is not null && o.CheckInDate < Today.AddDays(-10)).First();
        var heldBefore = data.Deposits.Find(d => d.OccupancyId == stay.Id).Sum(d => d.SignedAmount);
        var target = service.GetRoomOptions().First(r => r.Selectable && r.Capacity >= stay.OccupantCountOn(Today));
        var oldHandover = service.GetRoomHandover(stay.RoomId, Today);
        var newHandover = service.GetRoomHandover(target.Id, Today);
        var oldContractId = stay.ContractId!.Value;

        var result = await service.TransferAsync(new TransferInput(stay.Id, target.Id, Today, oldHandover.LastElectricity + 10, oldHandover.LastWater + 1,
            newHandover.LastElectricity, newHandover.LastWater, [], Terms(Today, rent: target.MonthlyRent, deposit: target.Deposit), 0, PaymentMethod.Cash,
            RoomStatus.Available, null, null));
        Assert.True(result.Success, result.Message);

        var next = data.Occupancies.GetById(result.Value)!;
        Assert.Equal(OccupancyEndReason.Transfer, stay.EndReason);
        Assert.Equal(next.Id, stay.TransferredToId);
        Assert.Equal(stay.Id, next.TransferredFromId);
        Assert.Equal(0, data.Deposits.Find(d => d.OccupancyId == stay.Id).Sum(d => d.SignedAmount));
        Assert.Equal(heldBefore, data.Deposits.Find(d => d.OccupancyId == next.Id).Sum(d => d.SignedAmount));
        var newContract = data.Contracts.GetById(next.ContractId!.Value)!;
        Assert.Equal(oldContractId, newContract.PreviousContractId);
        Assert.Equal(ContractStatus.Terminated, data.Contracts.GetById(oldContractId)!.Status);
        Assert.Equal(RoomStatus.Occupied, data.Rooms.GetById(target.Id)!.Status);
        Assert.Equal(RoomStatus.Available, data.Rooms.GetById(stay.RoomId)!.Status);
    }

    [Fact]
    public async Task Contract_signed_before_move_in_is_linked_at_check_in()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var (tenant, room) = FreeTenantAndRoom(data);
        var contracts = sp.GetRequiredService<IContractService>();
        var draft = await contracts.CreateDraftAsync(new ContractDraftInput(tenant.Id, room.Id, Terms(Today), null, []));
        Assert.True((await contracts.ActivateAsync(draft.Value, Today)).Success);

        var service = sp.GetRequiredService<IOccupancyService>();
        var option = Assert.Single(service.GetDraftContracts(tenant.Id, room.Id));
        Assert.True(option.IsSigned);
        var input = CheckIn(data, sp, tenant, room, ContractMode.UseExisting) with { DraftContractId = option.Id };
        var result = await service.CheckInAsync(input);
        Assert.True(result.Success, result.Message);
        Assert.Equal(draft.Value, data.Occupancies.GetById(result.Value)!.ContractId);
        Assert.Equal(result.Value, data.Contracts.GetById(draft.Value)!.OccupancyId);
        Assert.Single(data.Contracts.Find(c => c.TenantId == tenant.Id && c.Status == ContractStatus.Active));
    }

    [Fact]
    public async Task Accountant_cannot_check_in_or_sign_contracts()
    {
        using var sp = await LoginAsync("accountant@smartrent.test");
        var data = Data(sp);
        var (tenant, room) = FreeTenantAndRoom(data);
        Assert.False((await sp.GetRequiredService<IOccupancyService>().CheckInAsync(CheckIn(data, sp, tenant, room))).Success);
        Assert.False((await sp.GetRequiredService<IContractService>().CreateDraftAsync(new ContractDraftInput(tenant.Id, room.Id, Terms(Today), null, []))).Success);
    }
}
