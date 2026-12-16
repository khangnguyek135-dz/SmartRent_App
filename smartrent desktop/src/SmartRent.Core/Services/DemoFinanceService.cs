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
public sealed class DemoFinanceService(IDataContext data, IUserContext user, IClock clock) : DemoServiceBase(data, user, clock), IFinanceService
{
    private bool EntryInScope(CashEntry e, int? propertyId) =>
        e.PropertyId is { } pid ? InScope(pid) && (propertyId is null || pid == propertyId) : propertyId is null && User.ScopedPropertyIds is null;

    public async Task<PagedResult<CashEntryRow>> GetEntriesAsync(CashQuery q, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Snapshot();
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

    private static CashEntryRow ToRow(ReadModel rm, Dictionary<int, CashCategory> categories, CashEntry e)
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
            var rm = Snapshot();
            var scope = ScopedPropertyIds(propertyId);
            var entries = Data.CashEntries.GetAll().Where(e => EntryInScope(e, propertyId)).ToList();
            var payments = rm.Payments.Where(p => p.PropertyId is { } pid && scope.Contains(pid)).ToList();
            var deposits = rm.Deposits.Where(d => !d.IsVoided && scope.Contains(rm.Rooms[d.RoomId].PropertyId) && DateOnly.FromDateTime(d.Date) >= from && DateOnly.FromDateTime(d.Date) <= to).ToList();
            var rent = FinanceMetrics.CashInflow(payments, from, to);
            var other = FinanceMetrics.OtherIncome(entries, from, to);
            var expenses = FinanceMetrics.Expenses(entries, from, to);
            var categories = Data.CashCategories.GetAll().ToDictionary(c => c.Id);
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
        var counts = Data.CashEntries.GetAll().GroupBy(e => e.CategoryId).ToDictionary(g => g.Key, g => g.Count());
        return Data.CashCategories.GetAll()
            .Where(c => (direction is null || c.Direction == direction) && (includeArchived || !c.IsArchived))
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
            else if (Data.CashEntries.Find(e => e.TicketId == tid && !e.IsVoided && e.Id != existingId).Count > 0)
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
        if (Data.CashCategories.Find(c => c.Id != id && c.Direction == direction && !c.IsArchived && TextSearch.Normalize(c.Name) == TextSearch.Normalize(trimmed)).Count > 0)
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

/// <summary>Báo cáo dùng CÙNG định nghĩa với Dashboard (<see cref="FinanceMetrics"/>); xuất CSV (UTF-8) — Excel/PDF chưa hỗ trợ.</summary>
public sealed class DemoReportService(IDataContext data, IUserContext user, IClock clock) : DemoServiceBase(data, user, clock), IReportService
{
    public static readonly IReadOnlyList<string> Definitions =
    [
        "Doanh thu theo kỳ = Σ tổng hóa đơn đã phát hành (không gồm hóa đơn hủy) có kỳ trong khoảng.",
        "Đã thu của kỳ = phần đã thanh toán của các hóa đơn thuộc kỳ (gồm cấn trừ cọc).",
        "Thực thu = Σ giao dịch hợp lệ theo ngày giao dịch, KHÔNG gồm cấn trừ cọc.",
        "Công nợ = Σ tổng hóa đơn hợp lệ − Σ phân bổ hợp lệ (tính đến hôm nay).",
        "Chi phí = Σ khoản chi theo ngày chi; chi phí sửa chữa = khoản chi gắn ticket hoặc danh mục Sửa chữa.",
        "Kết quả vận hành tạm tính = Doanh thu − Chi phí cùng tháng (không phải lợi nhuận kế toán).",
        "Tỷ lệ lấp đầy = phòng có người ở cuối tháng ÷ phòng cho thuê được (không gồm phòng tạm ẩn).",
        "Tiền cọc đang giữ là khoản giữ hộ — không tính vào doanh thu hay thực thu."
    ];

    public async Task<ReportData> GetAsync(BillingMonth from, BillingMonth to, int? propertyId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 1.4);
        return Data.Read(() => Build(from, to, propertyId));
    }

    private ReportData Build(BillingMonth from, BillingMonth to, int? propertyId)
    {
        if (to < from) (from, to) = (to, from);
        var rm = Snapshot();
        var scope = ScopedPropertyIds(propertyId);
        var invoices = rm.Invoices.Where(i => scope.Contains(i.PropertyId)).ToList();
        var payments = rm.Payments.Where(p => p.PropertyId is { } pid && scope.Contains(pid)).ToList();
        var entries = Data.CashEntries.GetAll().Where(e => e.PropertyId is { } pid ? scope.Contains(pid) : propertyId is null && User.ScopedPropertyIds is null).ToList();
        var categories = Data.CashCategories.GetAll().ToDictionary(c => c.Id);
        var rooms = rm.Rooms.Values.Where(r => scope.Contains(r.PropertyId)).ToList();
        var rentable = rooms.Count(r => r.Status != RoomStatus.Hidden);

        bool IsRepair(CashEntry e) => e.TicketId is not null || (categories.TryGetValue(e.CategoryId, out var c) && TextSearch.Normalize(c.Name).Contains("sua chua"));

        decimal OccupancyAt(DateOnly date) => rentable == 0 ? 0
            : (decimal)rooms.Count(r => rm.Occupancies.Any(o => o.RoomId == r.Id && o.CoversDate(date))) / rentable;

        var months = BillingMonth.Range(from, to).Select(m =>
        {
            var end = m.LastDay < Today ? m.LastDay : Today;
            var revenue = FinanceMetrics.Revenue(invoices, m, m);
            var expenses = FinanceMetrics.Expenses(entries, m.FirstDay, m.LastDay);
            var periodInvoices = FinanceMetrics.ReceivableInPeriods(invoices, m, m).ToList();
            return new ReportMonthRow(m, revenue, FinanceMetrics.RentRevenue(invoices, m, m), FinanceMetrics.CollectedForPeriods(invoices, rm.Ledger, m, m),
                FinanceMetrics.CashInflow(payments, m.FirstDay, m.LastDay), FinanceMetrics.OtherIncome(entries, m.FirstDay, m.LastDay), expenses,
                entries.Where(e => !e.IsVoided && e.Direction == CashDirection.Expense && e.Date >= m.FirstDay && e.Date <= m.LastDay && IsRepair(e)).Sum(e => e.Amount),
                revenue - expenses, periodInvoices.Sum(rm.Ledger.Outstanding), m.FirstDay > Today ? 0 : OccupancyAt(end),
                FinanceMetrics.OnTimeRate(invoices, rm.Ledger, m, m, Today), periodInvoices.Count);
        }).ToList();

        var properties = scope.Select(pid =>
        {
            var pRooms = rooms.Where(r => r.PropertyId == pid).ToList();
            var pRentable = pRooms.Count(r => r.Status != RoomStatus.Hidden);
            var occupied = pRooms.Count(r => r.Status == RoomStatus.Occupied);
            var pInvoices = invoices.Where(i => i.PropertyId == pid).ToList();
            var revenue = FinanceMetrics.Revenue(pInvoices, from, to);
            var expenses = FinanceMetrics.Expenses(entries.Where(e => e.PropertyId == pid), from.FirstDay, to.LastDay);
            return new ReportPropertyRow(pid, rm.PropertyName(pid), pRooms.Count, occupied, pRentable == 0 ? 0 : (decimal)occupied / pRentable, revenue,
                FinanceMetrics.CollectedForPeriods(pInvoices, rm.Ledger, from, to), FinanceMetrics.Outstanding(pInvoices, rm.Ledger), expenses, revenue - expenses,
                FinanceMetrics.DepositsHeld(rm.Deposits.Where(d => pRooms.Any(r => r.Id == d.RoomId))));
        }).Where(p => p.Rooms > 0).OrderByDescending(p => p.Revenue).ToList();

        var roomRows = rooms.Select(r =>
        {
            var rInvoices = invoices.Where(i => i.RoomId == r.Id).ToList();
            var inRange = FinanceMetrics.ReceivableInPeriods(rInvoices, from, to).ToList();
            var days = rm.Occupancies.Where(o => o.RoomId == r.Id).Sum(o =>
            {
                var start = o.CheckInDate > from.FirstDay ? o.CheckInDate : from.FirstDay;
                var last = to.LastDay < Today ? to.LastDay : Today;
                var stop = o.CheckOutDate is { } co && co < last ? co : last;
                return Math.Max(0, stop.DayNumber - start.DayNumber + 1);
            });
            return new ReportRoomRow(r.Id, r.Code, rm.PropertyName(r.PropertyId), inRange.Sum(i => i.Total), inRange.Sum(rm.Ledger.Collected),
                rInvoices.Where(i => i.IsReceivable).Sum(rm.Ledger.Outstanding), days,
                inRange.SelectMany(i => i.Items).Where(x => x.Kind is InvoiceItemKind.Electricity or InvoiceItemKind.Water).Sum(x => x.Amount));
        }).OrderByDescending(r => r.Revenue).ToList();

        var expenseByCategory = entries.Where(e => !e.IsVoided && e.Direction == CashDirection.Expense && e.Date >= from.FirstDay && e.Date <= to.LastDay)
            .GroupBy(e => e.CategoryId)
            .Select(g => categories.TryGetValue(g.Key, out var c) ? new CashCategoryTotal(c.Id, c.Name, c.ColorHex, c.Direction, g.Sum(e => e.Amount))
                : new CashCategoryTotal(g.Key, "—", "#64748B", CashDirection.Expense, g.Sum(e => e.Amount)))
            .OrderByDescending(c => c.Amount).ToList();

        var totalRevenue = months.Sum(m => m.Revenue);
        var totalExpenses = months.Sum(m => m.Expenses);
        return new ReportData
        {
            From = from, To = to, Months = months, Properties = properties, Rooms = roomRows, ExpenseByCategory = expenseByCategory,
            Revenue = totalRevenue, Collected = months.Sum(m => m.Collected), Outstanding = FinanceMetrics.Outstanding(invoices, rm.Ledger), Expenses = totalExpenses,
            OperatingResult = totalRevenue - totalExpenses, DepositsHeld = FinanceMetrics.DepositsHeld(rm.Deposits.Where(d => rooms.Any(r => r.Id == d.RoomId))),
            OnTimeRate = FinanceMetrics.OnTimeRate(invoices, rm.Ledger, from, to, Today), OccupancyRate = rentable == 0 ? 0 : (decimal)rooms.Count(r => r.Status == RoomStatus.Occupied) / rentable,
            Definitions = Definitions
        };
    }

    public async Task<OperationResult<string>> ExportCsvAsync(string table, BillingMonth from, BillingMonth to, int? propertyId, CancellationToken ct = default)
    {
        if (Require(Permission.ExportData) is { } denied) return OperationResult<string>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct, 0.8);
        return Data.Read(() =>
        {
            var report = Build(from, to, propertyId);
            var rm = Snapshot();
            var csv = new StringBuilder();
            void Row(params object?[] values) => csv.AppendLine(string.Join(",", values.Select(Cell)));
            switch (table)
            {
                case "months":
                    Row("Kỳ", "Doanh thu", "Tiền phòng", "Đã thu của kỳ", "Thực thu", "Thu khác", "Chi phí", "Chi sửa chữa", "Kết quả vận hành", "Còn nợ của kỳ", "Lấp đầy (%)", "Đúng hạn (%)", "Số hóa đơn");
                    foreach (var m in report.Months)
                        Row(m.Period.ToString(), m.Revenue, m.RentRevenue, m.Collected, m.CashIn, m.OtherIncome, m.Expenses, m.RepairCost, m.OperatingResult, m.Outstanding,
                            Math.Round(m.OccupancyRate * 100, 1), Math.Round(m.OnTimeRate * 100, 1), m.Invoices);
                    break;
                case "properties":
                    Row("Cơ sở", "Số phòng", "Đang thuê", "Lấp đầy (%)", "Doanh thu", "Đã thu", "Công nợ", "Chi phí", "Kết quả vận hành", "Cọc đang giữ");
                    foreach (var p in report.Properties)
                        Row(p.PropertyName, p.Rooms, p.Occupied, Math.Round(p.OccupancyRate * 100, 1), p.Revenue, p.Collected, p.Outstanding, p.Expenses, p.OperatingResult, p.DepositsHeld);
                    break;
                case "rooms":
                    Row("Phòng", "Cơ sở", "Doanh thu", "Đã thu", "Công nợ", "Số ngày có người ở", "Tiền điện nước");
                    foreach (var r in report.Rooms) Row(r.RoomCode, r.PropertyName, r.Revenue, r.Collected, r.Outstanding, r.OccupiedDays, r.Utilities);
                    break;
                case "invoices":
                    Row("Mã hóa đơn", "Kỳ", "Phòng", "Khách", "Cơ sở", "Ngày phát hành", "Hạn", "Tổng", "Đã thu", "Còn nợ", "Trạng thái");
                    var scope = ScopedPropertyIds(propertyId);
                    foreach (var i in rm.Invoices.Where(i => scope.Contains(i.PropertyId) && i.Period >= report.From && i.Period <= report.To).OrderBy(i => i.Period).ThenBy(i => i.Code).Select(rm.ToRow))
                        Row(i.Code, i.Period.ToString(), i.RoomCode, i.TenantName, i.PropertyName, DateFormats.Date(i.IssueDate), DateFormats.Date(i.DueDate), i.Total, i.Paid, i.Outstanding,
                            StatusMapper.Map(i.Status).Label);
                    break;
                case "payments":
                    Row("Mã giao dịch", "Thời điểm", "Khách", "Phòng", "Số tiền", "Hình thức", "Tham chiếu", "Hóa đơn", "Trạng thái", "Người ghi");
                    var pscope = ScopedPropertyIds(propertyId);
                    foreach (var p in rm.Payments.Where(p => p.PropertyId is { } pid && pscope.Contains(pid)
                                                             && DateOnly.FromDateTime(p.ReceivedAt) >= report.From.FirstDay && DateOnly.FromDateTime(p.ReceivedAt) <= report.To.LastDay)
                                 .OrderBy(p => p.ReceivedAt).Select(rm.ToRow))
                        Row(p.Code, DateFormats.DateTime(p.ReceivedAt), p.TenantName, p.RoomCode, p.Amount, Labels.Of(p.Method), p.Reference, p.InvoiceCodes, StatusMapper.Map(p.Status).Label, p.RecordedBy);
                    break;
                default:
                    return OperationResult<string>.Fail($"Bảng “{table}” chưa hỗ trợ xuất CSV.");
            }
            Audit("Xuất CSV", EntityKind.Report, null, table, $"Kỳ {report.From} – {report.To}");
            return OperationResult<string>.Ok(csv.ToString(), "Đã tạo tệp CSV.");
        });
    }

    private static string Cell(object? value)
    {
        var text = value switch
        {
            null => string.Empty,
            decimal d => d.ToString("0.##", CultureInfo.InvariantCulture),
            _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
        };
        return text.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? $"\"{text.Replace("\"", "\"\"")}\"" : text;
    }
}
