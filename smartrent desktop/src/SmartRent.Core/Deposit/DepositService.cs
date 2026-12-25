using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>Sổ tiền cọc tách khỏi doanh thu: nhận, hoàn, cấn trừ vào công nợ (qua giao dịch “cấn trừ cọc”), chuyển cọc khi chuyển phòng.</summary>
public sealed class DepositService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), IDepositService
{
    public async Task<IReadOnlyList<DepositBalance>> GetBalancesAsync(DepositQuery q, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        IReadOnlyList<Occupancy>? matches = Data is ISelectionQueries sql
            ? await sql.StaysAsync(ScopedPropertyIds(q.PropertyId).ToArray(), q.Search, null, ct) : null;
        return Data.Read(() =>
        {
            var rm = Mapper();
            var scope = ScopedPropertyIds(q.PropertyId);
            return (matches ?? rm.Stays(scope))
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
            var rm = Mapper();
            var scope = ScopedPropertyIds(propertyId);
            return rm.DepositsFor(scope).Where(d => (occupancyId is null || d.OccupancyId == occupancyId))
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
            var rm = Mapper();
            var scope = ScopedPropertyIds(propertyId);
            var txns = rm.DepositsFor(scope).Where(d => !d.IsVoided).ToList();
            var stays = rm.Stays(scope).Select(o => (o, s: rm.DepositOf(o))).ToList();
            decimal Sum(DepositTxnType t) => txns.Where(x => x.Type == t).Sum(x => x.Amount);
            return new DepositTotals(FinanceMetrics.DepositsHeld(txns), Sum(DepositTxnType.Received), Sum(DepositTxnType.Refund), Sum(DepositTxnType.Deduction),
                stays.Where(x => x.o.IsActive).Sum(x => x.s.Shortfall), stays.Count(x => !x.o.IsActive && x.s.Held > 0));
        });
    }

    public async Task<OperationResult<int>> RecordAsync(int occupancyId, DepositTxnType type, decimal amount, PaymentMethod method, string? note, CancellationToken ct = default)
    {
        if (Require(Permission.ManageDeposits) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct);
        var rm = Mapper();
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
        var rm = Mapper();
        var o = Data.Occupancies.GetById(occupancyId);
        if (o is null || !InScope(rm.Rooms[o.RoomId].PropertyId)) return OperationResult<int>.Fail("Không tìm thấy lưu trú.");
        var held = rm.DepositOf(o).Held;
        var open = rm.Invoices.Find(i => i.OccupancyId == o.Id && i.Status == InvoiceStatus.Issued).Where(i => rm.Ledger.Outstanding(i) > 0).OrderBy(i => i.DueDate).ThenBy(i => i.Id).ToList();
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
        var rm = Mapper();
        var occupancy = rm.Occupancies.GetById(txn.OccupancyId) ?? throw new InvalidOperationException("Không tìm thấy lưu trú.");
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
