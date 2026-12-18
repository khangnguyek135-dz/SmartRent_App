using System.Globalization;
using System.Text;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Thu chi vận hành ngoài hóa đơn tiền phòng: khoản thu khác, khoản chi theo danh mục, liên kết ticket sửa chữa (một ticket một khoản chi).
/// Tổng hợp tách bạch: thực thu tiền phòng (theo ngày giao dịch, không gồm cấn trừ cọc), thu khác, chi, tiền cọc vào/ra.
/// </summary>
public sealed class FinanceService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), IFinanceService
{
    private bool EntryInScope(CashEntry e, int? propertyId) =>
        e.PropertyId is { } pid ? InScope(pid) && (propertyId is null || pid == propertyId) : propertyId is null && User.ScopedPropertyIds is null;

    public async Task<PagedResult<CashEntryRow>> GetEntriesAsync(CashQuery q, CancellationToken ct = default)
    {
        if (Data is IPageRepository sql)
        {
            var mapper = Mapper();
            return await QueryPage<CashEntryRow>(sql, q, ids =>
            {
                var entries = Data.CashEntries.Find(e => ids.Contains(e.Id));
                var keys = entries.Select(e => e.CategoryId).Distinct().ToArray();
                var categories = Data.CashCategories.Find(c => keys.Contains(c.Id)).ToDictionary(c => c.Id);
                return entries.Select(e => (e.Id, ToRow(mapper, categories, e)));
            }, ct);
        }
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Mapper();
            var categories = Data.CashCategories.GetAll().ToDictionary(c => c.Id);
            var rows = Data.CashEntries.GetAll()
                .Where(e => EntryInScope(e, q.PropertyId))
                .Where(e => q.IncludeVoided || !e.IsVoided)
                .Where(e => q.Direction is null || e.Direction == q.Direction)
                .Where(e => q.CategoryId is null || e.CategoryId == q.CategoryId)
                .Where(e => q.From is null || e.Date >= q.From)
                .Where(e => q.To is null || e.Date <= q.To)
                .Select(e => ToRow(rm, categories, e))
                .Where(r => TextSearch.Matches(q.Search, r.Code, r.Description, r.CategoryName, r.Counterparty, r.PropertyName, r.RoomCode, r.Reference));
            rows = (q.SortBy, q.Descending) switch
            {
                ("Amount", false) => rows.OrderBy(r => r.Amount),
                ("Amount", true) => rows.OrderByDescending(r => r.Amount),
                ("Date", false) => rows.OrderBy(r => r.Date),
                ("Category", false) => rows.OrderBy(r => r.CategoryName),
                ("Category", true) => rows.OrderByDescending(r => r.CategoryName),
                _ => rows.OrderByDescending(r => r.Date).ThenByDescending(r => r.Id)
            };
            return Page(rows, q.PageIndex, q.PageSize);
        });
    }

    private static CashEntryRow ToRow(DtoMapper rm, Dictionary<int, CashCategory> categories, CashEntry e)
    {
        var category = categories.TryGetValue(e.CategoryId, out var c) ? c : null;
        return new CashEntryRow(e.Id, e.Code, e.Date, e.Direction, e.CategoryId, category?.Name ?? "—", category?.ColorHex ?? "#64748B", e.Amount, e.PropertyId,
            e.PropertyId is { } pid ? rm.PropertyName(pid) : "Cấp công ty", e.RoomId is { } rid ? rm.RoomCode(rid) : null, e.Description, e.Method, e.Counterparty,
            e.Reference, e.RecordedBy, e.TicketId, e.IsVoided, e.VoidReason, e.RoomId);
    }

    public async Task<CashSummary> GetSummaryAsync(DateOnly from, DateOnly to, int? propertyId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.4);
        return Data.Read(() =>
        {
            var rm = Mapper();
            var scope = ScopedPropertyIds(propertyId);
            var company = propertyId == null && User.ScopedPropertyIds == null;
            var entries = Data.CashEntries.Find(e => e.Date >= from && e.Date <= to && !e.IsVoided &&
                (e.PropertyId.HasValue ? scope.Contains(e.PropertyId.Value) : company));
            var payments = rm.Payments.Find(p => p.PropertyId.HasValue && scope.Contains(p.PropertyId.Value) && DateOnly.FromDateTime(p.ReceivedAt) >= from && DateOnly.FromDateTime(p.ReceivedAt) <= to);
            var deposits = rm.DepositsFor(scope).Where(d => !d.IsVoided && DateOnly.FromDateTime(d.Date) >= from && DateOnly.FromDateTime(d.Date) <= to).ToList();
            var rent = FinanceMetrics.CashInflow(payments, from, to);
            var other = FinanceMetrics.OtherIncome(entries, from, to);
            var expenses = FinanceMetrics.Expenses(entries, from, to);
            var keys = entries.Select(e => e.CategoryId).Distinct().ToArray();
            var categories = Data.CashCategories.Find(c => keys.Contains(c.Id)).ToDictionary(c => c.Id);
            var byCategory = entries.Where(e => !e.IsVoided && e.Date >= from && e.Date <= to).GroupBy(e => e.CategoryId)
                .Select(g => categories.TryGetValue(g.Key, out var c)
                    ? new CashCategoryTotal(c.Id, c.Name, c.ColorHex, c.Direction, g.Sum(e => e.Amount))
                    : new CashCategoryTotal(g.Key, "—", "#64748B", g.First().Direction, g.Sum(e => e.Amount)))
                .OrderBy(c => c.Direction).ThenByDescending(c => c.Amount).ToList();
            return new CashSummary(from, to, rent, other, expenses, rent + other - expenses,
                deposits.Where(d => d.Type == DepositTxnType.Received).Sum(d => d.Amount), deposits.Where(d => d.Type == DepositTxnType.Refund).Sum(d => d.Amount), byCategory);
        });
    }

    public IReadOnlyList<CategoryItem> GetCategories(CashDirection? direction = null, bool includeArchived = false) => Data.Read(() =>
    {
        var counts = Data is IPageRepository sql ? sql.CategoryCounts() : Data.CashEntries.GetAll().GroupBy(e => e.CategoryId).ToDictionary(g => g.Key, g => g.Count());
        return Data.CashCategories.Find(c => (direction == null || c.Direction == direction) && (includeArchived || !c.IsArchived))
            .OrderBy(c => c.Direction).ThenBy(c => c.Name)
            .Select(c => new CategoryItem(c.Id, c.Name, c.Direction, c.Icon, c.ColorHex, c.IsSystem, c.IsArchived, counts.GetValueOrDefault(c.Id)))
            .ToList();
    });

    private ValidationBag Validate(CashEntryInput input, int? existingId)
    {
        var errors = new ValidationBag();
        var category = Data.CashCategories.GetById(input.CategoryId);
        if (category is null || category.IsArchived) errors.Add(nameof(input.CategoryId), "Vui lòng chọn danh mục.");
        else if (category.Direction != input.Direction) errors.Add(nameof(input.CategoryId), "Danh mục không khớp loại thu/chi.");
        if (input.Amount <= 0) errors.Add(nameof(input.Amount), "Số tiền phải lớn hơn 0.");
        if (input.Date > Today) errors.Add(nameof(input.Date), "Ngày không được ở tương lai.");
        if (input.Date < Today.AddYears(-2)) errors.Add(nameof(input.Date), "Ngày quá xa (tối đa 2 năm).");
        if (Validators.Text(input.Description, "nội dung", 300) is { } d) errors.Add(nameof(input.Description), d);
        if (input.PropertyId is { } pid && !InScope(pid)) errors.Add(nameof(input.PropertyId), "Cơ sở ngoài phạm vi được phân quyền.");
        if (input.PropertyId is null && User.ScopedPropertyIds is not null) errors.Add(nameof(input.PropertyId), "Vai trò giới hạn cơ sở phải chọn cơ sở.");
        if (input.RoomId is { } rid && (Data.Rooms.GetById(rid) is not { } room || room.PropertyId != input.PropertyId)) errors.Add(nameof(input.RoomId), "Phòng không thuộc cơ sở đã chọn.");
        if (input.Method == PaymentMethod.DepositOffset) errors.Add(nameof(input.Method), "Phương thức không hợp lệ cho thu chi.");
        if (input.TicketId is { } tid)
        {
            if (input.Direction != CashDirection.Expense) errors.Add(nameof(input.TicketId), "Chỉ khoản chi mới liên kết ticket.");
            else if (Data.CashEntries.Exists(e => e.TicketId == tid && !e.IsVoided && e.Id != existingId))
                errors.Add(nameof(input.TicketId), "Ticket đã có khoản chi sửa chữa — mỗi ticket chỉ một khoản chi.");
        }
        return errors;
    }

    public async Task<OperationResult<int>> CreateEntryAsync(CashEntryInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageFinance) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct);
        var errors = Validate(input, null);
        if (errors.HasErrors) return OperationResult<int>.Fail(errors.Errors);
        var id = Data.Write(() =>
        {
            var entry = Data.CashEntries.Add(new CashEntry
            {
                Code = Data.NextCode(input.Direction == CashDirection.Income ? "PTK" : "PC", BillingMonth.FromDate(input.Date)), Direction = input.Direction,
                CategoryId = input.CategoryId, Amount = input.Amount, Date = input.Date, PropertyId = input.PropertyId, RoomId = input.RoomId,
                Description = input.Description.Trim(), Method = input.Method, Counterparty = input.Counterparty?.Trim(), Reference = input.Reference?.Trim(),
                RecordedBy = User.ActorName, CreatedAt = Now, TicketId = input.TicketId
            });
            Audit(input.Direction == CashDirection.Income ? "Ghi khoản thu khác" : "Ghi khoản chi", EntityKind.CashEntry, entry.Id, entry.Code,
                $"{Money.Format(entry.Amount)} · {entry.Description}", entry.PropertyId);
            return entry.Id;
        }, EntityKind.CashEntry);
        return OperationResult<int>.Ok(id, input.Direction == CashDirection.Income ? "Đã ghi khoản thu." : "Đã ghi khoản chi.");
    }

    public async Task<OperationResult> UpdateEntryAsync(int id, CashEntryInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageFinance) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var entry = Data.CashEntries.GetById(id);
        if (entry is null || !EntryInScope(entry, null)) return OperationResult.Fail("Không tìm thấy khoản thu chi.");
        if (entry.IsVoided) return OperationResult.Fail("Khoản đã hủy — không sửa.");
        var errors = Validate(input, id);
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);
        var before = Money.Format(entry.Amount);
        Data.Write(() =>
        {
            entry.Direction = input.Direction;
            entry.CategoryId = input.CategoryId;
            entry.Amount = input.Amount;
            entry.Date = input.Date;
            entry.PropertyId = input.PropertyId;
            entry.RoomId = input.RoomId;
            entry.Description = input.Description.Trim();
            entry.Method = input.Method;
            entry.Counterparty = input.Counterparty?.Trim();
            entry.Reference = input.Reference?.Trim();
            entry.TicketId = input.TicketId;
            if (entry.TicketId is { } tid && Data.Tickets.GetById(tid) is { } ticket && ticket.CashEntryId == entry.Id) ticket.ActualCost = entry.Amount;
            Audit("Sửa khoản thu chi", EntityKind.CashEntry, id, entry.Code, entry.Description, entry.PropertyId, null, before, Money.Format(entry.Amount));
        }, EntityKind.CashEntry, EntityKind.Ticket);
        return OperationResult.Ok("Đã cập nhật.");
    }

    public async Task<OperationResult> VoidEntryAsync(int id, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.ManageFinance) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var entry = Data.CashEntries.GetById(id);
        if (entry is null || !EntryInScope(entry, null)) return OperationResult.Fail("Không tìm thấy khoản thu chi.");
        if (entry.IsVoided) return OperationResult.Fail("Khoản đã hủy trước đó.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return OperationResult.Fail("Reason", "Vui lòng ghi lý do (ít nhất 5 ký tự).");
        Data.Write(() =>
        {
            entry.IsVoided = true;
            entry.VoidReason = reason.Trim();
            // Khoản chi sửa chữa bị hủy → ticket không còn chi phí liên kết (có thể ghi lại khoản đúng).
            if (entry.TicketId is { } tid && Data.Tickets.GetById(tid) is { } ticket && ticket.CashEntryId == entry.Id)
            {
                ticket.CashEntryId = null;
                ticket.ActualCost = null;
                ticket.Events.Add(new TicketEvent { At = Now, Actor = User.ActorName, Action = "Hủy khoản chi", Detail = $"{entry.Code}: {reason.Trim()}" });
            }
            Audit("Hủy khoản thu chi", EntityKind.CashEntry, id, entry.Code, $"{Money.Format(entry.Amount)} · {entry.Description}", entry.PropertyId, reason);
        }, EntityKind.CashEntry, EntityKind.Ticket);
        return OperationResult.Ok($"Đã hủy {entry.Code}.");
    }

    public async Task<OperationResult<int>> SaveCategoryAsync(int? id, string name, CashDirection direction, string colorHex, CancellationToken ct = default)
    {
        if (Require(Permission.ManageFinance) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct, 0.5);
        if (Validators.Text(name, "tên danh mục", 60) is { } error) return OperationResult<int>.Fail("Name", error);
        var trimmed = name.Trim();
        if (Data.CashCategories.Find(c => c.Id != id && c.Direction == direction && !c.IsArchived).Any(c => TextSearch.Normalize(c.Name) == TextSearch.Normalize(trimmed)))
            return OperationResult<int>.Fail("Name", "Danh mục đã tồn tại.");
        var result = Data.Write(() =>
        {
            if (id is { } existingId && Data.CashCategories.GetById(existingId) is { } existing)
            {
                existing.Name = trimmed;
                existing.ColorHex = colorHex;
                Audit("Sửa danh mục thu chi", EntityKind.CashEntry, null, trimmed, "Cập nhật danh mục");
                return existing.Id;
            }
            var category = Data.CashCategories.Add(new CashCategory { Name = trimmed, Direction = direction, ColorHex = colorHex, Icon = direction == CashDirection.Income ? "ArrowDownLeft" : "ArrowUpRight" });
            Audit("Thêm danh mục thu chi", EntityKind.CashEntry, null, trimmed, direction == CashDirection.Income ? "Danh mục thu" : "Danh mục chi");
            return category.Id;
        }, EntityKind.CashEntry);
        return OperationResult<int>.Ok(result, "Đã lưu danh mục.");
    }

    public async Task<OperationResult> ArchiveCategoryAsync(int id, CancellationToken ct = default)
    {
        if (Require(Permission.ManageFinance) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.5);
        var category = Data.CashCategories.GetById(id);
        if (category is null) return OperationResult.Fail("Không tìm thấy danh mục.");
        if (category.IsSystem) return OperationResult.Fail("Danh mục hệ thống không lưu trữ được.");
        Data.Write(() =>
        {
            category.IsArchived = true;
            Audit("Lưu trữ danh mục thu chi", EntityKind.CashEntry, null, category.Name, "Danh mục ẩn khỏi lựa chọn; khoản cũ giữ nguyên");
        }, EntityKind.CashEntry);
        return OperationResult.Ok($"Đã lưu trữ danh mục “{category.Name}”.");
    }
}
