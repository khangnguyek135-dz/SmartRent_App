# SmartRent Desktop — Feature Checklist

Trạng thái: **Not Started** · **In Progress** · **Implemented** (có mã, build được) · **Verified** (build + test tự động và/hoặc kiểm tra bằng ảnh chụp `--capture`).
Mọi tính năng đều chạy trên **dữ liệu mock trong bộ nhớ**; các mục gắn *(mock)* là mô phỏng, không thực hiện tác vụ thật.

Cập nhật: 16/10/2026 — kết thúc Phase 3.

## Phase 1 — Foundation

| Tính năng | Trạng thái | Bằng chứng / ghi chú |
|---|---|---|
| Solution .NET 10 (Core / Desktop WPF / Tests), C# 14 | Verified | `dotnet build` 0 lỗi 0 cảnh báo |
| Gói: WPF UI 4.3, CommunityToolkit.Mvvm 8.4.2, Hosting/DI/Logging 10.0.13, LiveCharts2 2.0.5 | Verified | TFM `net10.0-windows10.0.19041.0` để tránh fallback .NET Framework |
| DI + Generic Host, scope theo phiên đăng nhập | Verified | Đăng nhập/đăng xuất trong capture |
| Logging ra file `%LOCALAPPDATA%\SmartRent\logs` + xử lý ngoại lệ toàn cục (toast, không crash) | Verified | Lỗi XAML được ghi log và hiện toast |
| Design tokens Light + Dark, typography, spacing | Verified | Ảnh Light/Dark 1366 & 1920 |
| Style nút, chip, segmented, card, bảng, tab, badge, skeleton | Verified | Bảng phòng/khách, tab chi tiết (Phase 2) |
| Style input kế thừa WPF UI + template lỗi validation | Verified | Màn đăng nhập |
| AppShell: sidebar nhóm, thu gọn, tự thu gọn < 1180 px, badge | Verified | Ảnh 1024×640, sidebar thu gọn |
| Topbar: breadcrumb, quay lại, đổi theme, thông báo, trợ giúp, nút AI | Verified | |
| Tìm kiếm toàn cục (Ctrl+K, debounce, popup kết quả) | Implemented | Chưa chụp ảnh trạng thái có kết quả |
| Điều hướng ViewModel-first, back stack, giữ bộ lọc, cảnh báo rời form và khi đóng cửa sổ | Verified | Trang danh sách giữ theo phiên; trang chi tiết/form tạo mới mỗi lần mở |
| Trang “Đang phát triển” trung thực cho module chưa làm | Verified | |
| StatCard, ChartCard, PageHeader, StatusBadge, Avatar, FormField, ResponsiveGrid, ActivityTimeline | Verified | Dashboard, đăng nhập |
| SectionHeader, InfoRow, EmptyState, StateView (Loading/Empty/NoResults/Error) | Implemented | EmptyState compact dùng trong dashboard khi danh sách rỗng |
| MonthYearPicker | Verified | Bộ lọc dashboard |
| CurrencyInput, Pagination | Verified | Form phòng/bảng giá, bảng phòng/khách |
| DateRangePicker, PercentageInput | Implemented | Dùng ở Phase 3–4 |
| ConfirmDialog (kèm lý do), AlertDialog, UnsavedChangesDialog, Toast | Verified (Confirm) / Implemented | |
| Mock Data Store dùng chung + repository in-memory + IDataContext | Verified | 57 unit test |
| Domain: BillingCalculator, TariffResolver, LedgerIndex, FinanceMetrics, ContractRules, SlaRules, TicketWorkflow, PermissionMatrix, StatusMapper | Verified | Unit test (ví dụ 3.655.000 ₫, phí một lần, cuối tháng/năm nhuận, không tự hủy quá hạn…) |
| Seed liên kết (4 cơ sở, 32 phòng, 24 khách, 220 hóa đơn…) tương đối theo ngày | Verified | Bất biến kiểm thử ở 4 ngày khác nhau |
| Đăng nhập demo 5 vai trò *(mock)*, ghi nhớ email, quên mật khẩu *(mock)*, đăng xuất | Verified | Sai mật khẩu → “Email hoặc mật khẩu không đúng.” (unit test) |
| Phân quyền demo: ẩn menu theo vai trò, giới hạn dữ liệu theo cơ sở *(mock)* | Verified | Manager chỉ thấy 2 cơ sở/21 phòng (unit test) |
| Dashboard: 12 KPI, doanh thu 12 tháng, thu–chi 6 tháng, trạng thái phòng, hiệu quả cơ sở, hóa đơn quá hạn, hợp đồng cần xử lý, ticket, việc cần làm, hoạt động gần đây, bộ lọc cơ sở/tháng/năm/khoảng ngày | Verified | Ảnh 1366/1920/1024, Light/Dark |
| Thông báo nhắc việc tự sinh (chống trùng, tự đánh dấu đã xử lý) + badge | Verified | Unit test + badge trên topbar |
| Chế độ kiểm tra giao diện `--capture` | Verified | 13 ảnh/lần chạy |
| SideDrawer | Verified | Xem nhanh phòng (ảnh drawer-room) |
| ImageUploader / ImageGallery / trình xem ảnh | Verified | Form phòng, ảnh giấy tờ khách, chi tiết phòng |
| Nút trợ giúp & phím tắt | Implemented | |

