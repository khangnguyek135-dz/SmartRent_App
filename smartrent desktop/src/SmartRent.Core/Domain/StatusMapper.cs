using SmartRent.Core.Enums;

namespace SmartRent.Core.Domain;

public readonly record struct StatusInfo(string Label, StatusTone Tone);

/// <summary>
/// Ánh xạ DUY NHẤT từ trạng thái nghiệp vụ sang nhãn tiếng Việt và màu.
/// Mọi màn hình (danh sách, chi tiết, tính tiền, dashboard, AI) đều dùng lớp này
/// để tránh lỗi website cũ: hóa đơn đã hủy vẫn hiện “Chờ thanh toán”.
/// </summary>
public static class StatusMapper
{
    public static StatusInfo Map(RoomStatus s) => s switch
    {
        RoomStatus.Available => new("Còn trống", StatusTone.Success),
        RoomStatus.Occupied => new("Đang thuê", StatusTone.Primary),
        RoomStatus.Maintenance => new("Bảo trì", StatusTone.Warning),
        RoomStatus.Hidden => new("Tạm ẩn", StatusTone.Neutral),
        _ => new(s.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(PropertyStatus s) => s switch
    {
        PropertyStatus.Active => new("Đang hoạt động", StatusTone.Success),
        PropertyStatus.Inactive => new("Ngừng hoạt động", StatusTone.Warning),
        PropertyStatus.Archived => new("Lưu trữ", StatusTone.Neutral),
        _ => new(s.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(ContractDisplayStatus s) => s switch
    {
        ContractDisplayStatus.Draft => new("Nháp", StatusTone.Neutral),
        ContractDisplayStatus.Active => new("Đang hiệu lực", StatusTone.Success),
        ContractDisplayStatus.ExpiringSoon => new("Sắp hết hạn", StatusTone.Warning),
        ContractDisplayStatus.Expired => new("Đã hết hạn", StatusTone.Danger),
        ContractDisplayStatus.Terminated => new("Đã kết thúc", StatusTone.Neutral),
        _ => new(s.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(InvoiceDisplayStatus s) => s switch
    {
        InvoiceDisplayStatus.Draft => new("Chưa phát hành", StatusTone.Neutral),
        InvoiceDisplayStatus.Pending => new("Chờ thanh toán", StatusTone.Info),
        InvoiceDisplayStatus.PartiallyPaid => new("Thanh toán một phần", StatusTone.Purple),
        InvoiceDisplayStatus.Paid => new("Đã thanh toán", StatusTone.Success),
        InvoiceDisplayStatus.Overdue => new("Quá hạn", StatusTone.Danger),
        InvoiceDisplayStatus.Cancelled => new("Đã hủy", StatusTone.Neutral),
        _ => new(s.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(TicketStatus s) => s switch
    {
        TicketStatus.New => new("Mới", StatusTone.Info),
        TicketStatus.Acknowledged => new("Đã tiếp nhận", StatusTone.Primary),
        TicketStatus.InProgress => new("Đang xử lý", StatusTone.Purple),
        TicketStatus.AwaitingParts => new("Chờ vật tư", StatusTone.Warning),
        TicketStatus.Resolved => new("Đã giải quyết", StatusTone.Success),
        TicketStatus.Closed => new("Đã đóng", StatusTone.Neutral),
        TicketStatus.Cancelled => new("Đã hủy", StatusTone.Neutral),
        _ => new(s.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(TicketPriority p) => p switch
    {
        TicketPriority.Low => new("Thấp", StatusTone.Neutral),
        TicketPriority.Normal => new("Bình thường", StatusTone.Info),
        TicketPriority.High => new("Cao", StatusTone.Warning),
        TicketPriority.Urgent => new("Khẩn cấp", StatusTone.Danger),
        _ => new(p.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(TenantResidency s) => s switch
    {
        TenantResidency.NeverAssigned => new("Chưa nhận phòng", StatusTone.Info),
        TenantResidency.Staying => new("Đang ở", StatusTone.Success),
        TenantResidency.MovedOut => new("Đã trả phòng", StatusTone.Neutral),
        TenantResidency.Archived => new("Lưu trữ", StatusTone.Neutral),
        _ => new(s.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(VerificationStatus s) => s switch
    {
        VerificationStatus.Unverified => new("Chưa xác minh", StatusTone.Neutral),
        VerificationStatus.Pending => new("Chờ xác minh", StatusTone.Warning),
        VerificationStatus.Verified => new("Đã xác minh", StatusTone.Success),
        VerificationStatus.Rejected => new("Bị từ chối", StatusTone.Danger),
        _ => new(s.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(OccupancyStatus s) => s switch
    {
        OccupancyStatus.Active => new("Đang ở", StatusTone.Success),
        OccupancyStatus.Ended => new("Đã kết thúc", StatusTone.Neutral),
        _ => new(s.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(PaymentStatus s) => s switch
    {
        PaymentStatus.Completed => new("Hợp lệ", StatusTone.Success),
        PaymentStatus.Voided => new("Đã hủy", StatusTone.Neutral),
        _ => new(s.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(ReadingStatus s) => s switch
    {
        ReadingStatus.Draft => new("Bản nháp", StatusTone.Warning),
        ReadingStatus.Confirmed => new("Đã xác nhận", StatusTone.Success),
        _ => new(s.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(BillingPeriodStatus s) => s switch
    {
        BillingPeriodStatus.Open => new("Đang mở", StatusTone.Info),
        BillingPeriodStatus.Locked => new("Đã chốt", StatusTone.Neutral),
        _ => new(s.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(MeterStatus s) => s switch
    {
        MeterStatus.Active => new("Đang dùng", StatusTone.Success),
        MeterStatus.Replaced => new("Đã thay", StatusTone.Neutral),
        _ => new(s.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(AssetCondition c) => c switch
    {
        AssetCondition.New => new("Mới", StatusTone.Success),
        AssetCondition.Good => new("Tốt", StatusTone.Success),
        AssetCondition.Fair => new("Trung bình", StatusTone.Info),
        AssetCondition.NeedsRepair => new("Cần sửa", StatusTone.Warning),
        AssetCondition.Broken => new("Hỏng", StatusTone.Danger),
        AssetCondition.Disposed => new("Đã thanh lý", StatusTone.Neutral),
        _ => new(c.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(UserStatus s) => s switch
    {
        UserStatus.Active => new("Hoạt động", StatusTone.Success),
        UserStatus.Locked => new("Đã khóa", StatusTone.Danger),
        UserStatus.Invited => new("Đã mời", StatusTone.Info),
        _ => new(s.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(UserRole r) => r switch
    {
        UserRole.Owner => new("Chủ sở hữu", StatusTone.Purple),
        UserRole.Admin => new("Quản trị", StatusTone.Primary),
        UserRole.Manager => new("Quản lý", StatusTone.Info),
        UserRole.Accountant => new("Kế toán", StatusTone.Success),
        UserRole.Staff => new("Nhân viên", StatusTone.Neutral),
        _ => new(r.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(NotificationSeverity s) => s switch
    {
        NotificationSeverity.Info => new("Thông tin", StatusTone.Info),
        NotificationSeverity.Success => new("Thành công", StatusTone.Success),
        NotificationSeverity.Warning => new("Cảnh báo", StatusTone.Warning),
        NotificationSeverity.Critical => new("Khẩn", StatusTone.Danger),
        _ => new(s.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(ReservationStatus s) => s switch
    {
        ReservationStatus.Active => new("Đang giữ chỗ", StatusTone.Purple),
        ReservationStatus.Converted => new("Đã nhận phòng", StatusTone.Success),
        ReservationStatus.Cancelled => new("Đã hủy", StatusTone.Neutral),
        ReservationStatus.Expired => new("Hết hạn giữ", StatusTone.Neutral),
        _ => new(s.ToString(), StatusTone.Neutral)
    };

    public static StatusInfo Map(Interfaces.TariffState s) => s switch
    {
        Interfaces.TariffState.Active => new("Đang áp dụng", StatusTone.Success),
        Interfaces.TariffState.Scheduled => new("Đã lên lịch", StatusTone.Purple),
        Interfaces.TariffState.Superseded => new("Đã thay thế", StatusTone.Neutral),
        Interfaces.TariffState.Cancelled => new("Đã hủy", StatusTone.Neutral),
        _ => new(s.ToString(), StatusTone.Neutral)
    };

    /// <summary>Ánh xạ động cho control dùng chung (StatusBadge).</summary>
    public static StatusInfo Map(DepositTxnType t) => t switch
    {
        DepositTxnType.Received => new(Labels.Of(t), StatusTone.Success),
        DepositTxnType.Refund => new(Labels.Of(t), StatusTone.Warning),
        DepositTxnType.Deduction => new(Labels.Of(t), StatusTone.Info),
        _ => new(Labels.Of(t), StatusTone.Purple)
    };

    public static StatusInfo MapAny(object? value) => value switch
    {
        null => new("—", StatusTone.Neutral),
        RoomStatus v => Map(v),
        PropertyStatus v => Map(v),
        ContractDisplayStatus v => Map(v),
        InvoiceDisplayStatus v => Map(v),
        TicketStatus v => Map(v),
        TicketPriority v => Map(v),
        TenantResidency v => Map(v),
        VerificationStatus v => Map(v),
        OccupancyStatus v => Map(v),
        PaymentStatus v => Map(v),
        ReadingStatus v => Map(v),
        BillingPeriodStatus v => Map(v),
        MeterStatus v => Map(v),
        AssetCondition v => Map(v),
        UserStatus v => Map(v),
        UserRole v => Map(v),
        NotificationSeverity v => Map(v),
        ReservationStatus v => Map(v),
        DepositTxnType v => Map(v),
        Interfaces.TariffState v => Map(v),
        StatusInfo v => v,
        _ => new(value.ToString() ?? "—", StatusTone.Neutral)
    };
}

/// <summary>Nhãn tiếng Việt cho các enum không phải trạng thái.</summary>
public static class Labels
{
    public static string Of(RoomType t) => t switch
    {
        RoomType.Boarding => "Phòng trọ",
        RoomType.Studio => "Studio",
        RoomType.Single => "Phòng đơn",
        RoomType.Double => "Phòng đôi",
        RoomType.Apartment => "Căn hộ",
        RoomType.Penthouse => "Penthouse",
        _ => "Khác"
    };

    public static string Of(FeeCycle c) => c == FeeCycle.Monthly ? "Hàng tháng" : "Một lần";

    public static string Of(FeeBasis b) => b switch
    {
        FeeBasis.Fixed => "Mức cố định",
        FeeBasis.PerPerson => "Theo người",
        FeeBasis.PerQuantity => "Theo số lượng",
        _ => b.ToString()
    };

    public static string Of(AmenityGroup g) => g switch
    {
        AmenityGroup.Furniture => "Nội thất",
        AmenityGroup.Utility => "Tiện ích",
        AmenityGroup.Rule => "Quy định",
        _ => "Khác"
    };

    public static string Of(IdDocumentType t) => t switch
    {
        IdDocumentType.Cccd => "CCCD",
        IdDocumentType.Cmnd => "CMND",
        IdDocumentType.Passport => "Hộ chiếu",
        _ => "Chưa chọn"
    };

    public static string Of(Gender g) => g switch
    {
        Gender.Male => "Nam",
        Gender.Female => "Nữ",
        Gender.Other => "Khác",
        _ => "Không xác định"
    };

    public static string Of(PaymentMethod m) => m switch
    {
        PaymentMethod.Cash => "Tiền mặt",
        PaymentMethod.BankTransfer => "Chuyển khoản",
        PaymentMethod.OnlineSimulated => "Online (mô phỏng)",
        PaymentMethod.DepositOffset => "Cấn trừ tiền cọc",
        _ => "Khác"
    };

    public static string Of(DepositTxnType t) => t switch
    {
        DepositTxnType.Received => "Nhận cọc",
        DepositTxnType.Deduction => "Khấu trừ",
        DepositTxnType.Refund => "Hoàn cọc",
        DepositTxnType.TransferIn => "Chuyển đến",
        DepositTxnType.TransferOut => "Chuyển đi",
        _ => t.ToString()
    };

    public static string Of(CashDirection d) => d == CashDirection.Income ? "Khoản thu" : "Khoản chi";

    public static string Of(TicketCategory c) => c switch
    {
        TicketCategory.Electrical => "Điện",
        TicketCategory.Plumbing => "Nước / ống",
        TicketCategory.Furniture => "Nội thất",
        TicketCategory.Appliance => "Thiết bị",
        TicketCategory.Internet => "Internet",
        TicketCategory.Cleaning => "Vệ sinh",
        TicketCategory.Security => "An ninh",
        TicketCategory.Structure => "Kết cấu / thấm dột",
        _ => "Khác"
    };

    public static string Of(AssetCategory c) => c switch
    {
        AssetCategory.Furniture => "Nội thất",
        AssetCategory.Appliance => "Thiết bị gia dụng",
        AssetCategory.Electronics => "Điện tử",
        AssetCategory.Fixture => "Thiết bị cố định",
        AssetCategory.Security => "An ninh / PCCC",
        _ => "Khác"
    };

    public static string Of(AssetEventType t) => t switch
    {
        AssetEventType.Purchased => "Mua mới",
        AssetEventType.CheckIn => "Bàn giao nhận phòng",
        AssetEventType.CheckOut => "Kiểm kê trả phòng",
        AssetEventType.Moved => "Điều chuyển",
        AssetEventType.Maintenance => "Bảo trì",
        AssetEventType.ConditionChanged => "Đổi tình trạng",
        AssetEventType.Disposed => "Thanh lý",
        _ => t.ToString()
    };

    public static string Of(InvoiceItemKind k) => k switch
    {
        InvoiceItemKind.Rent => "Tiền thuê",
        InvoiceItemKind.Electricity => "Tiền điện",
        InvoiceItemKind.Water => "Tiền nước",
        InvoiceItemKind.Service => "Phí dịch vụ",
        InvoiceItemKind.Internet => "Phí internet",
        InvoiceItemKind.Garbage => "Phí rác",
        InvoiceItemKind.Management => "Phí quản lý",
        InvoiceItemKind.ExtraFee => "Phụ phí",
        InvoiceItemKind.OneTimeFee => "Phí một lần",
        InvoiceItemKind.Surcharge => "Phụ thu",
        InvoiceItemKind.Discount => "Giảm giá",
        InvoiceItemKind.Adjustment => "Điều chỉnh",
        _ => k.ToString()
    };

    public static string Of(ContractVersionKind k) => k switch
    {
        ContractVersionKind.Original => "Bản gốc",
        ContractVersionKind.Renewal => "Gia hạn",
        ContractVersionKind.Amendment => "Phụ lục",
        ContractVersionKind.PriceAdjustment => "Điều chỉnh giá",
        _ => k.ToString()
    };

    public static string Of(MeterKind k) => k == MeterKind.Electricity ? "Điện" : "Nước";
    public static string UnitOf(MeterKind k) => k == MeterKind.Electricity ? "kWh" : "m³";

    public static string Of(NotificationType t) => t switch
    {
        NotificationType.InvoiceOverdue => "Hóa đơn quá hạn",
        NotificationType.UnpaidTenant => "Khách chưa thanh toán",
        NotificationType.ContractExpiring => "Hợp đồng sắp hết hạn",
        NotificationType.NewTicket => "Ticket mới",
        NotificationType.UrgentIssue => "Sự cố khẩn cấp",
        NotificationType.PaymentReceived => "Thanh toán mới",
        NotificationType.MeterReadingMissing => "Công tơ chưa nhập",
        NotificationType.MaintenanceDue => "Công việc bảo trì",
        _ => "Hệ thống"
    };

    public static string Of(EntityKind k) => k switch
    {
        EntityKind.Property => "Cơ sở",
        EntityKind.Floor => "Tầng",
        EntityKind.Room => "Phòng",
        EntityKind.Tenant => "Khách thuê",
        EntityKind.Occupancy => "Đợt lưu trú",
        EntityKind.Contract => "Hợp đồng",
        EntityKind.Meter => "Công tơ",
        EntityKind.Reading => "Chỉ số",
        EntityKind.BillingPeriod => "Kỳ tính tiền",
        EntityKind.Invoice => "Hóa đơn",
        EntityKind.Payment => "Giao dịch",
        EntityKind.Deposit => "Tiền cọc",
        EntityKind.CashEntry => "Thu chi",
        EntityKind.Ticket => "Ticket",
        EntityKind.Asset => "Tài sản",
        EntityKind.Notification => "Thông báo",
        EntityKind.User => "Người dùng",
        EntityKind.Settings => "Cài đặt",
        EntityKind.Report => "Báo cáo",
        EntityKind.AiConversation => "Hội thoại AI",
        _ => k.ToString()
    };

    public static string Of(Permission p) => p switch
    {
        Permission.ViewDashboard => "Xem bảng điều khiển",
        Permission.ViewProperties => "Xem cơ sở",
        Permission.ManageProperties => "Quản lý cơ sở & bảng giá",
        Permission.ViewRooms => "Xem phòng",
        Permission.ManageRooms => "Quản lý phòng",
        Permission.ViewTenants => "Xem khách thuê",
        Permission.ManageTenants => "Quản lý khách thuê",
        Permission.ViewSensitiveTenantData => "Xem đầy đủ giấy tờ khách",
        Permission.ViewContracts => "Xem hợp đồng",
        Permission.ManageContracts => "Quản lý hợp đồng",
        Permission.ManageOccupancy => "Nhận / trả / chuyển phòng",
        Permission.ViewUtilities => "Xem điện nước",
        Permission.ManageUtilities => "Nhập chỉ số điện nước",
        Permission.LockBillingPeriod => "Chốt kỳ",
        Permission.ManageBilling => "Tính tiền & phát hành hóa đơn",
        Permission.ViewInvoices => "Xem hóa đơn & công nợ",
        Permission.AdjustInvoices => "Điều chỉnh hóa đơn",
        Permission.CancelInvoices => "Hủy hóa đơn",
        Permission.RecordPayments => "Ghi nhận thanh toán",
        Permission.VoidPayments => "Hủy giao dịch",
        Permission.ManageDeposits => "Quản lý tiền cọc",
        Permission.ViewFinance => "Xem thu chi",
        Permission.ManageFinance => "Ghi thu chi",
        Permission.ViewReports => "Xem báo cáo",
        Permission.ExportData => "Xuất dữ liệu",
        Permission.ViewTickets => "Xem ticket",
        Permission.ManageTickets => "Xử lý ticket",
        Permission.ViewAssets => "Xem tài sản",
        Permission.ManageAssets => "Quản lý tài sản",
        Permission.ViewNotifications => "Xem thông báo",
        Permission.ManageUsers => "Quản lý nhân viên & phân quyền",
        Permission.ViewAuditLog => "Xem nhật ký hoạt động",
        Permission.ManageSettings => "Cài đặt hệ thống",
        Permission.UseAiAssistant => "Dùng SmartRent AI",
        Permission.ManageWebsiteIntegration => "Kết nối website",
        _ => p.ToString()
    };
}
