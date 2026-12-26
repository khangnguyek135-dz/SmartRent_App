using System.Runtime.CompilerServices;
using Microsoft.Win32;

namespace SmartRent.WinForms;

/// <summary>Only translate interface captions. Tenant names and other business data stay unchanged.</summary>
internal static class Ui
{
    private sealed record Caption(string Original);
    private static readonly ConditionalWeakTable<object, Caption> captions = new();
    internal static bool English { get; private set; }
    internal static bool Dark { get; private set; }
    internal static Color PanelColor => Dark ? Color.FromArgb(28, 40, 57) : Color.White;
    internal static Color Muted => Dark ? Color.FromArgb(160, 180, 204) : Color.FromArgb(82, 104, 133);
    internal static Color Good => Dark ? Color.Turquoise : Color.FromArgb(0, 122, 104);
    internal static Color Bad => Dark ? Color.Salmon : Color.Firebrick;
    internal static Color Warn => Dark ? Color.Orange : Color.DarkOrange;
    internal static Color Ink => Dark ? Color.FromArgb(234, 241, 251) : Color.FromArgb(30, 50, 78);
    private static readonly Dictionary<string, string> translations = new(StringComparer.Ordinal)
    {
        ["SmartRent   •   Quản lý cho thuê"] = "SmartRent   •   Rental management",
        ["Chủ sở hữu"] = "Owner",
        ["Quản trị"] = "Administrator",
        ["Quản lý"] = "Manager",
        ["Kế toán"] = "Accountant",
        ["Chờ thanh toán"] = "Pending",
        ["Chưa phát hành"] = "Unissued",
        ["Hợp lệ"] = "Valid",
        ["Nhận cọc"] = "Deposit received",
        ["Khấu trừ"] = "Deduction",
        ["Chuyển đến"] = "Transfer in",
        ["Chuyển đi"] = "Transfer out",
        ["Online (mô phỏng)"] = "Online (demo)",
        ["Cấn trừ tiền cọc"] = "Deposit offset",
        ["Khác"] = "Other",
        ["QUẢN LÝ CHO THUÊ"] = "RENTAL MANAGEMENT",
        ["TÀI CHÍNH"] = "FINANCE",
        ["VẬN HÀNH"] = "OPERATIONS",
        ["HỆ THỐNG"] = "SYSTEM",
        ["Tổng quan"] = "Overview",
        ["Cơ sở"] = "Property",
        ["Phòng cho thuê"] = "Rooms",
        ["Khách thuê"] = "Tenant",
        ["Hợp đồng"] = "Contract",
        ["Lưu trú"] = "Stays",
        ["Điện nước"] = "Utilities",
        ["Tính tiền phòng"] = "Billing",
        ["Hóa đơn"] = "Invoice",
        ["hóa đơn"] = "invoices",
        ["Thanh toán"] = "Payments",
        ["Tiền cọc"] = "Deposits",
        ["Sổ thu chi"] = "Cash book",
        ["Báo cáo"] = "Reports",
        ["Yêu cầu bảo trì"] = "Maintenance",
        ["Tài sản"] = "Assets",
        ["Thông báo"] = "Notifications",
        ["Nhân viên"] = "Staff",
        ["Nhật ký"] = "Audit log",
        ["Cài đặt"] = "Settings",
        ["Kết nối website"] = "Website",
        ["Trợ lý AI"] = "AI assistant",
        ["Đăng xuất"] = "Sign out",
        ["Tất cả cơ sở"] = "All properties",
        ["Tìm kiếm  (Ctrl+F)"] = "Search  (Ctrl+F)",
        ["Nhập câu hỏi cho trợ lý"] = "Ask the assistant",
        ["Tìm mã, nội dung, đối tác"] = "Search code, description or partner",
        ["Tìm trong bảng theo tháng"] = "Search monthly records",
        ["Từ kỳ"] = "From",
        ["Đến"] = "To",
        ["3 tháng"] = "3 months",
        ["6 tháng"] = "6 months",
        ["12 tháng"] = "12 months",
        ["Năm nay"] = "This year",
        ["Thêm"] = "Add",
        ["Sửa"] = "Edit",
        ["Xóa"] = "Delete",
        ["Đóng"] = "Close",
        ["Lưu"] = "Save",
        ["Hủy"] = "Cancel",
        ["Chuyển"] = "Move",
        ["Nhận"] = "In",
        ["Trả"] = "Out",
        ["Nhận phòng"] = "Check in",
        ["Trả phòng"] = "Check out",
        ["Hỏi AI"] = "Ask AI",
        ["Chi tiết"] = "Details",
        ["Thao tác ▾"] = "Actions ▾",
        ["Thu tiền"] = "Collect",
        ["Lập hóa đơn"] = "Issue invoice",
        ["Ghi chỉ số"] = "Read meters",
        ["Đọc / bỏ đọc"] = "Read / unread",
        ["Giao dịch"] = "Transaction",
        ["Hóa đơn quá hạn"] = "Overdue invoices",
        ["Điều chỉnh hóa đơn"] = "Adjust invoice",
        ["Hủy hóa đơn"] = "Cancel invoice",
        ["Hủy phiếu thu"] = "Void payment",
        ["Hủy giao dịch"] = "Void entry",
        ["Lịch sử tiền cọc"] = "Deposit history",
        ["Xác nhận chỉ số phòng"] = "Confirm room readings",
        ["Thay công tơ"] = "Replace meter",
        ["Mở lại kỳ của cơ sở"] = "Reopen property period",
        ["Chốt kỳ của cơ sở"] = "Close property period",
        ["Lập hóa đơn hàng loạt"] = "Issue invoices in bulk",
        ["Lý do (ít nhất 5 ký tự)"] = "Reason (5+ characters)",
        ["Điều chỉnh"] = "Adjustment",
        ["Tăng"] = "Increase",
        ["Giảm"] = "Decrease",
        ["Công tơ"] = "Meter",
        ["Chỉ số chốt"] = "Final reading",
        ["Số công tơ mới"] = "New meter serial",
        ["Chỉ số đầu"] = "Initial reading",
        ["Lý do thay"] = "Replacement reason",
        ["Ngày thay"] = "Replacement date",
        ["Ngày phát hành"] = "Issue date",
        ["Đây là khoản thu khác, vẫn ghi nhận?"] = "Record this as a separate payment?",
        ["Chưa có giao dịch cọc."] = "No deposit entries yet.",
        ["Không thể hủy riêng giao dịch này."] = "This entry cannot be voided separately.",
        ["Không có công tơ đang dùng."] = "No active meters.",
        ["Toàn bộ cơ sở sẽ bị khóa ghi chỉ số và lập hóa đơn cho kỳ này."] = "This blocks meter edits and billing for the entire property for this period.",
        ["Chỉ phát hành cho các dòng sẵn sàng đang hiển thị."] = "Issue invoices for visible, ready rows only.",
        ["Nhóm cài đặt"] = "Settings group",
        ["Giá trị hiện tại"] = "Current values",
        ["Giao diện cá nhân"] = "My appearance",
        ["Giao diện"] = "Appearance",
        ["Cài đặt chung"] = "General settings",
        ["Thông tin đơn vị"] = "Organization",
        ["Hóa đơn và đơn giá"] = "Billing and rates",
        ["Chọn thông báo trong ứng dụng"] = "Choose in-app notifications",
        ["Lịch nhắc"] = "Reminders",
        ["Chỉ lưu lịch, chưa gửi email hoặc SMS"] = "Schedule only, no email or SMS delivery",
        ["Chủ đề"] = "Theme",
        ["Ngôn ngữ"] = "Language",
        ["Sáng"] = "Light",
        ["Tối"] = "Dark",
        ["Theo hệ thống"] = "System default",
        ["Tên đơn vị"] = "Organization name",
        ["Chủ cơ sở"] = "Owner",
        ["Địa chỉ"] = "Address",
        ["Điện thoại"] = "Phone",
        ["Mã số thuế"] = "Tax ID",
        ["Ngân hàng"] = "Bank",
        ["Số tài khoản"] = "Account number",
        ["Chủ tài khoản"] = "Account holder",
        ["Ngày lập mặc định"] = "Default invoice day",
        ["Hạn trả (ngày)"] = "Payment term (days)",
        ["Điện cơ sở mới (₫/kWh)"] = "New property (₫/kWh)",
        ["Nước cơ sở mới (₫/m³)"] = "New property (₫/m³)",
        ["Báo hết hạn HĐ (ngày)"] = "Expiry alert (days)",
        ["Tính theo ngày ở thực tế"] = "Prorate partial months",
        ["Hợp đồng sắp hết hạn"] = "Expiring contracts",
        ["Đã thu tiền"] = "Payment received",
        ["Yêu cầu bảo trì mới"] = "New maintenance ticket",
        ["Đến hạn bảo trì"] = "Maintenance due",
        ["Nhắc thanh toán"] = "Payment reminders",
        ["Ngày trước hạn (7,3,1)"] = "Days before due (7,3,1)",
        ["Ngày sau hạn (1,3,7)"] = "Days after due (1,3,7)",
        ["Nhắc hết hạn hợp đồng"] = "Contract reminders",
        ["Số ngày trước hết hạn"] = "Days until expiry",
        ["Giờ nhắc (HH:mm)"] = "Reminder time (HH:mm)",
        ["Tên không gian làm việc"] = "Workspace name",
        ["Độ trễ mô phỏng (ms)"] = "Simulated latency (ms)",
        ["Phòng"] = "Room",
        ["Điện"] = "Electricity",
        ["Nước"] = "Water",
        ["Trạng thái"] = "Status",
        ["Đã khóa kỳ"] = "Locked",
        ["Dự tính (₫)"] = "Estimate (₫)",
        ["Còn nợ"] = "Balance",
        ["Kỳ"] = "Period",
        ["Tổng (₫)"] = "Total (₫)",
        ["Đã trả"] = "Paid",
        ["Hạn thanh toán"] = "Due date",
        ["Mã phiếu"] = "Receipt",
        ["Thời gian"] = "Time",
        ["Số tiền (₫)"] = "Amount (₫)",
        ["Hình thức"] = "Method",
        ["Người thu"] = "Collector",
        ["Đang giữ (₫)"] = "Held (₫)",
        ["Công nợ"] = "Balance due",
        ["Hóa đơn và khách thuê"] = "Invoice and tenant",
        ["Mã tham chiếu"] = "Reference",
        ["Ghi chú"] = "Note",
        ["Loại giao dịch"] = "Entry type",
        ["Ghi nhận thanh toán"] = "Record payment",
        ["Giao dịch tiền cọc"] = "Deposit entry",
        ["Lý do điều chỉnh"] = "Reason for correction",
        ["Nội dung"] = "Description",
        ["Tiền mặt"] = "Cash",
        ["Chuyển khoản"] = "Bank transfer",
        ["Nhận thêm"] = "Receive",
        ["Hoàn cọc"] = "Refund",
        ["Cấn trừ hóa đơn"] = "Apply to invoices",
        ["Thiếu chỉ số"] = "Missing readings",
        ["Bản nháp"] = "Draft",
        ["Đã xác nhận"] = "Confirmed",
        ["Sẵn sàng"] = "Ready",
        ["Đã lập hóa đơn"] = "Invoiced",
        ["Đã thanh toán"] = "Paid",
        ["Đã hủy"] = "Voided",
        ["Quá hạn"] = "Overdue",
        ["Chưa thanh toán"] = "Unpaid",
        ["Thanh toán một phần"] = "Partly paid",
        ["Đã thu một phần"] = "Partly paid",
        ["Đã ghi nhận"] = "Recorded",
        ["Hoàn tất"] = "Completed",
        ["Đã trả phòng"] = "Checked out",
        ["Đang ở"] = "Checked in",
        ["Đã chuyển phòng"] = "Transferred",
        ["Có"] = "Yes",
        ["Không"] = "No",
        ["Bảo hành đến"] = "Warranty until",
        ["Cập nhật"] = "Updated",
        ["Chi phí"] = "Cost",
        ["Chức vụ"] = "Position",
        ["Còn nợ (₫)"] = "Due (₫)",
        ["Cư trú"] = "Residence",
        ["Danh mục"] = "Category",
        ["Dịch vụ"] = "Service",
        ["Doanh thu"] = "Revenue",
        ["Doanh thu (₫)"] = "Revenue (₫)",
        ["Đã đọc"] = "Read",
        ["Đã thu"] = "Collected",
        ["Đã thuê"] = "Occupied",
        ["Đã xử lý"] = "Handled",
        ["Đối tượng"] = "Object",
        ["Đường dẫn"] = "Path",
        ["Giá thuê (₫)"] = "Rent (₫)",
        ["Giá trị (₫)"] = "Value (₫)",
        ["Họ tên"] = "Name",
        ["Lấp đầy"] = "Occupancy",
        ["Loại"] = "Type",
        ["Loại phòng"] = "Room type",
        ["Mã cơ sở"] = "Property ID",
        ["Mã khách"] = "Tenant ID",
        ["Mã tài sản"] = "Asset ID",
        ["Mã yêu cầu"] = "Ticket ID",
        ["Mô tả"] = "Description",
        ["Ngày"] = "Date",
        ["Ngày bắt đầu"] = "Start",
        ["Ngày kết thúc"] = "End",
        ["Ngày mua"] = "Purchased",
        ["Người dùng"] = "User",
        ["Người lập"] = "Created by",
        ["Phụ trách"] = "Assigned to",
        ["Phương thức"] = "Method",
        ["Số ngày trễ"] = "Days overdue",
        ["Số phòng"] = "Rooms",
        ["Số tin nhắn"] = "Messages",
        ["Tầng"] = "Floor",
        ["Tên tài sản"] = "Asset",
        ["Thao tác"] = "Action",
        ["Thời hạn"] = "Due",
        ["Thu khác"] = "Other income",
        ["Tiền phòng"] = "Rent",
        ["Tiền vào"] = "Inflow",
        ["Tiêu đề"] = "Title",
        ["Tình trạng"] = "Condition",
        ["Trống"] = "Vacant",
        ["Ưu tiên"] = "Priority",
        ["Vai trò"] = "Role",
        ["Xác minh"] = "Verified",
        ["Hiệu quả theo cơ sở"] = "Property performance",
        ["Đang thuê"] = "Occupied",
        ["Đang tải dữ liệu…"] = "Loading…",
        ["Tải lại"] = "Reload",
        ["Nhấp đúp để xem chi tiết"] = "Double-click for details",
        ["dòng"] = "rows",
        ["Trang"] = "Page",
        ["Thông tin"] = "Info",
        ["Khẩn"] = "Critical",
        ["Thành công"] = "Success",
        ["Cảnh báo"] = "Warning",
        ["Nháp"] = "Draft",
        ["Giá trị"] = "Value",
        ["Duyệt tài khoản"] = "Approve account",
        ["‹ Trước"] = "‹ Previous",
        ["Sau ›"] = "Next ›",
        ["Mở"] = "Open",
        ["Mức độ"] = "Severity",
        ["Việc"] = "Task",
        ["Số lượng"] = "Count",
        ["Việc cần xử lý"] = "Needs attention",
        ["Không có"] = "None",
        ["Đọc tất cả"] = "Read all",
        ["Đánh dấu đã xử lý"] = "Mark handled",
        ["Chưa xử lý"] = "Open items",
        ["Chưa đọc"] = "Unread",
        ["Tất cả"] = "All",
        ["Tất cả loại"] = "All types",
        ["Có thông báo mới"] = "New notifications",
        ["Đã thu của kỳ"] = "Collected",
        ["Kết quả vận hành"] = "Operating result",
        ["Còn nợ hiện tại"] = "Outstanding now",
        ["Cọc đang giữ"] = "Deposits held",
        ["Doanh thu trừ chi phí"] = "Revenue less expenses",
        ["Gồm mọi kỳ"] = "All periods",
        ["Không tính vào doanh thu"] = "Not counted as revenue",
        ["Kỳ trước không có số liệu"] = "No previous figures",
        ["Không đổi"] = "No change",
        ["Tất cả hợp đồng"] = "All contracts",
        ["Sắp hết hạn"] = "Expiring soon",
        ["Đã hết hạn"] = "Expired",
        ["Khách chưa có hợp đồng"] = "Tenants without contract",
        ["Đang hiệu lực"] = "Active",
        ["Đã thanh lý"] = "Terminated",
        ["Chưa có hợp đồng"] = "No contract",
        ["Không có hợp đồng cần chú ý"] = "No contracts need attention",
        ["Hợp đồng nháp"] = "Draft contract",
        ["Chi tiết hợp đồng"] = "Contract details",
        ["Ký hợp đồng"] = "Sign",
        ["Gia hạn"] = "Renew",
        ["Phụ lục"] = "Addendum",
        ["Thanh lý"] = "Terminate",
        ["Sửa nháp"] = "Edit draft",
        ["Lưu nháp"] = "Save draft",
        ["Hủy nháp"] = "Discard draft",
        ["Quay lại"] = "Back",
        ["Điều khoản"] = "Terms",
        ["Lịch sử"] = "History",
        ["Tệp đính kèm"] = "Attachments",
        ["Thêm tệp"] = "Add file",
        ["Mở tệp"] = "Open file",
        ["Bỏ tệp"] = "Remove file",
        ["Tên tệp"] = "File",
        ["Ngày thêm"] = "Added",
        ["Đường dẫn trên máy này"] = "Path on this computer",
        ["Phiên bản"] = "Version",
        ["Hiệu lực từ"] = "Effective from",
        ["Kết thúc"] = "End",
        ["Lý do"] = "Reason",
        ["Người làm"] = "User",
        ["Lúc"] = "Time",
        ["Đổi giá"] = "Change price",
        ["Điện, nước"] = "Utilities",
        ["Ngày ký"] = "Signed on",
        ["Ngày thanh lý"] = "Terminated on",
        ["Nội dung phụ lục"] = "Addendum details",
        ["Thời hạn (tháng)"] = "Term (months)",
        ["Gia hạn thêm (tháng)"] = "Extend by (months)",
        ["Giá thuê mới (₫)"] = "New rent (₫)",
        ["Giá thuê (₫/tháng)"] = "Rent (₫/month)",
        ["Phí dịch vụ (₫/tháng)"] = "Service fee (₫/month)",
        ["Phí dịch vụ (₫)"] = "Service fee (₫)",
        ["Tiền cọc (₫)"] = "Deposit (₫)",
        ["Ngày thanh toán hằng tháng (1–28)"] = "Monthly payment day (1–28)",
    };