## Phase 2 — Property Management

| Tính năng | Trạng thái | Bằng chứng / ghi chú |
|---|---|---|
| Danh sách cơ sở dạng card: tìm kiếm, lọc (có phòng trống/hoạt động/ngừng/lưu trữ), số liệu phòng, lấp đầy, phải thu kỳ này, công nợ, ticket | Verified | Ảnh properties; số liệu trùng trang chi tiết |
| Thêm/sửa cơ sở (tạo kèm tầng + bảng giá ban đầu; mã không đổi sau khi tạo; sửa không sửa đơn giá) | Verified | Unit test + ảnh property-editor |
| Chi tiết cơ sở 6 tab (tổng quan, tầng & phòng, bảng giá, khách, tài chính, bảo trì) | Verified | Ảnh property-detail |
| Tầng: thêm/sửa/xóa (chỉ xóa tầng trống) | Implemented | Service có test; hộp thoại chưa chụp ảnh |
| Bảng giá có ngày hiệu lực: không hồi tố, hủy được lịch tương lai, hóa đơn đã phát hành không đổi | Verified | Unit test + ảnh dialog-tariff |
| Đổi trạng thái/lưu trữ/xóa cơ sở có điều kiện chặn | Verified | Unit test |
| Danh sách phòng dạng bảng: pill trạng thái kèm số lượng (= số dòng khi lọc), lọc cơ sở/tầng/loại, tìm kiếm, sắp xếp & phân trang toàn tập | Verified | Unit test KPI = bộ lọc + ảnh rooms 1366/1920 |
| Sơ đồ phòng theo tầng, màu theo trạng thái, lớp giữ chỗ/nợ quá hạn/HĐ sắp hết riêng, làm nổi bật theo nhóm | Verified | Ảnh room-map |
| Drawer xem nhanh phòng (người ở, hợp đồng, đã TT đến, công nợ, thao tác) | Verified | Ảnh drawer-room |
| Form phòng: cơ sở (khóa khi sửa), tầng, mã gợi ý, loại, diện tích, sức chứa, thông tin thêm, giá & trạng thái (không chọn được “Đang thuê”), lý do đổi giá, kế thừa/giá riêng + phí riêng, tiện nghi theo nhóm + tự thêm, ảnh (bìa), mô tả, chỉ số công tơ ban đầu | Verified | Unit test + ảnh room-editor / room-editor-new |
| Chi tiết phòng 8 tab: tổng quan (ảnh, thông tin, người ở, giữ chỗ, giá áp dụng), lưu trú, hợp đồng, điện nước, hóa đơn, tài sản, bảo trì, lịch sử giá | Verified | Ảnh room-detail, -utilities, -invoices |
| Giữ chỗ (không đổi trạng thái phòng, tiền giữ chỗ không phải doanh thu/cọc), hủy giữ chỗ có lý do | Verified | Unit test + ảnh dialog-reservation |
| Đổi trạng thái phòng (Còn trống/Bảo trì/Tạm ẩn, bắt buộc lý do; ẩn với phòng đang có người) | Implemented | Unit test service |
| Danh sách khách: 6 KPI bấm để lọc (cùng định nghĩa), lọc lưu trú/cơ sở/hồ sơ/còn nợ/cần xác minh, sắp xếp, phân trang | Verified | Unit test KPI = bộ lọc + ảnh tenants |
| “Đã thanh toán đến” tách khỏi hạn hợp đồng; chỉ tô đỏ khi có hóa đơn quá hạn | Verified | Ảnh tenants |
| Hồ sơ khách (tạo/sửa): kiểm tra trùng điện thoại/email/giấy tờ, CCCD 12 số, ảnh giấy tờ, phương tiện | Verified | Unit test + ảnh tenant-editor |
| Chi tiết khách 6 tab: hồ sơ (che dữ liệu nhạy cảm; xem đầy đủ có ghi nhật ký), lưu trú hiện tại, người ở cùng, lịch sử thuê, hợp đồng, hóa đơn, giao dịch, ticket | Verified | Unit test che/mở + ảnh tenant-detail |
| Người ở cùng (giới hạn sức chứa), ghi nhận rời đi | Verified | Unit test + ảnh dialog-coresident |
| Xác minh hồ sơ, lưu trữ hồ sơ (chặn khi đang ở/còn nợ) | Implemented | Unit test service |
| Nút Nhận phòng / Chuyển phòng / Trả phòng từ phòng, khách, hợp đồng | Verified | Mở đúng wizard với dữ liệu chọn sẵn (Phase 3) |

