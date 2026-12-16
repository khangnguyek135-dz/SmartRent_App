using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Desktop.Features.Dashboard;
using Wpf.Ui.Controls;

namespace SmartRent.Desktop.Services.Navigation;

public enum PageKey
{
    Dashboard,
    Properties, PropertyDetail, PropertyEditor,
    Rooms, RoomMap, RoomDetail, RoomEditor,
    Tenants, TenantDetail, TenantEditor,
    Contracts, ContractDetail, ContractEditor,
    Occupancy, CheckIn, CheckOut, Transfer,
    Tickets, TicketDetail,
    Assets, AssetDetail,
    Utilities, Billing, BillingRoom,
    Invoices, InvoiceDetail,
    Payments, PaymentDetail, Deposits,
    Finance,
    Reports,
    Notifications,
    Users,
    Ai,
    Website,
    Settings
}

public static class NavGroups
{
    public const string Overview = "Tổng quan";
    public const string Operations = "Quản lý vận hành";
    public const string Finance = "Quản lý tài chính";
    public const string System = "Hệ thống";
}

/// <param name="ViewModelType">null = chưa triển khai (hiển thị trang “Đang phát triển” trung thực).</param>
/// <param name="Phase">Phase dự kiến hoàn thiện theo FRONTEND_ROADMAP.md.</param>
public sealed record PageDefinition(
    PageKey Key,
    string Title,
    string Group,
    SymbolRegular Icon,
    Permission? Permission,
    int Phase,
    string Description,
    Type? ViewModelType = null,
    string[]? PlannedScreens = null,
    bool KeepAlive = false);

