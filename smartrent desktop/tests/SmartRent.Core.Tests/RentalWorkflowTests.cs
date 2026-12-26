using Microsoft.Extensions.DependencyInjection;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;

namespace SmartRent.Core.Tests;

/// <summary>Chỉ số nguyên, chuyển trạng thái hóa đơn và hợp đồng, bản in hợp đồng, đặt cọc phòng, tài khoản và chức vụ.</summary>
public class RentalWorkflowTests
{
    private static readonly DateTime Now = new(2026, 10, 15, 10, 30, 0);
    private static DateOnly Today => DateOnly.FromDateTime(Now);
    private static BillingMonth Current => BillingMonth.FromDate(Today);

    private static async Task<ServiceProvider> LoginAsync(UserRole role = UserRole.Owner)
    {
        var sp = DemoDataConsistencyTests.Build(Now);
        var auth = sp.GetRequiredService<IAuthService>();
        Assert.True((await auth.LoginAsync(auth.GetDemoAccounts().First(a => a.Role == role).Email, DemoSeeder.DemoPassword)).Success);
        return sp;
    }

    private static IDataContext Data(ServiceProvider sp) => sp.GetRequiredService<IDataContext>();
    private static T Get<T>(ServiceProvider sp) where T : notnull => sp.GetRequiredService<T>();

    // ───────────── Điện nước ─────────────

    [Fact]
    public async Task Readings_must_be_whole_numbers()
    {
        using var sp = await LoginAsync();
        var utility = Get<IUtilityService>(sp);
        var row = (await utility.GetPeriodAsync(Current, null, null)).First(r => r.Status == "missing" && r.Electricity is not null);
        var value = row.Electricity!.Previous + 30;
        var half = await utility.SaveReadingsAsync(Current, [new(row.RoomId, MeterKind.Electricity, value + 0.5m)]);
        Assert.False(half.Success);
        Assert.Contains("số nguyên", half.ErrorSummary);
        Assert.True((await utility.SaveReadingsAsync(Current, [new(row.RoomId, MeterKind.Electricity, value)])).Success);
        Assert.All(Data(sp).Readings.GetAll(), r => Assert.True(Validators.IsWhole(r.CurrentValue) && Validators.IsWhole(r.PreviousValue)));
        Assert.All(Data(sp).Meters.GetAll(), m => Assert.True(Validators.IsWhole(m.InitialReading)));
    }

    [Theory]
    [InlineData(1234, 1389, 0)]
    [InlineData(0, 28, 0)]
    [InlineData(12_345, 12_400, 17)]
    public void Invoice_line_keeps_the_old_and_new_readings(decimal previous, decimal current, decimal carried)
    {
        var prices = new ResolvedPrices(3_000_000, "", 3_500, 20_000, "", 0, "", 0, 0, 0, [], "");
        var result = BillingCalculator.Calculate(new(Current, prices, Today.AddYears(-1), null, new(previous, current, carried), null, 1));
        var line = result.Items.Single(i => i.Kind == InvoiceItemKind.Electricity);
        Assert.Equal((previous, current, carried), line.MeterReadings());
        Assert.Null(result.Items.First(i => i.Kind == InvoiceItemKind.Rent).MeterReadings());
    }

    // ───────────── Hóa đơn ─────────────

    [Fact]
    public async Task Paid_invoice_can_go_back_to_unpaid_by_voiding_its_payments()
    {
        using var sp = await LoginAsync();
        var invoices = Get<IInvoiceService>(sp);
        var paid = (await invoices.GetListAsync(new(Filter: "Paid", PageSize: 200))).Items.First();
        Assert.False((await invoices.MarkUnpaidAsync(paid.Id, "ngắn")).Success);
        var result = await invoices.MarkUnpaidAsync(paid.Id, "Ghi nhầm phiếu thu");
        Assert.True(result.Success, result.ErrorSummary);
        var detail = (await invoices.GetDetailAsync(paid.Id))!;
        Assert.Equal(paid.Total, detail.Row.Outstanding);
        Assert.Equal(0, detail.Row.Paid);
        Assert.All(detail.Payments, p => Assert.Equal(PaymentStatus.Voided, p.Status));
        Assert.False((await invoices.MarkUnpaidAsync(paid.Id, "Không còn phiếu thu")).Success);
    }

