using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Hóa đơn &amp; công nợ. Trạng thái thanh toán SUY RA từ giao dịch hợp lệ (không có nút “đánh dấu đã thu”);
/// khoản đã phát hành bất biến — chỉ điều chỉnh có lý do; hủy có lý do khi chưa có giao dịch; không tự hủy hóa đơn quá hạn.
/// Công nợ = Σ tổng hợp lệ − Σ phân bổ hợp lệ.
/// </summary>
public sealed class DemoInvoiceService(IDataContext data, IUserContext user, IClock clock) : DemoServiceBase(data, user, clock), IInvoiceService
{
    private IEnumerable<Invoice> InScopeInvoices(ReadModel rm, int? propertyId)
    {
        var scope = ScopedPropertyIds(propertyId);
        return rm.Invoices.Where(i => scope.Contains(i.PropertyId) && i.Status != InvoiceStatus.Draft);
    }

    private static bool Matches(InvoiceRow r, string filter) => filter switch
    {
        "unpaid" => r.Outstanding > 0,
        "all" or "" => true,
        _ => Enum.TryParse<InvoiceDisplayStatus>(filter, out var s) && r.Status == s
    };

    public async Task<PagedResult<InvoiceRow>> GetListAsync(InvoiceQuery q, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Snapshot();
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
        return Data.Read(() =>
        {
            var rm = Snapshot();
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
            var rm = Snapshot();
            var invoice = rm.Invoices.FirstOrDefault(i => i.Id == id);
            if (invoice is null || !InScope(invoice.PropertyId)) return null;
            var row = rm.ToRow(invoice);
            var tenant = rm.Tenants[invoice.TenantId];
            var room = rm.Rooms[invoice.RoomId];
            var paid = rm.Ledger.PaidFor(id);
            var payments = rm.Payments.Where(p => p.Allocations.Any(a => a.InvoiceId == id)).OrderByDescending(p => p.ReceivedAt).Select(rm.ToRow).ToList();
            var contract = invoice.ContractId is { } cid && rm.Contracts.TryGetValue(cid, out var c) ? c.Code : null;
            return new InvoiceDetail
            {
                Invoice = Clone(invoice), Row = row, TenantPhone = tenant.Phone, TenantEmail = tenant.Email, RoomName = room.DisplayName,
                PropertyAddress = rm.Properties[invoice.PropertyId].FullAddress, ContractCode = contract, Payments = payments,
                Activities = Data.Audit.Find(a => a.EntityKind == EntityKind.Invoice && a.EntityId == id).OrderByDescending(a => a.At).Select(DemoAuditService.ToItem).ToList(),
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
        var paid = new LedgerIndex(Data.Payments.GetAll()).PaidFor(id);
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

    public async Task<OperationResult> CancelAsync(int id, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.CancelInvoices) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var invoice = Data.Invoices.GetById(id);
        if (invoice is null || !InScope(invoice.PropertyId)) return OperationResult.Fail("Không tìm thấy hóa đơn.");
        if (invoice.Status == InvoiceStatus.Cancelled) return OperationResult.Fail("Hóa đơn đã hủy trước đó.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return OperationResult.Fail("Reason", "Vui lòng ghi lý do hủy (ít nhất 5 ký tự).");
        var paid = new LedgerIndex(Data.Payments.GetAll()).PaidFor(id);
        if (paid > 0) return OperationResult.Fail($"Hóa đơn đã có giao dịch {Money.Format(paid)} — hủy giao dịch trước.");
        Data.Write(() =>
        {
            invoice.Status = InvoiceStatus.Cancelled;
            invoice.CancelledAt = Now;
            invoice.CancelledBy = User.ActorName;
            invoice.CancelReason = reason.Trim();
            Audit("Hủy hóa đơn", EntityKind.Invoice, id, invoice.Code, $"Hủy hóa đơn {Money.Format(invoice.Total)} — không còn tính vào công nợ", invoice.PropertyId, reason);
        }, EntityKind.Invoice);
        return OperationResult.Ok($"Đã hủy {invoice.Code}. Có thể lập lại hóa đơn đúng cho kỳ này ở Tính tiền phòng.");
    }

    public async Task<OperationResult> RemindAsync(int id, CancellationToken ct = default)
    {
        if (Require(Permission.RecordPayments) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.6);
        var invoice = Data.Invoices.GetById(id);
        if (invoice is null || !InScope(invoice.PropertyId)) return OperationResult.Fail("Không tìm thấy hóa đơn.");
        if (!invoice.IsReceivable || new LedgerIndex(Data.Payments.GetAll()).Outstanding(invoice) == 0) return OperationResult.Fail("Hóa đơn không còn nợ.");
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
            var rm = Snapshot();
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

/// <summary>Giao dịch thu tiền: một lần thu phân bổ vào một/nhiều hóa đơn; chống ghi trùng (khóa idempotency + cảnh báo nghi trùng); hủy có lý do.</summary>
public sealed class DemoPaymentService(IDataContext data, IUserContext user, IClock clock) : DemoServiceBase(data, user, clock), IPaymentService
{
    private IEnumerable<PaymentRow> Rows(ReadModel rm, PaymentQuery q)
    {
        var scope = ScopedPropertyIds(q.PropertyId);
        return rm.Payments
            .Where(p => p.PropertyId is { } pid ? scope.Contains(pid) : q.PropertyId is null && User.ScopedPropertyIds is null)
            .Where(p => q.Method is null || p.Method == q.Method)
            .Where(p => q.From is null || DateOnly.FromDateTime(p.ReceivedAt) >= q.From)
            .Where(p => q.To is null || DateOnly.FromDateTime(p.ReceivedAt) <= q.To)
            .Where(p => q.Filter switch
            {
                "Completed" => p.Status == PaymentStatus.Completed,
                "Voided" => p.Status == PaymentStatus.Voided,
                "cash" => p.IsCashInflow,
                "offset" => p.Method == PaymentMethod.DepositOffset,
                _ => true
            })
            .Select(rm.ToRow)
            .Where(r => TextSearch.Matches(q.Search, r.Code, r.TenantName, r.RoomCode, r.Reference, r.InvoiceCodes));
    }

    public async Task<PagedResult<PaymentRow>> GetListAsync(PaymentQuery q, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rows = Rows(Snapshot(), q);
            rows = (q.SortBy, q.Descending) switch
            {
                ("Amount", false) => rows.OrderBy(r => r.Amount),
                ("Amount", true) => rows.OrderByDescending(r => r.Amount),
                ("Date", false) => rows.OrderBy(r => r.ReceivedAt),
                ("Tenant", false) => rows.OrderBy(r => r.TenantName),
                ("Tenant", true) => rows.OrderByDescending(r => r.TenantName),
                _ => rows.OrderByDescending(r => r.ReceivedAt)
            };
            return Page(rows, q.PageIndex, q.PageSize);
        });
    }

    public async Task<PaymentTotals> GetTotalsAsync(PaymentQuery q, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.3);
        return Data.Read(() =>
        {
            var rows = Rows(Snapshot(), q with { Filter = "all" }).ToList();
            var valid = rows.Where(r => r.Status == PaymentStatus.Completed).ToList();
            return new PaymentTotals(valid.Count, valid.Where(r => r.Method != PaymentMethod.DepositOffset).Sum(r => r.Amount),
                valid.Where(r => r.Method == PaymentMethod.DepositOffset).Sum(r => r.Amount),
                rows.Count(r => r.Status == PaymentStatus.Voided), rows.Where(r => r.Status == PaymentStatus.Voided).Sum(r => r.Amount));
        });
    }

    public async Task<PaymentDetail?> GetDetailAsync(int id, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Snapshot();
            var p = rm.Payments.FirstOrDefault(x => x.Id == id);
            if (p is null || (p.PropertyId is { } pid && !InScope(pid))) return null;
            var allocations = p.Allocations.Select(a => rm.Invoices.FirstOrDefault(i => i.Id == a.InvoiceId) is { } inv ? new AllocationRow(rm.ToRow(inv), a.Amount) : null)
                .OfType<AllocationRow>().ToList();
            return new PaymentDetail { Payment = p, Row = rm.ToRow(p), Allocations = allocations, CanVoid = User.Can(Permission.VoidPayments) && p.IsValid };
        });
    }

    public async Task<IReadOnlyList<InvoiceRow>> GetOpenInvoicesAsync(int tenantId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.4);
        return Data.Read(() =>
        {
            var rm = Snapshot();
            return OpenInvoices(rm, tenantId).Select(rm.ToRow).ToList();
        });
    }