## Phase 3 — Rental Management

| Tính năng | Trạng thái | Bằng chứng / ghi chú |
|---|---|---|
| Danh sách hợp đồng: pill trạng thái = KPI (nháp, hiệu lực, sắp hết hạn, hết hạn, thanh lý), nhóm riêng “khách đang ở chưa có hợp đồng”, tìm kiếm/lọc/sắp xếp/phân trang | Verified | Unit test số đếm = số dòng + ảnh contracts |
| Lập/sửa hợp đồng nháp: khách, phòng, thời hạn nhanh 3/6/12/24 + tùy chỉnh (cuối tháng, năm nhuận), giá gợi ý từ phòng & bảng giá, cố định đơn giá điện nước, điều khoản, ảnh hợp đồng | Verified | Unit test + ảnh contract-editor-new |
| Ký/kích hoạt (không tự gán phòng); chặn trùng phòng/khách khác, hướng dẫn gia hạn thay vì lập mới | Verified | Unit test “ký không gán phòng” |
| Gia hạn = phiên bản mới nối tiếp; phụ lục; điều chỉnh giá không hồi tố, không chen giữa phiên bản; hóa đơn đã phát hành giữ nguyên | Verified | Unit test + ảnh dialog-renew, lịch sử phiên bản |
| Thanh lý hợp đồng ≠ trả phòng; hủy chỉ áp dụng cho nháp | Verified | Unit test |
| Chi tiết hợp đồng 5 tab: tổng quan (điều khoản hiện hành, bên thuê, lưu trú & cọc, hợp đồng trước/sau), lịch sử phiên bản có so sánh thay đổi, hóa đơn, ảnh hợp đồng, nhật ký | Verified | Ảnh contract-detail, -versions |
| Trung tâm Nhận/Trả phòng: KPI, lối vào 3 quy trình, lịch sử lưu trú (đang ở/đã kết thúc/thiếu hợp đồng) | Verified | Ảnh stays |
| Wizard nhận phòng 8 bước: khách → phòng → hợp đồng (mới/có sẵn/chưa ký) → cọc → chỉ số → tài sản → người ở & phí số lượng → xác nhận | Verified | Unit test (cập nhật phòng, hợp đồng, sổ cọc, chặn hai khách chính, chỉ số < gần nhất) + ảnh check-in |
| Wizard trả phòng 9 bước với bảng quyết toán (tiền phòng theo ngày nếu kỳ chưa lập hóa đơn, điện nước tới chỉ số chốt, phí phát sinh), cấn trừ cọc (giao dịch “cấn trừ cọc”, không phải tiền thu), hoàn cọc, thanh lý tùy chọn, trạng thái phòng | Verified | Unit test quyết toán = công nợ còn lại + ảnh check-out |
| Wizard chuyển phòng 7 bước: chốt phòng cũ, chuyển cọc (sổ cọc chuyển đi/đến), hợp đồng mới liên kết hợp đồng cũ | Verified | Unit test + ảnh transfer |
| Chỉ số chốt khi bàn giao làm chỉ số cũ cho người ở sau (không tính trùng) | Verified | Unit test |