    [Fact]
    public async Task Paid_invoice_is_cancelled_only_together_with_its_payments()
    {
        using var sp = await LoginAsync();
        var invoices = Get<IInvoiceService>(sp);
        var paid = (await invoices.GetListAsync(new(Filter: "Paid", PageSize: 200))).Items.First();
        Assert.False((await invoices.CancelAsync(paid.Id, "Lập sai hóa đơn")).Success);
        Assert.True((await invoices.CancelAsync(paid.Id, "Lập sai hóa đơn", voidPayments: true)).Success);
        var detail = (await invoices.GetDetailAsync(paid.Id))!;
        Assert.Equal(InvoiceDisplayStatus.Cancelled, detail.Row.Status);
        Assert.DoesNotContain(detail.Payments, p => p.Status == PaymentStatus.Completed);
    }

    [Fact]
    public async Task Cancelled_invoice_is_restored_unless_the_month_was_billed_again()
    {
        using var sp = await LoginAsync();
        var invoices = Get<IInvoiceService>(sp);
        var billing = Get<IBillingService>(sp);
        var row = (await billing.GetPeriodAsync(Current, null, null)).First(r => r.State == "issued" && r.InvoiceOutstanding > 0);
        var id = row.InvoiceId!.Value;
        var before = (await invoices.GetDetailAsync(id))!.Row;
        if (before.Paid > 0) Assert.True((await invoices.MarkUnpaidAsync(id, "Chuẩn bị kiểm tra")).Success);
        Assert.True((await invoices.CancelAsync(id, "Hủy nhầm hóa đơn")).Success);
        var restored = await invoices.RestoreAsync(id, "Hủy nhầm hóa đơn");
        Assert.True(restored.Success, restored.ErrorSummary);
        Assert.Equal(before.Total, (await invoices.GetDetailAsync(id))!.Row.Outstanding);

        Assert.True((await invoices.CancelAsync(id, "Lập lại hóa đơn")).Success);
        var again = await billing.IssueAsync(row.OccupancyId, Current, null, Today, null);
        Assert.True(again.Success, again.ErrorSummary);
        var blocked = await invoices.RestoreAsync(id, "Khôi phục bản cũ");
        Assert.False(blocked.Success);
        Assert.Contains("đã có hóa đơn", blocked.ErrorSummary);
    }

    [Fact]
    public async Task Cancelled_invoice_is_not_restored_after_its_readings_changed()
    {
        using var sp = await LoginAsync();
        var invoices = Get<IInvoiceService>(sp);
        var row = (await Get<IBillingService>(sp).GetPeriodAsync(Current, null, null)).First(r => r.State == "issued" && r.ReadingsComplete
            && Data(sp).Invoices.GetById(r.InvoiceId!.Value)!.Items.Any(i => i.Kind == InvoiceItemKind.Electricity && i.MeterReadings() != null));
        var id = row.InvoiceId!.Value;
        if (row.InvoiceOutstanding < row.EstimatedTotal) Assert.True((await invoices.MarkUnpaidAsync(id, "Chuẩn bị kiểm tra")).Success);
        Assert.True((await invoices.CancelAsync(id, "Ghi sai chỉ số")).Success);
        var reading = Data(sp).Readings.Find(r => r.RoomId == row.RoomId && r.Period == Current && r.Kind == MeterKind.Electricity).Single();
        Assert.True((await Get<IUtilityService>(sp).SaveReadingsAsync(Current, [new(row.RoomId, MeterKind.Electricity, reading.CurrentValue + 5, null, "Đọc lại công tơ")])).Success);
        var result = await invoices.RestoreAsync(id, "Khôi phục bản cũ");
        Assert.False(result.Success);
        Assert.Contains("Chỉ số", result.ErrorSummary);
    }