    private IEnumerable<Invoice> OpenInvoices(ReadModel rm, int tenantId) =>
        rm.Invoices.Where(i => i.TenantId == tenantId && i.IsReceivable && InScope(i.PropertyId) && rm.Ledger.Outstanding(i) > 0)
            .OrderBy(i => i.DueDate).ThenBy(i => i.Id);

    public IReadOnlyList<LookupItem> GetPayers() => Data.Read(() =>
    {
        var rm = Snapshot();
        return rm.Invoices.Where(i => InScope(i.PropertyId) && i.IsReceivable).GroupBy(i => i.TenantId)
            .Select(g =>
            {
                var outstanding = g.Sum(rm.Ledger.Outstanding);
                return new LookupItem(g.Key, rm.TenantName(g.Key), outstanding > 0 ? $"Còn nợ {Money.Format(outstanding)}" : "Không còn nợ");
            })
            .OrderBy(x => x.Subtitle == "Không còn nợ").ThenBy(x => x.Name).ToList();
    });

    public async Task<OperationResult<int>> RecordAsync(PaymentInput input, CancellationToken ct = default)
    {
        if (Require(Permission.RecordPayments) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct, 1.2);
        if (string.IsNullOrWhiteSpace(input.IdempotencyKey)) return OperationResult<int>.Fail("Thiếu khóa chống ghi trùng.");
        if (Data.Payments.Find(p => p.IdempotencyKey == input.IdempotencyKey).FirstOrDefault() is { } already)
            return OperationResult<int>.Ok(already.Id, $"Giao dịch {already.Code} đã được ghi nhận trước đó — không ghi trùng.");

        var errors = new ValidationBag();
        if (Data.Tenants.GetById(input.TenantId) is null) errors.Add(nameof(input.TenantId), "Vui lòng chọn khách thanh toán.");
        if (input.Amount <= 0) errors.Add(nameof(input.Amount), "Số tiền phải lớn hơn 0.");
        if (input.Method == PaymentMethod.DepositOffset) errors.Add(nameof(input.Method), "Cấn trừ cọc thực hiện ở Sổ tiền cọc hoặc khi trả phòng.");
        if (input.ReceivedAt > Now.AddMinutes(5)) errors.Add(nameof(input.ReceivedAt), "Thời điểm nhận tiền không được ở tương lai.");
        if (input.ReceivedAt < Now.AddYears(-1)) errors.Add(nameof(input.ReceivedAt), "Thời điểm nhận tiền quá xa (tối đa 1 năm).");
        if (input.Method == PaymentMethod.BankTransfer && string.IsNullOrWhiteSpace(input.Reference))
            errors.Add(nameof(input.Reference), "Chuyển khoản cần mã tham chiếu để đối soát.");
        if (errors.HasErrors) return OperationResult<int>.Fail(errors.Errors);

        var rm = Snapshot();
        var open = OpenInvoices(rm, input.TenantId).ToList();
        var outstanding = open.Sum(rm.Ledger.Outstanding);
        if (open.Count == 0) return OperationResult<int>.Fail("Khách không còn hóa đơn nợ.");
        List<PaymentAllocation> allocations;
        if (input.Allocations.Count == 0)
        {
            if (input.Amount > outstanding)
                return OperationResult<int>.Fail(nameof(input.Amount), $"Số tiền vượt tổng công nợ ({Money.Format(outstanding)}). Ghi phần dư ở Thu chi (thu khác) hoặc giảm số tiền.");
            allocations = [];
            var remaining = input.Amount;
            foreach (var invoice in open)
            {
                if (remaining <= 0) break;
                var amount = Math.Min(rm.Ledger.Outstanding(invoice), remaining);
                allocations.Add(new PaymentAllocation { InvoiceId = invoice.Id, Amount = amount });
                remaining -= amount;
            }
        }
        else
        {
            // Một hóa đơn có thể xuất hiện trên nhiều dòng của cùng một phiếu thu.
            allocations = [];
            var remaining = input.Amount;
            foreach (var group in input.Allocations.GroupBy(a => a.InvoiceId))
            {
                var invoice = open.FirstOrDefault(i => i.Id == group.Key);
                if (invoice is null) return OperationResult<int>.Fail("Allocations", "Có hóa đơn không còn nợ hoặc không thuộc khách này.");
                var balance = rm.Ledger.Outstanding(invoice);
                decimal total = 0;
                foreach (var line in group)
                {
                    if (line.Amount <= 0 || line.Amount > balance - total)
                        return OperationResult<int>.Fail("Allocations", $"{invoice.Code}: mỗi dòng phải dương và tổng phân bổ không được vượt số còn nợ ({Money.Format(balance)}).");
                    if (line.Amount > remaining)
                        return OperationResult<int>.Fail("Allocations", "Tổng phân bổ vượt số tiền thu.");
                    total += line.Amount;
                    remaining -= line.Amount;
                }
                allocations.Add(new PaymentAllocation { InvoiceId = invoice.Id, Amount = total });
            }
            if (remaining != 0)
                return OperationResult<int>.Fail("Allocations", "Tổng phân bổ phải bằng số tiền thu.");
        }

        if (!input.ConfirmPossibleDuplicate)
        {
            var similar = rm.Payments.FirstOrDefault(p => p.IsValid && p.TenantId == input.TenantId && p.Amount == input.Amount
                                                          && Math.Abs((p.ReceivedAt - input.ReceivedAt).TotalHours) <= 24
                                                          && (string.IsNullOrWhiteSpace(input.Reference) || string.Equals(p.Reference, input.Reference, StringComparison.OrdinalIgnoreCase)));
            if (similar is not null)
                return OperationResult<int>.Fail("possible-duplicate",
                    $"Có giao dịch {similar.Code} cùng khách, cùng số tiền {Money.Format(similar.Amount)} lúc {DateFormats.DateTime(similar.ReceivedAt)}. Kiểm tra lại trước khi ghi thêm.");
        }

        var first = open.First(i => i.Id == allocations[0].InvoiceId);
        var id = Data.Write(() =>
        {
            if (Data.Payments.Find(p => p.IdempotencyKey == input.IdempotencyKey).FirstOrDefault() is { } dup) return dup.Id;
            var payment = Data.Payments.Add(new Payment
            {
                Code = Data.NextCode("PT", BillingMonth.FromDate(DateOnly.FromDateTime(input.ReceivedAt))), TenantId = input.TenantId, RoomId = first.RoomId,
                PropertyId = first.PropertyId, ReceivedAt = input.ReceivedAt, Amount = input.Amount, Method = input.Method, Reference = input.Reference?.Trim(),
                Note = input.Note?.Trim(), RecordedBy = User.ActorName, RecordedAt = Now, Allocations = allocations, IdempotencyKey = input.IdempotencyKey
            });
            var codes = string.Join(", ", allocations.Select(a => rm.Invoices.First(i => i.Id == a.InvoiceId).Code));
            Audit("Ghi nhận thanh toán", EntityKind.Payment, payment.Id, payment.Code, $"{Money.Format(payment.Amount)} ({Labels.Of(payment.Method)}) cho hóa đơn {codes}", payment.PropertyId);
            return payment.Id;
        }, EntityKind.Payment, EntityKind.Invoice);
        return OperationResult<int>.Ok(id, $"Đã ghi nhận {Money.Format(input.Amount)}.");
    }

