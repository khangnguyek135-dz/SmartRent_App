using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Domain;

public static class ContractRules
{
    public static readonly int[] QuickDurations = [3, 6, 12, 24];

    /// <summary>
    /// Ngày kết thúc = ngày bắt đầu + N tháng − 1 ngày.
    /// Nếu ngày kỷ niệm bị dồn về cuối tháng (bắt đầu 29/30/31) thì hợp đồng kết thúc vào ngày cuối tháng đó.
    /// Ví dụ: 01/10/2026 + 3 → 31/12/2026; 31/01/2027 + 1 → 28/02/2027.
    /// </summary>
    public static DateOnly EndDate(DateOnly start, int months)
    {
        if (months <= 0) throw new ArgumentOutOfRangeException(nameof(months));
        var anniversary = start.AddMonths(months);
        return anniversary.Day != start.Day
            ? new DateOnly(anniversary.Year, anniversary.Month, DateTime.DaysInMonth(anniversary.Year, anniversary.Month))
            : anniversary.AddDays(-1);
    }

    public static ContractDisplayStatus DisplayStatus(Contract contract, DateOnly today, int warningDays = 30) => contract.Status switch
    {
        ContractStatus.Draft => ContractDisplayStatus.Draft,
        ContractStatus.Terminated => ContractDisplayStatus.Terminated,
        ContractStatus.Expired => ContractDisplayStatus.Expired,
        _ when contract.EndDate < today => ContractDisplayStatus.Expired,
        _ when contract.EndDate.DayNumber - today.DayNumber <= warningDays => ContractDisplayStatus.ExpiringSoon,
        _ => ContractDisplayStatus.Active
    };

    public static int DaysRemaining(Contract contract, DateOnly today) => contract.EndDate.DayNumber - today.DayNumber;
}

public static class InvoiceRules
{
    /// <summary>
    /// Trạng thái hiển thị suy ra từ trạng thái lưu trữ + số tiền đã thanh toán hợp lệ + hạn.
    /// Không bao giờ tự hủy hóa đơn vì quá hạn.
    /// </summary>
    public static InvoiceDisplayStatus DisplayStatus(Invoice invoice, decimal paid, DateOnly today)
    {
        if (invoice.Status == InvoiceStatus.Cancelled) return InvoiceDisplayStatus.Cancelled;
        if (invoice.Status == InvoiceStatus.Draft) return InvoiceDisplayStatus.Draft;
        if (paid >= invoice.Total) return InvoiceDisplayStatus.Paid;
        if (today > invoice.DueDate) return InvoiceDisplayStatus.Overdue;
        return paid > 0 ? InvoiceDisplayStatus.PartiallyPaid : InvoiceDisplayStatus.Pending;
    }

    public static bool IsOpen(InvoiceDisplayStatus s) =>
        s is InvoiceDisplayStatus.Pending or InvoiceDisplayStatus.PartiallyPaid or InvoiceDisplayStatus.Overdue;
}

/// <summary>Cảnh báo tiêu thụ bất thường: vượt hệ số × trung bình tối đa 3 kỳ trước và vượt ngưỡng sàn.</summary>
public static class ConsumptionRules
{
    public static bool IsAnomaly(decimal current, IReadOnlyList<decimal> previous, decimal factor, decimal minimum)
    {
        if (previous.Count == 0 || current < minimum) return false;
        var avg = previous.TakeLast(3).Average();
        return avg > 0 && current > avg * factor && current - avg >= minimum;
    }

    public static decimal? AverageOfLast(IReadOnlyList<decimal> previous, int count = 3) =>
        previous.Count == 0 ? null : Math.Round(previous.TakeLast(count).Average(), 1);
}

public static class SlaRules
{
    public static TimeSpan For(TicketPriority priority) => priority switch
    {
        TicketPriority.Urgent => TimeSpan.FromHours(4),
        TicketPriority.High => TimeSpan.FromHours(12),
        TicketPriority.Normal => TimeSpan.FromHours(48),
        _ => TimeSpan.FromHours(96)
    };

    public static bool IsClosed(TicketStatus s) => s is TicketStatus.Resolved or TicketStatus.Closed or TicketStatus.Cancelled;

    /// <summary>Ticket còn mở (đếm cho KPI “đang xử lý”).</summary>
    public static bool IsOpen(TicketStatus s) => !IsClosed(s);

    public static string Describe(MaintenanceTicket t, DateTime now)
    {
        if (IsClosed(t.Status)) return "Đã đóng";
        var left = t.SlaDueAt - now;
        if (left.TotalMinutes < 0)
        {
            var over = -left;
            return over.TotalHours >= 24 ? $"Quá hạn {(int)over.TotalDays} ngày" : $"Quá hạn {Math.Max(1, (int)over.TotalHours)} giờ";
        }
        return left.TotalHours >= 24 ? $"Còn {(int)left.TotalDays} ngày" : $"Còn {Math.Max(1, (int)left.TotalHours)} giờ";
    }

    public static bool IsBreached(MaintenanceTicket t, DateTime now) => !IsClosed(t.Status) && now > t.SlaDueAt;