    [Fact]
    public async Task Unpaid_count_matches_the_unpaid_filter()
    {
        using var sp = await LoginAsync();
        var invoices = Get<IInvoiceService>(sp);
        var counts = await invoices.GetCountsAsync(null, null);
        Assert.Equal((await invoices.GetListAsync(new(Filter: "unpaid", PageSize: 200))).TotalCount, counts.Unpaid);
        Assert.Equal(counts.All, counts.Unpaid + counts.Paid + counts.Cancelled);
    }

    // ───────────── Hợp đồng ─────────────

    private static Contract Staying(IDataContext data) => data.Occupancies.Find(o => o.IsActive && o.ContractId != null)
        .Select(o => data.Contracts.GetById(o.ContractId!.Value)!).First(c => c.Status == ContractStatus.Active && c.Versions.Count == 1);

    [Fact]
    public async Task Ended_contract_can_be_reopened_while_the_tenant_still_stays()
    {
        using var sp = await LoginAsync();
        var contracts = Get<IContractService>(sp);
        var contract = Staying(Data(sp));
        Assert.True((await contracts.TerminateAsync(contract.Id, Today, "Kết thúc nhầm hợp đồng")).Success);
        Assert.Equal("Đã kết thúc", StatusMapper.Map((await contracts.GetDetailAsync(contract.Id))!.Summary.Status).Label);
        Assert.Null((await contracts.GetDetailAsync(contract.Id))!.ReopenBlockReason);
        Assert.True((await contracts.ReopenAsync(contract.Id, "Kết thúc nhầm")).Success);
        var detail = (await contracts.GetDetailAsync(contract.Id))!;
        Assert.Equal(ContractStatus.Active, detail.Contract.Status);
        Assert.Null(detail.Contract.TerminatedOn);
        Assert.NotNull(detail.Occupancy);
    }

    [Fact]
    public async Task Ended_contract_stays_closed_after_check_out()
    {
        using var sp = await LoginAsync();
        var contracts = Get<IContractService>(sp);
        var data = Data(sp);
        var contract = Staying(data);
        Assert.True((await contracts.TerminateAsync(contract.Id, Today, "Khách trả phòng")).Success);
        var stay = data.Occupancies.Find(o => o.ContractId == contract.Id && o.IsActive).Single();
        (contract.OccupancyId, stay.Status, stay.CheckOutDate) = (stay.Id, OccupancyStatus.Ended, Today);
        Assert.NotNull((await contracts.GetDetailAsync(contract.Id))!.ReopenBlockReason);
        Assert.False((await contracts.ReopenAsync(contract.Id, "Thử mở lại")).Success);
    }

    [Fact]
    public async Task Signed_contract_returns_to_draft_only_before_the_first_invoice()
    {
        using var sp = await LoginAsync();
        var contracts = Get<IContractService>(sp);
        var data = Data(sp);
        var billed = data.Contracts.GetById(data.Invoices.Find(i => i.ContractId != null && i.Status == InvoiceStatus.Issued).First().ContractId!.Value)!;
        if (billed.Status == ContractStatus.Active) Assert.False((await contracts.RevertToDraftAsync(billed.Id, "Sửa điều khoản")).Success);

        var contract = Staying(data);
        foreach (var invoice in data.Invoices.Find(i => i.ContractId == contract.Id)) invoice.ContractId = null;
        Assert.True((await contracts.RevertToDraftAsync(contract.Id, "Ký nhầm giá thuê")).Success);
        var draft = (await contracts.GetDetailAsync(contract.Id))!;
        Assert.True(draft.CanEditDraft);
        Assert.Null(draft.Contract.SignedOn);
        Assert.True((await contracts.ActivateAsync(contract.Id, Today)).Success);
        Assert.NotNull((await contracts.GetDetailAsync(contract.Id))!.Occupancy);
    }

