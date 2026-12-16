using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Tests;

public class BillingMonthTests
{
    [Fact]
    public void Previous_of_January_is_December_of_previous_year()
    {
        Assert.Equal(new BillingMonth(2025, 12), new BillingMonth(2026, 1).Previous);
    }

    [Fact]
    public void Range_is_inclusive_and_ordered()
    {
        var months = BillingMonth.Range(new BillingMonth(2026, 11), new BillingMonth(2027, 2)).ToList();
        Assert.Equal(["11/2026", "12/2026", "01/2027", "02/2027"], months.Select(m => m.ToString()));
    }

    [Fact]
    public void Invalid_month_is_rejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BillingMonth(2026, 13));
    }
}

public class BillingCalculatorTests
{
    private static ResolvedPrices Prices(decimal rent = 3_000_000, decimal service = 100_000, decimal internet = 50_000, params FeeDefinition[] fees) =>
        new(rent, "test", 4_000, 25_000, "test", service, "test", internet, 0, 0, fees, "test");

    [Fact]
    public void Reproduces_website_example_total_3655000_with_monthly_fee()
    {
        // Ví dụ đã kiểm thử trên website (mục 8.3 của đặc tả).
        var fee = new FeeDefinition { Key = "other", Name = "Phí khác", Amount = 30_000, Cycle = FeeCycle.Monthly };
        var result = BillingCalculator.Calculate(new BillingInput(
            new BillingMonth(2026, 10), Prices(fees: fee), new DateOnly(2026, 1, 1), null,
            new MeterUsage(100, 200), new MeterUsage(10, 13), 1));

        Assert.Equal(3_655_000m, result.Total);
        Assert.Equal(400_000m, result.AmountOf(InvoiceItemKind.Electricity));
        Assert.Equal(75_000m, result.AmountOf(InvoiceItemKind.Water));
    }

    [Fact]
    public void One_time_fee_is_charged_once_and_not_repeated_in_later_periods()
    {
        var fee = new FeeDefinition { Key = "card", Name = "Phí làm thẻ", Amount = 30_000, Cycle = FeeCycle.OneTime };
        var charged = new HashSet<string>();
        var first = BillingCalculator.Calculate(new BillingInput(new BillingMonth(2026, 9), Prices(fees: fee), new DateOnly(2026, 9, 1), null,
            new MeterUsage(0, 0), new MeterUsage(0, 0), 1, ChargedOneTimeFeeKeys: charged));
        Assert.Equal(30_000m, first.AmountOf(InvoiceItemKind.OneTimeFee));

        charged.Add("card");
        var second = BillingCalculator.Calculate(new BillingInput(new BillingMonth(2026, 10), Prices(fees: fee), new DateOnly(2026, 9, 1), null,
            new MeterUsage(0, 0), new MeterUsage(0, 0), 1, ChargedOneTimeFeeKeys: charged));
        Assert.Equal(0m, second.AmountOf(InvoiceItemKind.OneTimeFee));
        Assert.Contains(second.Notes, n => n.Contains("phí một lần"));
    }

    [Fact]
    public void First_month_rent_is_prorated_by_days_stayed()
    {
        var result = BillingCalculator.Calculate(new BillingInput(new BillingMonth(2026, 10), Prices(rent: 3_100_000, service: 0, internet: 0),
            new DateOnly(2026, 10, 17), null, null, null, 1));
        // 15/31 ngày × 3.100.000 = 1.500.000
        Assert.Equal(1_500_000m, result.AmountOf(InvoiceItemKind.Rent));
        Assert.True(result.IsProrated);
    }

    [Fact]
    public void Per_person_and_per_quantity_fees_use_counts()
    {
        var perPerson = new FeeDefinition { Key = "pp", Name = "Vệ sinh", Amount = 30_000, Basis = FeeBasis.PerPerson };
        var parking = new FeeDefinition { Key = "xe", Name = "Gửi xe", Amount = 100_000, Basis = FeeBasis.PerQuantity };
        var result = BillingCalculator.Calculate(new BillingInput(new BillingMonth(2026, 10), Prices(0, 0, 0, perPerson, parking),
            new DateOnly(2026, 1, 1), null, null, null, OccupantCount: 3, FeeQuantities: new Dictionary<string, decimal> { ["xe"] = 2 }));
        Assert.Equal(90_000m + 200_000m, result.AmountOf(InvoiceItemKind.ExtraFee));
    }

