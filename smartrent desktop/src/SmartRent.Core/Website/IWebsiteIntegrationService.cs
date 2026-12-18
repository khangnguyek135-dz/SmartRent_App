using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ═════════════════════════ KẾT NỐI WEBSITE (MÔ PHỎNG) ═════════════════════════

public sealed record IntegrationEndpoint(string Name, string Method, string Path, string Direction, string Status, string Description);

public sealed record SyncPreviewItem(string Entity, int Count, string Note);

public sealed record IntegrationLogItem(DateTime At, string Level, string Message);

public sealed record WebsiteIntegrationStatus(bool Connected, string Mode, string ExpectedBackendUrl, string TenantPortalUrl, string WebhookUrl,
    IReadOnlyList<IntegrationEndpoint> Endpoints, IReadOnlyList<SyncPreviewItem> Pending, IReadOnlyList<IntegrationLogItem> Log);

public interface IWebsiteIntegrationService
{
    Task<WebsiteIntegrationStatus> GetStatusAsync(CancellationToken ct = default);
    /// <summary>Kiểm tra kết nối — Demo Mode không gọi mạng; luôn báo trung thực “chưa có backend”.</summary>
    Task<OperationResult> TestConnectionAsync(CancellationToken ct = default);
}