/// <summary>Danh mục trang của ứng dụng — nguồn duy nhất cho sidebar, breadcrumb, quyền và trang chưa triển khai.</summary>
public static class PageRegistry
{
    private static readonly Dictionary<PageKey, PageDefinition> Pages = new[]
    {
        new PageDefinition(PageKey.Dashboard, "Bảng điều khiển", NavGroups.Overview, SymbolRegular.Home24, Permission.ViewDashboard, 1,
            "Trung tâm điều hành: KPI, biểu đồ, cảnh báo cần xử lý.", typeof(DashboardViewModel), KeepAlive: true),

        new PageDefinition(PageKey.Properties, "Cơ sở", NavGroups.Operations, SymbolRegular.BuildingMultiple24, Permission.ViewProperties, 2,
            "Quản lý tòa nhà/chi nhánh, tầng và bảng giá có ngày hiệu lực.", PlannedScreens: ["Danh sách cơ sở", "Thêm/sửa cơ sở", "Chi tiết 6 tab", "Quản lý tầng", "Bảng giá theo hiệu lực"]),
        new PageDefinition(PageKey.PropertyDetail, "Chi tiết cơ sở", NavGroups.Operations, SymbolRegular.BuildingMultiple24, Permission.ViewProperties, 2, "Tổng quan, tầng & phòng, bảng giá, khách, tài chính, bảo trì."),
        new PageDefinition(PageKey.PropertyEditor, "Cơ sở", NavGroups.Operations, SymbolRegular.BuildingMultiple24, Permission.ManageProperties, 2, "Form thêm/sửa cơ sở."),

        new PageDefinition(PageKey.Rooms, "Danh sách phòng", NavGroups.Operations, SymbolRegular.DoorTag24, Permission.ViewRooms, 2,
            "Danh sách phòng dạng bảng với tìm kiếm, lọc, sắp xếp, phân trang.", PlannedScreens: ["Bảng phòng", "Thêm/sửa phòng (13 nhóm thông tin)", "Chi tiết phòng 8 tab", "Lịch sử giá"]),
        new PageDefinition(PageKey.RoomMap, "Sơ đồ phòng", NavGroups.Operations, SymbolRegular.Grid24, Permission.ViewRooms, 2,
            "Sơ đồ phòng theo cơ sở và tầng, màu theo trạng thái, lớp giữ chỗ riêng."),
        new PageDefinition(PageKey.RoomDetail, "Chi tiết phòng", NavGroups.Operations, SymbolRegular.DoorTag24, Permission.ViewRooms, 2, "Chi tiết phòng."),
        new PageDefinition(PageKey.RoomEditor, "Phòng", NavGroups.Operations, SymbolRegular.DoorTag24, Permission.ManageRooms, 2, "Form thêm/sửa phòng."),

        new PageDefinition(PageKey.Tenants, "Khách thuê", NavGroups.Operations, SymbolRegular.People24, Permission.ViewTenants, 2,
            "Hồ sơ khách thuê, giấy tờ (che thông tin nhạy cảm), người ở cùng, lịch sử thuê.", PlannedScreens: ["Danh sách khách", "Thêm khách", "Chi tiết khách", "Người ở cùng", "Lịch sử thuê"]),
        new PageDefinition(PageKey.TenantDetail, "Chi tiết khách thuê", NavGroups.Operations, SymbolRegular.People24, Permission.ViewTenants, 2, "Chi tiết khách."),
        new PageDefinition(PageKey.TenantEditor, "Khách thuê", NavGroups.Operations, SymbolRegular.People24, Permission.ManageTenants, 2, "Form hồ sơ khách."),

        new PageDefinition(PageKey.Contracts, "Hợp đồng", NavGroups.Operations, SymbolRegular.DocumentText24, Permission.ViewContracts, 3,
            "Hợp đồng có phiên bản: nháp, kích hoạt, gia hạn, phụ lục, điều chỉnh giá, thanh lý.", PlannedScreens: ["Danh sách hợp đồng", "Tạo hợp đồng", "Chi tiết & lịch sử phiên bản", "Gia hạn", "Phụ lục", "Thanh lý"]),
        new PageDefinition(PageKey.ContractDetail, "Chi tiết hợp đồng", NavGroups.Operations, SymbolRegular.DocumentText24, Permission.ViewContracts, 3, "Chi tiết hợp đồng."),
        new PageDefinition(PageKey.ContractEditor, "Hợp đồng", NavGroups.Operations, SymbolRegular.DocumentText24, Permission.ManageContracts, 3, "Form hợp đồng."),

        new PageDefinition(PageKey.Occupancy, "Nhận / Trả phòng", NavGroups.Operations, SymbolRegular.PeopleSwap24, Permission.ManageOccupancy, 3,
            "Wizard nhận phòng, trả phòng, chuyển phòng — cập nhật phòng, hợp đồng, cọc, công tơ, tài sản.", PlannedScreens: ["Nhận phòng (8 bước)", "Trả phòng (9 bước)", "Chuyển phòng (7 bước)", "Lịch sử lưu trú"]),
        new PageDefinition(PageKey.CheckIn, "Nhận phòng", NavGroups.Operations, SymbolRegular.PeopleSwap24, Permission.ManageOccupancy, 3, "Wizard nhận phòng."),
        new PageDefinition(PageKey.CheckOut, "Trả phòng", NavGroups.Operations, SymbolRegular.PeopleSwap24, Permission.ManageOccupancy, 3, "Wizard trả phòng."),
        new PageDefinition(PageKey.Transfer, "Chuyển phòng", NavGroups.Operations, SymbolRegular.PeopleSwap24, Permission.ManageOccupancy, 3, "Wizard chuyển phòng."),

        new PageDefinition(PageKey.Tickets, "Ticket & Bảo trì", NavGroups.Operations, SymbolRegular.WrenchScrewdriver24, Permission.ViewTickets, 5,
            "Inbox sự cố, hội thoại, phân công, SLA, mở lại, chi phí sửa chữa liên kết Thu chi.", PlannedScreens: ["Danh sách ticket", "Tạo ticket", "Chi tiết/hội thoại", "Phân công", "Chi phí sửa chữa"]),
        new PageDefinition(PageKey.TicketDetail, "Chi tiết ticket", NavGroups.Operations, SymbolRegular.WrenchScrewdriver24, Permission.ViewTickets, 5, "Chi tiết ticket."),

        new PageDefinition(PageKey.Assets, "Tài sản", NavGroups.Operations, SymbolRegular.BoxMultiple24, Permission.ViewAssets, 5,
            "Tài sản theo cơ sở/phòng, lịch sử bàn giao, lịch bảo trì.", PlannedScreens: ["Danh sách tài sản", "Tài sản theo phòng", "Chi tiết thiết bị", "Lịch bảo trì"]),
        new PageDefinition(PageKey.AssetDetail, "Chi tiết tài sản", NavGroups.Operations, SymbolRegular.BoxMultiple24, Permission.ViewAssets, 5, "Chi tiết tài sản."),

        new PageDefinition(PageKey.Utilities, "Điện nước", NavGroups.Finance, SymbolRegular.Flash24, Permission.ViewUtilities, 4,
            "Công tơ, chỉ số theo kỳ, nhập hàng loạt dạng bảng tính, cảnh báo bất thường, thay công tơ, chốt kỳ.", PlannedScreens: ["Danh sách công tơ", "Chỉ số theo kỳ", "Nhập hàng loạt", "Thay công tơ", "Chốt kỳ"]),
        new PageDefinition(PageKey.Billing, "Tính tiền phòng", NavGroups.Finance, SymbolRegular.Calculator24, Permission.ManageBilling, 4,
            "Chọn kỳ → nhập chỉ số → tính phí → kiểm tra → xem trước → phát hành → chốt.", PlannedScreens: ["Danh sách theo kỳ", "Chi tiết phòng", "Bảng tính hàng loạt", "Xem trước hóa đơn", "Phát hành"]),
        new PageDefinition(PageKey.BillingRoom, "Tính tiền phòng", NavGroups.Finance, SymbolRegular.Calculator24, Permission.ManageBilling, 4, "Chi tiết tính tiền một phòng."),

        new PageDefinition(PageKey.Invoices, "Hóa đơn & Công nợ", NavGroups.Finance, SymbolRegular.ReceiptMoney24, Permission.ViewInvoices, 4,
            "Hóa đơn bất biến sau phát hành, công nợ theo khách/phòng/cơ sở, điều chỉnh & hủy có lý do.", PlannedScreens: ["Danh sách hóa đơn", "Chi tiết hóa đơn", "Công nợ", "Lịch sử điều chỉnh", "Xem trước bản in"]),
        new PageDefinition(PageKey.InvoiceDetail, "Chi tiết hóa đơn", NavGroups.Finance, SymbolRegular.ReceiptMoney24, Permission.ViewInvoices, 4, "Chi tiết hóa đơn."),

        new PageDefinition(PageKey.Payments, "Giao dịch & Tiền cọc", NavGroups.Finance, SymbolRegular.Wallet24, Permission.ViewInvoices, 4,
            "Giao dịch thu (một phần, nhiều hóa đơn, phát hiện trùng, hủy có lý do) và sổ tiền cọc riêng.", PlannedScreens: ["Danh sách giao dịch", "Ghi nhận thu tiền", "Chi tiết giao dịch", "Sổ tiền cọc", "Hoàn cọc", "Đối soát demo"]),
        new PageDefinition(PageKey.PaymentDetail, "Chi tiết giao dịch", NavGroups.Finance, SymbolRegular.Wallet24, Permission.ViewInvoices, 4, "Chi tiết giao dịch."),
        new PageDefinition(PageKey.Deposits, "Tiền cọc", NavGroups.Finance, SymbolRegular.Wallet24, Permission.ManageDeposits, 4, "Sổ tiền cọc."),

        new PageDefinition(PageKey.Finance, "Thu chi", NavGroups.Finance, SymbolRegular.ArrowSwap24, Permission.ViewFinance, 4,
            "Khoản thu khác, khoản chi theo danh mục, dòng tiền — tách bạch doanh thu, dòng tiền và kết quả vận hành.", PlannedScreens: ["Tổng quan thu chi", "Khoản thu", "Khoản chi", "Danh mục chi phí"]),

        new PageDefinition(PageKey.Reports, "Báo cáo", NavGroups.Finance, SymbolRegular.DataBarVertical24, Permission.ViewReports, 4,
            "Doanh thu, lấp đầy, công nợ, dòng tiền, chi phí sửa chữa, cọc, tỷ lệ thanh toán đúng hạn; xuất CSV.", PlannedScreens: ["Dashboard phân tích", "Bảng theo tháng/cơ sở/phòng", "Xuất CSV (Excel/PDF: chưa hỗ trợ)"]),

        new PageDefinition(PageKey.Notifications, "Thông báo", NavGroups.System, SymbolRegular.Alert24, Permission.ViewNotifications, 5,
            "Notification Center độc lập với Ticket: đọc/chưa đọc, đã xử lý, lọc theo loại, mở đối tượng.", PlannedScreens: ["Trung tâm thông báo", "Lọc theo loại", "Lịch sử"]),
        new PageDefinition(PageKey.Users, "Nhân viên & Phân quyền", NavGroups.System, SymbolRegular.PeopleSettings24, Permission.ManageUsers, 5,
            "Người dùng demo, vai trò, cơ sở được phép, ma trận quyền, nhật ký hoạt động (mô phỏng phía frontend).", PlannedScreens: ["Danh sách người dùng", "Tạo/sửa nhân viên", "Ma trận quyền", "Nhật ký hoạt động"]),
        new PageDefinition(PageKey.Ai, "SmartRent AI", NavGroups.System, SymbolRegular.BotSparkle24, Permission.UseAiAssistant, 6,
            "Trợ lý AI demo trả lời từ Mock Data — chưa kết nối mô hình thật.", PlannedScreens: ["Trang hội thoại", "Panel AI bên phải", "Gợi ý câu hỏi", "Card kết quả", "Xác nhận hành động đề xuất"]),
        new PageDefinition(PageKey.Website, "Kết nối Website", NavGroups.System, SymbolRegular.GlobeDesktop24, Permission.ManageWebsiteIntegration, 5,
            "Trạng thái kết nối website/cổng thanh toán — toàn bộ là mô phỏng, chưa kết nối.", PlannedScreens: ["Trạng thái kết nối", "Đồng bộ hóa đơn", "Nhật ký lỗi đồng bộ", "Webhook dự kiến"]),
        new PageDefinition(PageKey.Settings, "Cài đặt", NavGroups.System, SymbolRegular.Settings24, Permission.ManageSettings, 5,
            "12 nhóm cài đặt: chung, đơn vị, giá & kỳ thu, SMTP, mẫu email, nhắc thanh toán, hỗ trợ, giao diện, thông báo, website, AI, sao lưu.",
            PlannedScreens: ["Cài đặt chung", "Thông tin đơn vị", "Giá & kỳ thu mặc định", "SMTP", "Mẫu email", "Luồng nhắc thanh toán", "Thông tin hỗ trợ", "Giao diện/Ngôn ngữ", "Thông báo", "Tích hợp website", "AI Assistant", "Backup & Restore"]),
    }.ToDictionary(p => p.Key);

