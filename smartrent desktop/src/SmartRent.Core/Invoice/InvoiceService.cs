using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Hóa đơn &amp; công nợ. Trạng thái thanh toán SUY RA từ giao dịch hợp lệ: chuyển sang đã thanh toán là ghi một phiếu thu,
/// chuyển ngược lại là hủy phiếu thu. Khoản đã phát hành bất biến — chỉ điều chỉnh có lý do; không tự hủy hóa đơn quá hạn.
/// Công nợ = Σ tổng hợp lệ − Σ phân bổ hợp lệ.
/// </summary>
public sealed class InvoiceService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), IInvoiceService
{
    private IEnumerable<Invoice> InScopeInvoices(DtoMapper rm, int? propertyId)
    {
        var scope = ScopedPropertyIds(propertyId);
        return rm.Invoices.Find(i => scope.Contains(i.PropertyId) && i.Status != InvoiceStatus.Draft);
    }

    private static bool Matches(InvoiceRow r, string filter) => filter switch
    {
        "unpaid" => r.Outstanding > 0,
        "all" or "" => true,
        _ => Enum.TryParse<InvoiceDisplayStatus>(filter, out var s) && r.Status == s
    };

    public async Task<PagedResult<InvoiceRow>> GetListAsync(InvoiceQuery q, CancellationToken ct = default)
    {
        if (Data is IPageRepository sql)
        {
            var mapper = Mapper();
            return await QueryPage<InvoiceRow>(sql, q, ids =>
                Data.Invoices.Find(i => ids.Contains(i.Id)).Select(i => (i.Id, mapper.ToRow(i))), ct);
        }
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Mapper();
            var rows = InScopeInvoices(rm, q.PropertyId)
                .Where(i => q.Period is null || i.Period == q.Period)
                .Where(i => q.TenantId is null || i.TenantId == q.TenantId)
                .Select(rm.ToRow)
                .Where(r => Matches(r, q.Filter))
                .Where(r => TextSearch.Matches(q.Search, r.Code, r.TenantName, r.RoomCode, r.PropertyName));
            rows = (q.SortBy, q.Descending) switch
            {
                ("Due", false) => rows.OrderBy(r => r.DueDate),
                ("Due", true) => rows.OrderByDescending(r => r.DueDate),
                ("Total", false) => rows.OrderBy(r => r.Total),
                ("Total", true) => rows.OrderByDescending(r => r.Total),
                ("Outstanding", false) => rows.OrderBy(r => r.Outstanding),
                ("Outstanding", true) => rows.OrderByDescending(r => r.Outstanding),
                ("Period", false) => rows.OrderBy(r => r.Period).ThenBy(r => r.RoomCode),
                ("Period", true) => rows.OrderByDescending(r => r.Period).ThenBy(r => r.RoomCode),
                ("Tenant", false) => rows.OrderBy(r => r.TenantName),
                ("Tenant", true) => rows.OrderByDescending(r => r.TenantName),
                ("Code", false) => rows.OrderBy(r => r.Code),
                ("Code", true) => rows.OrderByDescending(r => r.Code),
                _ => rows.OrderByDescending(r => r.Status == InvoiceDisplayStatus.Overdue).ThenByDescending(r => r.Period).ThenBy(r => r.DueDate).ThenBy(r => r.RoomCode)
            };
            return Page(rows, q.PageIndex, q.PageSize);
        });
    }

    public async Task<InvoiceCounts> GetCountsAsync(int? propertyId, BillingMonth? period, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.3);
        if (Data is IPageRepository sql)
            return await sql.InvoiceCountsAsync(ScopedPropertyIds(propertyId).ToArray(), period, Today, ct);
        return Data.Read(() =>
        {
            var rm = Mapper();
            var invoices = InScopeInvoices(rm, propertyId).Where(i => period is null || i.Period == period).ToList();
            var rows = invoices.Select(rm.ToRow).ToList();
            int C(InvoiceDisplayStatus s) => rows.Count(r => r.Status == s);
            return new InvoiceCounts(rows.Count, C(InvoiceDisplayStatus.Pending), C(InvoiceDisplayStatus.PartiallyPaid), C(InvoiceDisplayStatus.Overdue),
                C(InvoiceDisplayStatus.Paid), C(InvoiceDisplayStatus.Cancelled),
                invoices.Where(i => i.IsReceivable).Sum(i => i.Total), invoices.Sum(rm.Ledger.Collected),
                FinanceMetrics.Outstanding(invoices, rm.Ledger), FinanceMetrics.OverdueAmount(invoices, rm.Ledger, Today));
        });
    }

    public async Task<InvoiceDetail?> GetDetailAsync(int id, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Mapper();
            var invoice = rm.Invoices.GetById(id);
            if (invoice is null || !InScope(invoice.PropertyId)) return null;
            var row = rm.ToRow(invoice);
            var tenant = rm.Tenants[invoice.TenantId];
            var room = rm.Rooms[invoice.RoomId];
            var paid = rm.Ledger.PaidFor(id);
            var payments = (Data is IPageRepository sql ? sql.PaymentsFor(id) : rm.Payments.GetAll().Where(p => p.Allocations.Any(a => a.InvoiceId == id))).OrderByDescending(p => p.ReceivedAt).Select(rm.ToRow).ToList();
            var contract = invoice.ContractId is { } cid && rm.Contracts.TryGetValue(cid, out var c) ? c.Code : null;
            return new InvoiceDetail
            {
                Invoice = Clone(invoice), Row = row, TenantPhone = tenant.Phone, TenantEmail = tenant.Email, RoomName = room.DisplayName,
                PropertyAddress = rm.Properties[invoice.PropertyId].FullAddress, ContractCode = contract, Payments = payments,
                Activities = Data.Audit.Find(a => a.EntityKind == EntityKind.Invoice && a.EntityId == id).OrderByDescending(a => a.At).Select(AuditService.ToItem).ToList(),
                DaysOverdue = row.DaysOverdue(Today),
                CanRecordPayment = User.Can(Permission.RecordPayments) && invoice.IsReceivable && row.Outstanding > 0,
                CanAdjust = User.Can(Permission.AdjustInvoices) && invoice.IsReceivable,
                CanCancel = User.Can(Permission.CancelInvoices) && invoice.IsReceivable && paid == 0,
                CancelBlockReason = !invoice.IsReceivable ? "Hóa đơn đã hủy." : paid > 0 ? $"Đã có giao dịch {Money.Format(paid)} — hủy giao dịch trước khi hủy hóa đơn." : null
            };
        });
    }

    private static Invoice Clone(Invoice i) => new()
    {
        Id = i.Id, Code = i.Code, PropertyId = i.PropertyId, RoomId = i.RoomId, TenantId = i.TenantId, OccupancyId = i.OccupancyId, ContractId = i.ContractId,
        Period = i.Period, IssueDate = i.IssueDate, DueDate = i.DueDate, Status = i.Status, Items = i.Items.Select(x => x.Clone()).ToList(),
        Adjustments = i.Adjustments.Select(a => new InvoiceAdjustment { Id = a.Id, CreatedAt = a.CreatedAt, CreatedBy = a.CreatedBy, Amount = a.Amount, Reason = a.Reason, Description = a.Description }).ToList(),
        CreatedAt = i.CreatedAt, CreatedBy = i.CreatedBy, IssuedAt = i.IssuedAt, CancelledAt = i.CancelledAt, CancelledBy = i.CancelledBy, CancelReason = i.CancelReason,
        LastReminderAt = i.LastReminderAt, ReminderCount = i.ReminderCount, Note = i.Note, IsSettlement = i.IsSettlement
    };

    public async Task<OperationResult> AdjustAsync(int id, decimal amount, string description, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.AdjustInvoices) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var invoice = Data.Invoices.GetById(id);
        if (invoice is null || !InScope(invoice.PropertyId)) return OperationResult.Fail("Không tìm thấy hóa đơn.");
        if (!invoice.IsReceivable) return OperationResult.Fail("Hóa đơn đã hủy — không điều chỉnh.");
        if (amount == 0) return OperationResult.Fail("Amount", "Số tiền điều chỉnh phải khác 0.");
        if (Validators.Text(description, "nội dung điều chỉnh", 200) is { } d) return OperationResult.Fail("Description", d);
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return OperationResult.Fail("Reason", "Vui lòng ghi lý do (ít nhất 5 ký tự).");
        var paid = Mapper().Ledger.PaidFor(id);
        var newTotal = invoice.Subtotal + invoice.AdjustmentTotal + amount;
        if (newTotal < 0) return OperationResult.Fail("Amount", "Điều chỉnh làm tổng hóa đơn âm.");
        if (newTotal < paid) return OperationResult.Fail("Amount", $"Đã thu {Money.Format(paid)} — không giảm thấp hơn số đã thu (hủy bớt giao dịch hoặc hoàn tiền trước).");
        var before = invoice.Total;
        Data.Write(() =>
        {
            invoice.Adjustments.Add(new InvoiceAdjustment { Amount = amount, Description = description.Trim(), Reason = reason.Trim(), CreatedAt = Now, CreatedBy = User.ActorName });
            Audit(amount < 0 ? "Điều chỉnh giảm hóa đơn" : "Điều chỉnh tăng hóa đơn", EntityKind.Invoice, id, invoice.Code, description.Trim(), invoice.PropertyId,
                reason, Money.Format(before), Money.Format(invoice.Total));
        }, EntityKind.Invoice);
        return OperationResult.Ok($"Đã điều chỉnh {invoice.Code}: {Money.Format(before)} → {Money.Format(invoice.Total)}.");
    }

    private static bool HasReason(string? reason) => reason?.Trim().Length >= 5;

    private List<Payment> ValidPayments(int invoiceId) =>
        (Data is IPageRepository sql ? sql.PaymentsFor(invoiceId) : Data.Payments.GetAll().Where(p => p.Allocations.Any(a => a.InvoiceId == invoiceId)))
            .Select(p => Data.Payments.GetById(p.Id)!).Where(p => p.IsValid).ToList();

    private OperationResult? PaymentBlock(List<Payment> payments) =>
        Require(Permission.VoidPayments) ?? (payments.Any(p => p.PropertyId is { } id && !InScope(id))
            ? OperationResult.Fail("Có phiếu thu thuộc cơ sở ngoài phạm vi được phân quyền.") : null);

    public async Task<OperationResult> MarkUnpaidAsync(int id, string reason, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        var invoice = Data.Invoices.GetById(id);
        if (invoice is null || !InScope(invoice.PropertyId)) return OperationResult.Fail("Không tìm thấy hóa đơn.");
        if (!invoice.IsReceivable) return OperationResult.Fail("Hóa đơn đã hủy — dùng khôi phục hóa đơn.");
        var payments = ValidPayments(id);
        if (payments.Count == 0) return OperationResult.Fail("Hóa đơn chưa có phiếu thu nào.");
        if (PaymentBlock(payments) is { } block) return block;
        if (!HasReason(reason)) return OperationResult.Fail("Reason", "Vui lòng ghi lý do (ít nhất 5 ký tự).");
        Data.Write(() =>
        {
            foreach (var payment in payments) VoidPayment(payment, reason);
            Audit("Chuyển về chưa thanh toán", EntityKind.Invoice, id, invoice.Code,
                $"Hủy phiếu thu {string.Join(", ", payments.Select(p => p.Code))}", invoice.PropertyId, reason);
        }, EntityKind.Invoice, EntityKind.Payment, EntityKind.Deposit);
        return OperationResult.Ok($"{invoice.Code} đã về chưa thanh toán, hủy {payments.Count} phiếu thu.");
    }

    private void VoidPayment(Payment payment, string reason)
    {
        PaymentService.Void(Data, payment, reason, Now, User.ActorName);
        Audit("Hủy giao dịch", EntityKind.Payment, payment.Id, payment.Code, $"Hủy {Money.Format(payment.Amount)} — công nợ các hóa đơn được khôi phục", payment.PropertyId, reason);
    }

    public async Task<OperationResult> RestoreAsync(int id, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.CancelInvoices) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var invoice = Data.Invoices.GetById(id);
        if (invoice is null || !InScope(invoice.PropertyId)) return OperationResult.Fail("Không tìm thấy hóa đơn.");
        if (invoice.Status != InvoiceStatus.Cancelled) return OperationResult.Fail("Chỉ khôi phục được hóa đơn đã hủy.");
        if (!HasReason(reason)) return OperationResult.Fail("Reason", "Vui lòng ghi lý do khôi phục (ít nhất 5 ký tự).");
        if (RestoreBlock(invoice) is { } block) return OperationResult.Fail(block);
        Data.Write(() =>
        {
            invoice.Status = InvoiceStatus.Issued;
            invoice.CancelledAt = null;
            invoice.CancelledBy = null;
            invoice.CancelReason = null;
            Audit("Khôi phục hóa đơn", EntityKind.Invoice, id, invoice.Code, $"Tính lại {Money.Format(invoice.Total)} vào công nợ", invoice.PropertyId, reason);
        }, EntityKind.Invoice);
        return OperationResult.Ok($"Đã khôi phục {invoice.Code}, trạng thái chưa thanh toán.");
    }

    /// <summary>Sau khi hủy, kỳ đó có thể đã được lập hóa đơn khác hoặc sửa chỉ số; khi ấy bản cũ không còn đúng để dùng lại.</summary>
    private string? RestoreBlock(Invoice invoice)
    {
        var others = Data.Invoices.Find(i => i.OccupancyId == invoice.OccupancyId && i.Id != invoice.Id && i.Status == InvoiceStatus.Issued);
        if (others.FirstOrDefault(i => i.IsSettlement == invoice.IsSettlement && (i.IsSettlement || i.Period == invoice.Period)) is { } other)
            return invoice.IsSettlement ? $"Đợt thuê đã có hóa đơn quyết toán {other.Code}." : $"Kỳ {invoice.Period} đã có hóa đơn {other.Code} — không khôi phục để tránh thu trùng.";
        var charged = others.SelectMany(i => i.Items).Where(i => i.Kind == InvoiceItemKind.OneTimeFee).Select(i => i.SourceFeeKey).OfType<string>().ToHashSet();
        if (invoice.Items.FirstOrDefault(i => i.Kind == InvoiceItemKind.OneTimeFee && i.SourceFeeKey != null && charged.Contains(i.SourceFeeKey)) is { } fee)
            return $"“{fee.Description}” đã thu ở hóa đơn khác — lập hóa đơn mới ở Tính tiền phòng.";
        if (invoice.IsSettlement) return null;
        if (UtilityRules.IsLocked(Data, invoice.PropertyId, invoice.Period)) return $"Kỳ {invoice.Period} đã chốt.";
        foreach (var (kind, meter) in new[] { (InvoiceItemKind.Electricity, MeterKind.Electricity), (InvoiceItemKind.Water, MeterKind.Water) })
            if (invoice.Items.FirstOrDefault(i => i.Kind == kind)?.MeterReadings() is { } old
                && !Data.Readings.Exists(r => r.RoomId == invoice.RoomId && r.Kind == meter && r.Period == invoice.Period && r.CurrentValue == old.Current))
                return "Chỉ số điện nước đã sửa sau khi hủy — lập hóa đơn mới ở Tính tiền phòng.";
        return null;
    }

    public async Task<OperationResult> CancelAsync(int id, string reason, bool voidPayments = false, CancellationToken ct = default)
    {
        if (Require(Permission.CancelInvoices) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var invoice = Data.Invoices.GetById(id);
        if (invoice is null || !InScope(invoice.PropertyId)) return OperationResult.Fail("Không tìm thấy hóa đơn.");
        if (invoice.Status == InvoiceStatus.Cancelled) return OperationResult.Fail("Hóa đơn đã hủy trước đó.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return OperationResult.Fail("Reason", "Vui lòng ghi lý do hủy (ít nhất 5 ký tự).");
        var paid = Mapper().Ledger.PaidFor(id);
        if (paid > 0 && !voidPayments) return OperationResult.Fail($"Hóa đơn đã có giao dịch {Money.Format(paid)} — hủy giao dịch trước.");
        var payments = paid > 0 ? ValidPayments(id) : [];
        if (payments.Count > 0 && PaymentBlock(payments) is { } block) return block;
        Data.Write(() =>
        {
            foreach (var payment in payments) VoidPayment(payment, reason);
            invoice.Status = InvoiceStatus.Cancelled;
            invoice.CancelledAt = Now;
            invoice.CancelledBy = User.ActorName;
            invoice.CancelReason = reason.Trim();
            Audit("Hủy hóa đơn", EntityKind.Invoice, id, invoice.Code, $"Hủy hóa đơn {Money.Format(invoice.Total)} — không còn tính vào công nợ", invoice.PropertyId, reason);
        }, EntityKind.Invoice, EntityKind.Payment, EntityKind.Deposit);
        return OperationResult.Ok($"Đã hủy {invoice.Code}{(payments.Count > 0 ? $" và {payments.Count} phiếu thu" : "")}. Có thể lập lại hóa đơn đúng cho kỳ này ở Tính tiền phòng.");
    }

    public async Task<OperationResult> RemindAsync(int id, CancellationToken ct = default)
    {
        if (Require(Permission.RecordPayments) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.6);
        var invoice = Data.Invoices.GetById(id);
        if (invoice is null || !InScope(invoice.PropertyId)) return OperationResult.Fail("Không tìm thấy hóa đơn.");
        if (!invoice.IsReceivable || Mapper().Ledger.Outstanding(invoice) == 0) return OperationResult.Fail("Hóa đơn không còn nợ.");
        if (invoice.LastReminderAt is { } last && Now - last < TimeSpan.FromHours(12)) return OperationResult.Fail($"Đã nhắc lúc {DateFormats.DateTime(last)} — chờ ít nhất 12 giờ trước khi nhắc lại.");
        Data.Write(() =>
        {
            invoice.LastReminderAt = Now;
            invoice.ReminderCount++;
            Audit("Tạo nhắc thanh toán (mô phỏng)", EntityKind.Invoice, id, invoice.Code, $"Lần nhắc thứ {invoice.ReminderCount} — không gửi email/SMS thật", invoice.PropertyId);
        }, EntityKind.Invoice);
        return OperationResult.Ok($"Đã ghi nhận nhắc thanh toán lần {invoice.ReminderCount} (mô phỏng — chưa gửi email/SMS thật).");
    }

    public InvoicePrintHeader GetPrintHeader()
    {
        var o = Data.Settings.Organization;
        var bank = string.IsNullOrWhiteSpace(o.BankAccount) ? null : $"{o.BankName} · STK {o.BankAccount} · {o.BankAccountName}";
        return new InvoicePrintHeader(string.IsNullOrWhiteSpace(o.LegalName) ? "SmartRent" : o.LegalName, o.Address, o.Phone, o.TaxCode, bank);
    }

    public async Task<IReadOnlyList<DebtRow>> GetDebtAsync(string groupBy, int? propertyId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Mapper();
            var open = InScopeInvoices(rm, propertyId).Where(i => rm.Ledger.Outstanding(i) > 0).ToList();
            IEnumerable<IGrouping<int, Invoice>> groups = groupBy switch
            {
                "room" => open.GroupBy(i => i.RoomId),
                "property" => open.GroupBy(i => i.PropertyId),
                _ => open.GroupBy(i => i.TenantId)
            };
            return groups.Select(g =>
            {
                decimal Bucket(Func<int, bool> days) => g.Where(i => days(Today.DayNumber - i.DueDate.DayNumber)).Sum(rm.Ledger.Outstanding);
                var first = g.First();
                var (name, caption, tenantId, roomId, propId) = groupBy switch
                {
                    "room" => (rm.RoomCode(g.Key), rm.PropertyName(first.PropertyId), (int?)null, (int?)g.Key, (int?)first.PropertyId),
                    "property" => (rm.PropertyName(g.Key), $"{g.Select(i => i.RoomId).Distinct().Count()} phòng", null, null, (int?)g.Key),
                    _ => (rm.TenantName(g.Key), string.Join(", ", g.Select(i => rm.RoomCode(i.RoomId)).Distinct()), (int?)g.Key, null, (int?)first.PropertyId)
                };
                return new DebtRow($"{groupBy}-{g.Key}", name, caption, tenantId, roomId, propId, g.Count(), g.Sum(rm.Ledger.Outstanding),
                    Bucket(d => d <= 0), Bucket(d => d is >= 1 and <= 30), Bucket(d => d is >= 31 and <= 60), Bucket(d => d > 60), g.Min(i => (DateOnly?)i.DueDate));
            }).OrderByDescending(r => r.Over60 + r.Days31To60).ThenByDescending(r => r.Outstanding).ToList();
        });
    }
}