    internal static string Text(string vi) => English ? translations.GetValueOrDefault(vi, vi) : vi;
    internal static string Month(BillingMonth period) => English ? $"{period.Month:00}/{period.Year}" : period.Label;
    internal static string ThemeName(string theme) => Text(theme switch
    {
        "Dark" => "Tối", "System" => "Theo hệ thống", _ => "Sáng"
    });

    internal static void Set(AppearanceSettings settings)
    {
        English = settings.Language == "en-US";
        Dark = settings.Theme == "Dark" || settings.Theme == "System" &&
            Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme", 1) is 0;
        AntdUI.Config.Mode = Dark ? AntdUI.TMode.Dark : AntdUI.TMode.Light;
    }

    private static string Translate(object element, string value)
    {
        var original = captions.GetValue(element, _ => new Caption(value)).Original;
        return English && translations.TryGetValue(original.TrimStart(), out var en)
            ? original[..(original.Length - original.TrimStart().Length)] + en : original;
    }

    // Nội dung do chương trình ghi lại theo dữ liệu nên không dịch từ chữ gốc.
    private static bool Dynamic(string name) => name is "lblNguoiDung" or "lblTrangThai" or "lblTieuDe" or "btnThongBao" or "btnChuong"
        or "lblLocHopDong" or "lblCanXuLy" or "lblQuaHan" or "lblCoSoTongQuan" or "lblTen" or "lblMoTa" or "lblTomTat" or "lblGoiY" or "lblKetThuc";

