using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Ticket &amp; bảo trì: tiếp nhận (gợi ý loại/ưu tiên), phân công, SLA theo ưu tiên, trạng thái theo ma trận cho phép, hội thoại với khách
/// (mô phỏng — không gửi tin thật) và ghi chú nội bộ, mở lại có lý do, chi phí sửa chữa liên kết đúng một khoản chi trong Thu chi.
/// </summary>
public sealed class TicketService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), ITicketService
{
    private bool TicketInScope(MaintenanceTicket t) => InScope(t.PropertyId);

    private TicketRow ToRow(DtoMapper rm, MaintenanceTicket t)
    {
        var property = t.PropertyId is { } pid && rm.Properties.TryGetValue(pid, out var p) ? p.Name : null;
        var room = t.RoomId is { } rid && rm.Rooms.TryGetValue(rid, out var r) ? r.Code : null;
        var shortProperty = property?.Replace("SmartRent ", "");
        var location = room is null ? shortProperty ?? "—" : $"{room} · {shortProperty}";
        var assignee = t.AssigneeUserId is { } uid && rm.Users.TryGetValue(uid, out var u) ? u.FullName : null;
        var last = new[] { t.ReportedAt }.Concat(t.Messages.Select(m => m.At)).Concat(t.Events.Select(e => e.At)).Max();
        return new TicketRow(t.Id, t.Code, t.Title, t.Category, t.Priority, t.Status, t.PropertyId, property, t.RoomId, room, location, t.ReporterName,
            t.ReportedByStaff, t.AssigneeUserId, assignee, t.ReportedAt, t.SlaDueAt, SlaRules.Describe(t, Now), SlaRules.IsBreached(t, Now),
            t.Messages.Count, t.EstimatedCost, t.ActualCost, t.ReopenCount, last);
    }

    private static bool Matches(TicketRow r, string filter) => filter switch
    {
        "open" => SlaRules.IsOpen(r.Status),
        "New" => r.Status == TicketStatus.New,
        "InProgress" => r.Status is TicketStatus.Acknowledged or TicketStatus.InProgress,
        "AwaitingParts" => r.Status == TicketStatus.AwaitingParts,
        "breached" => r.IsBreached,
        "unassigned" => SlaRules.IsOpen(r.Status) && r.AssigneeId is null,
        "Resolved" => r.Status == TicketStatus.Resolved,
        "Closed" => r.Status == TicketStatus.Closed,
        "Cancelled" => r.Status == TicketStatus.Cancelled,
        _ => true
    };

    private List<TicketRow> Rows(DtoMapper rm, int? propertyId)
    {
        var scope = ScopedPropertyIds(propertyId);
        var company = propertyId == null && User.CanAccessProperty(null);
        return Data.Tickets.Find(t => t.PropertyId.HasValue ? scope.Contains(t.PropertyId.Value) : company)
            .Select(t => ToRow(rm, t)).ToList();
    }

