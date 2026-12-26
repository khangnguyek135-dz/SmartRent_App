namespace SmartRent.Core.Models;

/// <summary>Cài đặt chung và giao diện theo tài khoản, lưu trong dữ liệu workspace.</summary>
public sealed class AppSettings
{
    public GeneralSettings General { get; set; } = new();
    public OrganizationSettings Organization { get; set; } = new();
    public BillingDefaults Billing { get; set; } = new();
    public SmtpSettings Smtp { get; set; } = new();
    public List<EmailTemplate> EmailTemplates { get; set; } = [];
    public ReminderSettings Reminders { get; set; } = new();
    public SupportSettings Support { get; set; } = new();
    public AppearanceSettings Appearance { get; set; } = new();
    public Dictionary<int, AppearanceSettings> AppearanceByUser { get; set; } = new();
    public NotificationSettings Notifications { get; set; } = new();
    public WebsiteIntegrationSettings Website { get; set; } = new();
    public AiSettings Ai { get; set; } = new();
    public BackupSettings Backup { get; set; } = new();
}

public sealed class GeneralSettings
{
    public string WorkspaceName { get; set; } = "SmartRent Demo Workspace";
    public string TimeZone { get; set; } = "Asia/Ho_Chi_Minh";
    public string Currency { get; set; } = "VND";
    public string DateFormat { get; set; } = "dd/MM/yyyy";
    /// <summary>Độ trễ mô phỏng khi gọi service (ms) để hiển thị trạng thái tải.</summary>
    public int SimulatedLatencyMs { get; set; } = 220;
}

public sealed class OrganizationSettings
{
    public string LegalName { get; set; } = string.Empty;
    public string OwnerName { get; set; } = string.Empty;
    /// <summary>Giấy tờ của chủ trọ, in trên hợp đồng thuê.</summary>
    public DateOnly? OwnerBirthDate { get; set; }
    public string OwnerIdNumber { get; set; } = string.Empty;
    public DateOnly? OwnerIdIssuedOn { get; set; }
    public string OwnerIdIssuedPlace { get; set; } = string.Empty;
    public string TaxCode { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string BankName { get; set; } = string.Empty;
    public string BankAccount { get; set; } = string.Empty;
    public string BankAccountName { get; set; } = string.Empty;
}

public sealed class BillingDefaults
{
    public int DefaultInvoiceDay { get; set; } = 5;
    /// <summary>Hạn thanh toán = ngày phát hành + N ngày.</summary>
    public int DueDays { get; set; } = 10;
    public bool ProrateFirstAndLastMonth { get; set; } = true;
    public int ContractExpiringWarningDays { get; set; } = 30;
    public decimal DefaultElectricityPrice { get; set; } = 4_000;
    public decimal DefaultWaterPrice { get; set; } = 25_000;
    /// <summary>Hệ số cảnh báo tiêu thụ bất thường so với trung bình 3 kỳ trước.</summary>
    public decimal AnomalyFactor { get; set; } = 1.5m;
    public decimal AnomalyMinElectricity { get; set; } = 20;
    public decimal AnomalyMinWater { get; set; } = 5;
    public string InvoiceCodePrefix { get; set; } = "HD";
}

public sealed class SmtpSettings
{
    public bool Enabled { get; set; }
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    /// <summary>STARTTLS / SSL / NONE</summary>
    public string Encryption { get; set; } = "STARTTLS";
    public bool UseAuthentication { get; set; } = true;
    public string Username { get; set; } = string.Empty;
    /// <summary>Cờ của bản WPF cũ. Mật khẩu thật nằm trong IMailSecrets, không ghi vào database.</summary>
    public bool HasPasswordPlaceholder { get; set; }
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = "SmartRent";
    public DateTime? LastTestAt { get; set; }
    public string? LastTestResult { get; set; }
}

public sealed class EmailTemplate
{
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
}

public sealed class ReminderSettings
{
    public bool SendNewInvoice { get; set; } = true;
    public bool SendPaymentReminder { get; set; } = true;
    public bool SendContractReminder { get; set; } = true;
    public string BeforeDueDays { get; set; } = "7,3,1";
    public string AfterDueDays { get; set; } = "1,3,7,14";
    public int ContractReminderDays { get; set; } = 30;
    public string SendTime { get; set; } = "08:00";
}

public sealed class SupportSettings
{
    public string SupportEmail { get; set; } = "hotro@smartrent.test";
    public string SupportPhone { get; set; } = "0900 000 999";
    public string WorkingHours { get; set; } = "08:00 – 21:00 hằng ngày";
    public string? Note { get; set; }
}

public sealed class AppearanceSettings
{
    /// <summary>Light / Dark / System</summary>
    public string Theme { get; set; } = "Light";
    public string Language { get; set; } = "vi-VN";
    public bool CompactTables { get; set; }
    public bool ReduceMotion { get; set; }
    public bool SidebarCollapsed { get; set; }
}

public sealed class NotificationSettings
{
    public bool InvoiceOverdue { get; set; } = true;
    public bool ContractExpiring { get; set; } = true;
    public bool NewTicket { get; set; } = true;
    public bool PaymentReceived { get; set; } = true;
    public bool MeterReadingMissing { get; set; } = true;
    public bool MaintenanceDue { get; set; } = true;
    public bool ShowToastForNew { get; set; } = true;
}

public sealed class WebsiteIntegrationSettings
{
    public string ExpectedBackendUrl { get; set; } = "https://api.smartrent.test/v1";
    public string TenantPortalUrl { get; set; } = "https://portal.smartrent.test";
    public string WebhookUrl { get; set; } = "https://api.smartrent.test/webhooks/payments";
    public bool SyncInvoices { get; set; } = true;
    public bool SyncPayments { get; set; } = true;
    public bool SyncTickets { get; set; } = true;
}

public sealed class AiSettings
{
    public bool Enabled { get; set; } = true;
    public bool ShowSuggestions { get; set; } = true;
    public bool AllowProposedActions { get; set; } = true;
    public string Provider { get; set; } = "Mock (chưa kết nối mô hình thật)";
    public string Tone { get; set; } = "Chuyên nghiệp, ngắn gọn";
}

public sealed class BackupSettings
{
    public bool AutoBackup { get; set; }
    public string Schedule { get; set; } = "Hằng ngày 23:00";
    public string Location { get; set; } = string.Empty;
    public DateTime? LastBackupAt { get; set; }
}