    public async Task<OperationResult> VoidAsync(int id, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.VoidPayments) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var payment = Data.Payments.GetById(id);
        if (payment is null || (payment.PropertyId is { } pid && !InScope(pid))) return OperationResult.Fail("Không tìm thấy giao dịch.");
        if (!payment.IsValid) return OperationResult.Fail("Giao dịch đã hủy trước đó.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return OperationResult.Fail("Reason", "Vui lòng ghi lý do hủy (ít nhất 5 ký tự).");
        Data.Write(() =>
        {
            payment.Status = PaymentStatus.Voided;
            payment.VoidedAt = Now;
            payment.VoidedBy = User.ActorName;
            payment.VoidReason = reason.Trim();
            // Hủy cấn trừ cọc thì số dư cọc được khôi phục.
            foreach (var txn in Data.Deposits.Find(d => d.RelatedPaymentId == id && !d.IsVoided)) txn.IsVoided = true;
            Audit("Hủy giao dịch", EntityKind.Payment, id, payment.Code, $"Hủy {Money.Format(payment.Amount)} — công nợ các hóa đơn được khôi phục", payment.PropertyId, reason);
        }, EntityKind.Payment, EntityKind.Invoice, EntityKind.Deposit);
        return OperationResult.Ok($"Đã hủy giao dịch {payment.Code}. Công nợ các hóa đơn liên quan được khôi phục.");
    }
}

