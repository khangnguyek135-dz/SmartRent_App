using System.Globalization;
using System.Net.Mail;
using System.Text.Json;
using System.Text.RegularExpressions;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;

namespace SmartRent.Core.Services;

/// <summary>
/// Kết nối website — MÔ PHỎNG hoàn toàn: liệt kê endpoint dự kiến, dữ liệu sẽ đồng bộ khi có backend, nhật ký kiểm tra.
/// Không gọi mạng, không gọi API website.
/// </summary>
public sealed class WebsiteIntegrationService(IDataContext data, IUserContext user, IClock clock) : RentalServiceBase(data, user, clock), IWebsiteIntegrationService
{
    private readonly List<IntegrationLogItem> _log = [];

    public async Task<WebsiteIntegrationStatus> GetStatusAsync(CancellationToken ct = default)
    {
        await SimulateLatencyAsync(ct);
        return Data.Read(() =>
        {
            var w = Data.Settings.Website;
            var since = Today.AddDays(-30);
            var scope = ScopedPropertyIds();
            var endpoints = new List<IntegrationEndpoint>
            {
                new("Đăng nhập & phiên", "POST", "/api/auth/login", "Desktop → Server", "Chưa kết nối", "JWT/refresh token, lưu an toàn bằng DPAPI"),
                new("Phòng và ảnh phòng", "GET", "/api/rooms", "Desktop → Server", "Chờ backend", "Đọc view v_website_rooms và v_website_room_photos"),
                new("Hóa đơn", "GET/POST", "/api/invoices", "Hai chiều", w.SyncInvoices ? "Chờ backend" : "Tắt", "Phát hành, điều chỉnh, hủy có lý do"),
                new("Thanh toán", "POST", "/api/payments", "Hai chiều", w.SyncPayments ? "Chờ backend" : "Tắt", "Idempotency-Key chống ghi trùng"),
                new("Webhook thanh toán", "POST", Uri.TryCreate(w.WebhookUrl, UriKind.Absolute, out var hook) ? hook.AbsolutePath : w.WebhookUrl,
                    "Server → Desktop", "Chưa kết nối", "Cổng thanh toán báo kết quả — chưa tích hợp cổng thật"),
                new("Ticket từ cổng khách", "GET/POST", "/api/tickets", "Hai chiều", w.SyncTickets ? "Chờ backend" : "Tắt", "Khách gửi yêu cầu & nhận phản hồi"),
                new("Cổng khách thuê", "—", w.TenantPortalUrl, "Website", "Chưa kết nối", "Khách xem hóa đơn, thanh toán, gửi ticket")
            };
            var pending = new List<SyncPreviewItem>
            {
                new("Hóa đơn phát hành 30 ngày qua", Data.Invoices.CountWhere(i => scope.Contains(i.PropertyId) && i.IssueDate >= since && i.Status == InvoiceStatus.Issued), w.SyncInvoices ? "Sẽ đẩy lên cổng khách" : "Đồng bộ đang tắt"),
                new("Giao dịch thu 30 ngày qua", Data.Payments.CountWhere(p => (p.PropertyId == null || scope.Contains(p.PropertyId.Value)) && DateOnly.FromDateTime(p.ReceivedAt) >= since), w.SyncPayments ? "Sẽ đối soát với server" : "Đồng bộ đang tắt"),
                new("Ticket đang mở", Data.Tickets.CountWhere(t => t.PropertyId.HasValue && scope.Contains(t.PropertyId.Value) && t.Status != TicketStatus.Resolved && t.Status != TicketStatus.Closed && t.Status != TicketStatus.Cancelled), w.SyncTickets ? "Sẽ đồng bộ hội thoại" : "Đồng bộ đang tắt")
            };
            return new WebsiteIntegrationStatus(false, Data is IPageRepository ? "SQL Server · Chưa kết nối website" : "Demo Mode — dữ liệu chỉ nằm trong bộ nhớ máy này", w.ExpectedBackendUrl, w.TenantPortalUrl, w.WebhookUrl,
                endpoints, pending, _log.OrderByDescending(l => l.At).ToList());
        });
    }

    public async Task<OperationResult> TestConnectionAsync(CancellationToken ct = default)
    {
        if (Require(Permission.ManageWebsiteIntegration) is { } denied) return denied;
        await SimulateLatencyAsync(ct, 2);
        var url = Data.Settings.Website.ExpectedBackendUrl;
        _log.Add(new IntegrationLogItem(Now, "Thông tin", $"Kiểm tra kết nối tới {url} — bỏ qua: Demo Mode không gọi mạng."));
        Audit("Kiểm tra kết nối website", EntityKind.Settings, null, "Kết nối website", "Mô phỏng — không gọi mạng");
        return OperationResult.Fail($"Chưa có backend để kết nối. Demo Mode không gọi {url} — khi có backend, thay service mô phỏng bằng service HTTP (xem FUTURE_BACKEND_INTEGRATION.md).");
    }
}
