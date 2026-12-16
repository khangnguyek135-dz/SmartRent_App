using System.Text;
using System.Text.RegularExpressions;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// SmartRent AI bản demo: nhận diện ý định bằng từ khóa (không phân biệt dấu), lấy số liệu qua chính các service nghiệp vụ trong phạm vi quyền
/// của người dùng, trả lời kèm card mở đối tượng, gợi ý tiếp theo và nguồn dữ liệu. Không gọi mô hình bên ngoài, không dùng API key.
/// Yêu cầu gửi email/thanh toán/xóa dữ liệu được từ chối trung thực; hành động đề xuất chỉ thực hiện thao tác mô phỏng sau khi xác nhận.
/// </summary>
public sealed partial class MockAiAssistantService(
    IDataContext data, IUserContext user, IClock clock,
    IDashboardService dashboard, IInvoiceService invoices, IRoomService rooms, ITicketService tickets, IContractService contracts,
    ITenantService tenants, IOccupancyService occupancy, IReportService reports, IDepositService deposits)
    : DemoServiceBase(data, user, clock), IAiAssistantService
{
    private sealed class Draft
    {
        public StringBuilder Text { get; } = new();
        public List<AiResultCard> Cards { get; } = [];
        public List<string> FollowUps { get; } = [];
        public List<string> Sources { get; } = [];
        public AiProposedAction? Action { get; set; }
        public bool Unsupported { get; set; }
        public Draft Line(string s = "") { Text.AppendLine(s); return this; }
    }

    public bool IsEnabled => Data.Settings.Ai.Enabled && User.Can(Permission.UseAiAssistant);

    public IReadOnlyList<string> GetSuggestions() => Data.Settings.Ai.ShowSuggestions
        ?
        [
            "Tổng quan hôm nay", "Doanh thu tháng này", "Phòng trống", "Hóa đơn chưa thanh toán", "Ticket mới",
            "Khách thuê cần xử lý", "Hợp đồng sắp hết hạn", "Chi phí sửa chữa tháng này", "Soạn email nhắc nợ", "SmartRent AI làm được gì?"
        ]
        : [];

    private int? CurrentUserId => User.CurrentUser?.Id;

    public Task<IReadOnlyList<AiConversationSummary>> GetConversationsAsync(CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<AiConversationSummary>>(Data.Read(() => Data.AiConversations.GetAll()
            .Where(c => c.UserId == CurrentUserId)
            .OrderByDescending(c => c.UpdatedAt)
            .Select(c => new AiConversationSummary(c.Id, c.Title, c.UpdatedAt, c.Messages.Count,
                c.Messages.LastOrDefault(m => m.Role == AiRole.User)?.Text))
            .ToList()));

    public Task<AiConversation?> GetConversationAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Data.Read(() => Data.AiConversations.GetById(id) is { } c && c.UserId == CurrentUserId ? c : null));

    public async Task<OperationResult<AiReply>> AskAsync(int? conversationId, string message, CancellationToken ct = default)
    {
        if (!User.Can(Permission.UseAiAssistant)) return OperationResult<AiReply>.Fail("Vai trò hiện tại không được dùng SmartRent AI.");
        if (!Data.Settings.Ai.Enabled) return OperationResult<AiReply>.Fail("SmartRent AI đang tắt trong Cài đặt › SmartRent AI.");
        var text = message?.Trim() ?? string.Empty;
        if (text.Length == 0) return OperationResult<AiReply>.Fail("Message", "Nhập câu hỏi.");
        if (text.Length > IAiAssistantService.MaxMessageLength) return OperationResult<AiReply>.Fail("Message", $"Tối đa {IAiAssistantService.MaxMessageLength} ký tự.");
        AiConversation? conversation = null;
        if (conversationId is { } cid)
        {
            conversation = Data.AiConversations.GetById(cid);
            if (conversation is null || conversation.UserId != CurrentUserId) return OperationResult<AiReply>.Fail("Không tìm thấy hội thoại.");
        }

        await SimulateLatencyAsync(ct, 2.5);
        var draft = await AnswerAsync(text, ct);
        if (!Data.Settings.Ai.AllowProposedActions) draft.Action = null;
        if (!Data.Settings.Ai.ShowSuggestions) draft.FollowUps.Clear();

        var question = new AiMessage { Role = AiRole.User, Text = text, At = Now };
        var answer = new AiMessage
        {
            Role = AiRole.Assistant, Text = draft.Text.ToString().TrimEnd(), At = Now, IsUnsupported = draft.Unsupported, Cards = draft.Cards,
            FollowUps = draft.FollowUps.Distinct().Take(4).ToList(), ProposedAction = draft.Action,
            SourceSummary = draft.Sources.Count == 0 ? null : $"Nguồn: {string.Join(" · ", draft.Sources.Distinct())} (dữ liệu demo, trong phạm vi quyền của bạn)"
        };
        var id = Data.Write(() =>
        {
            conversation ??= Data.AiConversations.Add(new AiConversation { UserId = CurrentUserId ?? 0, Title = Title(text), CreatedAt = Now });
            conversation.Messages.Add(question);
            conversation.Messages.Add(answer);
            conversation.UpdatedAt = Now;
            return conversation.Id;
        }, EntityKind.AiConversation);
        return OperationResult<AiReply>.Ok(new AiReply(id, question, answer));
    }

    private static string Title(string text) => text.Length <= 48 ? text : text[..45].TrimEnd() + "…";

    public async Task<OperationResult> ConfirmActionAsync(int conversationId, string messageId, CancellationToken ct = default)
    {
        var (conversation, message) = Find(conversationId, messageId);
        if (message?.ProposedAction is not { } action) return OperationResult.Fail("Không tìm thấy hành động đề xuất.");
        if (action.IsConfirmed || action.IsDismissed) return OperationResult.Fail("Hành động đã được xử lý trước đó.");
        string result;
        switch (action.Kind)
        {
            case "remind-overdue":
                var done = 0;
                foreach (var id in action.TargetIds)
                    if ((await invoices.RemindAsync(id, ct)).Success) done++;
                result = $"Đã ghi nhận nhắc thanh toán (mô phỏng) cho {done}/{action.TargetIds.Count} hóa đơn — chưa gửi tin nhắn/email thật.";
                break;
            case "draft-email":
                result = "Đã lưu bản nháp trong hội thoại. Email KHÔNG được gửi — sao chép nội dung để gửi qua kênh của bạn.";
                break;
            default:
                return OperationResult.Fail("Hành động không được hỗ trợ trong bản demo.");
        }
        Data.Write(() =>
        {
            action.IsConfirmed = true;
            action.ResultMessage = result;
            conversation!.UpdatedAt = Now;
            Audit("Xác nhận đề xuất AI", EntityKind.AiConversation, conversation.Id, conversation.Title, $"{action.Title} — {result}");
        }, EntityKind.AiConversation);
        return OperationResult.Ok(result);
    }

    public Task<OperationResult> DismissActionAsync(int conversationId, string messageId, CancellationToken ct = default)
    {
        var (conversation, message) = Find(conversationId, messageId);
        if (message?.ProposedAction is not { } action) return Task.FromResult(OperationResult.Fail("Không tìm thấy hành động đề xuất."));
        if (action.IsConfirmed || action.IsDismissed) return Task.FromResult(OperationResult.Ok("Đã xử lý trước đó."));
        Data.Write(() =>
        {
            action.IsDismissed = true;
            conversation!.UpdatedAt = Now;
        }, EntityKind.AiConversation);
        return Task.FromResult(OperationResult.Ok("Đã bỏ qua đề xuất."));
    }

    public Task<OperationResult> DeleteConversationAsync(int id, CancellationToken ct = default)
    {
        var conversation = Data.AiConversations.GetById(id);
        if (conversation is null || conversation.UserId != CurrentUserId) return Task.FromResult(OperationResult.Fail("Không tìm thấy hội thoại."));
        Data.Write(() => Data.AiConversations.Remove(conversation.Id), EntityKind.AiConversation);
        return Task.FromResult(OperationResult.Ok("Đã xóa hội thoại khỏi lịch sử demo."));
    }

    private (AiConversation? Conversation, AiMessage? Message) Find(int conversationId, string messageId)
    {
        var c = Data.AiConversations.GetById(conversationId);
        return c is null || c.UserId != CurrentUserId ? (null, null) : (c, c.Messages.FirstOrDefault(m => m.Id == messageId));
    }

    // ───────────────────────── Nhận diện ý định ─────────────────────────

    private static bool Has(string text, params string[] keys) => keys.Any(k => text.Contains(k, StringComparison.Ordinal));

    private async Task<Draft> AnswerAsync(string question, CancellationToken ct)
    {
        var q = $" {TextSearch.Normalize(question)} ";
        if (Has(q, " xoa ", "xoa het", "xoa du lieu", "chuyen tien", "thanh toan ho", "tra tien", "gui email", "gui mail", "gui tin", "gui sms", "gui zalo", "hack", "mat khau"))
            return Refuse(q);
        if (Has(q, "lam duoc gi", "giup duoc gi", "huong dan", "tro giup", "ban la ai", "chatbot", "help"))
            return Help();
        if (Has(q, "soan email", "soan mail", "mau email", "viet email", "soan tin", "email nhac"))
            return await DraftEmailAsync(ct);
        if (Has(q, "du bao", "du doan", "forecast"))
            return await ForecastAsync(ct);
        if (Has(q, "sua chua", "chi phi bao tri")) return await RepairCostAsync(q, ct);
        if (Has(q, "doanh thu", "thu nhap", "da thu", "loi nhuan", "ket qua van hanh")) return await RevenueAsync(q, ct);
        if (Has(q, "phong trong", "con trong", "trong phong", "phong nao trong", "lap day", "ty le lap")) return await VacancyAsync(ct);
        if (Has(q, "chua thanh toan", "cong no", "qua han", "tre han", "no tien", "chua dong", " no ")) return await UnpaidAsync(ct);
        if (Has(q, "ticket", "su co", "bao tri", " hong ", "hu hong", "yeu cau sua")) return await TicketsAsync(ct);
        if (Has(q, "hop dong", "het han", "gia han")) return await ContractsAsync(ct);
        if (Has(q, "khach thue", "khach ", "can xu ly", "tien coc", " coc ")) return await TenantsAsync(ct);
        if (Has(q, "tong quan", "hom nay", "tinh hinh", "bao cao nhanh", "tom tat")) return await OverviewAsync(ct);
        return NotUnderstood();
    }

    private Draft Refuse(string q)
    {
        var d = new Draft();
        d.Line("Mình không thực hiện yêu cầu này trong bản demo.");
        d.Line();
        d.Line("SmartRent AI chỉ đọc số liệu và gợi ý. Các thao tác gửi email/tin nhắn, thanh toán, chuyển tiền hay xóa dữ liệu phải do bạn thực hiện trên màn hình nghiệp vụ tương ứng, có xác nhận và ghi nhật ký.");
        if (Has(q, "email", "mail", "tin", "sms", "zalo"))
        {
            d.Line("Bạn có thể yêu cầu “Soạn email nhắc nợ” để nhận bản nháp, rồi tự gửi qua kênh của mình.");
            d.FollowUps.Add("Soạn email nhắc nợ");
        }
        d.FollowUps.Add("SmartRent AI làm được gì?");
        return d;
    }

    private Draft Help()
    {
        var d = new Draft();
        d.Line("Mình là SmartRent AI (bản demo, chưa kết nối mô hình thật). Mình trả lời từ dữ liệu mẫu trong phạm vi quyền của bạn:");
        d.Line("• Tổng quan hôm nay: lấp đầy, công nợ quá hạn, ticket, hợp đồng cần xử lý.");
        d.Line("• Doanh thu theo tháng/quý/năm (cùng định nghĩa với Báo cáo).");
        d.Line("• Phòng trống, hóa đơn chưa thanh toán, ticket mới, hợp đồng sắp hết hạn, khách cần xử lý.");
        d.Line("• Soạn bản nháp email nhắc nợ (không tự gửi).");
        d.Line();
        d.Line("Mình KHÔNG gửi email, thanh toán, xóa hay sửa dữ liệu. Đề xuất hành động luôn cần bạn xác nhận và chỉ thực hiện thao tác mô phỏng an toàn.");
        d.FollowUps.AddRange(["Tổng quan hôm nay", "Doanh thu tháng này", "Hóa đơn chưa thanh toán"]);
        return d;
    }

    private Draft NotUnderstood()
    {
        var d = new Draft { Unsupported = true };
        d.Line("Mình chưa hiểu câu hỏi này. Bản demo nhận diện các chủ đề: tổng quan, doanh thu, phòng trống, công nợ, ticket, hợp đồng, khách thuê, chi phí sửa chữa, soạn email nhắc nợ.");
        d.Line("Hãy thử một câu hỏi gợi ý bên dưới.");
        d.FollowUps.AddRange(["Tổng quan hôm nay", "Phòng trống", "Ticket mới", "SmartRent AI làm được gì?"]);
        return d;
    }

    private BillingMonth CurrentPeriod => BillingMonth.FromDate(Today);

    private async Task<Draft> OverviewAsync(CancellationToken ct)
    {
        var d = new Draft();
        var m = CurrentPeriod;
        var data = await dashboard.GetAsync(new DashboardFilter(null, PeriodMode.Month, m, m.Year, Today, Today), ct);
        d.Line($"Tổng quan ngày {DateFormats.Date(Today)}:");
        d.Line($"• Lấp đầy {data.OccupancyRate:P0}: {data.OccupiedRooms}/{data.RentableRooms} phòng có khách, {data.AvailableRooms} phòng trống, {data.MaintenanceRooms} phòng bảo trì.");
        d.Line($"• Doanh thu kỳ {m.Label}: {Money.Format(data.Revenue)} · đã thu {Money.Format(data.CollectedForPeriod)} ({data.CollectionRate:P0}).");
        d.Line($"• Công nợ hiện tại {Money.Format(data.Outstanding)}, trong đó quá hạn {Money.Format(data.OverdueAmount)} ({data.OverdueCount} hóa đơn).");
        d.Line($"• Ticket đang mở {data.OpenTickets} ({data.UrgentTickets} khẩn cấp/quá SLA, {data.NewTickets} mới).");
        d.Line($"• Hợp đồng sắp hết hạn {data.ExpiringContracts}, đã hết hạn {data.ExpiredContracts}; {data.OccupanciesWithoutContract} khách đang ở chưa có hợp đồng.");
        if (data.OverdueCount > 0) d.Line().Line("Gợi ý: ưu tiên liên hệ các hóa đơn quá hạn lâu nhất và xử lý ticket khẩn cấp trước.");
        d.Cards.Add(Card("Công nợ quá hạn", Money.Format(data.OverdueAmount), $"{data.OverdueCount} hóa đơn", StatusTone.Danger, EntityKind.Invoice, filter: "Overdue"));
        d.Cards.Add(Card("Phòng trống", data.AvailableRooms.ToString(), "Sẵn sàng cho thuê", StatusTone.Success, EntityKind.Room, filter: "available"));
        d.Cards.Add(Card("Ticket đang mở", data.OpenTickets.ToString(), $"{data.UrgentTickets} khẩn cấp/quá SLA", StatusTone.Warning, EntityKind.Ticket, filter: "open"));
        d.Cards.Add(Card("Hợp đồng sắp hết hạn", data.ExpiringContracts.ToString(), "Cần gia hạn hoặc thanh lý", StatusTone.Purple, EntityKind.Contract, filter: "ExpiringSoon"));
        d.Sources.Add("Bảng điều khiển");
        d.FollowUps.AddRange(["Hóa đơn chưa thanh toán", "Ticket mới", "Hợp đồng sắp hết hạn", "Doanh thu tháng này"]);
        return d;
    }

    [GeneratedRegex(@"thang (\d{1,2})(?:[/ ](\d{4}))?")]
    private static partial Regex MonthRegex();

    [GeneratedRegex(@"(?:quy|q) ?([1-4])")]
    private static partial Regex QuarterRegex();

    /// <summary>Khoảng kỳ được nhắc trong câu hỏi; mặc định là tháng hiện tại.</summary>
    private (BillingMonth From, BillingMonth To, string Label) ParseRange(string q)
    {
        var current = CurrentPeriod;
        if (Has(q, "thang truoc")) { var p = current.Previous; return (p, p, p.Label); }
        if (Has(q, "nam nay")) return (new BillingMonth(current.Year, 1), current, $"năm {current.Year} (đến {current.Label})");
        if (Has(q, "nam ngoai", "nam truoc")) return (new BillingMonth(current.Year - 1, 1), new BillingMonth(current.Year - 1, 12), $"năm {current.Year - 1}");
        if (QuarterRegex().Match(q) is { Success: true } qm)
        {
            var quarter = int.Parse(qm.Groups[1].Value);
            var year = quarter * 3 - 2 > current.Month ? current.Year - 1 : current.Year;
            var from = new BillingMonth(year, quarter * 3 - 2);
            var to = new BillingMonth(year, quarter * 3);
            if (to > current) to = current;
            return (from, to, $"quý {quarter}/{year}");
        }
        if (MonthRegex().Match(q) is { Success: true } mm && int.TryParse(mm.Groups[1].Value, out var month) && month is >= 1 and <= 12)
        {
            var year = mm.Groups[2].Success ? int.Parse(mm.Groups[2].Value) : month > current.Month ? current.Year - 1 : current.Year;
            var p = new BillingMonth(year, month);
            return (p, p, p.Label);
        }
        return (current, current, current.Label);
    }

    private async Task<Draft> RevenueAsync(string q, CancellationToken ct)
    {
        var d = new Draft();
        var (from, to, label) = ParseRange(q);
        if (from > CurrentPeriod)
        {
            d.Line($"{label} chưa diễn ra — chưa có doanh thu. Bản demo không dự báo số liệu tương lai.");
            d.FollowUps.Add("Doanh thu tháng này");
            return d;
        }
        if (!User.Can(Permission.ViewReports) && !User.Can(Permission.ViewInvoices))
        {
            d.Line("Vai trò hiện tại không được xem số liệu doanh thu.");
            return d;
        }
        var report = await reports.GetAsync(from, to, null, ct);
        var rate = report.Revenue == 0 ? 0 : report.Collected / report.Revenue;
        d.Line($"Doanh thu {label} (theo kỳ hóa đơn, không gồm hóa đơn hủy và tiền cọc): {Money.Format(report.Revenue)}.");
        d.Line($"• Đã thu của các kỳ này: {Money.Format(report.Collected)} ({rate:P0}) · còn nợ {Money.Format(report.Outstanding)}.");
        d.Line($"• Chi phí vận hành: {Money.Format(report.Expenses)} → kết quả vận hành tạm tính {Money.FormatSigned(report.OperatingResult)}.");
        if (report.Months.Count > 1)
        {
            var best = report.Months.MaxBy(m => m.Revenue)!;
            d.Line($"• Kỳ cao nhất: {best.Period.Label} với {Money.Format(best.Revenue)}.");
        }
        var top = report.Properties.OrderByDescending(p => p.Revenue).FirstOrDefault();
        if (top is not null && top.Revenue > 0) d.Line($"• Cơ sở đóng góp nhiều nhất: {top.PropertyName} ({Money.Format(top.Revenue)}).");
        d.Cards.Add(Card("Doanh thu", Money.Format(report.Revenue), label, StatusTone.Primary, EntityKind.Report));
        d.Cards.Add(Card("Còn nợ", Money.Format(report.Outstanding), "Của các kỳ trong khoảng", StatusTone.Warning, EntityKind.Invoice, filter: "unpaid"));
        d.Sources.Add("Báo cáo");
        d.FollowUps.AddRange(["Doanh thu tháng trước", "Doanh thu quý này", "Hóa đơn chưa thanh toán"]);
        return d;
    }

    private async Task<Draft> VacancyAsync(CancellationToken ct)
    {
        var d = new Draft();
        if (!User.Can(Permission.ViewRooms)) { d.Line("Vai trò hiện tại không được xem phòng."); return d; }
        var list = await rooms.GetListAsync(new RoomQuery(Status: RoomStatus.Available, PageSize: 50, SortBy: "Rent"), ct);
        if (list.TotalCount == 0)
        {
            d.Line("Hiện không có phòng trống trong phạm vi của bạn.");
            d.FollowUps.Add("Hợp đồng sắp hết hạn");
            d.Sources.Add("Danh sách phòng");
            return d;
        }
        d.Line($"Có {list.TotalCount} phòng trống sẵn sàng cho thuê:");
        foreach (var r in list.Items.Take(6))
        {
            d.Line($"• {r.Code} · {r.PropertyName} — {Money.Format(r.MonthlyRent)}/tháng, cọc {Money.Format(r.Deposit)}, {r.Area:0.#} m²{(r.HasReservation ? " (đang có giữ chỗ)" : "")}.");
            d.Cards.Add(Card(r.Code, Money.Format(r.MonthlyRent), r.PropertyName, r.HasReservation ? StatusTone.Warning : StatusTone.Success, EntityKind.Room, r.Id));
        }
        if (list.TotalCount > 6) d.Line($"… và {list.TotalCount - 6} phòng khác.");
        d.Cards.Add(Card("Xem tất cả phòng trống", list.TotalCount.ToString(), "Mở danh sách phòng", StatusTone.Primary, EntityKind.Room, filter: "available"));
        d.Sources.Add("Danh sách phòng");
        d.FollowUps.AddRange(["Tổng quan hôm nay", "Hợp đồng sắp hết hạn"]);
        return d;
    }

    private async Task<Draft> UnpaidAsync(CancellationToken ct)
    {
        var d = new Draft();
        if (!User.Can(Permission.ViewInvoices)) { d.Line("Vai trò hiện tại không được xem hóa đơn & công nợ."); return d; }
        var counts = await invoices.GetCountsAsync(null, null, ct);
        var overdue = await invoices.GetListAsync(new InvoiceQuery(Filter: "Overdue", PageSize: 50, SortBy: "Due"), ct);
        d.Line($"Công nợ hiện tại: {Money.Format(counts.Outstanding)} (tổng hợp lệ − đã phân bổ).");
        d.Line($"• Chờ thanh toán: {counts.Pending} · thanh toán một phần: {counts.PartiallyPaid} · quá hạn: {counts.Overdue} ({Money.Format(counts.OverdueAmount)}).");
        if (overdue.TotalCount > 0)
        {
            d.Line();
            d.Line("Quá hạn lâu nhất:");
            foreach (var i in overdue.Items.OrderBy(i => i.DueDate).Take(5))
            {
                var days = Today.DayNumber - i.DueDate.DayNumber;
                d.Line($"• {i.Code} — {i.TenantName}, phòng {i.RoomCode}: còn {Money.Format(i.Outstanding)}, quá hạn {days} ngày.");
                d.Cards.Add(Card(i.Code, Money.Format(i.Outstanding), $"{i.TenantName} · quá hạn {days} ngày", StatusTone.Danger, EntityKind.Invoice, i.Id));
            }
            if (User.Can(Permission.RecordPayments))
            {
                var ids = overdue.Items.Select(i => i.Id).ToList();
                d.Action = new AiProposedAction
                {
                    Kind = "remind-overdue", TargetIds = ids, Title = $"Ghi nhận nhắc thanh toán cho {ids.Count} hóa đơn quá hạn",
                    Description = "Chỉ ghi nhật ký “đã nhắc” trên từng hóa đơn (mô phỏng) — không gửi email/tin nhắn thật. Hóa đơn quá hạn không bị tự hủy.",
                    ConfirmLabel = "Ghi nhận nhắc"
                };
            }
        }
        else d.Line("Không có hóa đơn quá hạn. 👍");
        d.Cards.Add(Card("Công nợ theo tuổi nợ", Money.Format(counts.Outstanding), "Theo khách/phòng/cơ sở", StatusTone.Warning, EntityKind.Invoice, filter: "debt"));
        d.Sources.Add("Hóa đơn & công nợ");
        d.FollowUps.AddRange(["Soạn email nhắc nợ", "Khách thuê cần xử lý"]);
        return d;
    }

    private async Task<Draft> TicketsAsync(CancellationToken ct)
    {
        var d = new Draft();
        if (!User.Can(Permission.ViewTickets)) { d.Line("Vai trò hiện tại không được xem ticket."); return d; }
        var counts = await tickets.GetCountsAsync(null, ct);
        var open = await tickets.GetListAsync(new TicketQuery(Filter: "open", PageSize: 10), ct);
        d.Line($"Ticket đang mở: {counts.Open} (mới {counts.New}, đang xử lý {counts.InProgress}, chờ vật tư {counts.AwaitingParts}).");
        d.Line($"• Quá SLA: {counts.Breached} · chưa phân công: {counts.Unassigned}.");
        foreach (var t in open.Items.Take(5))
        {
            d.Line($"• {t.Code} — {t.Title} ({t.Location}): {StatusMapper.Map(t.Priority).Label}, {StatusMapper.Map(t.Status).Label}, {t.SlaText}.");
            d.Cards.Add(Card(t.Code, StatusMapper.Map(t.Status).Label, t.Title, t.IsBreached ? StatusTone.Danger : StatusTone.Warning, EntityKind.Ticket, t.Id));
        }
        if (counts.Unassigned > 0) d.Line().Line("Gợi ý: phân công các ticket chưa có người xử lý để bắt đầu tính tiến độ.");
        d.Sources.Add("Ticket & bảo trì");
        d.FollowUps.AddRange(["Chi phí sửa chữa tháng này", "Tổng quan hôm nay"]);
        return d;
    }

    private async Task<Draft> RepairCostAsync(string q, CancellationToken ct)
    {
        var d = new Draft();
        if (!User.Can(Permission.ViewReports) && !User.Can(Permission.ViewFinance))
        {
            d.Line("Vai trò hiện tại không được xem chi phí.");
            return d;
        }
        var (from, to, label) = ParseRange(q);
        var report = await reports.GetAsync(from, to, null, ct);
        var repair = report.Months.Sum(m => m.RepairCost);
        d.Line($"Chi phí sửa chữa {label}: {Money.Format(repair)} trên tổng chi {Money.Format(report.Expenses)}.");
        var categories = report.ExpenseByCategory.OrderByDescending(c => c.Amount).Take(3).ToList();
        if (categories.Count > 0) d.Line($"• Nhóm chi lớn nhất: {string.Join(", ", categories.Select(c => $"{c.Name} {Money.Format(c.Amount)}"))}.");
        d.Cards.Add(Card("Chi phí sửa chữa", Money.Format(repair), label, StatusTone.Warning, EntityKind.CashEntry, filter: "Expense"));
        d.Sources.Add("Báo cáo · Thu chi");
        d.FollowUps.AddRange(["Ticket mới", "Doanh thu tháng này"]);
        return d;
    }

    private async Task<Draft> ContractsAsync(CancellationToken ct)
    {
        var d = new Draft();
        if (!User.Can(Permission.ViewContracts)) { d.Line("Vai trò hiện tại không được xem hợp đồng."); return d; }
        var counts = await contracts.GetCountsAsync(null, ct);
        var expiring = await contracts.GetListAsync(new ContractQuery(Filter: "ExpiringSoon", PageSize: 20, SortBy: "End"), ct);
        d.Line($"Hợp đồng sắp hết hạn: {counts.ExpiringSoon} · đã hết hạn: {counts.Expired} · khách đang ở chưa có hợp đồng: {counts.Missing}.");
        foreach (var c in expiring.Items.OrderBy(c => c.EndDate).Take(5))
        {
            d.Line($"• {c.Code} — {c.TenantName}, phòng {c.RoomCode}: hết hạn {DateFormats.Date(c.EndDate)} (còn {c.DaysRemaining} ngày).");
            if (c.ContractId is { } id) d.Cards.Add(Card(c.Code ?? "Hợp đồng", DateFormats.Date(c.EndDate), c.TenantName, StatusTone.Purple, EntityKind.Contract, id));
        }
        if (counts.Missing > 0) d.Cards.Add(Card("Thiếu hợp đồng", counts.Missing.ToString(), "Khách đang ở chưa ký", StatusTone.Danger, EntityKind.Contract, filter: "missing"));
        d.Line().Line("Gia hạn tạo phiên bản mới nối tiếp; giá mới không làm thay đổi hóa đơn đã phát hành.");
        d.Sources.Add("Hợp đồng");
        d.FollowUps.AddRange(["Khách thuê cần xử lý", "Phòng trống"]);
        return d;
    }

    private async Task<Draft> TenantsAsync(CancellationToken ct)
    {
        var d = new Draft();
        if (!User.Can(Permission.ViewTenants)) { d.Line("Vai trò hiện tại không được xem khách thuê."); return d; }
        var debtors = await tenants.GetListAsync(new TenantQuery(Residency: TenantResidency.Staying, DebtOnly: true, PageSize: 50, SortBy: "Outstanding", Descending: true), ct);
        var unverified = await tenants.GetListAsync(new TenantQuery(NeedsVerification: true, PageSize: 1), ct);
        var occ = await occupancy.GetCountsAsync(null, ct);
        var depositTotals = User.Can(Permission.ManageDeposits) ? await deposits.GetTotalsAsync(null, ct) : null;
        d.Line("Khách thuê cần xử lý:");
        d.Line($"• Đang ở và còn nợ: {debtors.TotalCount} khách.");
        d.Line($"• Đang ở chưa có hợp đồng: {occ.MissingContract}.");
        d.Line($"• Hồ sơ cần xác minh: {unverified.TotalCount}.");
        if (depositTotals is not null)
            d.Line($"• Cọc còn thiếu {Money.Format(depositTotals.Shortfall)}; {depositTotals.PendingRefunds} đợt ở đã trả phòng còn giữ cọc chờ hoàn.");
        foreach (var t in debtors.Items.Take(4))
            d.Cards.Add(Card(t.FullName, Money.Format(t.Outstanding), $"{t.RoomCode} · {t.OverdueInvoices} HĐ quá hạn", t.OverdueInvoices > 0 ? StatusTone.Danger : StatusTone.Warning, EntityKind.Tenant, t.Id));
        if (occ.MissingContract > 0) d.Cards.Add(Card("Thiếu hợp đồng", occ.MissingContract.ToString(), "Lập & ký hợp đồng", StatusTone.Purple, EntityKind.Contract, filter: "missing"));
        d.Sources.Add("Khách thuê · Lưu trú · Sổ cọc");
        d.FollowUps.AddRange(["Hóa đơn chưa thanh toán", "Soạn email nhắc nợ"]);
        return d;
    }

    private async Task<Draft> DraftEmailAsync(CancellationToken ct)
    {
        var d = new Draft();
        if (!User.Can(Permission.ViewInvoices)) { d.Line("Vai trò hiện tại không được xem hóa đơn để soạn nhắc nợ."); return d; }
        var overdue = await invoices.GetListAsync(new InvoiceQuery(Filter: "Overdue", PageSize: 50, SortBy: "Due"), ct);
        var target = overdue.Items.OrderBy(i => i.DueDate).FirstOrDefault()
            ?? (await invoices.GetListAsync(new InvoiceQuery(Filter: "unpaid", PageSize: 1), ct)).Items.FirstOrDefault();
        if (target is null)
        {
            d.Line("Không có hóa đơn còn nợ để soạn nhắc.");
            return d;
        }
        var template = Data.Settings.EmailTemplates.FirstOrDefault(t => t.Key == "payment-reminder");
        var org = Data.Settings.Organization;
        var values = new Dictionary<string, string>
        {
            ["TenKhach"] = target.TenantName, ["MaHoaDon"] = target.Code, ["SoTienConLai"] = Money.Format(target.Outstanding),
            ["HanThanhToan"] = DateFormats.Date(target.DueDate), ["HoTro"] = Data.Settings.Support.SupportPhone,
            ["TenDonVi"] = string.IsNullOrWhiteSpace(org.LegalName) ? "SmartRent" : org.LegalName, ["Phong"] = target.RoomCode, ["Ky"] = target.Period.Label
        };
        string Render(string s) => VariableRegex().Replace(s, m => values.TryGetValue(m.Groups[1].Value, out var v) ? v : m.Value);
        var subject = Render(template?.Subject ?? "[SmartRent] Nhắc thanh toán hóa đơn {MaHoaDon}");
        var body = Render(template?.Body ?? "Chào {TenKhach},\n\nHóa đơn {MaHoaDon} còn {SoTienConLai}, hạn {HanThanhToan}.\n\nTrân trọng,\n{TenDonVi}");
        d.Line($"Bản nháp email nhắc nợ cho {target.TenantName} (hóa đơn {target.Code}, theo mẫu “Nhắc thanh toán” trong Cài đặt):");
        d.Line();
        d.Line($"Tiêu đề: {subject}");
        d.Line();
        d.Line(body);
        d.Line();
        d.Line("Lưu ý: mình KHÔNG gửi email. Sao chép nội dung và gửi qua kênh của bạn.");
        d.Cards.Add(Card(target.Code, Money.Format(target.Outstanding), $"{target.TenantName} · hạn {DateFormats.Date(target.DueDate)}", StatusTone.Danger, EntityKind.Invoice, target.Id));
        d.Action = new AiProposedAction
        {
            Kind = "draft-email", TargetIds = [target.Id], Title = "Lưu bản nháp nhắc nợ", Description = "Lưu bản nháp vào hội thoại để dùng lại — không gửi email.",
            ConfirmLabel = "Lưu bản nháp", Draft = $"{subject}\n\n{body}"
        };
        d.Sources.Add("Hóa đơn · Mẫu email");
        d.FollowUps.AddRange(["Hóa đơn chưa thanh toán", "Khách thuê cần xử lý"]);
        return d;
    }

    [GeneratedRegex(@"\{(\w+)\}")]
    private static partial Regex VariableRegex();

    private async Task<Draft> ForecastAsync(CancellationToken ct)
    {
        var d = new Draft { Unsupported = true };
        d.Line("Bản demo chưa có mô hình dự báo — mình không đưa ra con số dự báo để tránh hiểu nhầm.");
        if (User.Can(Permission.ViewReports))
        {
            var report = await reports.GetAsync(CurrentPeriod.AddMonths(-3), CurrentPeriod.Previous, null, ct);
            if (report.Months.Count > 0)
            {
                d.Line();
                d.Line("Số liệu thực tế 3 tháng gần nhất để bạn tham khảo:");
                foreach (var m in report.Months) d.Line($"• {m.Period.Label}: doanh thu {Money.Format(m.Revenue)}, lấp đầy {m.OccupancyRate:P0}.");
                d.Sources.Add("Báo cáo");
            }
        }
        d.FollowUps.AddRange(["Doanh thu tháng này", "Phòng trống"]);
        return d;
    }

    private static AiResultCard Card(string title, string? value, string? subtitle, StatusTone tone, EntityKind kind, int? id = null, string? filter = null) =>
        new() { Title = title, Value = value, Subtitle = subtitle, Tone = tone, TargetKind = kind, TargetId = id, NavigationKey = filter };
}
