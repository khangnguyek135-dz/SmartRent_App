using System.Globalization;
using System.Text;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>Báo cáo dùng CÙNG định nghĩa với Dashboard (<see cref="FinanceMetrics"/>); xuất CSV (UTF-8) — Excel/PDF chưa hỗ trợ.</summary>
public sealed class ReportService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), IReportService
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
        if (Data is IFinancialQueries sql)
            return await sql.ReportAsync(ScopedPropertyIds(propertyId).ToArray(), propertyId == null && User.ScopedPropertyIds == null, from, to, Today, ct);
        return Data.Read(() => Build(from, to, propertyId));
    }

    private ReportData Build(BillingMonth from, BillingMonth to, int? propertyId)
    {
        if (to < from) (from, to) = (to, from);
        var rm = Mapper();
        var scope = ScopedPropertyIds(propertyId);
        var invoices = rm.Invoices.Find(i => scope.Contains(i.PropertyId)).ToList();
        var payments = rm.Payments.Find(p => p.PropertyId.HasValue && scope.Contains(p.PropertyId.Value)).ToList();
        var entries = Data.CashEntries.GetAll().Where(e => e.PropertyId is { } pid ? scope.Contains(pid) : propertyId is null && User.ScopedPropertyIds is null).ToList();
        var categories = Data.CashCategories.GetAll().ToDictionary(c => c.Id);
        var rooms = rm.Rooms.Find(r => scope.Contains(r.PropertyId)).ToList();
        var roomIds = rooms.Select(r => r.Id).ToArray();
        var reportStays = rm.Occupancies.Find(o => roomIds.Contains(o.RoomId));
        var rentable = rooms.Count(r => r.Status != RoomStatus.Hidden);

        bool IsRepair(CashEntry e) => e.TicketId is not null || (categories.TryGetValue(e.CategoryId, out var c) && TextSearch.Normalize(c.Name).Contains("sua chua"));

        decimal OccupancyAt(DateOnly date) => rentable == 0 ? 0
            : (decimal)rooms.Count(r => reportStays.Any(o => o.RoomId == r.Id && o.CoversDate(date))) / rentable;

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
                FinanceMetrics.DepositsHeld(rm.Deposits.Find(d => pRooms.Select(r => r.Id).ToArray().Contains(d.RoomId))));
        }).Where(p => p.Rooms > 0).OrderByDescending(p => p.Revenue).ToList();

        var roomRows = rooms.Select(r =>
        {
            var rInvoices = invoices.Where(i => i.RoomId == r.Id).ToList();
            var inRange = FinanceMetrics.ReceivableInPeriods(rInvoices, from, to).ToList();
            var days = reportStays.Where(o => o.RoomId == r.Id).Sum(o =>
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
            OperatingResult = totalRevenue - totalExpenses, DepositsHeld = FinanceMetrics.DepositsHeld(rm.Deposits.Find(d => roomIds.Contains(d.RoomId))),
            OnTimeRate = FinanceMetrics.OnTimeRate(invoices, rm.Ledger, from, to, Today), OccupancyRate = rentable == 0 ? 0 : (decimal)rooms.Count(r => r.Status == RoomStatus.Occupied) / rentable,
            Definitions = Definitions
        };
    }

    public async Task<OperationResult<string>> ExportCsvAsync(string table, BillingMonth from, BillingMonth to, int? propertyId, CancellationToken ct = default)
    {
        if (Require(Permission.ExportData) is { } denied) return OperationResult<string>.Fail(denied.ErrorSummary);
        var report = await GetAsync(from, to, propertyId, ct);
        return Data.Read(() =>
        {
            var rm = Mapper();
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
                    foreach (var i in rm.Invoices.Find(i => scope.Contains(i.PropertyId) && i.Period >= report.From && i.Period <= report.To).OrderBy(i => i.Period).ThenBy(i => i.Code).Select(rm.ToRow))
                        Row(i.Code, i.Period.ToString(), i.RoomCode, i.TenantName, i.PropertyName, DateFormats.Date(i.IssueDate), DateFormats.Date(i.DueDate), i.Total, i.Paid, i.Outstanding,
                            StatusMapper.Map(i.Status).Label);
                    break;
                case "payments":
                    Row("Mã giao dịch", "Thời điểm", "Khách", "Phòng", "Số tiền", "Hình thức", "Tham chiếu", "Hóa đơn", "Trạng thái", "Người ghi");
                    var pscope = ScopedPropertyIds(propertyId);
                    foreach (var p in rm.Payments.Find(p => p.PropertyId.HasValue && pscope.Contains(p.PropertyId.Value))
                        .Where(p => DateOnly.FromDateTime(p.ReceivedAt) >= report.From.FirstDay && DateOnly.FromDateTime(p.ReceivedAt) <= report.To.LastDay)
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