    public async Task<PagedResult<TicketRow>> GetListAsync(TicketQuery q, CancellationToken ct = default)
    {
        if (Data is IPageRepository sql)
        {
            var mapper = Mapper();
            return await QueryPage<TicketRow>(sql, q, ids =>
                Data.Tickets.Find(t => ids.Contains(t.Id)).Select(t => (t.Id, ToRow(mapper, t))), ct);
        }
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var rm = Mapper();
            var rows = Rows(rm, q.PropertyId)
                .Where(r => Matches(r, q.Filter))
                .Where(r => q.Priority is null || r.Priority == q.Priority)
                .Where(r => q.Category is null || r.Category == q.Category)
                .Where(r => q.AssigneeId is null || r.AssigneeId == q.AssigneeId)
                .Where(r => q.RoomId is null || r.RoomId == q.RoomId)
                .Where(r => TextSearch.Matches(q.Search, r.Code, r.Title, r.Location, r.ReporterName, r.AssigneeName));
            IEnumerable<TicketRow> sorted = (q.SortBy, q.Descending) switch
            {
                ("Code", false) => rows.OrderBy(r => r.Code),
                ("Code", true) => rows.OrderByDescending(r => r.Code),
                ("Reported", false) => rows.OrderBy(r => r.ReportedAt),
                ("Reported", true) => rows.OrderByDescending(r => r.ReportedAt),
                ("Sla", false) => rows.OrderBy(r => r.SlaDueAt),
                ("Sla", true) => rows.OrderByDescending(r => r.SlaDueAt),
                ("Priority", false) => rows.OrderBy(r => r.Priority),
                ("Priority", true) => rows.OrderByDescending(r => r.Priority),
                // Mặc định: đang mở trước, quá SLA trước, ưu tiên cao trước, hạn SLA gần trước; đã đóng theo thời gian mới nhất.
                _ => rows.OrderBy(r => SlaRules.IsOpen(r.Status) ? 0 : 1).ThenByDescending(r => r.IsBreached).ThenByDescending(r => r.Priority)
                    .ThenBy(r => SlaRules.IsOpen(r.Status) ? r.SlaDueAt : DateTime.MaxValue).ThenByDescending(r => r.LastActivityAt)
            };
            return Page(sorted, q.PageIndex, q.PageSize);
        });
    }

    public async Task<TicketCounts> GetCountsAsync(int? propertyId, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct, 0.3);
        return Data.Read(() =>
        {
            var rm = Mapper();
            var rows = Rows(rm, propertyId);
            int C(string f) => rows.Count(r => Matches(r, f));
            var month = BillingMonth.FromDate(Today);
            var ids = rows.Select(r => r.Id).ToArray();
            var tickets = Data.Tickets.Find(t => ids.Contains(t.Id));
            var cost = Data.CashEntries.Find(e => !e.IsVoided && e.TicketId != null && e.Date >= month.FirstDay && e.Date <= month.LastDay && tickets.Select(t => t.Id).ToArray().Contains(e.TicketId.Value))
                .Sum(e => e.Amount);
            var resolved = tickets.Where(t => t.ResolvedAt is not null && t.Status != TicketStatus.Cancelled).ToList();
            double? avg = resolved.Count == 0 ? null : resolved.Average(t => (t.ResolvedAt!.Value - t.ReportedAt).TotalHours);
            return new TicketCounts(C("open"), C("New"), C("InProgress"), C("AwaitingParts"), C("breached"), C("unassigned"), C("Resolved"), C("Closed"),
                C("Cancelled"), rows.Count, cost, avg);
        });
    }

    public async Task<TicketDetail?> GetDetailAsync(int id, CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var t = Data.Tickets.GetById(id);
            if (t is null || !TicketInScope(t)) return null;
            var rm = Mapper();
            var tenant = t.ReporterTenantId is { } tid && rm.Tenants.TryGetValue(tid, out var ten) ? ten : null;
            var canManage = User.Can(Permission.ManageTickets);
            var entry = t.CashEntryId is { } eid ? Data.CashEntries.GetById(eid) : null;
            return new TicketDetail
            {
                Ticket = t,
                Row = ToRow(rm, t),
                ReporterPhone = tenant?.Phone,
                ReporterTenantId = tenant?.Id,
                NextStatuses = canManage ? TicketWorkflow.NextStatuses(t.Status) : [],
                CanManage = canManage,
                CanReopen = canManage && TicketWorkflow.CanReopen(t.Status),
                CanRecordCost = User.Can(Permission.ManageFinance) && t.Status != TicketStatus.Cancelled && (entry is null || entry.IsVoided),
                CashEntryCode = entry is { IsVoided: false } ? entry.Code : null,
                RoomAssets = t.RoomId is { } rid
                    ? Data.Assets.Find(a => a.RoomId == rid && a.Condition != AssetCondition.Disposed).Select(rm.ToRow).OrderBy(a => a.Name).ToList()
                    : []
            };
        });
    }

    public (TicketCategory Category, TicketPriority Priority) Suggest(string title, string? description) => SlaRules.Infer(title ?? string.Empty, description);

    public IReadOnlyList<LookupItem> GetAssignees(int? propertyId) =>
        Data.Read(() => Data.Users.Find(u => u.Status == UserStatus.Active && (u.Role == UserRole.Staff || u.Role == UserRole.Manager || u.Role == UserRole.Admin || u.Role == UserRole.Owner))
            .Where(u => propertyId is null || u.HasFullScope || u.AllowedPropertyIds.Contains(propertyId.Value))
            .Where(u => Data.RolePermissions.TryGetValue(u.Role, out var set) && set.Contains(Permission.ManageTickets))
            .OrderBy(u => u.Role == UserRole.Staff ? 0 : 1).ThenBy(u => u.FullName)
            .Select(u => new LookupItem(u.Id, u.FullName, u.Title, u.AvatarHex)).ToList());

    private ValidationBag Validate(TicketInput input)
    {
        var errors = new ValidationBag();
        if (Validators.Text(input.Title, "tiêu đề", 120) is { } t) errors.Add(nameof(input.Title), t);
        else if (input.Title.Trim().Length < 5) errors.Add(nameof(input.Title), "Tiêu đề ít nhất 5 ký tự.");
        if (Validators.Text(input.Description, "mô tả", 2000) is { } d) errors.Add(nameof(input.Description), d);
        var property = Data.Properties.GetById(input.PropertyId);
        if (property is null || !InScope(property.Id)) errors.Add(nameof(input.PropertyId), "Vui lòng chọn cơ sở trong phạm vi được phân quyền.");
        if (input.RoomId is { } rid && Data.Rooms.GetById(rid)?.PropertyId != input.PropertyId) errors.Add(nameof(input.RoomId), "Phòng không thuộc cơ sở đã chọn.");
        if (input.ReporterTenantId is { } tid && Data.Tenants.GetById(tid) is null) errors.Add(nameof(input.ReporterTenantId), "Không tìm thấy khách.");
        if (input.AssigneeId is { } uid && GetAssignees(input.PropertyId).All(a => a.Id != uid)) errors.Add(nameof(input.AssigneeId), "Người được giao không xử lý được cơ sở này.");
        if (input.EstimatedCost is < 0) errors.Add(nameof(input.EstimatedCost), "Chi phí dự kiến không âm.");
        return errors;
    }

    public async Task<OperationResult<int>> CreateAsync(TicketInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageTickets) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct);
        var errors = Validate(input);
        if (errors.HasErrors) return OperationResult<int>.Fail(errors.Errors);
        var id = Data.Write(() =>
        {
            var tenant = input.ReporterTenantId is { } tid ? Data.Tenants.GetById(tid) : null;
            var ticket = Data.Tickets.Add(new MaintenanceTicket
            {
                Code = Data.NextCode("MT", BillingMonth.FromDate(Today)), Title = input.Title.Trim(), Description = input.Description.Trim(),
                Category = input.Category, Priority = input.Priority, Status = TicketStatus.New, PropertyId = input.PropertyId, RoomId = input.RoomId,
                ReporterTenantId = tenant?.Id, ReporterName = tenant?.FullName ?? User.ActorName, ReportedByStaff = tenant is null,
                ReportedAt = Now, SlaDueAt = Now + SlaRules.For(input.Priority), EstimatedCost = input.EstimatedCost
            });
            ticket.Messages.Add(new TicketMessage
            {
                At = Now, SenderName = ticket.ReporterName, SenderRole = tenant is null ? "Nhân viên" : "Khách thuê (nhân viên ghi hộ)", FromTenant = tenant is not null,
                Body = ticket.Description
            });
            ticket.Events.Add(new TicketEvent { At = Now, Actor = User.ActorName, Action = "Tạo ticket", Detail = $"{Labels.Of(input.Category)} · {StatusMapper.Map(input.Priority).Label}" });
            if (input.AssigneeId is { } uid)
            {
                ticket.AssigneeUserId = uid;
                ticket.Events.Add(new TicketEvent { At = Now, Actor = User.ActorName, Action = "Phân công", Detail = Data.Users.GetById(uid)?.FullName });
            }
            Audit("Tạo ticket", EntityKind.Ticket, ticket.Id, ticket.Code, ticket.Title, ticket.PropertyId);
            return ticket.Id;
        }, EntityKind.Ticket);
        return OperationResult<int>.Ok(id, "Đã tạo ticket.");
    }

    public async Task<OperationResult> UpdateAsync(int id, TicketInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageTickets) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var ticket = Data.Tickets.GetById(id);
        if (ticket is null || !TicketInScope(ticket)) return OperationResult.Fail("Không tìm thấy ticket.");
        if (SlaRules.IsClosed(ticket.Status)) return OperationResult.Fail("Ticket đã đóng — mở lại trước khi sửa.");
        var errors = Validate(input with { AssigneeId = null });
        if (errors.HasErrors) return OperationResult.Fail(errors.Errors);
        Data.Write(() =>
        {
            var changes = new List<string>();
            if (ticket.Priority != input.Priority)
            {
                changes.Add($"Ưu tiên {StatusMapper.Map(ticket.Priority).Label} → {StatusMapper.Map(input.Priority).Label}");
                ticket.Priority = input.Priority;
                // SLA tính lại từ thời điểm tiếp nhận theo ưu tiên mới.
                ticket.SlaDueAt = ticket.ReportedAt + SlaRules.For(input.Priority);
            }
            if (ticket.Category != input.Category) changes.Add($"Loại {Labels.Of(ticket.Category)} → {Labels.Of(input.Category)}");
            if (ticket.RoomId != input.RoomId || ticket.PropertyId != input.PropertyId) changes.Add("Đổi vị trí");
            ticket.Title = input.Title.Trim();
            ticket.Description = input.Description.Trim();
            ticket.Category = input.Category;
            ticket.PropertyId = input.PropertyId;
            ticket.RoomId = input.RoomId;
            ticket.EstimatedCost = input.EstimatedCost;
            ticket.Events.Add(new TicketEvent { At = Now, Actor = User.ActorName, Action = "Cập nhật thông tin", Detail = changes.Count > 0 ? string.Join("; ", changes) : null });
            Audit("Cập nhật ticket", EntityKind.Ticket, id, ticket.Code, changes.Count > 0 ? string.Join("; ", changes) : "Sửa nội dung", ticket.PropertyId);
        }, EntityKind.Ticket);
        return OperationResult.Ok("Đã cập nhật ticket.");
    }

    public async Task<OperationResult> ChangeStatusAsync(int id, TicketStatus next, string? note, CancellationToken ct = default)
    {
        if (Require(Permission.ManageTickets) is { } denied) return denied;
        await SimulateLatencyAsync(ct);
        var ticket = Data.Tickets.GetById(id);
        if (ticket is null || !TicketInScope(ticket)) return OperationResult.Fail("Không tìm thấy ticket.");
        if (!TicketWorkflow.CanTransition(ticket.Status, next))
            return OperationResult.Fail($"Không chuyển được từ “{StatusMapper.Map(ticket.Status).Label}” sang “{StatusMapper.Map(next).Label}”.");
        if (next == TicketStatus.Resolved && string.IsNullOrWhiteSpace(note)) return OperationResult.Fail("Note", "Ghi chú kết quả xử lý trước khi hoàn tất.");
        if (next == TicketStatus.Cancelled && (string.IsNullOrWhiteSpace(note) || note.Trim().Length < 5)) return OperationResult.Fail("Note", "Ghi lý do hủy (ít nhất 5 ký tự).");
        if (next is TicketStatus.InProgress or TicketStatus.AwaitingParts && ticket.AssigneeUserId is null)
            return OperationResult.Fail("Phân công người xử lý trước khi bắt đầu.");
        var before = ticket.Status;
        Data.Write(() =>
        {
            ticket.Status = next;
            if (next == TicketStatus.Acknowledged) ticket.AcknowledgedAt ??= Now;
            if (next == TicketStatus.InProgress) ticket.AcknowledgedAt ??= Now;
            if (next == TicketStatus.Resolved) { ticket.ResolvedAt = Now; ticket.ResolutionNote = note!.Trim(); }
            if (next is TicketStatus.Closed or TicketStatus.Cancelled) { ticket.ClosedAt = Now; ticket.ResolvedAt ??= Now; }
            ticket.Events.Add(new TicketEvent { At = Now, Actor = User.ActorName, Action = "Đổi trạng thái", Detail = $"{StatusMapper.Map(before).Label} → {StatusMapper.Map(next).Label}" });
            if (!string.IsNullOrWhiteSpace(note))
                ticket.Messages.Add(new TicketMessage { At = Now, SenderName = User.ActorName, SenderRole = User.Role is { } r ? StatusMapper.Map(r).Label : "Nhân viên", Body = note.Trim(), IsInternalNote = next == TicketStatus.Cancelled });
            Audit("Đổi trạng thái ticket", EntityKind.Ticket, id, ticket.Code, $"{StatusMapper.Map(before).Label} → {StatusMapper.Map(next).Label}", ticket.PropertyId,
                next == TicketStatus.Cancelled ? note : null, StatusMapper.Map(before).Label, StatusMapper.Map(next).Label);
        }, EntityKind.Ticket);
        return OperationResult.Ok($"Ticket chuyển sang “{StatusMapper.Map(next).Label}”.");
    }

    public async Task<OperationResult> AssignAsync(int id, int? userId, CancellationToken ct = default)
    {
        if (Require(Permission.ManageTickets) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.5);
        var ticket = Data.Tickets.GetById(id);
        if (ticket is null || !TicketInScope(ticket)) return OperationResult.Fail("Không tìm thấy ticket.");
        if (SlaRules.IsClosed(ticket.Status)) return OperationResult.Fail("Ticket đã đóng.");
        if (userId is { } uid && GetAssignees(ticket.PropertyId).All(a => a.Id != uid)) return OperationResult.Fail("Người được giao không xử lý được cơ sở này.");
        if (ticket.AssigneeUserId == userId) return OperationResult.Ok("Không có thay đổi.");
        var name = userId is { } u ? Data.Users.GetById(u)?.FullName : null;
        Data.Write(() =>
        {
            ticket.AssigneeUserId = userId;
            if (userId is not null && ticket.Status == TicketStatus.New)
            {
                ticket.Status = TicketStatus.Acknowledged;
                ticket.AcknowledgedAt = Now;
                ticket.Events.Add(new TicketEvent { At = Now, Actor = User.ActorName, Action = "Đổi trạng thái", Detail = "Mới → Đã tiếp nhận" });
            }
            ticket.Events.Add(new TicketEvent { At = Now, Actor = User.ActorName, Action = userId is null ? "Bỏ phân công" : "Phân công", Detail = name });
            Audit(userId is null ? "Bỏ phân công ticket" : "Phân công ticket", EntityKind.Ticket, id, ticket.Code, name ?? "Chưa giao", ticket.PropertyId);
        }, EntityKind.Ticket);
        return OperationResult.Ok(userId is null ? "Đã bỏ phân công." : $"Đã giao cho {name}.");
    }

    public async Task<OperationResult> AddMessageAsync(int id, string body, bool internalNote, CancellationToken ct = default)
    {
        if (Require(Permission.ManageTickets) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.5);
        var ticket = Data.Tickets.GetById(id);
        if (ticket is null || !TicketInScope(ticket)) return OperationResult.Fail("Không tìm thấy ticket.");
        if (Validators.Text(body, "nội dung", 2000) is { } error) return OperationResult.Fail("Body", error);
        Data.Write(() =>
        {
            ticket.Messages.Add(new TicketMessage
            {
                At = Now, SenderName = User.ActorName, SenderRole = User.Role is { } r ? StatusMapper.Map(r).Label : "Nhân viên", Body = body.Trim(), IsInternalNote = internalNote
            });
            if (!internalNote) ticket.AcknowledgedAt ??= Now;
        }, EntityKind.Ticket);
        return OperationResult.Ok(internalNote ? "Đã thêm ghi chú nội bộ." : "Đã lưu phản hồi (mô phỏng — chưa gửi tới khách vì chưa có kênh thật).");
    }

    public async Task<OperationResult> ReopenAsync(int id, string reason, CancellationToken ct = default)
    {
        if (Require(Permission.ManageTickets) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 0.5);
        var ticket = Data.Tickets.GetById(id);
        if (ticket is null || !TicketInScope(ticket)) return OperationResult.Fail("Không tìm thấy ticket.");
        if (!TicketWorkflow.CanReopen(ticket.Status)) return OperationResult.Fail("Ticket đang mở.");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5) return OperationResult.Fail("Reason", "Ghi lý do mở lại (ít nhất 5 ký tự).");
        var before = ticket.Status;
        Data.Write(() =>
        {
            ticket.Status = ticket.AssigneeUserId is null ? TicketStatus.New : TicketStatus.InProgress;
            ticket.ReopenCount++;
            ticket.ResolvedAt = null;
            ticket.ClosedAt = null;
            // SLA mới tính từ lúc mở lại.
            ticket.SlaDueAt = Now + SlaRules.For(ticket.Priority);
            ticket.Events.Add(new TicketEvent { At = Now, Actor = User.ActorName, Action = "Mở lại", Detail = reason.Trim() });
            ticket.Messages.Add(new TicketMessage { At = Now, SenderName = User.ActorName, SenderRole = "Mở lại", Body = reason.Trim(), IsInternalNote = true });
            Audit("Mở lại ticket", EntityKind.Ticket, id, ticket.Code, $"{StatusMapper.Map(before).Label} → {StatusMapper.Map(ticket.Status).Label} (lần {ticket.ReopenCount})", ticket.PropertyId, reason);
        }, EntityKind.Ticket);
        return OperationResult.Ok("Đã mở lại ticket.");
    }

    public async Task<OperationResult<int>> RecordCostAsync(int id, TicketCostInput input, CancellationToken ct = default)
    {
        if (Require(Permission.ManageFinance) is { } denied) return OperationResult<int>.Fail(denied.ErrorSummary);
        await SimulateLatencyAsync(ct);
        var ticket = Data.Tickets.GetById(id);
        if (ticket is null || !TicketInScope(ticket)) return OperationResult<int>.Fail("Không tìm thấy ticket.");
        if (ticket.Status == TicketStatus.Cancelled) return OperationResult<int>.Fail("Ticket đã hủy — không ghi chi phí.");
        if (ticket.CashEntryId is { } existing && Data.CashEntries.GetById(existing) is { IsVoided: false } entryExisting)
            return OperationResult<int>.Fail($"Ticket đã có khoản chi {entryExisting.Code} — mỗi ticket chỉ một khoản chi; sửa khoản đó trong Thu chi.");
        if (input.Amount <= 0) return OperationResult<int>.Fail("Amount", "Số tiền phải lớn hơn 0.");
        if (input.Date > Today) return OperationResult<int>.Fail("Date", "Ngày không được ở tương lai.");
        if (input.Method == PaymentMethod.DepositOffset) return OperationResult<int>.Fail("Method", "Phương thức không hợp lệ.");
        var category = Data.CashCategories.Find(c => c.IsSystem && c.Direction == CashDirection.Expense && c.Icon == "Wrench").FirstOrDefault()
            ?? Data.CashCategories.Find(c => c.Direction == CashDirection.Expense && !c.IsArchived).FirstOrDefault();
        if (category is null) return OperationResult<int>.Fail("Chưa có danh mục chi “Sửa chữa”.");
        var entryId = Data.Write(() =>
        {
            var entry = Data.CashEntries.Add(new CashEntry
            {
                Code = Data.NextCode("PC", BillingMonth.FromDate(input.Date)), Direction = CashDirection.Expense, CategoryId = category.Id, Amount = input.Amount,
                Date = input.Date, PropertyId = ticket.PropertyId, RoomId = ticket.RoomId,
                Description = $"Chi phí sửa chữa — {ticket.Code}: {ticket.Title}{(string.IsNullOrWhiteSpace(input.Note) ? "" : $" ({input.Note.Trim()})")}",
                Method = input.Method, Counterparty = input.Counterparty?.Trim(), RecordedBy = User.ActorName, CreatedAt = Now, TicketId = ticket.Id
            });
            ticket.CashEntryId = entry.Id;
            ticket.ActualCost = input.Amount;
            ticket.Events.Add(new TicketEvent { At = Now, Actor = User.ActorName, Action = "Ghi nhận chi phí", Detail = $"{entry.Code} · {Money.Format(input.Amount)}" });
            Audit("Ghi chi phí sửa chữa", EntityKind.CashEntry, entry.Id, entry.Code, $"{Money.Format(input.Amount)} cho {ticket.Code}", ticket.PropertyId);
            return entry.Id;
        }, EntityKind.Ticket, EntityKind.CashEntry);
        return OperationResult<int>.Ok(entryId, $"Đã ghi khoản chi sửa chữa {Money.Format(input.Amount)} vào Thu chi.");
    }
}
