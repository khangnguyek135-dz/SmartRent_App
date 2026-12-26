using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>Giao dịch thu tiền: một lần thu phân bổ vào một/nhiều hóa đơn; chống ghi trùng (khóa idempotency + cảnh báo nghi trùng); hủy có lý do.</summary>
public sealed class PaymentService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), IPaymentService
{
    private IEnumerable<PaymentRow> Rows(DtoMapper rm, PaymentQuery q)
    {
        var scope = ScopedPropertyIds(q.PropertyId);
        var company = q.PropertyId == null && User.ScopedPropertyIds == null;
        return rm.Payments.Find(p => (p.PropertyId.HasValue ? scope.Contains(p.PropertyId.Value) : company) &&
            (q.Method == null || p.Method == q.Method) && (q.From == null || DateOnly.FromDateTime(p.ReceivedAt) >= q.From) &&
            (q.To == null || DateOnly.FromDateTime(p.ReceivedAt) <= q.To))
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
        if (Data is IPageRepository sql)
        {
            var mapper = Mapper();
            return await QueryPage<PaymentRow>(sql, q, ids =>
                Data.Payments.Find(p => ids.Contains(p.Id)).Select(p => (p.Id, mapper.ToRow(p))), ct);
        }
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rows = Rows(Mapper(), q);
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
            var rows = Rows(Mapper(), q with { Filter = "all" }).ToList();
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
            var rm = Mapper();
            var p = rm.Payments.GetById(id);
            if (p is null || (p.PropertyId is { } pid && !InScope(pid))) return null;
            var allocations = p.Allocations.Select(a => rm.Invoices.GetById(a.InvoiceId) is { } inv ? new AllocationRow(rm.ToRow(inv), a.Amount) : null)
                .OfType<AllocationRow>().ToList();
            return new PaymentDetail { Payment = p, Row = rm.ToRow(p), Allocations = allocations, CanVoid = User.Can(Permission.VoidPayments) && p.IsValid };
        });
    }

    public async Task<IReadOnlyList<InvoiceRow>> GetOpenInvoicesAsync(int tenantId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.4);
        return Data.Read(() =>
        {
            var rm = Mapper();
            return OpenInvoices(rm, tenantId).Select(rm.ToRow).ToList();
        });
    }

    private IEnumerable<Invoice> OpenInvoices(DtoMapper rm, int tenantId) =>
        rm.Invoices.Find(i => i.TenantId == tenantId && i.Status == InvoiceStatus.Issued).Where(i => InScope(i.PropertyId) && rm.Ledger.Outstanding(i) > 0)
            .OrderBy(i => i.DueDate).ThenBy(i => i.Id);

    public IReadOnlyList<LookupItem> GetPayers() => Data.Read(() =>
    {
        var rm = Mapper();
        return rm.Invoices.Find(i => i.Status == InvoiceStatus.Issued).Where(i => InScope(i.PropertyId)).GroupBy(i => i.TenantId)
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

        var rm = Mapper();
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
            var similar = rm.Payments.Find(p => p.Status == PaymentStatus.Completed && p.TenantId == input.TenantId && p.Amount == input.Amount).FirstOrDefault(p => Math.Abs((p.ReceivedAt - input.ReceivedAt).TotalHours) <= 24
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
            var codes = string.Join(", ", allocations.Select(a => rm.Invoices.GetById(a.InvoiceId)!.Code));
            Audit("Ghi nhận thanh toán", EntityKind.Payment, payment.Id, payment.Code, $"{Money.Format(payment.Amount)} ({Labels.Of(payment.Method)}) cho hóa đơn {codes}", payment.PropertyId);
            return payment.Id;
        }, EntityKind.Payment, EntityKind.Invoice);
        return OperationResult<int>.Ok(id, $"Đã ghi nhận {Money.Format(input.Amount)}.");
    }

    /// <summary>Hủy phiếu thu; phiếu cấn trừ cọc thì số dư cọc được khôi phục.</summary>
    internal static void Void(IDataContext data, Payment payment, string reason, DateTime now, string actor)
    {
        payment.Status = PaymentStatus.Voided;
        payment.VoidedAt = now;
        payment.VoidedBy = actor;
        payment.VoidReason = reason.Trim();
        foreach (var txn in data.Deposits.Find(d => d.RelatedPaymentId == payment.Id && !d.IsVoided)) txn.IsVoided = true;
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
            Void(Data, payment, reason, Now, User.ActorName);
            Audit("Hủy giao dịch", EntityKind.Payment, id, payment.Code, $"Hủy {Money.Format(payment.Amount)} — công nợ các hóa đơn được khôi phục", payment.PropertyId, reason);
        }, EntityKind.Payment, EntityKind.Invoice, EntityKind.Deposit);
        return OperationResult.Ok($"Đã hủy giao dịch {payment.Code}. Công nợ các hóa đơn liên quan được khôi phục.");
    }
}
