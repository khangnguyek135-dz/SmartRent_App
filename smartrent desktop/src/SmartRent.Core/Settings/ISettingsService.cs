using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Models;

namespace SmartRent.Core.Interfaces;

// ═════════════════════════ CÀI ĐẶT ═════════════════════════

/// <summary>Các nhóm cài đặt (tab).</summary>
public enum SettingsSection { General, Organization, Billing, Smtp, EmailTemplates, Reminders, Support, Appearance, Notifications, Website, Ai, Backup }

public interface ISettingsService
{
    /// <summary>Bản sao sâu của cài đặt hiện tại (sửa thoải mái, chỉ ghi khi Lưu).</summary>
    AppSettings GetCopy();
    /// <summary>Lưu một nhóm cài đặt từ bản sao đã sửa (các nhóm khác giữ nguyên). Kiểm tra hợp lệ theo nhóm.</summary>
    Task<OperationResult> SaveSectionAsync(SettingsSection section, AppSettings edited, CancellationToken ct = default);
    /// <summary>Kiểm tra cấu hình SMTP — MÔ PHỎNG: chỉ kiểm tra định dạng, không kết nối máy chủ, không gửi email.</summary>
    Task<OperationResult> TestSmtpAsync(SmtpSettings smtp, string recipient, CancellationToken ct = default);
    /// <summary>Xem trước mẫu email với dữ liệu mẫu (thay biến dạng {TenKhach}).</summary>
    string RenderTemplatePreview(string template);
    IReadOnlyList<string> TemplateVariables { get; }
}
