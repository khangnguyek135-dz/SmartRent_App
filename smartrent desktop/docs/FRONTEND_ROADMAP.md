# SmartRent Desktop — Phân tích & Roadmap Frontend

> Phạm vi: **FRONTEND DESKTOP ONLY** (C# 14 · .NET 10 · WPF · WPF UI 4.3 · MVVM).
> Backend: chưa triển khai · Database: chưa kết nối · Payment gateway: chưa tích hợp · AI model: chưa tích hợp.
> Ngày lập: 15/10/2026. Tài liệu được cập nhật sau mỗi Phase.

---

## 1. Nguồn tham chiếu đã đọc

| Nguồn | Trạng thái |
|---|---|
| `DAC_TA_LUONG_ADMIN_CHO_APP_DESKTOP.md` (1.679 dòng, 21 mục) | **Đã đọc toàn bộ** |
| Ảnh `docs/admin-audit-20261015/01…26-*.png` được tài liệu trích dẫn | **THIẾU** — không có trong thư mục dự án |
| `browser-evidence.json`, `test-*.csv/xlsx` | **THIẾU** |
| File ZIP Google Stitch / HTML-CSS website | **THIẾU** — không được cung cấp |
| Mã nguồn website (Spring Boot/Thymeleaf) | Không có trong thư mục (chỉ được tài liệu trích dẫn đường dẫn) |

**Hệ quả:** giao diện được thiết kế theo token màu/typography mô tả trong mục 3.2 của đặc tả và Phần 3 của prompt. Mọi chỗ cần đối chiếu ảnh thật được đánh dấu `TODO(ref-image)` trong `SCREEN_MAP.md` để rà lại khi có ảnh.

---

## 2. Phân tích chức năng

### 2.1. Đã có trên website và đã được xác minh (giữ lại nghiệp vụ)

| Nhóm | Nghiệp vụ giữ lại cho desktop |
|---|---|
| Shell | Sidebar nhóm menu, topbar + breadcrumb, toast sau thao tác, AI nổi |
| Đăng nhập | Email/mật khẩu, hiện/ẩn, ghi nhớ, quên mật khẩu, lỗi “Email hoặc mật khẩu không đúng.” |
| Dashboard | KPI doanh thu/phòng/ticket, biểu đồ 12 tháng, khối “cần xử lý” có điều hướng |
| Cơ sở | Danh sách card, tìm theo tên/địa chỉ, lọc có phòng trống, thêm/sửa, đơn giá + phí khác, chặn xóa khi còn phòng |
| Phòng | Pill trạng thái, lọc cơ sở/loại, form 5 khối, kế thừa giá, tiện nghi theo nhóm, ảnh + ảnh bìa, chặn xóa phòng có khách |
| Tính tiền | Danh sách theo kỳ + KPI (chưa nhập chỉ số/chưa xuất/đã xuất/đã thanh toán), chi tiết 3 panel, chỉ số cũ kế thừa, chặn mới < cũ, công thức tổng tiền (ví dụ 3.655.000) |
| Hóa đơn | KPI theo trạng thái, bảng, chi tiết khoản thu, in |
| Khách thuê | KPI, tạo khách (validation), hồ sơ giấy tờ, xác minh thủ công, hợp đồng & hóa đơn của khách |
| Hợp đồng | Thời hạn nhanh 3/6/12/24 tháng, `kết thúc = bắt đầu + N tháng − 1 ngày`, kết thúc > bắt đầu, ảnh hợp đồng |
| Ticket | Inbox, hội thoại, trả lời, phân công, trạng thái, SLA (4/12/48/96 giờ), mở lại khi trả lời ticket đã đóng |
| Cài đặt | SMTP (preset, validation), thông tin hỗ trợ, luồng email nhắc (7,3,1 / 1,3,7,14 / 30 ngày) |
| Báo cáo | Lọc từ–đến tháng + cơ sở, thu theo tháng/cơ sở/phòng, CSV, loại hóa đơn hủy |

### 2.2. Có trong mã website nhưng chưa có UI (desktop sẽ dựng UI thật sự)

- Chốt kỳ (`/period/lock`) → desktop: **khóa kỳ có hiệu lực thật**, chặn sửa chỉ số khi đã khóa.
- Cảnh báo tiêu thụ bất thường (TB 3 kỳ × 1,5; sàn điện 20 / nước 5) → desktop: hiển thị nhất quán.
- Tạo hóa đơn hàng loạt, nhắc thanh toán, xóa hóa đơn → desktop: phát hành hàng loạt, nhắc demo, **hủy có lý do** thay cho xóa.
- Lọc nâng cao hóa đơn (q, cơ sở, phòng, khoảng ngày) → desktop: có thanh lọc thật.
- Bulk tạo phòng, bulk trạng thái ticket → backlog Phase 6 (không bắt buộc).
- Trang Báo cáo/AI có route nhưng không có trên sidebar → desktop: đưa vào sidebar.

### 2.3. Chức năng mới của desktop (định hướng mở rộng, **không phải tính năng website đã có**)

Quản lý tầng · bảng giá có ngày hiệu lực · sơ đồ phòng · lịch sử phòng/giá · người ở cùng · wizard Nhận/Trả/Chuyển phòng · phiên bản hợp đồng (gia hạn/phụ lục/điều chỉnh giá/thanh lý) · công tơ & thay công tơ · nhập chỉ số hàng loạt dạng bảng tính · thanh toán là sự kiện độc lập (thu một phần, nhiều hóa đơn, phát hiện trùng, hủy giao dịch) · sổ tiền cọc · thu chi & danh mục chi phí · tài sản & lịch bảo trì · Notification Center độc lập với Ticket · nhân viên & ma trận quyền demo · nhật ký hoạt động · Dark Mode · AI panel mock · màn hình tích hợp website (mô phỏng).

### 2.4. Lỗi website KHÔNG sao chép (đối chiếu mục 19 của đặc tả)

| Lỗi website | Thiết kế desktop |
|---|---|
| P0 — Bấm “Đã thu” lặp làm tăng `paidUntil` | Thanh toán là bản ghi `Payment` có idempotency key; trạng thái hóa đơn **suy ra** từ số đã phân bổ; “đã thanh toán đến” được **tính** từ hóa đơn đã tất toán, không cộng dồn |
| P0 — Sửa chỉ số sau PAID làm đổi tổng & paidAmount | Hóa đơn đã phát hành là **bất biến**; thay đổi đi qua phiếu điều chỉnh có lý do + audit |
| P0 — Tự hủy hóa đơn quá hạn sau 10 ngày | Quá hạn chỉ là trạng thái hiển thị; hủy chỉ do người dùng, có lý do |
| P1 — Phí “Một lần” thành phí tháng | `FeeDefinition.Cycle = OneTime` được lưu; billing bỏ qua nếu đợt thuê đã có hóa đơn hợp lệ chứa phí đó |
| P1 — Đổi cơ sở phòng không lưu | Cơ sở **bị khóa** khi sửa phòng (có giải thích); chuyển cơ sở không nằm trong phạm vi |
| P1 — Hóa đơn hủy hiển thị “Chờ thanh toán” | Một `StatusMapper` duy nhất cho nhãn/màu ở mọi màn hình |
| P2 — Công nợ khách cộng `total` thay vì phần còn lại | `Công nợ = Σ(tổng hợp lệ) − Σ(thanh toán hợp lệ đã phân bổ)` dùng chung cho mọi màn hình |
| P2 — Lọc client chỉ trên trang đã tải | Lọc/sắp xếp/phân trang luôn trên toàn tập dữ liệu, KPI ghi rõ phạm vi |
| P2 — Bộ lọc “Đang hoạt động” vô nghĩa | `PropertyStatus` thật (Hoạt động/Ngừng hoạt động/Lưu trữ) |
| Tháng 1 so sánh với tháng 1 | So sánh kỳ trước dùng `BillingMonth.Previous` (tháng 12 năm trước) |
| Gán phòng = có hợp đồng | Tách `Occupancy` (đợt lưu trú) và `Contract`; không tự sinh hợp đồng “AUTO” — billing cảnh báo nếu phòng chưa có hợp đồng |
| Xóa hợp đồng không gỡ khách | Xóa chỉ áp dụng cho hợp đồng **Nháp**; thanh lý ≠ trả phòng; mỗi nghiệp vụ có workflow riêng |
| Gia hạn ghi đè hợp đồng | Gia hạn tạo `ContractVersion` mới, giữ giá & thời điểm hiệu lực cũ |
| Test phụ thuộc ngày hiện tại | `IClock` được inject; seed data sinh tương đối theo “hôm nay” |

---

## 3. Quyết định kiến trúc (giải thích trước khi triển khai)

1. **Tách `SmartRent.Core` (net10.0) khỏi `SmartRent.Desktop` (WPF).**
   Core chứa Models, Enums, Interfaces, quy tắc nghiệp vụ (BillingCalculator, StatusMapper, FinanceMetrics…), Mock Data Store và các service demo. Lý do: unit test chạy không cần WPF; khi có backend chỉ thay implementation của interface. Cấu trúc thư mục `Features/…` trong Desktop vẫn giữ như đề xuất.
2. **Điểm thay thế khi có backend = interface service (`I*Service`)**, repository (`I*Repository`) là lớp lưu trữ in-memory của bản demo. Xem `FUTURE_BACKEND_INTEGRATION.md`.
3. **Một `DemoDataStore` duy nhất** (singleton) — mọi màn hình đọc/ghi qua service → số liệu không lệch. Seed một lần mỗi phiên chạy; hiển thị nhãn **Demo Mode**.
4. **Điều hướng ViewModel-first** trong một `MainWindow` (FluentWindow): `NavigationService` + `DataTemplate` ánh xạ VM → View, back stack, breadcrumb, cảnh báo rời form chưa lưu. Trang danh sách là *scoped theo phiên đăng nhập* để giữ bộ lọc khi quay lại.
5. **Đợt lưu trú (`Occupancy`)** là nguồn sự thật cho “phòng đang có ai ở”; trạng thái `Đang thuê` chỉ được đặt bởi workflow Nhận phòng/Chuyển phòng.
6. **Tiền dùng `decimal`**, làm tròn đồng (`MidpointRounding.AwayFromZero`); `BillingMonth` là kiểu kỳ riêng; ngày dùng `DateOnly`.
7. **Đơn giá điện/nước mặc định theo bảng giá cơ sở có ngày hiệu lực** (hoặc giá riêng của phòng). Hợp đồng chụp tiền thuê/cọc/phí dịch vụ; chỉ cố định đơn giá điện nước khi hợp đồng bật “Cố định đơn giá điện nước”. Hóa đơn đã phát hành lưu bản chụp từng khoản → đổi giá không sửa lịch sử.
8. **Theme**: token màu riêng (Light/Dark) qua `DynamicResource` + `ApplicationThemeManager` của WPF UI; accent `#2563EB`.
9. **TFM `net10.0-windows10.0.19041.0`** để SkiaSharp/LiveCharts2 dùng asset .NET hiện đại (tránh fallback .NET Framework).
10. **Font**: Segoe UI Variable (có sẵn trên Windows 11, hỗ trợ tiếng Việt). Inter/Be Vietnam Pro chưa có trên máy; có thể nhúng sau (OFL) — xem `DESIGN_SYSTEM.md`.

---

## 4. Kế hoạch theo Phase

Mỗi Phase phải: build thành công → chạy test → chạy ứng dụng (chế độ chụp màn hình tự động ở 1366×768 và 1920×1080) → cập nhật `FEATURE_CHECKLIST.md`.

### PHASE 1 — Foundation
- Solution, package, DI/Hosting, logging (file log), xử lý ngoại lệ toàn cục.
- Design System: Colors (Light/Dark), Typography, Spacing, Buttons, Inputs, Tables, Cards.
- Component dùng chung: AppShell, AppSidebar (thu gọn), AppTopbar, Breadcrumb, PageHeader, SectionHeader, StatCard, GlassCard, StatusBadge, Avatar, SearchBox, MonthYearPicker, DateRangePicker, CurrencyInput, PercentageInput, DataTable style, Pagination, EmptyState/LoadingState/ErrorState/StateView, ConfirmDialog/FormDialog, SideDrawer, Toast, ChartCard, ActivityTimeline, DetailPanel, ResponsiveGrid.
- Toàn bộ domain model + Mock Data Store + seed liên kết + các quy tắc tài chính lõi (BillingCalculator, FinanceMetrics, StatusMapper) + unit test.
- Login demo (5 vai trò), phiên & đăng xuất, Dashboard đầy đủ, Notification badge, trang “Đang phát triển” trung thực cho module chưa làm.

### PHASE 2 — Property Management
Cơ sở (danh sách/thêm/sửa/chi tiết 6 tab/tầng/bảng giá có hiệu lực/lưu trữ) · Phòng (bảng + sơ đồ + drawer xem nhanh, form 8 khối gồm 5 khối của website + đơn giá riêng/kế thừa, mô tả, công tơ ban đầu, chi tiết 8 tab, lịch sử giá, giữ chỗ) · Tiện nghi · ImageUploader/ImageGallery · Khách thuê (danh sách/thêm/chi tiết/hồ sơ/che dữ liệu nhạy cảm/người ở cùng).

### PHASE 3 — Rental Management
Hợp đồng (danh sách/nháp/kích hoạt/gia hạn/phụ lục/điều chỉnh giá/thanh lý/lịch sử phiên bản) · Wizard Nhận phòng / Trả phòng / Chuyển phòng · lịch sử lưu trú · tiền cọc gắn đợt thuê.

### PHASE 4 — Financial Management
Điện nước (công tơ, nhập theo kỳ & hàng loạt, validation, bất thường, thay công tơ, khóa kỳ) · Tính tiền (kỳ, chi tiết phòng, xem trước, phát hành đơn lẻ/hàng loạt) · Hóa đơn & công nợ (theo khách/phòng/cơ sở, điều chỉnh, hủy có lý do, in/xem trước) · Giao dịch (thu một phần, nhiều hóa đơn, phát hiện trùng, hủy giao dịch) · Sổ cọc · Thu chi & danh mục · Báo cáo + xuất CSV.

### PHASE 5 — Operations & System
Ticket (inbox/chi tiết/hội thoại/phân công/SLA/mở lại/chi phí liên kết Thu chi) · Tài sản (theo cơ sở/phòng, lịch sử bàn giao, lịch bảo trì) · Notification Center · Nhân viên & phân quyền demo (ma trận quyền, giới hạn cơ sở, nhật ký) · Cài đặt 12 tab · Kết nối Website (mô phỏng).

### PHASE 6 — AI UI & Polish
AI panel + trang AI (hội thoại, gợi ý, card kết quả, mở đối tượng, xác nhận hành động đề xuất) · MockAiAssistantService · Dark Mode rà soát tương phản · animation · global search · kiểm thử luồng FLOW 01–12 · tối ưu hiệu năng · tài liệu cuối.

---

## 5. Tiến độ

| Phase | Trạng thái | Xác minh |
|---|---|---|
| 1 — Foundation | **Hoàn thành** (16/10/2026) | Build 0 lỗi/0 cảnh báo · 57 unit test đạt · chạy app, chụp 13 ảnh (login, dashboard 3 vùng, trang đang phát triển, sidebar thu gọn, hộp thoại, Dark Mode, 1024×640) |
| 2 — Property Management | **Hoàn thành** (16/10/2026) | Build 0 lỗi/0 cảnh báo · 73 unit test đạt (thêm 16 test nghiệp vụ Cơ sở/Phòng/Khách + KPI = bộ lọc) · chạy app, chụp ~50 ảnh: danh sách/chi tiết/form Cơ sở, hộp thoại bảng giá, bảng phòng + drawer, sơ đồ phòng, chi tiết phòng (tổng quan, điện nước, hóa đơn), giữ chỗ, form phòng (sửa/thêm), khách thuê (danh sách, chi tiết, hóa đơn, form, người ở cùng) ở 1366×768 và 1920×1080 |
| 3 — Rental Management | **Hoàn thành** (16/10/2026) | Build 0 lỗi/0 cảnh báo · 87 unit test đạt (thêm 14 test hợp đồng/nhận/trả/chuyển phòng) · chụp ảnh danh sách/chi tiết/lịch sử phiên bản/form hợp đồng, hộp thoại gia hạn, trung tâm Nhận/Trả phòng, 3 wizard (nhận, trả có bảng quyết toán, chuyển) ở 1366×768 và 1920×1080 |
| 4 — Financial Management | **Hoàn thành** (16/10/2026) | Build 0 lỗi/0 cảnh báo · 100 unit test đạt (thêm 13 test điện nước/tính tiền/hóa đơn/thu tiền/cọc/thu chi/báo cáo) · chụp ảnh Điện nước (chỉ số, công tơ), Tính tiền (kỳ, xem trước phòng), Hóa đơn (danh sách, công nợ tuổi nợ, chi tiết, bản in), Ghi nhận thu tiền, Giao dịch (danh sách, chi tiết), Sổ cọc (số dư, sổ giao dịch), Thu chi (sổ, danh mục, hộp thoại khoản chi), Báo cáo ở 1366×768/1920×1080, Light và Dark |
| 5 — Operations & System | **Hoàn thành** (17/10/2026) | Build 0 lỗi/0 cảnh báo · 111 unit test đạt (thêm 11 test ticket/tài sản/nhân viên & quyền/cài đặt/website) · chụp ảnh Ticket (danh sách, chi tiết hội thoại, hộp thoại tạo), Tài sản (danh sách, chi tiết, ghi bảo trì), Thông báo, Nhân viên (danh sách, ma trận quyền, nhật ký), Cài đặt (chung, tính tiền, mẫu email), Kết nối Website ở 1366×768/1920×1080, Light/Dark |
| 6 — AI UI & Polish | **Hoàn thành** (17/10/2026) | 121 unit test đạt (thêm 6 test AI + 4 test luồng xuyên module FLOW 01–05/09/12 và KPI dashboard = danh sách) · chụp trang AI và panel AI · bộ ảnh toàn bộ 54 bước (216 ảnh) Light và Dark để rà soát tương phản · tìm kiếm toàn cục mở rộng (giao dịch, tài sản, lọc theo quyền, icon theo loại) |

Lỗi phát hiện & đã sửa trong Phase 1 (nhờ chạy thật + ảnh chụp, build/test không bắt được): style override trong App.xaml làm mất template WPF UI; converter trong App.xaml không thấy được từ template của dictionary con; icon mã ngoài BMP (`Door24`) không hiển thị; template nút dùng StackPanel làm nội dung không giãn; danh sách tài khoản demo không cập nhật; tệp seed bị lỗi mã hóa do công cụ PowerShell 5.1 (đã khôi phục không mất ký tự); trục biểu đồ dòng tiền không bắt đầu từ 0.

Lỗi phát hiện & đã sửa trong Phase 2 (qua ảnh chụp): tiêu đề tab bị cắt chữ (TabPanel trừ Margin của TabItem hai lần); nội dung tab đang chọn bị tô màu xanh vì kế thừa Foreground của TabItem; DatePicker hiển thị ngày kiểu tiếng Anh (đặt Language vi-VN + định dạng ngắn); nút “xem nhanh” bị cắt do cột thao tác hẹp; bảng khách thuê tràn ngang ở 1366 px; badge “Occupied” hiện chữ thô; ô sơ đồ phòng căn giữa theo chiều dọc; 6 icon tiện nghi không tồn tại hoặc ngoài BMP; con lăn chuột bị “kẹt” khi trỏ vào bảng nằm trong trang cuộn; ngày “đã thanh toán đến” bị tô đỏ dù chưa có hóa đơn quá hạn (lỗi tư duy của website — đã sửa: chỉ đỏ khi có hóa đơn quá hạn).

Lỗi phát hiện & đã sửa trong Phase 3 (qua ảnh chụp): `StringFormat` không áp dụng cho `Content` (nút thời hạn thiếu chữ “tháng”, “Thanh toán 5”) → dùng `ContentStringFormat`; ngày kết thúc rỗng hiện “—” thay vì “nay”; “còn -16 ngày” → “quá hạn 16 ngày”; hợp đồng nháp hiện “khách đã rời phòng” → “chưa nhận phòng”; bảng rỗng trong tab bị trạng thái trống đè lên tiêu đề cột (bảng gọn nay tự ẩn khi không có dòng); tiêu đề KPI bị cắt; nút thao tác trong bảng lưu trú bị cắt.

Lỗi phát hiện & đã sửa trong Phase 4 (qua ảnh chụp): số trong binding hiển thị kiểu en-US “2,575” → đặt ngôn ngữ vi-VN toàn cục cho FrameworkElement; combobox “kỳ” trống khi chọn “Tất cả kỳ” (giá trị null) → dùng tùy chọn có nhãn; ô chỉ số đã khóa trông như ô nhập được → kiểu chỉ đọc không viền; ô chọn hàng loạt bị cắt; nguồn đơn giá bị cắt chữ → xuống dòng; hàng nút chi tiết hóa đơn rớt dòng ở 1366 px; bản in hóa đơn tràn chân hộp thoại ở 768 px; dấu “·” thừa khi thiếu phòng/đối tác; nút “Hoàn cọc” hiện cho đợt ở đang hoạt động → chỉ hiện sau khi trả/chuyển phòng; mọi danh mục thu chi mẫu bị khóa “hệ thống” → chỉ khóa danh mục sửa chữa (gắn ticket) và danh mục “khác”.

Lỗi phát hiện & đã sửa trong Phase 5 (qua ảnh chụp/test): chi phí trong lịch sử tài sản hiện “chi phí —” khi không có số tiền → ẩn khi null; nội dung mẫu email bị căn đều hai lề → căn trái; tiêu đề cột “PHƯƠNG THỨC” bị cắt → “HTTP”; menu “Giao dịch & Tiền cọc” không có mục Sổ tiền cọc (trang không vào được từ sidebar) → nhóm con “Giao dịch thu” / “Sổ tiền cọc”; mở Sổ tiền cọc lại tô sáng mục Giao dịch thu → tách ánh xạ; đổi ma trận quyền không cập nhật menu đến khi đăng nhập lại → shell dựng lại menu khi quyền đổi; hủy khoản chi sửa chữa không gỡ liên kết ticket (không ghi lại được chi phí) → gỡ liên kết + ghi diễn biến; sửa số tiền khoản chi liên kết không cập nhật chi phí thực của ticket → đồng bộ.

Lỗi phát hiện & đã sửa trong Phase 6: card kết quả AI chỉ hiện tiêu đề (style nút có chiều cao cố định) → cao tự động; từ khóa “hỏng” khớp nhầm “phòng” → so khớp nguyên từ; số trong `Run` (DataTemplate) vẫn định dạng en-US “150,000” → đặt vi-VN cho `TextElement`; chỉ số công tơ ở chi tiết phòng không có dấu phân cách nghìn → định dạng N0; Cài đặt › Giao diện hiển thị “Light” khi đang dùng Dark → đồng bộ trạng thái thật khi mở trang.

## 6. Rủi ro & giới hạn đã biết

| Rủi ro | Cách xử lý |
|---|---|
| Không có ảnh tham chiếu website | Bám token/bố cục trong đặc tả; đánh dấu cần đối chiếu |
| LiveCharts2/SkiaSharp trên WPF .NET 10 | Đã chọn TFM windows10.0.19041; xác minh render thật bằng ảnh chụp |
| Kiểm thử UI tự động hạn chế trong môi trường CLI | Chế độ `--capture` tự đăng nhập, điều hướng và lưu ảnh PNG từng màn hình ở nhiều độ phân giải |
| Dữ liệu mất khi đóng app | Đúng thiết kế giai đoạn demo (Demo Mode); Backup/Restore chỉ là UI mô phỏng |
| Phân quyền chỉ ở UI | Ghi rõ trên màn hình và tài liệu: backend tương lai phải kiểm tra lại |