    [Fact]
    public void Discount_is_negative_and_total_never_below_zero()
    {
        var result = BillingCalculator.Calculate(new BillingInput(new BillingMonth(2026, 10), Prices(rent: 100_000, service: 0, internet: 0),
            new DateOnly(2026, 1, 1), null, null, null, 1, ManualCharges: [new ManualCharge(InvoiceItemKind.Discount, "Giảm", 500_000)]));
        Assert.Equal(-500_000m, result.AmountOf(InvoiceItemKind.Discount));
        Assert.Equal(0m, result.Total);
    }

    [Fact]
    public void Contract_fixed_utility_prices_override_property_tariff_only_when_flagged()
    {
        var room = new Room { Code = "A1", MonthlyRent = 3_000_000 };
        var tariff = new PropertyTariff { EffectiveFrom = new DateOnly(2026, 1, 1), Prices = new TariffSet { ElectricityPrice = 4_000, WaterPrice = 25_000 } };
        var terms = new ContractVersion { VersionNo = 1, MonthlyRent = 2_800_000, ElectricityPrice = 3_500, WaterPrice = 20_000 };

        var notFixed = TariffResolver.Resolve(room, tariff, terms, "HDT-1");
        Assert.Equal(2_800_000m, notFixed.MonthlyRent);
        Assert.Equal(4_000m, notFixed.ElectricityPrice);

        terms.FixUtilityPrices = true;
        var fixedPrices = TariffResolver.Resolve(room, tariff, terms, "HDT-1");
        Assert.Equal(3_500m, fixedPrices.ElectricityPrice);
        Assert.Equal(20_000m, fixedPrices.WaterPrice);
    }

    [Fact]
    public void Effective_tariff_respects_effective_date_so_history_is_preserved()
    {
        var tariffs = new[]
        {
            new PropertyTariff { Id = 1, EffectiveFrom = new DateOnly(2026, 1, 1), Prices = new TariffSet { ElectricityPrice = 3_800 } },
            new PropertyTariff { Id = 2, EffectiveFrom = new DateOnly(2026, 6, 1), Prices = new TariffSet { ElectricityPrice = 4_000 } },
            new PropertyTariff { Id = 3, EffectiveFrom = new DateOnly(2026, 11, 1), Prices = new TariffSet { ElectricityPrice = 4_200 }, IsCancelled = true },
        };
        Assert.Equal(3_800m, TariffResolver.EffectiveTariff(tariffs, new DateOnly(2026, 5, 31))!.Prices.ElectricityPrice);
        Assert.Equal(4_000m, TariffResolver.EffectiveTariff(tariffs, new DateOnly(2026, 6, 1))!.Prices.ElectricityPrice);
        Assert.Equal(4_000m, TariffResolver.EffectiveTariff(tariffs, new DateOnly(2026, 12, 1))!.Prices.ElectricityPrice);
    }
}

public class ContractRulesTests
{
    [Theory]
    [InlineData("2026-10-01", 3, "2026-12-31")] // ca kiểm thử website
    [InlineData("2026-10-15", 12, "2027-10-14")]
    [InlineData("2027-01-31", 1, "2027-02-28")]
    [InlineData("2028-01-31", 1, "2028-02-29")]
    [InlineData("2028-01-29", 1, "2028-02-28")]
    [InlineData("2027-03-31", 1, "2027-04-30")]
    [InlineData("2026-08-30", 6, "2027-02-28")]
    public void End_date_handles_month_ends_and_leap_years(string start, int months, string expected)
    {
        Assert.Equal(DateOnly.Parse(expected), ContractRules.EndDate(DateOnly.Parse(start), months));
    }

    [Fact]
    public void Display_status_distinguishes_expiring_and_expired()
    {
        var contract = new Contract { Status = ContractStatus.Active, Versions = [new ContractVersion { VersionNo = 1, StartDate = new DateOnly(2026, 1, 1), EndDate = new DateOnly(2026, 11, 1) }] };
        Assert.Equal(ContractDisplayStatus.ExpiringSoon, ContractRules.DisplayStatus(contract, new DateOnly(2026, 10, 15)));
        Assert.Equal(ContractDisplayStatus.Active, ContractRules.DisplayStatus(contract, new DateOnly(2026, 9, 1)));
        Assert.Equal(ContractDisplayStatus.Expired, ContractRules.DisplayStatus(contract, new DateOnly(2026, 11, 2)));
    }

