using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Quét dữ liệu và tạo thông báo nhắc việc (có khóa chống trùng). Thông báo có điều kiện
/// không còn đúng (ví dụ hóa đơn đã được thu đủ) được tự đánh dấu “đã xử lý”.
/// Thông báo KHÔNG được gộp thành ticket.
/// </summary>
public static class NotificationGenerator
{
    private const string AutoHandled = "Hệ thống (điều kiện đã được giải quyết)";

    public static int Refresh(IDataContext data, IClock clock, bool markOldAsRead = false)
    {
        var now = clock.Now;
        var today = DateOnly.FromDateTime(now);
        var period = BillingMonth.FromDate(today);
        var prefs = data.Settings.Notifications;
        var billing = data.Settings.Billing;

        // Chỉ cần hóa đơn kỳ này và hóa đơn còn nợ; SQL lọc sẵn để không tính lại toàn bộ hóa đơn cũ đã thu đủ.
        var invoices = data is IFinancialQueries sql ? sql.OpenInvoices(data.Properties.GetAll().Select(p => p.Id).ToArray(), period)
            : data.Invoices.Find(i => i.Period == period || i.Status == InvoiceStatus.Issued && i.DueDate < today);
        var ledger = new DtoMapper(data,today,now).Ledger;
        var tenants = data.Tenants;
        var rooms = new EntityLookup<Room>(data.Rooms);
        var occupancies = data.Occupancies.Find(o => o.Status == OccupancyStatus.Active);
        var existing = data.Notifications.Find(n => n.DedupKey != null).ToDictionary(n => n.DedupKey!);
        var activeKeys = new HashSet<string>();
        var created = 0;

        void Raise(string key, NotificationType type, NotificationSeverity severity, string title, string message, DateTime at,
            EntityKind? kind, int? id, int? propertyId)
        {
            activeKeys.Add(key);
            if (existing.TryGetValue(key, out var current))
            {
                // Chỉ mở lại thông báo do hệ thống tự đóng. Giữ nguyên thao tác xử lý thủ công.
                if (current.IsHandled && current.HandledBy == AutoHandled)
                {
                    current.IsHandled = current.IsRead = false;
                    current.HandledAt = null;
                    current.HandledBy = null;
                }
                current.Title = title;
                current.Message = message;
                current.Severity = severity;
                return;
            }
            var createdAt = at > now ? now : at;
            data.Notifications.Add(new Notification
            {
                Type = type, Severity = severity, Title = title, Message = message, CreatedAt = createdAt,
                TargetKind = kind, TargetId = id, PropertyId = propertyId, DedupKey = key,
                IsRead = markOldAsRead && createdAt < now.AddDays(-3)
            });
            created++;
        }

        data.Write(() =>
        {
            // 1. Hóa đơn quá hạn
            if (prefs.InvoiceOverdue)
            {
                foreach (var inv in invoices.Where(i => ledger.IsOverdue(i, today)))
                {
                    var days = today.DayNumber - inv.DueDate.DayNumber;
                    var tenant = tenants.GetById(inv.TenantId);
                    var room = data.Rooms.GetById(inv.RoomId);
                    Raise($"inv-overdue:{inv.Id}", NotificationType.InvoiceOverdue,
                        days > 15 ? NotificationSeverity.Critical : NotificationSeverity.Warning,
                        $"Hóa đơn {inv.Code} quá hạn {days} ngày",
                        $"{tenant?.FullName} · phòng {room?.Code} · còn nợ {Money.Format(ledger.Outstanding(inv))}",
                        inv.DueDate.AddDays(1).ToDateTime(new TimeOnly(8, 0)), EntityKind.Invoice, inv.Id, inv.PropertyId);
                }

                // 2. Khách có từ 2 hóa đơn chưa thanh toán trở lên
                foreach (var group in invoices.Where(i => i.IsReceivable && ledger.Outstanding(i) > 0 && i.DueDate < today).GroupBy(i => i.TenantId).Where(g => g.Count() >= 2))
                {
                    var tenant = tenants.GetById(group.Key);
                    Raise($"unpaid-tenant:{group.Key}:{period.Key}", NotificationType.UnpaidTenant, NotificationSeverity.Critical,
                        $"{tenant?.FullName} nợ {group.Count()} hóa đơn",
                        $"Tổng còn nợ {Money.Format(group.Sum(ledger.Outstanding))} — cần liên hệ nhắc thanh toán",
                        period.FirstDay.ToDateTime(new TimeOnly(8, 5)), EntityKind.Tenant, group.Key, group.First().PropertyId);
                }
            }

            // 3. Hợp đồng sắp hết hạn / đã hết hạn nhưng khách còn ở
            if (prefs.ContractExpiring)
            {
                foreach (var contract in data.Contracts.Find(c => c.Status == ContractStatus.Active))
                {
                    var status = ContractRules.DisplayStatus(contract, today, billing.ContractExpiringWarningDays);
                    var tenant = tenants.GetById(contract.TenantId);
                    var room = data.Rooms.GetById(contract.RoomId);
                    if (status == ContractDisplayStatus.ExpiringSoon)
                    {
                        var days = ContractRules.DaysRemaining(contract, today);
                        Raise($"contract-expiring:{contract.Id}:{contract.EndDate.DayNumber}", NotificationType.ContractExpiring, NotificationSeverity.Warning,
                            $"Hợp đồng {contract.Code} còn {days} ngày",
                            $"{tenant?.FullName} · phòng {room?.Code} · kết thúc {DateFormats.Date(contract.EndDate)}",
                            contract.EndDate.AddDays(-billing.ContractExpiringWarningDays).ToDateTime(new TimeOnly(8, 10)), EntityKind.Contract, contract.Id, contract.PropertyId);
                    }
                    else if (status == ContractDisplayStatus.Expired && occupancies.Any(o => o.IsActive && o.ContractId == contract.Id))
                    {
                        Raise($"contract-expired:{contract.Id}:{contract.EndDate.DayNumber}", NotificationType.ContractExpiring, NotificationSeverity.Critical,
                            $"Hợp đồng {contract.Code} đã hết hạn",
                            $"{tenant?.FullName} vẫn đang ở phòng {room?.Code} — cần gia hạn hoặc làm thủ tục trả phòng",
                            contract.EndDate.AddDays(1).ToDateTime(new TimeOnly(8, 10)), EntityKind.Contract, contract.Id, contract.PropertyId);
                    }
                }
            }

            // 4. Ticket mới & sự cố khẩn
            foreach (var ticket in data.Tickets.Find(t => t.Status != TicketStatus.Cancelled && t.Status != TicketStatus.Closed && t.Status != TicketStatus.Resolved))
            {
                if (prefs.NewTicket && ticket.Status == TicketStatus.New)
                    Raise($"ticket-new:{ticket.Id}", NotificationType.NewTicket, NotificationSeverity.Info,
                        $"Ticket mới {ticket.Code}", $"{ticket.Title} — {ticket.ReporterName}", ticket.ReportedAt, EntityKind.Ticket, ticket.Id, ticket.PropertyId);
                if (ticket.Priority == TicketPriority.Urgent && SlaRules.IsOpen(ticket.Status))
                    Raise($"ticket-urgent:{ticket.Id}", NotificationType.UrgentIssue, NotificationSeverity.Critical,
                        $"Sự cố khẩn: {ticket.Title}", $"{ticket.Code} · {SlaRules.Describe(ticket, now)}", ticket.ReportedAt.AddMinutes(1), EntityKind.Ticket, ticket.Id, ticket.PropertyId);
            }

            // 5. Công tơ chưa nhập chỉ số kỳ hiện tại (sau ngày lập hóa đơn dự kiến)
            if (prefs.MeterReadingMissing)
            {
                var readings = data.Readings.Find(r => r.Period == period && r.Status == ReadingStatus.Confirmed).Select(r => r.RoomId).ToHashSet();
                var invoiced = invoices.Where(i => i.Period == period && i.Status != InvoiceStatus.Cancelled).Select(i => i.RoomId).ToHashSet();
                foreach (var property in data.Properties.Find(p => p.Status == PropertyStatus.Active))
                {
                    var tariff = TariffResolver.EffectiveTariff(data.Tariffs.Find(t => t.PropertyId == property.Id), today);
                    var invoiceDay = tariff?.InvoiceDay ?? billing.DefaultInvoiceDay;
                    if (today.Day < invoiceDay) continue;
                    var missing = occupancies.Where(o => o.IsActive && rooms.TryGetValue(o.RoomId, out var r) && r.PropertyId == property.Id
                                                         && !readings.Contains(o.RoomId) && !invoiced.Contains(o.RoomId)).ToList();
                    if (missing.Count == 0) continue;
                    Raise($"meter-missing:{property.Id}:{period.Key}", NotificationType.MeterReadingMissing, NotificationSeverity.Warning,
                        $"{property.Name}: {missing.Count} phòng chưa chốt chỉ số",
                        $"Kỳ {period} đã qua ngày lập hóa đơn dự kiến ({invoiceDay}/{period.Month})",
                        new DateOnly(period.Year, period.Month, Math.Min(invoiceDay, period.DaysInMonth)).ToDateTime(new TimeOnly(9, 0)),
                        EntityKind.BillingPeriod, property.Id, property.Id);
                }
            }

            // 6. Tài sản đến lịch bảo trì trong 7 ngày
            if (prefs.MaintenanceDue)
            {
                foreach (var group in data.Assets.Find(a => a.Condition != AssetCondition.Disposed && a.NextMaintenanceDate <= today.AddDays(7)).GroupBy(a => a.PropertyId))
                {
                    var property = data.Properties.GetById(group.Key);
                    var earliest = group.Min(a => a.NextMaintenanceDate!.Value);
                    Raise($"asset-maint:{group.Key}:{earliest.DayNumber}", NotificationType.MaintenanceDue, NotificationSeverity.Info,
                        $"{group.Count()} tài sản đến lịch bảo trì", $"{property?.Name} · sớm nhất {DateFormats.Date(earliest)}",
                        earliest.AddDays(-7).ToDateTime(new TimeOnly(8, 30)), EntityKind.Asset, null, group.Key);
                }
            }

            // 7. Thanh toán mới trong 2 ngày gần nhất (sự kiện)
            if (prefs.PaymentReceived)
            {
                foreach (var payment in data.Payments.Find(p => p.Status == PaymentStatus.Completed && p.Method != PaymentMethod.DepositOffset && p.RecordedAt >= now.AddDays(-2)))
                {
                    var tenant = tenants.GetById(payment.TenantId);
                    Raise($"payment:{payment.Id}", NotificationType.PaymentReceived, NotificationSeverity.Success,
                        $"Đã ghi nhận {Money.Format(payment.Amount)}", $"{tenant?.FullName} · {payment.Code} · {Labels.Of(payment.Method)}",
                        payment.RecordedAt, EntityKind.Payment, payment.Id, payment.PropertyId);
                }
            }

            // Tự đánh dấu đã xử lý cho cảnh báo không còn hiệu lực (trừ thông báo sự kiện thanh toán)
            foreach (var n in existing.Values.Where(n => !n.IsHandled && n.Type != NotificationType.PaymentReceived && n.Type != NotificationType.System && !activeKeys.Contains(n.DedupKey!)))
            {
                n.IsHandled = true;
                n.IsRead = true;
                n.HandledAt = now;
                n.HandledBy = AutoHandled;
            }
        }, EntityKind.Notification);

        return created;
    }
}