    public static PageDefinition Get(PageKey key) => Pages[key];

    public static IEnumerable<PageDefinition> All => Pages.Values;

    /// <summary>Đăng ký ViewModel thật cho trang khi module được triển khai.</summary>
    /// <param name="keepAlive">true: trang danh sách giữ theo phiên (DI scoped, giữ bộ lọc); false: tạo mới mỗi lần mở.</param>
    public static void Register(PageKey key, Type viewModelType, bool keepAlive) => Pages[key] = Pages[key] with { ViewModelType = viewModelType, KeepAlive = keepAlive };

    /// <summary>Ánh xạ đích điều hướng độc lập UI (từ Core) sang trang.</summary>
    public static (PageKey Key, object? Parameter) Resolve(NavigationTarget target) => target.Kind switch
    {
        EntityKind.Property => target.Id is { } id ? (PageKey.PropertyDetail, id) : (PageKey.Properties, target.Filter),
        EntityKind.Floor => (PageKey.Properties, target.Filter),
        EntityKind.Room => target.Id is { } id ? (PageKey.RoomDetail, id) : (PageKey.Rooms, target.Filter),
        EntityKind.Tenant => target.Id is { } id ? (PageKey.TenantDetail, id) : (PageKey.Tenants, target.Filter),
        EntityKind.Contract => target.Id is { } id ? (PageKey.ContractDetail, id) : (PageKey.Contracts, target.Filter),
        EntityKind.Occupancy => (PageKey.Occupancy, target.Id),
        EntityKind.Meter or EntityKind.Reading or EntityKind.BillingPeriod => (PageKey.Utilities, target.Filter ?? (object?)target.Id),
        EntityKind.Invoice => target.Id is { } id ? (PageKey.InvoiceDetail, id) : (PageKey.Invoices, target.Filter),
        EntityKind.Payment => target.Id is { } id ? (PageKey.PaymentDetail, id) : (PageKey.Payments, target.Filter),
        EntityKind.Deposit => (PageKey.Deposits, target.Filter),
        EntityKind.CashEntry => (PageKey.Finance, target.Filter),
        EntityKind.Ticket => target.Id is { } id ? (PageKey.TicketDetail, id) : (PageKey.Tickets, target.Filter),
        EntityKind.Asset => target.Id is { } id ? (PageKey.AssetDetail, id) : (PageKey.Assets, target.Filter),
        EntityKind.Notification => (PageKey.Notifications, target.Filter),
        EntityKind.User => (PageKey.Users, target.Filter),
        EntityKind.Settings => (PageKey.Settings, target.Filter),
        EntityKind.Report => (PageKey.Reports, target.Filter),
        EntityKind.AiConversation => (PageKey.Ai, target.Id),
        _ => (PageKey.Dashboard, null)
    };
}