    [Fact]
    public void Renewal_keeps_previous_version_terms()
    {
        var v1 = new ContractVersion { VersionNo = 1, EffectiveFrom = new DateOnly(2026, 1, 1), StartDate = new DateOnly(2026, 1, 1), EndDate = new DateOnly(2026, 12, 31), MonthlyRent = 3_000_000 };
        var v2 = v1.CloneAs(2, ContractVersionKind.Renewal);
        v2.EffectiveFrom = new DateOnly(2027, 1, 1);
        v2.EndDate = new DateOnly(2027, 12, 31);
        v2.MonthlyRent = 3_200_000;
        var contract = new Contract { Versions = [v1, v2] };

        Assert.Equal(3_000_000m, contract.VersionAt(new DateOnly(2026, 6, 1)).MonthlyRent);
        Assert.Equal(3_200_000m, contract.VersionAt(new DateOnly(2027, 2, 1)).MonthlyRent);
        Assert.Equal(new DateOnly(2027, 12, 31), contract.EndDate);
        Assert.Equal(new DateOnly(2026, 1, 1), contract.StartDate);
    }
}

public class InvoiceAndLedgerTests
{
    private static Invoice NewInvoice(int id, decimal total, DateOnly due, InvoiceStatus status = InvoiceStatus.Issued, BillingMonth? period = null) => new()
    {
        Id = id, Status = status, DueDate = due, Period = period ?? new BillingMonth(2026, 10),
        Items = [new InvoiceItem { Kind = InvoiceItemKind.Rent, Amount = total }]
    };

    private static Payment Pay(decimal amount, params (int Invoice, decimal Amount)[] allocations) => new()
    {
        Amount = amount, Status = PaymentStatus.Completed, ReceivedAt = new DateTime(2026, 10, 5),
        Allocations = allocations.Select(a => new PaymentAllocation { InvoiceId = a.Invoice, Amount = a.Amount }).ToList()
    };

    [Fact]
    public void Status_is_derived_from_payments_and_due_date()
    {
        var today = new DateOnly(2026, 10, 15);
        var inv = NewInvoice(1, 1_000_000, new DateOnly(2026, 10, 20));
        Assert.Equal(InvoiceDisplayStatus.Pending, InvoiceRules.DisplayStatus(inv, 0, today));
        Assert.Equal(InvoiceDisplayStatus.PartiallyPaid, InvoiceRules.DisplayStatus(inv, 400_000, today));
        Assert.Equal(InvoiceDisplayStatus.Paid, InvoiceRules.DisplayStatus(inv, 1_000_000, today));
        Assert.Equal(InvoiceDisplayStatus.Overdue, InvoiceRules.DisplayStatus(inv, 400_000, new DateOnly(2026, 11, 30)));
    }

    [Fact]
    public void Overdue_invoice_is_never_auto_cancelled()
    {
        var inv = NewInvoice(1, 1_000_000, new DateOnly(2026, 1, 1));
        Assert.Equal(InvoiceDisplayStatus.Overdue, InvoiceRules.DisplayStatus(inv, 0, new DateOnly(2026, 12, 31)));
    }

    [Fact]
    public void Cancelled_invoice_is_never_shown_as_pending_and_has_no_receivable()
    {
        var inv = NewInvoice(1, 1_000_000, new DateOnly(2026, 12, 1), InvoiceStatus.Cancelled);
        var ledger = new LedgerIndex([]);
        Assert.Equal(InvoiceDisplayStatus.Cancelled, ledger.StatusOf(inv, new DateOnly(2026, 10, 1)));
        Assert.Equal(0m, ledger.Outstanding(inv));
    }

    [Fact]
    public void Outstanding_subtracts_valid_allocations_and_ignores_voided_payments()
    {
        var inv = NewInvoice(7, 3_000_000, new DateOnly(2026, 10, 20));
        var voided = Pay(1_000_000, (7, 1_000_000));
        voided.Status = PaymentStatus.Voided;
        var ledger = new LedgerIndex([Pay(1_200_000, (7, 1_200_000)), voided]);
        Assert.Equal(1_800_000m, ledger.Outstanding(inv));
        Assert.Equal(1_200_000m, ledger.Collected(inv));
    }