## Phase 4 — Financial Management

| Tính năng | Trạng thái | Bằng chứng / ghi chú |
|---|---|---|
| Điện nước: bảng chỉ số theo kỳ/cơ sở, nhập hàng loạt (Enter/Tab sang ô kế, ô đổi tô vàng), chỉ số cũ = gần nhất (kỳ trước/bàn giao/công tơ mới), chặn chỉ số nhỏ hơn, cảnh báo tiêu thụ bất thường (> 1,5× TB 3 kỳ), sửa chỉ số đã xác nhận phải ghi lý do | Verified | Unit test + ảnh utilities (Light/Dark) |
| Xác nhận chỉ số nháp; khóa sửa khi đã lập hóa đơn hoặc kỳ đã chốt | Verified | Unit test |
| Chốt kỳ / mở lại kỳ theo cơ sở (mở lại cần lý do) | Implemented | Unit test service; UI hiển thị khi chọn một cơ sở |
| Công tơ: danh sách, thay công tơ (chốt cũ + ban đầu mới, tiêu thụ cộng dồn) | Implemented | Unit test service + ảnh utilities-meters; hộp thoại chưa chụp |
| Tính tiền theo kỳ: KPI = bộ lọc (thiếu chỉ số, sẵn sàng, đã phát hành, đã thanh toán), tổng dự kiến, phát hành hàng loạt phòng sẵn sàng | Verified | Unit test + ảnh billing |
| Xem trước hóa đơn phòng: từng khoản với nguồn đơn giá (hợp đồng/giá riêng/bảng giá), chỉ số dùng tính, số ngày tính (theo ngày ở), phí một lần không thu lặp, phụ thu/giảm trừ nhập tay | Verified | Unit test + ảnh billing-room |
| Chống trùng: mỗi đợt ở – kỳ một hóa đơn định kỳ; bấm lặp không tạo hóa đơn thứ hai | Verified | Unit test |
| Hóa đơn & công nợ: pill trạng thái = KPI, lọc cơ sở/kỳ, tìm kiếm, sắp xếp, phân trang; tab công nợ theo khách/phòng/cơ sở với tuổi nợ | Verified | Unit test (công nợ = tổng hợp lệ − phân bổ hợp lệ) + ảnh invoices, invoices-debt |
| Chi tiết hóa đơn: khoản bất biến, điều chỉnh có lý do, giao dịch đã phân bổ, nhật ký; hủy có lý do (chặn khi đã có thu); không tự hủy khi quá hạn | Verified | Unit test + ảnh invoice-detail |
| Nhắc thanh toán | Implemented *(mock)* | Chỉ ghi nhật ký + đếm số lần; không gửi tin thật |
| Bản in hóa đơn: xem trước + in qua hộp thoại in Windows | Implemented | Ảnh dialog-print; lệnh in thật chưa thử với máy in |
| Ghi nhận thu tiền: tự phân bổ hóa đơn đến hạn trước hoặc phân bổ tay; khóa chống ghi trùng; nghi trùng (cùng khách, số tiền, tham chiếu trong 24h) phải xác nhận; không thu vượt công nợ | Verified | Unit test + ảnh dialog-record-payment |
| Giao dịch thu: danh sách, tổng thực thu (không gồm cấn trừ cọc/giao dịch hủy), chi tiết phân bổ, hủy có lý do (khôi phục công nợ, khôi phục cọc nếu là cấn trừ) | Verified | Unit test + ảnh payments, payment-detail |
| Sổ tiền cọc: số dư theo đợt ở (thiếu cọc, chờ hoàn), sổ giao dịch; nhận cọc, hoàn cọc (sau trả phòng), cấn trừ vào công nợ, hủy có lý do; cọc không tính doanh thu | Verified | Unit test + ảnh deposits, deposits-ledger |
| Thu chi: tổng hợp khoảng ngày (thực thu · thu khác · chi · chênh lệch; cọc tách riêng), chi theo danh mục (biểu đồ), sổ thu chi thêm/sửa/hủy có lý do, danh mục (thêm/sửa/lưu trữ, danh mục hệ thống khóa) | Verified | Unit test + ảnh finance, finance-categories, dialog-cash-entry |
| Báo cáo: doanh thu theo kỳ, đã thu, còn nợ, kết quả vận hành, lấp đầy, đúng hạn, cọc đang giữ; biểu đồ; bảng theo tháng/cơ sở/phòng; định nghĩa chỉ số | Verified | Unit test KPI khớp danh sách + ảnh reports |
| Xuất CSV (UTF-8 có BOM) qua hộp thoại lưu tệp | Implemented | Unit test nội dung CSV; hộp thoại lưu tệp không chụp tự động |
| Định dạng số theo vi-VN trong toàn bộ binding (2.575 thay vì 2,575) | Verified | Ảnh utilities |