    internal static void Apply(Control control)
    {
        if (control is Label or AntdUI.Button or System.Windows.Forms.Button or Form)
        {
            if (!string.IsNullOrEmpty(control.Text) && !Dynamic(control.Name))
                control.Text = Translate(control, control.Text);
        }
        if (control is DataGridView grid)
        {
            foreach (DataGridViewColumn column in grid.Columns)
                column.HeaderText = Translate(column, column.HeaderText);
            grid.BackgroundColor = grid.DefaultCellStyle.BackColor = PanelColor;
            grid.DefaultCellStyle.ForeColor = Ink;
            grid.AlternatingRowsDefaultCellStyle.BackColor = Dark ? Color.FromArgb(36, 51, 70) : Color.FromArgb(248, 250, 253);
            grid.GridColor = Dark ? Color.FromArgb(52, 70, 91) : Color.FromArgb(226, 232, 241);
            grid.ColumnHeadersDefaultCellStyle.BackColor = grid.ColumnHeadersDefaultCellStyle.SelectionBackColor =
                Dark ? Color.FromArgb(43, 61, 83) : Color.FromArgb(232, 239, 248);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Ink;
            return;
        }
        if (control.Name != "pnlMenu" && control.Parent?.Name != "pnlMenu")
        {
            if (control is Form or Panel or Label or DashboardChart or ReportChart or TextBox or ComboBox or NumericUpDown
                or CheckBox or System.Windows.Forms.Button or DateTimePicker)
            {
                control.BackColor = PanelColor;
                control.ForeColor = Ink;
            }
        }
        if (control is DashboardKpi) control.BackColor = Dark ? PanelColor : Color.AliceBlue;
        foreach (Control child in control.Controls) Apply(child);
        control.Invalidate();
    }
}
