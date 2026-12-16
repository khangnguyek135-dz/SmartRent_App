namespace SmartRent.Core.Enums;

// ───────────── Chung ─────────────

public enum EntityKind
{
    Property, Floor, Room, Tenant, Occupancy, Contract, Meter, Reading, BillingPeriod,
    Invoice, Payment, Deposit, CashEntry, Ticket, Asset, Notification, User, Settings, Report, AiConversation
}

/// <summary>Sắc thái màu thống nhất cho badge/nhãn trạng thái trên mọi màn hình.</summary>
public enum StatusTone { Neutral, Primary, Success, Warning, Danger, Info, Purple }

// ───────────── Cơ sở & phòng ─────────────

public enum PropertyStatus { Active, Inactive, Archived }

public enum RoomStatus { Available, Occupied, Maintenance, Hidden }

public enum RoomType { Boarding, Studio, Single, Double, Apartment, Penthouse, Other }

/// <summary>Chu kỳ thu phí: hàng tháng hoặc một lần cho mỗi đợt thuê.</summary>
public enum FeeCycle { Monthly, OneTime }

/// <summary>Cách tính phí: mức cố định, theo số người ở, theo số lượng.</summary>
public enum FeeBasis { Fixed, PerPerson, PerQuantity }

public enum AmenityGroup { Furniture, Utility, Rule, Other }

public enum ReservationStatus { Active, Converted, Cancelled, Expired }

// ───────────── Khách thuê & lưu trú ─────────────

public enum IdDocumentType { None, Cccd, Cmnd, Passport }

public enum Gender { Unspecified, Male, Female, Other }

public enum VerificationStatus { Unverified, Pending, Verified, Rejected }

/// <summary>Trạng thái hiển thị của khách — được suy ra từ lịch sử lưu trú, không lưu trực tiếp.</summary>
public enum TenantResidency { NeverAssigned, Staying, MovedOut, Archived }

public enum OccupancyStatus { Active, Ended }

public enum OccupancyEndReason { CheckOut, Transfer }

// ───────────── Hợp đồng ─────────────

public enum ContractStatus { Draft, Active, Expired, Terminated }

/// <summary>Trạng thái hiển thị (có thêm “sắp hết hạn” suy ra từ ngày kết thúc).</summary>
public enum ContractDisplayStatus { Draft, Active, ExpiringSoon, Expired, Terminated }

public enum ContractVersionKind { Original, Renewal, Amendment, PriceAdjustment }

// ───────────── Điện nước ─────────────

public enum MeterKind { Electricity, Water }

public enum MeterStatus { Active, Replaced }

public enum ReadingStatus { Draft, Confirmed }

public enum BillingPeriodStatus { Open, Locked }

// ───────────── Hóa đơn & thanh toán ─────────────

/// <summary>Trạng thái lưu trữ của hóa đơn. Trạng thái thanh toán được SUY RA từ các khoản thanh toán hợp lệ.</summary>
public enum InvoiceStatus { Draft, Issued, Cancelled }

public enum InvoiceDisplayStatus { Draft, Pending, PartiallyPaid, Paid, Overdue, Cancelled }

public enum InvoiceItemKind
{
    Rent, Electricity, Water, Service, Internet, Garbage, Management,
    ExtraFee, OneTimeFee, Surcharge, Discount, Adjustment
}

public enum PaymentMethod { Cash, BankTransfer, OnlineSimulated, Other, DepositOffset }

public enum PaymentStatus { Completed, Voided }

public enum DepositTxnType { Received, Deduction, Refund, TransferIn, TransferOut }

public enum CashDirection { Income, Expense }

// ───────────── Vận hành ─────────────

public enum TicketCategory { Electrical, Plumbing, Furniture, Appliance, Internet, Cleaning, Security, Structure, Other }

public enum TicketPriority { Low, Normal, High, Urgent }

public enum TicketStatus { New, Acknowledged, InProgress, AwaitingParts, Resolved, Closed, Cancelled }

public enum AssetCategory { Furniture, Appliance, Electronics, Fixture, Security, Other }

public enum AssetCondition { New, Good, Fair, NeedsRepair, Broken, Disposed }

public enum AssetEventType { Purchased, CheckIn, CheckOut, Moved, Maintenance, ConditionChanged, Disposed }

public enum NotificationType
{
    InvoiceOverdue, UnpaidTenant, ContractExpiring, NewTicket, UrgentIssue,
    PaymentReceived, MeterReadingMissing, MaintenanceDue, System
}

public enum NotificationSeverity { Info, Success, Warning, Critical }

// ───────────── Người dùng & hệ thống ─────────────

public enum UserRole { Owner, Admin, Manager, Accountant, Staff }

public enum UserStatus { Active, Locked, Invited }

public enum Permission
{
    ViewDashboard,
    ViewProperties, ManageProperties,
    ViewRooms, ManageRooms,
    ViewTenants, ManageTenants, ViewSensitiveTenantData,
    ViewContracts, ManageContracts,
    ManageOccupancy,
    ViewUtilities, ManageUtilities, LockBillingPeriod,
    ManageBilling,
    ViewInvoices, AdjustInvoices, CancelInvoices,
    RecordPayments, VoidPayments, ManageDeposits,
    ViewFinance, ManageFinance,
    ViewReports, ExportData,
    ViewTickets, ManageTickets,
    ViewAssets, ManageAssets,
    ViewNotifications,
    ManageUsers, ViewAuditLog,
    ManageSettings, UseAiAssistant, ManageWebsiteIntegration
}

public enum PeriodMode { Month, Year, DateRange }

public enum AiRole { User, Assistant }