    [Fact]
    public void Paid_through_is_computed_from_settled_periods_not_from_click_count()
    {
        var sep = NewInvoice(1, 1_000_000, new DateOnly(2026, 9, 15), period: new BillingMonth(2026, 9));
        var oct = NewInvoice(2, 1_000_000, new DateOnly(2026, 10, 15), period: new BillingMonth(2026, 10));
        var invoices = new[] { sep, oct };

        var onlySeptember = new LedgerIndex([Pay(1_000_000, (1, 1_000_000))]);
        Assert.Equal(new DateOnly(2026, 9, 30), OccupancyRules.PaidThrough(invoices, onlySeptember));

        // Dù có ghi nhận thêm thanh toán cho kỳ đã đủ, kết quả không “cộng thêm tháng”.
        var duplicated = new LedgerIndex([Pay(1_000_000, (1, 1_000_000)), Pay(1_000_000, (1, 1_000_000))]);
        Assert.Equal(new DateOnly(2026, 9, 30), OccupancyRules.PaidThrough(invoices, duplicated));

        var both = new LedgerIndex([Pay(2_000_000, (1, 1_000_000), (2, 1_000_000))]);
        Assert.Equal(new DateOnly(2026, 10, 31), OccupancyRules.PaidThrough(invoices, both));
    }

    [Fact]
    public void Deposits_are_not_counted_as_revenue()
    {
        var invoices = new[] { NewInvoice(1, 3_000_000, new DateOnly(2026, 10, 15)) };
        var deposits = new[] { new DepositTransaction { Type = DepositTxnType.Received, Amount = 3_000_000 } };
        Assert.Equal(3_000_000m, FinanceMetrics.Revenue(invoices, new BillingMonth(2026, 10), new BillingMonth(2026, 10)));
        Assert.Equal(3_000_000m, FinanceMetrics.DepositsHeld(deposits));
    }

    [Fact]
    public void Deposit_offset_is_not_cash_inflow()
    {
        var offset = new Payment { Amount = 500_000, Method = PaymentMethod.DepositOffset, ReceivedAt = new DateTime(2026, 10, 2) };
        var cash = new Payment { Amount = 700_000, Method = PaymentMethod.Cash, ReceivedAt = new DateTime(2026, 10, 3) };
        Assert.Equal(700_000m, FinanceMetrics.CashInflow([offset, cash], new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31)));
    }
}

public class OperationsRulesTests
{
    [Fact]
    public void Ticket_inference_matches_website_behaviour_for_water_outage()
    {
        var (category, priority) = SlaRules.Infer("AUDIT Desktop mat nuoc", null);
        Assert.Equal(TicketCategory.Plumbing, category);
        Assert.Equal(TicketPriority.Urgent, priority);
    }

    [Fact]
    public void Word_phong_is_not_mistaken_for_plumbing()
    {
        var (category, _) = SlaRules.Infer("Cửa sổ phòng không đóng kín", null);
        Assert.Equal(TicketCategory.Furniture, category);
    }

    [Fact]
    public void Ticket_workflow_blocks_invalid_transitions_and_allows_reopen()
    {
        Assert.True(TicketWorkflow.CanTransition(TicketStatus.New, TicketStatus.Acknowledged));
        Assert.False(TicketWorkflow.CanTransition(TicketStatus.Closed, TicketStatus.InProgress));
        Assert.True(TicketWorkflow.CanReopen(TicketStatus.Closed));
        Assert.False(TicketWorkflow.CanReopen(TicketStatus.InProgress));
    }

    [Fact]
    public void Sla_hours_match_specification()
    {
        Assert.Equal(4, SlaRules.For(TicketPriority.Urgent).TotalHours);
        Assert.Equal(12, SlaRules.For(TicketPriority.High).TotalHours);
        Assert.Equal(48, SlaRules.For(TicketPriority.Normal).TotalHours);
        Assert.Equal(96, SlaRules.For(TicketPriority.Low).TotalHours);
    }

    [Fact]
    public void Consumption_anomaly_uses_average_of_last_three_periods()
    {
        Assert.True(ConsumptionRules.IsAnomaly(300, [100, 110, 120], 1.5m, 20));
        Assert.False(ConsumptionRules.IsAnomaly(150, [100, 110, 120], 1.5m, 20));
        Assert.False(ConsumptionRules.IsAnomaly(15, [5, 5, 5], 1.5m, 20));
    }

    [Fact]
    public void Status_mapper_has_single_label_for_cancelled_invoice()
    {
        Assert.Equal("Đã hủy", StatusMapper.Map(InvoiceDisplayStatus.Cancelled).Label);
        Assert.Equal(StatusMapper.Map(InvoiceDisplayStatus.Paid), StatusMapper.MapAny(InvoiceDisplayStatus.Paid));
    }

    [Fact]
    public void Text_search_ignores_vietnamese_diacritics()
    {
        Assert.True(TextSearch.Matches("nguyen an", "Nguyễn Văn An"));
        Assert.True(TextSearch.Matches("dang", "Đặng Ngọc Hân"));
        Assert.False(TextSearch.Matches("lotus", "Riverside"));
    }
}