## Phase 5 — Operations & System

| Tính năng | Trạng thái | Bằng chứng / ghi chú |
|---|---|---|
| Ticket: inbox ưu tiên (quá SLA → ưu tiên cao → hạn gần), pill trạng thái = KPI (đang mở, mới, đang xử lý, chờ vật tư, quá SLA, chưa phân công…), lọc cơ sở/ưu tiên/người xử lý, KPI chi phí sửa chữa tháng & thời gian xử lý TB | Verified | Unit test số đếm = số dòng + ảnh tickets |
| Tạo/sửa ticket: gợi ý loại & ưu tiên từ tiêu đề (“mất nước” → Nước/ống, Khẩn cấp), SLA theo ưu tiên, đổi ưu tiên tính lại SLA từ lúc tiếp nhận | Verified | Unit test + ảnh dialog-ticket-new |
| Chi tiết ticket: hội thoại (phản hồi khách — mô phỏng, ghi chú nội bộ), phân công (tự chuyển “Đã tiếp nhận”), trạng thái theo ma trận cho phép, hoàn tất cần ghi chú, hủy cần lý do, mở lại có lý do + SLA mới, tài sản trong phòng, diễn biến | Verified | Unit test luồng + ảnh ticket-detail |
| Chi phí sửa chữa → đúng một khoản chi “Sửa chữa” liên kết ticket trong Thu chi; hủy khoản chi gỡ liên kết để ghi lại | Verified | Unit test |
| Tài sản: KPI = bộ lọc (trong phòng, khu vực chung, cần xử lý, đến hạn bảo trì, sắp hết bảo hành, đã thanh lý), thêm/sửa, ghi bảo trì (tính lại lần kế tiếp, tùy chọn ghi chi phí), đổi tình trạng, di chuyển (có lịch sử), thanh lý (giữ hồ sơ), báo sự cố → ticket | Verified | Unit test + ảnh assets, asset-detail, dialog-maintenance |
| Trung tâm thông báo: nhóm theo ngày, cần xử lý/chưa đọc/đã xử lý, lọc loại, mở đối tượng (tự đánh dấu đã đọc), đánh dấu đã xử lý, quét lại cảnh báo | Verified | Ảnh notifications; badge shell khớp số chưa đọc |
| Nhân viên: danh sách, mời (mô phỏng — trạng thái “Đã mời”, không gửi email), sửa vai trò/phạm vi cơ sở, khóa (có lý do; không tự khóa, không khóa Chủ sở hữu), kích hoạt/mở khóa | Verified | Unit test + ảnh users |
| Ma trận quyền theo vai trò: bật/tắt áp dụng ngay, cấp “quản lý” kèm “xem”, Chủ sở hữu khóa cố định, không tự gỡ quyền quản trị của vai trò đang dùng, khôi phục mặc định | Verified | Unit test + ảnh users-permissions |
| Nhật ký hoạt động: tìm kiếm, lọc loại đối tượng/khoảng ngày, phân trang, mở đối tượng | Verified | Ảnh users-audit |
| Cài đặt 12 nhóm (chung, đơn vị, tính tiền, SMTP, mẫu email, nhắc nhở, hỗ trợ, giao diện, thông báo, website, AI, sao lưu): lưu từng nhóm có kiểm tra hợp lệ & nhật ký, hủy thay đổi, cảnh báo rời trang khi chưa lưu | Verified | Unit test (lưu đúng nhóm, kiểm tra hợp lệ) + ảnh settings, settings-billing, settings-templates |
| Mẫu email: xem trước trực tiếp với dữ liệu mẫu, chèn biến, chặn biến không hỗ trợ | Verified | Unit test + ảnh |
| SMTP: không lưu mật khẩu; “Kiểm tra” chỉ xác minh định dạng, ghi rõ KHÔNG gửi email | Implemented *(mock)* | Unit test thông điệp trung thực |
| Giao diện: chủ đề Sáng/Tối/Theo Windows, thu gọn sidebar, giảm chuyển động | Implemented | Áp dụng ngay khi lưu |
| Sao lưu: lịch chỉ lưu cấu hình (chưa chạy); xuất cấu hình JSON thật qua hộp thoại lưu tệp (không gồm mật khẩu) | Implemented | Hộp thoại lưu tệp không chụp tự động |
| Kết nối website: trạng thái “Chưa kết nối — Demo Mode”, endpoint dự kiến, dữ liệu chờ đồng bộ, kiểm tra kết nối báo trung thực không gọi mạng | Implemented *(mock)* | Unit test + ảnh website |
| Tìm kiếm toàn cục: thêm giao dịch thu, tài sản; lọc theo quyền; icon theo loại | Implemented | Build + kiểm tra thủ công |