    /// <summary>Gợi ý loại & mức ưu tiên từ tiêu đề (giữ hành vi website: “mất nước” → Nước/ống, Khẩn cấp).</summary>
    public static (TicketCategory Category, TicketPriority Priority) Infer(string title, string? description)
    {
        // So khớp theo từ nguyên vẹn để tránh “phong” (phòng) khớp nhầm “ong” (ống).
        var text = $" {string.Join(' ', TextSearch.Normalize($"{title} {description}").Split(' ', StringSplitOptions.RemoveEmptyEntries))} ";
        var category = text switch
        {
            _ when HasWord(text, "may lanh", "dieu hoa", "tu lanh", "may giat", "nong lanh", "binh nong lanh") => TicketCategory.Appliance,
            _ when HasWord(text, "wifi", "mang", "internet", "router") => TicketCategory.Internet,
            _ when HasWord(text, "nuoc", "ong nuoc", "ro ri", "tac", "bon cau", "voi", "thoat nuoc") => TicketCategory.Plumbing,
            _ when HasWord(text, "dien", "o cam", "bong den", "den", "cau dao", "chap") => TicketCategory.Electrical,
            _ when HasWord(text, "tham", "dot", "nut", "tran", "tuong") => TicketCategory.Structure,
            _ when HasWord(text, "trom", "khoa", "camera", "an ninh") => TicketCategory.Security,
            _ when HasWord(text, "ve sinh", "rac", "don dep") => TicketCategory.Cleaning,
            _ when HasWord(text, "giuong", "tu quan ao", "ban ghe", "ghe", "cua", "nem") => TicketCategory.Furniture,
            _ => TicketCategory.Other
        };
        var priority = text switch
        {
            _ when HasWord(text, "mat nuoc", "mat dien", "chay no", "boc chay", "khoi", "chap dien", "ngap", "khan cap", "gap") => TicketPriority.Urgent,
            _ when HasWord(text, "hong", "ro ri", "tac", "khong hoat dong", "khong chay") => TicketPriority.High,
            _ => TicketPriority.Normal
        };
        return (category, priority);
    }

    private static bool HasWord(string paddedText, params string[] phrases) => phrases.Any(p => paddedText.Contains($" {p} "));
}

/// <summary>Ma trận chuyển trạng thái ticket. Mở lại là thao tác riêng.</summary>
public static class TicketWorkflow
{
    private static readonly Dictionary<TicketStatus, TicketStatus[]> Allowed = new()
    {
        [TicketStatus.New] = [TicketStatus.Acknowledged, TicketStatus.InProgress, TicketStatus.Cancelled],
        [TicketStatus.Acknowledged] = [TicketStatus.InProgress, TicketStatus.AwaitingParts, TicketStatus.Resolved, TicketStatus.Cancelled],
        [TicketStatus.InProgress] = [TicketStatus.AwaitingParts, TicketStatus.Resolved, TicketStatus.Cancelled],
        [TicketStatus.AwaitingParts] = [TicketStatus.InProgress, TicketStatus.Resolved, TicketStatus.Cancelled],
        [TicketStatus.Resolved] = [TicketStatus.Closed],
        [TicketStatus.Closed] = [],
        [TicketStatus.Cancelled] = []
    };

    public static IReadOnlyList<TicketStatus> NextStatuses(TicketStatus current) => Allowed[current];
    public static bool CanTransition(TicketStatus from, TicketStatus to) => Allowed[from].Contains(to);
    public static bool CanReopen(TicketStatus s) => s is TicketStatus.Resolved or TicketStatus.Closed or TicketStatus.Cancelled;
}

/// <summary>Quyền mặc định của từng vai trò (mô phỏng phía frontend — backend phải kiểm tra lại).</summary>
public static class PermissionMatrix
{
    public static Dictionary<UserRole, HashSet<Permission>> CreateDefaults()
    {
        var all = Enum.GetValues<Permission>().ToHashSet();
        return new Dictionary<UserRole, HashSet<Permission>>
        {
            [UserRole.Owner] = all,
            [UserRole.Admin] = all.Where(p => p != Permission.ManageWebsiteIntegration).ToHashSet(),
            [UserRole.Manager] =
            [
                Permission.ViewDashboard, Permission.ViewProperties, Permission.ViewRooms, Permission.ManageRooms,
                Permission.ViewTenants, Permission.ManageTenants, Permission.ViewSensitiveTenantData,
                Permission.ViewContracts, Permission.ManageContracts, Permission.ManageOccupancy,
                Permission.ViewUtilities, Permission.ManageUtilities, Permission.ViewInvoices,
                Permission.RecordPayments, Permission.ManageDeposits,
                Permission.ViewTickets, Permission.ManageTickets, Permission.ViewAssets, Permission.ManageAssets,
                Permission.ViewNotifications, Permission.ViewReports, Permission.UseAiAssistant
            ],
            [UserRole.Accountant] =
            [
                Permission.ViewDashboard, Permission.ViewProperties, Permission.ViewRooms, Permission.ViewTenants,
                Permission.ViewContracts, Permission.ViewUtilities, Permission.ManageBilling, Permission.LockBillingPeriod,
                Permission.ViewInvoices, Permission.AdjustInvoices, Permission.CancelInvoices,
                Permission.RecordPayments, Permission.VoidPayments, Permission.ManageDeposits,
                Permission.ViewFinance, Permission.ManageFinance, Permission.ViewReports, Permission.ExportData,
                Permission.ViewNotifications, Permission.UseAiAssistant
            ],
            [UserRole.Staff] =
            [
                Permission.ViewDashboard, Permission.ViewRooms, Permission.ViewTenants,
                Permission.ViewUtilities, Permission.ManageUtilities,
                Permission.ViewTickets, Permission.ManageTickets, Permission.ViewAssets,
                Permission.ViewNotifications
            ]
        };
    }
}