/// <summary>Sổ tiền cọc tách khỏi doanh thu: nhận, hoàn, cấn trừ vào công nợ (qua giao dịch “cấn trừ cọc”), chuyển cọc khi chuyển phòng.</summary>
public sealed class DemoDepositService(IDataContext data, IUserContext user, IClock clock) : DemoServiceBase(data, user, clock), IDepositService
{
    public async Task<IReadOnlyList<DepositBalance>> GetBalancesAsync(DepositQuery q, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Snapshot();
            var scope = ScopedPropertyIds(q.PropertyId);
            return rm.Occupancies.Where(o => scope.Contains(rm.Rooms[o.RoomId].PropertyId))
                .Select(o => new DepositBalance(o.Id, o.TenantId, rm.TenantName(o.TenantId), o.RoomId, rm.RoomCode(o.RoomId), rm.PropertyName(rm.Rooms[o.RoomId].PropertyId),
                    o.Status, o.CheckInDate, o.CheckOutDate, rm.DepositOf(o), rm.OutstandingOfOccupancy(o.Id)))
                .Where(b => q.Filter switch
                {
                    "shortfall" => b.StayStatus == OccupancyStatus.Active && b.Summary.Shortfall > 0,
                    "refund" => b.StayStatus == OccupancyStatus.Ended && b.Summary.Held > 0,
                    "all" => true,
                    _ => b.Summary.Held > 0
                })
                .Where(b => TextSearch.Matches(q.Search, b.TenantName, b.RoomCode, b.PropertyName))
                .OrderByDescending(b => b.StayStatus == OccupancyStatus.Ended && b.Summary.Held > 0).ThenBy(b => b.PropertyName).ThenBy(b => b.RoomCode)
                .ToList();
        });
    }

    public async Task<IReadOnlyList<DepositRow>> GetLedgerAsync(int? occupancyId, int? propertyId, string? search, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Snapshot();
            var scope = ScopedPropertyIds(propertyId);
            return rm.Deposits.Where(d => scope.Contains(rm.Rooms[d.RoomId].PropertyId) && (occupancyId is null || d.OccupancyId == occupancyId))
                .Select(d => new DepositRow(d.Id, d.Code, d.Date, d.TenantId, rm.TenantName(d.TenantId), d.RoomId, rm.RoomCode(d.RoomId), rm.PropertyName(rm.Rooms[d.RoomId].PropertyId),
                    d.Type, d.Amount, d.SignedAmount, d.Method, d.Note, d.RecordedBy, d.IsVoided, d.OccupancyId))
                .Where(r => TextSearch.Matches(search, r.Code, r.TenantName, r.RoomCode, r.Note))
                .OrderByDescending(r => r.Date).ToList();
        });
    }

    public async Task<DepositTotals> GetTotalsAsync(int? propertyId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.3);
        return Data.Read(() =>
        {
            var rm = Snapshot();
            var scope = ScopedPropertyIds(propertyId);
            var txns = rm.Deposits.Where(d => !d.IsVoided && scope.Contains(rm.Rooms[d.RoomId].PropertyId)).ToList();
            var stays = rm.Occupancies.Where(o => scope.Contains(rm.Rooms[o.RoomId].PropertyId)).Select(o => (o, s: rm.DepositOf(o))).ToList();
            decimal Sum(DepositTxnType t) => txns.Where(x => x.Type == t).Sum(x => x.Amount);
            return new DepositTotals(FinanceMetrics.DepositsHeld(txns), Sum(DepositTxnType.Received), Sum(DepositTxnType.Refund), Sum(DepositTxnType.Deduction),
                stays.Where(x => x.o.IsActive).Sum(x => x.s.Shortfall), stays.Count(x => !x.o.IsActive && x.s.Held > 0));
        });
    }

    public async Task<OperationResult<int>> RecordAsync(int occupancyId, DepositTxnType type, decimal amount, PaymentMethod method, string? note, CancellationToken ct = default)
    {
        if (Require(Permission.ManageDeposits) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct);
        var rm = Snapshot();
        var o = Data.Occupancies.GetById(occupancyId);
        if (o is null || !InScope(rm.Rooms[o.RoomId].PropertyId)) return OperationResult<int>.Fail("Không tìm thấy lưu trú.");
        if (type is not (DepositTxnType.Received or DepositTxnType.Refund)) return OperationResult<int>.Fail("Chỉ ghi nhận nhận cọc hoặc hoàn cọc ở đây.");
        if (amount <= 0) return OperationResult<int>.Fail("Amount", "Số tiền phải lớn hơn 0.");
        if (method == PaymentMethod.DepositOffset) return OperationResult<int>.Fail("Method", "Phương thức không hợp lệ.");
        var held = rm.DepositOf(o).Held;
        if (type == DepositTxnType.Refund && amount > held) return OperationResult<int>.Fail("Amount", $"Số hoàn vượt số cọc đang giữ ({Money.Format(held)}).");
        if (type == DepositTxnType.Refund && o.IsActive && rm.OutstandingOfOccupancy(o.Id) > 0 && string.IsNullOrWhiteSpace(note))
            return OperationResult<int>.Fail("Note", "Khách còn nợ — ghi chú lý do hoàn cọc khi chưa quyết toán.");
        var contractId = o.ContractId;
        var id = Data.Write(() =>
        {
            var txn = Data.Deposits.Add(new DepositTransaction
            {
                Code = Data.NextCode("COC", BillingMonth.FromDate(Today), 3), TenantId = o.TenantId, RoomId = o.RoomId, ContractId = contractId, OccupancyId = o.Id,
                Type = type, Amount = amount, Date = Now, Method = method, Note = note?.Trim() ?? (type == DepositTxnType.Received ? "Nhận tiền cọc" : "Hoàn tiền cọc"),
                RecordedBy = User.ActorName
            });
            Audit(type == DepositTxnType.Received ? "Nhận tiền cọc" : "Hoàn tiền cọc", EntityKind.Deposit, txn.Id, txn.Code,
                $"{Money.Format(amount)} · phòng {rm.RoomCode(o.RoomId)} · {rm.TenantName(o.TenantId)} (không tính doanh thu)", rm.Rooms[o.RoomId].PropertyId, note);
            return txn.Id;
        }, EntityKind.Deposit);
        return OperationResult<int>.Ok(id, type == DepositTxnType.Received ? "Đã ghi nhận tiền cọc." : "Đã ghi nhận hoàn cọc.");
    }

    public async Task<OperationResult<int>> OffsetToInvoicesAsync(int occupancyId, decimal amount, string? note, CancellationToken ct = default)
    {
        if (Require(Permission.ManageDeposits) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct);
        var rm = Snapshot();
        var o = Data.Occupancies.GetById(occupancyId);
        if (o is null || !InScope(rm.Rooms[o.RoomId].PropertyId)) return OperationResult<int>.Fail("Không tìm thấy lưu trú.");
        var held = rm.DepositOf(o).Held;
        var open = rm.Invoices.Where(i => i.OccupancyId == o.Id && i.IsReceivable && rm.Ledger.Outstanding(i) > 0).OrderBy(i => i.DueDate).ThenBy(i => i.Id).ToList();
        var outstanding = open.Sum(rm.Ledger.Outstanding);
        if (amount <= 0) return OperationResult<int>.Fail("Amount", "Số tiền phải lớn hơn 0.");
        if (amount > held) return OperationResult<int>.Fail("Amount", $"Vượt số cọc đang giữ ({Money.Format(held)}).");
        if (amount > outstanding) return OperationResult<int>.Fail("Amount", $"Vượt công nợ của đợt ở ({Money.Format(outstanding)}).");
        var allocations = new List<PaymentAllocation>();
        var remaining = amount;
        foreach (var invoice in open)
        {
            if (remaining <= 0) break;
            var a = Math.Min(remaining, rm.Ledger.Outstanding(invoice));
            allocations.Add(new PaymentAllocation { InvoiceId = invoice.Id, Amount = a });
            remaining -= a;
        }
        var id = Data.Write(() =>
        {
            var payment = Data.Payments.Add(new Payment
            {
                Code = Data.NextCode("PT", BillingMonth.FromDate(Today)), TenantId = o.TenantId, RoomId = o.RoomId, PropertyId = rm.Rooms[o.RoomId].PropertyId,
                ReceivedAt = Now, Amount = amount, Method = PaymentMethod.DepositOffset, Note = note?.Trim() ?? "Cấn trừ tiền cọc vào công nợ",
                RecordedBy = User.ActorName, RecordedAt = Now, Allocations = allocations, IdempotencyKey = $"offset-{o.Id}-{Guid.NewGuid():N}"
            });
            var txn = Data.Deposits.Add(new DepositTransaction
            {
                Code = Data.NextCode("COC", BillingMonth.FromDate(Today), 3), TenantId = o.TenantId, RoomId = o.RoomId, ContractId = o.ContractId, OccupancyId = o.Id,
                Type = DepositTxnType.Deduction, Amount = amount, Date = Now, Note = $"Cấn trừ vào công nợ ({payment.Code})", RecordedBy = User.ActorName,
                RelatedPaymentId = payment.Id, RelatedInvoiceId = allocations[0].InvoiceId
            });
            Audit("Cấn trừ cọc vào công nợ", EntityKind.Deposit, txn.Id, txn.Code, $"{Money.Format(amount)} — giao dịch {payment.Code} (không phải tiền thu mới)", rm.Rooms[o.RoomId].PropertyId, note);
            return txn.Id;
        }, EntityKind.Deposit, EntityKind.Payment, EntityKind.Invoice);
        return OperationResult<int>.Ok(id, $"Đã cấn trừ {Money.Format(amount)} tiền cọc vào công nợ.");
    }

    public async Task<OperationResult> VoidAsync(int id, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.ManageDeposits) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var txn = Data.Deposits.GetById(id);
        if (txn is null || !InScope(Data.Rooms.GetById(txn.RoomId)?.PropertyId)) return OperationResult.Fail("Không tìm thấy giao dịch cọc.");
        if (txn.IsVoided) return OperationResult.Fail("Giao dịch đã hủy trước đó.");
        if (txn.Type is DepositTxnType.TransferIn or DepositTxnType.TransferOut) return OperationResult.Fail("Giao dịch chuyển cọc thuộc nghiệp vụ chuyển phòng — không hủy riêng.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return OperationResult.Fail("Reason", "Vui lòng ghi lý do (ít nhất 5 ký tự).");
        var rm = Snapshot();
        var occupancy = rm.Occupancies.First(o => o.Id == txn.OccupancyId);
        if (txn.Type == DepositTxnType.Received && rm.DepositOf(occupancy).Held - txn.Amount < 0)
            return OperationResult.Fail("Số cọc đã được hoàn/cấn trừ — hủy các giao dịch đó trước.");
        Data.Write(() =>
        {
            txn.IsVoided = true;
            if (txn.RelatedPaymentId is { } pid && Data.Payments.GetById(pid) is { IsValid: true } payment)
            {
                payment.Status = PaymentStatus.Voided;
                payment.VoidedAt = Now;
                payment.VoidedBy = User.ActorName;
                payment.VoidReason = $"Hủy cấn trừ cọc {txn.Code}: {reason.Trim()}";
            }
            Audit("Hủy giao dịch cọc", EntityKind.Deposit, id, txn.Code, $"{Labels.Of(txn.Type)} {Money.Format(txn.Amount)}", Data.Rooms.GetById(txn.RoomId)?.PropertyId, reason);
        }, EntityKind.Deposit, EntityKind.Payment, EntityKind.Invoice);
        return OperationResult.Ok($"Đã hủy {txn.Code}.");
    }
}