## Phase 6 — AI UI & Polish

| Tính năng | Trạng thái | Bằng chứng / ghi chú |
|---|---|---|
| SmartRent AI (MockAiAssistantService): trả lời tổng quan, doanh thu theo tháng/quý/năm, phòng trống, công nợ, ticket, chi phí sửa chữa, hợp đồng, khách cần xử lý — số liệu lấy qua chính service nghiệp vụ (cùng định nghĩa KPI) | Verified | Unit test số liệu khớp InvoiceService/ReportService |
| Từ chối gửi email/thanh toán/xóa dữ liệu; câu hỏi không hiểu đánh dấu “chưa hỗ trợ”; dự báo không bịa số | Verified | Unit test |
| Hành động đề xuất cần xác nhận: ghi nhận nhắc nợ (mô phỏng — chỉ nhật ký), lưu bản nháp email (không gửi); không xác nhận hai lần | Verified | Unit test |
| Panel AI bên phải + trang AI dùng chung một phiên: gợi ý, Enter gửi/Shift+Enter xuống dòng, tối đa 1000 ký tự, trạng thái “đang kiểm tra dữ liệu”, card mở đối tượng/danh sách, gợi ý tiếp theo, nguồn dữ liệu, sao chép, cuộc trò chuyện mới, lịch sử (xóa được) | Verified | Ảnh ai, ai-panel |
| Tôn trọng Cài đặt AI (bật/tắt, gợi ý, đề xuất hành động) và quyền “Dùng SmartRent AI”; hội thoại riêng theo người dùng | Verified | Unit test |
| Luồng xuyên module FLOW 01–05, 09, 12 + KPI dashboard = số đếm danh sách | Verified | EndToEndFlowTests |
| Rà soát Dark Mode toàn bộ màn hình | Verified | Bộ ảnh 216 ảnh Light + 216 ảnh Dark (54 bước chụp) |
| Định dạng số vi-VN cả trong `Run` của DataTemplate | Verified | Ảnh asset-detail, billing-room |

## Hạn chế đã biết

- Bộ ảnh tham chiếu website và tài nguyên Google Stitch không có trong dự án → chưa đối chiếu pixel với website.
- Phân quyền chỉ mô phỏng phía frontend; backend tương lai phải kiểm tra lại.
- Dữ liệu reset khi đóng ứng dụng (đúng thiết kế Demo Mode).
- Các thao tác “thật” chưa có backend được mô phỏng và ghi rõ trên màn hình: nhắc nợ/phản hồi khách (chỉ ghi nhật ký), kiểm tra SMTP (chỉ định dạng), mời nhân viên (không gửi email), kết nối website, lịch sao lưu, SmartRent AI (quy tắc từ khóa, không phải mô hình ngôn ngữ).
- Lệnh in thật, hộp thoại lưu tệp (CSV/JSON) và các hộp thoại 🟡 trong SCREEN_MAP chưa được chụp/kiểm thử tự động; logic phía service đã có unit test.
- Kiểm thử UI là chụp ảnh tự động + kiểm tra bằng mắt; chưa có test tự động thao tác click trên giao diện.
