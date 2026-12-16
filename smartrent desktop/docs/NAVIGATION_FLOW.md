# SmartRent Desktop — Điều hướng

## 1. Cấu trúc cửa sổ

```
MainWindow (FluentWindow, một cửa sổ duy nhất)
├── TitleBar (kéo, snap layout, nhãn DEMO MODE)
├── TransitionContentControl ← MainWindowViewModel.CurrentContent
│   ├── LoginView      (chưa đăng nhập)
│   └── ShellView      (sau đăng nhập)
│       ├── Sidebar (nhóm menu, badge, thẻ người dùng, đăng xuất)
│       ├── Topbar  (thu gọn menu, quay lại, breadcrumb, tìm kiếm Ctrl+K, theme, thông báo, trợ giúp, SmartRent AI)
│       ├── Nội dung trang ← INavigationService.Current (DataTemplate VM → View)
│       └── Panel AI (bên phải, thu/mở)
├── DialogHost (overlay hộp thoại, Esc đóng hộp thoại trên cùng)
└── ToastHost (góc phải dưới)
```

## 2. Sidebar

| Nhóm | Mục | Trang | Phase |
|---|---|---|---|
| Tổng quan | Bảng điều khiển | `Dashboard` | 1 ✅ |
| Quản lý vận hành | Cơ sở · Phòng (Danh sách phòng, Sơ đồ phòng) · Khách thuê · Hợp đồng · Nhận / Trả phòng · Ticket & Bảo trì · Tài sản | `Properties`, `Rooms`, `RoomMap`, `Tenants`, `Contracts`, `Occupancy`, `Tickets`, `Assets` | 2/3/5 ✅ |
| Quản lý tài chính | Điện nước · Tính tiền phòng · Hóa đơn & Công nợ · Giao dịch & Tiền cọc (Giao dịch thu, Sổ tiền cọc) · Thu chi · Báo cáo | `Utilities`, `Billing`, `Invoices`, `Payments`, `Deposits`, `Finance`, `Reports` | 4 ✅ |
| Hệ thống | Thông báo · Nhân viên & Phân quyền · SmartRent AI · Kết nối Website · Cài đặt | `Notifications`, `Users`, `Ai`, `Website`, `Settings` | 5/6 ✅ |

- Mục bị ẩn nếu vai trò demo không có quyền (`PageDefinition.Permission`).
- Module chưa triển khai mở trang **“Đang phát triển”** nêu Phase dự kiến và màn hình dự kiến — không có nút giả chức năng.
- Badge: Ticket = ticket mới; Hóa đơn = hóa đơn quá hạn; Điện nước = phòng chưa chốt chỉ số kỳ hiện tại; Thông báo = chưa đọc. Cập nhật khi dữ liệu đổi (`DataChangedMessage`).

## 3. Quy tắc điều hướng (`Services/Navigation/NavigationService.cs`)

| Hành vi | Quy tắc |
|---|---|
| Từ sidebar | `NavigateAsync(key, root: true)` — xóa lịch sử quay lại |
| Đi sâu (danh sách → chi tiết) | Đẩy trang hiện tại vào back stack |
| Quay lại | Nút ← trên topbar, Alt+←, hoặc bấm breadcrumb |
| Giữ bộ lọc | Trang danh sách là **Scoped theo phiên** → quay lại vẫn còn bộ lọc/trang/từ khóa; dữ liệu được tải lại để phản ánh thay đổi |
| Trang chi tiết | **Transient**, giải phóng khi rời khỏi lịch sử (`ITransientPage`) |
| Rời form | `CanNavigateAwayAsync()` → hộp thoại Lưu / Bỏ thay đổi / Ở lại |
| Quyền | Thiếu quyền → toast cảnh báo, không điều hướng |
| Đăng xuất | Hủy DI scope của phiên → không rò trạng thái giữa vai trò |

Breadcrumb: `Nhóm menu / trang gốc / … / trang hiện tại`; tiêu đề cập nhật khi trang chi tiết tải xong.

## 4. Đích điều hướng độc lập UI

Core trả về `NavigationTarget(EntityKind, Id?, Filter?)` (dashboard, thông báo, tìm kiếm, AI). `PageRegistry.Resolve` ánh xạ:

| Kind | Có Id | Không có Id (Filter) |
|---|---|---|
| Property | PropertyDetail | Properties |
| Room | RoomDetail | Rooms (`occupied`, `available`, `maintenance`, `hidden`) |
| Tenant | TenantDetail | Tenants |
| Contract | ContractDetail | Contracts (`expiring`, `expired`, `missing`) |
| Invoice | InvoiceDetail | Invoices (`Overdue`, `Pending`, `unpaid`, `debt` → tab công nợ, `BillingMonth` → lọc kỳ) |
| Payment | PaymentDetail | Payments |
| Deposit | — | Deposits (`held`, `shortfall`, `refund`, `all`) |
| Ticket | TicketDetail | Tickets (`open`, `new`, `urgent`/`breached`, `unassigned`, trạng thái) |
| Reading/Meter/BillingPeriod | Utilities | Utilities (`missing`) |
| CashEntry | — | Finance (`Income`, `Expense`) |
| Asset | AssetDetail | Assets (`attention`, `maintenance-due`, `warranty`, `disposed`) |
| Notification | — | Notifications (`open`, `unread`, `handled`) |
| Settings | — | Settings (tên nhóm, ví dụ `Billing`, `Website`) |
| User | — | Users (`permissions`, `audit`) |
| AiConversation | — | Ai |

## 5. Phím tắt

Ctrl+K tìm kiếm · Ctrl+B thu gọn menu · Alt+← quay lại · Ctrl+Shift+L đổi theme · F5 tải lại trang · Esc đóng hộp thoại/kết quả tìm kiếm · Enter trong ô mật khẩu để đăng nhập.

## 6. Panel SmartRent AI

- Nút **SmartRent AI** trên topbar mở panel bên phải (380 px) trên mọi trang; nút ↗ mở trang AI đầy đủ (panel tự đóng).
- Panel và trang dùng **cùng một phiên trò chuyện** (`AiChatViewModel` scoped theo phiên đăng nhập) → đổi qua lại không mất hội thoại; lịch sử nằm ở trang AI.
- Card kết quả mở đúng chi tiết (Id) hoặc danh sách đã lọc (Filter) qua `NavigationTarget`.