    [Fact]
    public async Task Contract_document_has_both_parties_room_price_and_lists_what_is_missing()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var contract = Staying(data);
        var tenant = data.Tenants.GetById(contract.TenantId)!;
        tenant.IdIssuedPlace = null;
        var document = (await Get<IContractService>(sp).GetDocumentAsync(contract.Id))!;
        Assert.Equal(contract.Code, document.Code);
        Assert.Equal(tenant.FullName, document.Tenant.Name);
        Assert.Equal(tenant.IdNumber, document.Tenant.IdNumber);
        Assert.Equal(contract.Original.MonthlyRent, document.Terms.MonthlyRent);
        Assert.True(document.ElectricityPrice > 0 && document.WaterPrice > 0 && document.Address.Length > 0);
        Assert.Contains(document.Missing, m => m.Contains("nơi cấp"));
        Assert.Contains(document.Missing, m => m.Contains("CCCD chủ trọ"));

        var settings = Get<ISettingsService>(sp);
        var edited = settings.GetCopy();
        edited.Organization.OwnerIdNumber = "12";
        Assert.False((await settings.SaveSectionAsync(SettingsSection.Organization, edited)).Success);
        edited.Organization.OwnerIdNumber = "079201001234";
        Assert.True((await settings.SaveSectionAsync(SettingsSection.Organization, edited)).Success);
        document = (await Get<IContractService>(sp).GetDocumentAsync(contract.Id))!;
        Assert.Equal("079201001234", document.Landlord.IdNumber);
        Assert.DoesNotContain(document.Missing, m => m.Contains("CCCD chủ trọ"));
    }

    [Fact]
    public async Task Unsaved_contract_can_be_previewed_without_changing_data()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var contract = Staying(data);
        var count = data.Contracts.Count;
        var terms = new ContractTermsInput(Today, 6, ContractRules.EndDate(Today, 6), 3_210_000, 3_000_000, 50_000, true, 2_200, 20_000, 5, null);
        var document = await Get<IContractService>(sp).PreviewDocumentAsync(new(contract.TenantId, contract.RoomId, terms, "Điều khoản riêng", []), null);
        Assert.NotNull(document);
        Assert.Equal((3_210_000, 2_200, "Điều khoản riêng"), (document.Terms.MonthlyRent, document.ElectricityPrice, document.OtherTerms));
        Assert.Equal(count, data.Contracts.Count);
    }

    [Theory]
    [InlineData(0, "Không đồng")]
    [InlineData(5, "Năm đồng")]
    [InlineData(15_000, "Mười lăm nghìn đồng")]
    [InlineData(21_000, "Hai mươi mốt nghìn đồng")]
    [InlineData(105_000, "Một trăm lẻ năm nghìn đồng")]
    [InlineData(3_250_000, "Ba triệu hai trăm năm mươi nghìn đồng")]
    [InlineData(3_005_000, "Ba triệu không trăm lẻ năm nghìn đồng")]
    [InlineData(10_000_010, "Mười triệu không trăm mười đồng")]
    [InlineData(1_000_000_000, "Một tỷ đồng")]
    [InlineData(2_000_500_000, "Hai tỷ năm trăm nghìn đồng")]
    public void Money_is_read_in_vietnamese(decimal amount, string words) => Assert.Equal(words, MoneyWords.Read(amount));

    // ───────────── Phòng ─────────────

    [Fact]
    public async Task Reserved_rooms_are_counted_apart_from_free_rooms()
    {
        using var sp = await LoginAsync();
        var rooms = Get<IRoomService>(sp);
        var free = (await rooms.GetListAsync(new(Status: RoomStatus.Available, ExcludeReserved: true, PageSize: 200))).Items;
        var before = await rooms.GetStatusCountsAsync(null);
        Assert.Equal(before.Free, free.Count);
        var reserved = await rooms.CreateReservationAsync(free[0].Id, new("Nguyễn Văn A", "0901234567", Today.AddDays(3), Today.AddDays(5), 500_000, null));
        Assert.True(reserved.Success, reserved.ErrorSummary);
        var after = await rooms.GetStatusCountsAsync(null);
        Assert.Equal((before.Free - 1, before.Reserved + 1, before.Available), (after.Free, after.Reserved, after.Available));
        var row = (await rooms.GetListAsync(new(ReservedOnly: true, PageSize: 200))).Items.Single(r => r.Id == free[0].Id);
        Assert.Equal(reserved.Value, row.ReservationId);
    }

    [Fact]
    public async Task Room_list_shows_who_is_staying()
    {
        using var sp = await LoginAsync();
        var data = Data(sp);
        var stay = data.Occupancies.Find(o => o.IsActive).First();
        var tenant = data.Tenants.GetById(stay.TenantId)!;
        var rooms = (await Get<IRoomService>(sp).GetListAsync(new(Search: tenant.Phone, PageSize: 200))).Items;
        var row = rooms.Single(r => r.Id == stay.RoomId);
        Assert.Equal((stay.Id, tenant.FullName, tenant.Phone), (row.OccupancyId, row.TenantName, row.TenantPhone));
    }

    // ───────────── Nhân viên ─────────────

    [Fact]
    public async Task New_account_can_sign_in_at_once_with_its_role()
    {
        using var sp = await LoginAsync();
        var users = Get<IUserAdminService>(sp);
        var property = Data(sp).Properties.GetAll()[0].Id;
        var input = new UserInput("Lê Thị Kế", "ke.toan@example.test", "0912345678", "Kế toán", UserRole.Accountant, []);
        Assert.False((await users.CreateAsync(input, "yeu", "yeu")).Success);
        Assert.False((await users.CreateAsync(input with { Role = UserRole.Owner }, "MatKhau123", "MatKhau123")).Success);
        Assert.False((await users.CreateAsync(input with { Role = UserRole.Staff }, "MatKhau123", "MatKhau123")).Success);
        var created = await users.CreateAsync(input, "MatKhau123", "MatKhau123");
        Assert.True(created.Success, created.ErrorSummary);

        Assert.False((await users.AssignRoleAsync(created.Value, UserRole.Manager, [])).Success);
        Assert.True((await users.AssignRoleAsync(created.Value, UserRole.Manager, [property])).Success);
        var row = (await users.GetUsersAsync("ke.toan", null, null)).Single();
        Assert.Equal((UserRole.Manager, UserStatus.Active), (row.Role, row.Status));
        Assert.Equal([property], row.AllowedPropertyIds);

        var auth = Get<IAuthService>(sp);
        await auth.LogoutAsync();
        Assert.True((await auth.LoginAsync("ke.toan@example.test", "MatKhau123")).Success);
    }

    [Fact]
    public async Task Admin_cannot_hand_out_the_admin_role_or_change_the_owner()
    {
        using var sp = await LoginAsync(UserRole.Admin);
        var users = Get<IUserAdminService>(sp);
        var all = await users.GetUsersAsync(null, null, null);
        var staff = all.First(u => u.Role == UserRole.Staff);
        Assert.False((await users.AssignRoleAsync(staff.Id, UserRole.Admin, [])).Success);
        Assert.False((await users.AssignRoleAsync(all.First(u => u.Role == UserRole.Owner).Id, UserRole.Staff, [1])).Success);
        Assert.False((await users.AssignRoleAsync(all.First(u => u.IsCurrentUser).Id, UserRole.Staff, [1])).Success);
        Assert.True((await users.AssignRoleAsync(staff.Id, UserRole.Accountant, [])).Success);
    }
}
