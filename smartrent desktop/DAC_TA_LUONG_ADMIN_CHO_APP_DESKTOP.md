# SmartRent — Đặc tả giao diện và luồng Admin để xây dựng ứng dụng desktop

Ngày khảo sát: **15/10/2026**, múi giờ `Asia/Ho_Chi_Minh`.

Tài liệu này mô tả **website đang thực sự chạy và mã nguồn hiện tại**, không chỉ mô tả ý tưởng thiết kế. Mục đích là giúp nhóm phát triển tái sử dụng bố cục, cách điều hướng và nghiệp vụ cho ứng dụng desktop, đồng thời nhận biết những lỗi của website không nên sao chép sang sản phẩm mới.

## Mục lục

1. [Phạm vi, phương pháp và cách đọc](#1-phạm-vi-phương-pháp-và-cách-đọc)
2. [Bản đồ màn hình và quan hệ nghiệp vụ](#2-bản-đồ-màn-hình-và-quan-hệ-nghiệp-vụ)
3. [Khung giao diện dùng chung](#3-khung-giao-diện-dùng-chung)
4. [Đăng nhập, phân quyền và phiên làm việc](#4-đăng-nhập-phân-quyền-và-phiên-làm-việc)
5. [Bảng điều khiển](#5-bảng-điều-khiển)
6. [Cơ sở — danh sách, thêm, sửa](#6-cơ-sở--danh-sách-thêm-sửa)
7. [Phòng — danh sách, thêm, sửa, chi tiết](#7-phòng--danh-sách-thêm-sửa-chi-tiết)
8. [Tính tiền phòng — danh sách và chi tiết kỳ](#8-tính-tiền-phòng--danh-sách-và-chi-tiết-kỳ)
9. [Hóa đơn — danh sách và chi tiết](#9-hóa-đơn--danh-sách-và-chi-tiết)
10. [Khách thuê — danh sách và chi tiết](#10-khách-thuê--danh-sách-và-chi-tiết)
11. [Hợp đồng — danh sách và chi tiết](#11-hợp-đồng--danh-sách-và-chi-tiết)
12. [Ticket — danh sách, hội thoại, tạo và xử lý](#12-ticket--danh-sách-hội-thoại-tạo-và-xử-lý)
13. [Cài đặt hệ thống](#13-cài-đặt-hệ-thống)
14. [Báo cáo và trợ lý AI](#14-báo-cáo-và-trợ-lý-ai)
15. [Mô hình dữ liệu và quy tắc liên màn hình](#15-mô-hình-dữ-liệu-và-quy-tắc-liên-màn-hình)
16. [Các quy trình vận hành đầu cuối](#16-các-quy-trình-vận-hành-đầu-cuối)
17. [Danh mục thao tác và endpoint hiện có](#17-danh-mục-thao-tác-và-endpoint-hiện-có)
18. [Kết quả kiểm thử và giới hạn xác minh](#18-kết-quả-kiểm-thử-và-giới-hạn-xác-minh)
19. [Lỗi và điểm cần quyết định trước khi làm desktop](#19-lỗi-và-điểm-cần-quyết-định-trước-khi-làm-desktop)
20. [Đặc tả chuyển đổi sang desktop và tiêu chí nghiệm thu](#20-đặc-tả-chuyển-đổi-sang-desktop-và-tiêu-chí-nghiệm-thu)
21. [Ảnh tham chiếu và vị trí mã nguồn](#21-ảnh-tham-chiếu-và-vị-trí-mã-nguồn)

## 1. Phạm vi, phương pháp và cách đọc

### 1.1. Môi trường khảo sát

| Thành phần | Thông tin |
|---|---|
| Dự án | `D:\Downloads\smartrent-deploy\smartrent-deploy` |
| Website gốc | `http://localhost:8080` |
| Bản chạy kiểm thử | `http://localhost:8082`, cùng JAR và profile `dev` |
| Database gốc | PostgreSQL `glassliving` |
| Database kiểm thử | `glassliving_admin_audit_20261015`, sao chép từ database gốc |
| Tệp sao lưu phục vụ khảo sát | `target/admin-audit-20261015.dump` |
| Thư mục ảnh tải lên khi test | `target/admin-audit-uploads` |
| Kích thước cửa sổ tham chiếu | 1440 × 1000 CSS pixel; ảnh dài chụp toàn bộ trang |
| Công nghệ hiện tại | Java Spring Boot, Thymeleaf, PostgreSQL, Tailwind CSS, Alpine.js, JavaScript |

Đã đăng nhập, mở các trang trên website gốc để đối chiếu dữ liệu thực tế. Các thao tác tạo/sửa, đổi mật khẩu, đổi trạng thái hóa đơn, tạo ticket, tải ảnh và lưu cài đặt được thực hiện trên **bản sao ở cổng 8082**. Không đổi mật khẩu hay tạo dữ liệu khảo sát trong database gốc. Một số GET của website tự cập nhật trạng thái quá hạn; đây là hành vi sẵn có của ứng dụng, xem mục 9.

Bản test tắt SMTP và các luồng email trong cấu hình theo chủ trọ; tác vụ tự kiểm tra thanh toán ngân hàng được lùi lịch để không ảnh hưởng việc kiểm tra trạng thái thủ công. Không thực hiện giao dịch ngân hàng hoặc gửi email SMTP ra ngoài. Ảnh dùng để test upload là ảnh màn hình thử nghiệm, không phải giấy tờ cá nhân thật.

Khi bàn giao: server khảo sát cổng **8082 đã dừng**; website gốc cổng **8080 vẫn chạy** và trình duyệt được mở lại tại dashboard admin. Database sao chép, bản dump và các tệp bằng chứng được giữ lại để đối chiếu. Ảnh 01–20 được chụp lại từ website gốc sau khi khảo sát; ảnh 21–26 là các trạng thái bổ sung từ bản test. Đã kiểm tra database gốc không có cơ sở/tài khoản `AUDIT Desktop` do các test tạo. Không chỉnh sửa logic Java, template hay JavaScript của ứng dụng trong công việc này.

### 1.2. Mức độ bằng chứng

- **[UI]**: đã mở, quan sát hoặc thao tác trong trình duyệt. Những thao tác lưu cụ thể có trong bảng kiểm thử mục 18.
- **[CODE]**: xác minh bằng controller/service/template/JavaScript, chưa đồng nghĩa đã bấm chạy tất cả nhánh.
- **[DESKTOP]**: đề xuất cho ứng dụng mới, không khẳng định website đã có.
- **[LỖI]**: hành vi thiếu nhất quán hoặc có vấn đề được phát hiện; không dùng làm yêu cầu bắt buộc cho bản desktop.

Ảnh minh họa chụp từ dữ liệu tại thời điểm khảo sát; số lượng phòng, người thuê, doanh thu và ngày tháng trong ảnh không phải hằng số nghiệp vụ. Phần tổng hợp test không tuyên bố đã kiểm tra mọi tổ hợp dữ liệu, mọi vai trò hoặc mọi dịch vụ bên ngoài.

### 1.3. Các phân biệt quan trọng

1. **Cơ sở** là tòa nhà/chi nhánh. **Phòng** thuộc một cơ sở.
2. **Khách thuê** là tài khoản người dùng có vai trò TENANT. Gán phòng không tự đồng nghĩa đã có hợp đồng ký.
3. **Hợp đồng** chứa thời hạn thuê và bản chụp giá/đơn giá. Đường dẫn chi tiết hiện tại dùng **ID khách thuê**, không dùng ID hợp đồng.
4. **Kỳ tính tiền** là tháng/năm của một phòng. **Ngày phát hành hóa đơn** và **ngày đến hạn** là hai ngày riêng.
5. **Đã thanh toán đến** trên phòng/khách thuê khác với **ngày kết thúc hợp đồng**. Không dùng chung một trường trong app desktop.
6. **Ticket** hiện là kênh xử lý hỗ trợ. Trang gửi thông báo admin cũ đã được thay thế bằng Ticket.

## 2. Bản đồ màn hình và quan hệ nghiệp vụ

### 2.1. Các mục menu đang hiển thị

| Nhóm | Nhãn trên giao diện tiếng Việt | Đích đến |
|---|---|---|
| Tổng quan | Bảng điều khiển | `/admin` |
| Vận hành | Cơ sở | `/admin/properties` |
| Vận hành | Phòng | `/admin/rooms` |
| Vận hành | Tính tiền phòng | `/admin/utilities` |
| Vận hành | Ticket | `/admin/tickets` |
| Tài chính | Hóa đơn | `/admin/invoices` |
| Tài chính | Hợp đồng | `/admin/contracts` |
| Tài chính | Khách thuê | `/admin/tenants` |
| Tiện ích | Cài đặt hệ thống | `/admin/system-settings` |
| Tiện ích | Khu vực khách | `/` |

Có **9 mục thuộc vùng admin và 1 liên kết sang vùng khách**. Báo cáo và trang AI riêng có route nhưng không nằm trong sidebar hiện tại.

### 2.2. Danh sách màn hình để lập trình desktop

| ID đề xuất | Màn hình | Route website | Kiểu trình bày |
|---|---|---|---|
| AUTH-01 | Đăng nhập | `/login` | Trang độc lập |
| ADM-01 | Dashboard | `/admin`, `/admin/dashboard` | KPI, biểu đồ, danh sách cần xử lý |
| PROP-01 | Danh sách cơ sở | `/admin/properties` | Các card dạng hàng |
| PROP-02 | Thêm cơ sở | `/admin/properties/create` | Form toàn trang |
| PROP-03 | Sửa cơ sở | `/admin/properties/{propertyId}/edit` | Form toàn trang |
| ROOM-01 | Danh sách phòng | `/admin/rooms` | Bộ lọc và card phòng |
| ROOM-02 | Thêm phòng | `/admin/rooms/create` | Form chia 5 phần |
| ROOM-03 | Chi tiết phòng | `/admin/rooms/{roomId}` | Thông tin, ảnh, liên kết nghiệp vụ |
| ROOM-04 | Sửa phòng | `/admin/rooms/{roomId}/edit` | Dùng lại form thêm phòng |
| BILL-01 | Tính tiền theo kỳ | `/admin/utilities` | KPI, lọc kỳ, danh sách phòng |
| BILL-02 | Tính tiền một phòng | `/admin/utilities/rooms/{roomId}` | 3 cột và lịch sử các kỳ |
| INV-01 | Danh sách hóa đơn | `/admin/invoices` | KPI và bảng dữ liệu |
| INV-02 | Chi tiết hóa đơn | `/admin/invoices/{invoiceId}` | Bảng khoản thu, thông tin liên quan, in |
| TEN-01 | Danh sách khách thuê | `/admin/tenants` | KPI, bộ lọc, các hàng có thể bấm |
| TEN-02 | Chi tiết khách thuê | `/admin/tenants/{tenantId}` | Hồ sơ, gán phòng, hợp đồng, hóa đơn, bảo mật |
| CON-01 | Danh sách hợp đồng | `/admin/contracts` | Hàng theo khách đang được gán phòng |
| CON-02 | Chi tiết/lưu hợp đồng | `/admin/contracts/{tenantId}` | Form thời hạn, ảnh, lịch sử, tóm tắt |
| TKT-01 | Danh sách và xử lý ticket | `/admin/tickets` | Inbox; chi tiết mở ngay trong hàng |
| SET-01 | Cài đặt hệ thống | `/admin/system-settings` | 3 tab |
| REP-01 | Báo cáo | `/admin/reports` | Bộ lọc thời gian, KPI, biểu đồ và bảng |
| AI-01 | Trang trợ lý AI riêng | `/admin/ai` | Hội thoại và lịch sử cũ |
| AI-02 | Trợ lý AI nổi | Có trên các trang admin | Nút góc phải dưới, mở panel |

Các phần không có route riêng: chi tiết đơn giá cơ sở, popup tạo khách, popup tạo ticket, vùng đổi phòng của khách, menu trạng thái hóa đơn, bộ xem ảnh lớn, panel AI.

### 2.3. Quan hệ tổng thể

```mermaid
flowchart LR
    P[Cơ sở + đơn giá mặc định] --> R[Phòng]
    T[Tài khoản khách thuê] --> A[Gán khách vào phòng]
    R --> A
    A --> C[Hợp đồng + giá áp dụng]
    A --> U[Chỉ số điện nước theo tháng]
    C --> I[Hóa đơn của kỳ]
    U --> I
    I --> S[Trạng thái thu tiền]
    S --> D[Hạn thanh toán của khách]
    I --> B[Dashboard và báo cáo]
    A --> K[Ticket hỗ trợ]
    X[Cài đặt SMTP và liên hệ] --> N[Email/thông tin hỗ trợ]
    I --> N
    C --> N
```

Website cho phép có khách ở phòng nhưng chưa có hợp đồng; lúc xuất hóa đơn, service có thể tự tạo hồ sơ thu tiền `AUTO-...`. Đây là đường đi riêng, không phải thao tác “ký hợp đồng” của người dùng.

## 3. Khung giao diện dùng chung

### 3.1. Bố cục cửa sổ

**[UI/CODE]** Khung admin gồm:

- Sidebar cố định bên trái, rộng **260 px** trên desktop; logo phía trên, nhóm menu ở giữa, thẻ tài khoản và đăng xuất phía dưới.
- Topbar dính phía trên vùng nội dung; chiều cao tối thiểu khoảng **56 px**. Có breadcrumb `Admin / Tên trang`, đổi ngôn ngữ, chuông ticket và nút Trợ giúp.
- Vùng nội dung chiếm phần còn lại; các trang dài cuộn dọc. Sidebar có vùng cuộn riêng nếu thiếu chiều cao.
- Nút AI nổi ở góc phải dưới, dùng chung giữa các màn hình.
- Thông báo kết quả thao tác dạng flash/toast sau khi lưu hoặc chuyển trang.

Ở chiều rộng nhỏ hơn breakpoint `lg` của Tailwind, sidebar chuyển sang menu ẩn: bấm hamburger để mở, bấm nền mờ/nút đóng/Escape để đóng. Trong app desktop nên kiểm tra cửa sổ thu nhỏ thay vì chỉ thiết kế cho màn hình toàn màn hình.

### 3.2. Ngôn ngữ thiết kế

| Thành phần | Giá trị/đặc điểm nên tái sử dụng |
|---|---|
| Nền | Gradient `#F8FAFC → #EFF6FF → #F5F3FF` |
| Màu chính | Xanh `#2563EB`, hover `#1D4ED8`, nền xanh nhạt `#DBEAFE` |
| Màu phụ | Tím `#7C3AED`, cyan `#06B6D4` |
| Chữ chính | `#0F172A`; chữ phụ `#64748B`; chữ mờ `#94A3B8` |
| Thành công | Xanh lá `#16A34A`, nền nhạt `#DCFCE7` |
| Cảnh báo | Vàng/cam `#F59E0B`, nền `#FEF3C7` |
| Lỗi | Đỏ `#DC2626`, nền `#FEE2E2` |
| Font | Inter; fallback Roboto, Poppins, Public Sans, system/Segoe UI |
| Cỡ chữ nền | 15 px, line-height khoảng 1.55 |
| Surface | Card trắng mờ, viền nhạt, đổ bóng mềm; các khối chính bo góc lớn |
| Radius token CSS | 10, 14, 20, 28, 36 px; một số utility Tailwind có giá trị khác |
| Icon | Lucide nét mảnh, thường 16–20 px |
| Số liệu | Căn phải trong bảng tiền, chữ số tabular, phân cách nghìn kiểu Việt Nam |
| Tương tác | Hover sáng/nâng nhẹ; nút chính nổi bật; nút hủy trung tính; xóa màu đỏ |

Nên lấy `static/css/input.css` và CSS thực tế làm chuẩn màu thay vì chỉ lấy `tailwind.config.js`: trong repository còn một số token cũ khác màu.

### 3.3. Quy ước thao tác chung

| Tình huống | Website hiện tại | Đề xuất desktop |
|---|---|---|
| Điều hướng menu | Tải trang server, mục đang chọn được tô nền xanh | Đổi nội dung trong shell, giữ active menu |
| Tìm kiếm phòng/hợp đồng/ticket | Tự submit sau khoảng **450 ms** ngừng gõ | Debounce tương tự; hủy request cũ nếu có |
| Chọn bộ lọc server | Thường tự submit khi đổi select | Tải lại danh sách và reset trang về đầu |
| Tìm cơ sở/khách bằng bộ lọc local | Ẩn/hiện các phần tử đã tải của trang hiện tại | Nên áp dụng trên toàn bộ tập dữ liệu, không chỉ trang hiện tại |
| Phân trang | 10 / 20 / 50 / 100 bản ghi; server dùng page bắt đầu từ 0 | Hiển thị Trang 1 cho người dùng; giữ bộ lọc khi chuyển |
| Lưu form | POST; thành công thường redirect và hiện flash | Chờ kết quả, cập nhật dữ liệu, hiện toast, không cho lưu lặp |
| Lỗi dữ liệu | Có form hiển thị lỗi tại ô; có form redirect rồi hiện flash | Giữ dữ liệu đã nhập, focus ô lỗi đầu tiên |
| Hủy/Quay lại | Liên kết về danh sách hoặc chi tiết liên quan | Có lịch sử quay lại; cảnh báo nếu có thay đổi chưa lưu |
| Xóa | POST, nhiều chỗ có `confirm()` của trình duyệt | Hộp xác nhận native/app, nêu rõ đối tượng và tác động |
| Upload ảnh | Preview trước khi lưu; một số nơi cho bỏ chọn | File picker, preview, tiến độ và lỗi từng tệp |
| Select tùy biến | Nút mở listbox, chọn mục, click ngoài/Escape để đóng | ComboBox hỗ trợ bàn phím và tìm mục khi danh sách dài |

**Giới hạn hiện có:** bộ lọc client của Cơ sở/Khách thuê không đồng bộ lại tổng phân trang; số lượng tổng có thể vẫn là số trước khi lọc. Không sao chép cách đếm này sang desktop.

### 3.4. Topbar và chức năng phụ

- Đổi ngôn ngữ có Tiếng Việt/English và giữ route cùng query hiện tại.
- Chuông dẫn sang **Ticket**, không phải một trung tâm thông báo độc lập.
- Badge của chuông/menu Ticket là số ticket OPEN được model dùng chung cung cấp; khác với tổng ticket đang xử lý trên dashboard.
- Nút Trợ giúp hiện có biểu tượng nhưng trong layout chưa thấy handler hoặc route tương ứng **[CODE]**.
- Có CSS cho dark mode nhưng topbar hiện không cung cấp nút đổi theme rõ ràng. Không coi công tắc dark mode là tính năng đã có trên UI.
- Thẻ người dùng hiển thị chữ cái avatar, tên và email; đăng xuất là một form POST.

## 4. Đăng nhập, phân quyền và phiên làm việc

### 4.1. Màn hình đăng nhập

**[UI]** Bố cục hai vùng: khối giới thiệu SmartRent và form đăng nhập. Form có email, mật khẩu, nút hiện/ẩn mật khẩu, “Ghi nhớ tôi”, “Quên mật khẩu?”, “Đăng nhập”, liên kết đăng ký.

Luồng:

1. Mở `/login`; nhập email và mật khẩu.
2. Bấm Đăng nhập → POST `/login` với tham số `email`, `password` và CSRF.
3. Sai thông tin → `/login?error=1`, hiện “Email hoặc mật khẩu không đúng.”
4. Thành công → `/post-login`.
5. OWNER/ADMIN/STAFF → `/admin`; người dùng khác → `/me`.

**[UI]** Tài khoản demo trong launcher `owner@smartrent.local` không tồn tại trong dữ liệu cũ của máy này; database đang dùng tài khoản seed thương hiệu cũ. Đã đăng nhập được bằng tài khoản chủ trọ hiện có. Không lấy tên tài khoản demo làm điều kiện nghiệp vụ hoặc hard-code tài khoản vào desktop.

### 4.2. Phân quyền

| Trường hợp | Hành vi |
|---|---|
| Chưa đăng nhập, mở `/admin` | Chuyển đến `/login` — đã test |
| TENANT mở `/admin` | HTTP 403 — đã test bằng tài khoản test riêng |
| OWNER mở admin | Truy cập được — đã test |
| ADMIN/STAFF mở admin | Được SecurityConfig cho phép — xác minh mã nguồn; chưa duyệt từng màn hình bằng hai vai trò này |
| Đọc/sửa bản ghi phòng/cơ sở/hóa đơn | Phần lớn service kiểm tra `ownerId` bằng ID người đăng nhập |

**Điểm cần thiết kế lại:** quyền “vào vùng admin” và quyền “xem dữ liệu của chủ trọ nào” là hai lớp khác nhau. Code hiện dùng `me.getId()` làm ownerId trong nhiều màn hình, không tự ánh xạ STAFF/ADMIN về một chủ trọ chung. Danh mục khách TENANT ở một số controller được lấy toàn hệ thống. Desktop đa chủ trọ cần quy định workspace/ownerScope và quyền theo đối tượng rõ ràng.

### 4.3. Phiên và bảo mật khi tái sử dụng backend

- Web hiện dùng session; các POST HTML cần CSRF.
- “Ghi nhớ tôi” có thời hạn 30 ngày theo cấu hình.
- API `/api/**` hỗ trợ JWT và có thể tái sử dụng web session.
- API không đồng nghĩa toàn bộ thao tác admin đã có JSON endpoint; đa số thao tác admin vẫn là form MVC trả redirect.
- Desktop cần xử lý hết phiên, không có quyền, lỗi mạng và đăng xuất tập trung. Không đưa mật khẩu database/SMTP hoặc khóa AI vào mã giao diện.

## 5. Bảng điều khiển

**Route:** `/admin` hoặc `/admin/dashboard`. **Ảnh:** [01-dashboard](docs/admin-audit-20261015/01-dashboard.png).

### 5.1. Cấu trúc hiển thị

1. Header “SmartRent Admin”, tên “Bảng điều khiển”, mô tả ngắn.
2. Bốn KPI: tổng doanh thu tháng này; tổng số phòng; số phòng còn trống; ticket chưa xử lý.
3. Biểu đồ doanh thu theo 12 tháng của năm hiện tại, kèm tổng đã thu cả năm.
4. Khối “Thông báo cần xử lý” bên phải, mỗi dòng có mức cảnh báo và nút Xem.

### 5.2. Định nghĩa số liệu

| Dữ liệu | Cách lấy/tính trong code |
|---|---|
| Doanh thu tháng | Tiền đã thu của hóa đơn thuộc kỳ tháng hiện tại trong báo cáo |
| So với tháng trước | `(tháng này − tháng trước) / tháng trước × 100`; trước bằng 0 thì hiện 0% hoặc 100% |
| Tổng phòng | Số phòng chưa bị xóa mềm thuộc chủ trọ |
| Phòng đang thuê/bảo trì/trống | Đếm theo trạng thái phòng |
| Tỷ lệ trống | Phòng AVAILABLE / tổng phòng, làm tròn phần trăm |
| Ticket chưa xử lý | OPEN + ACKNOWLEDGED + IN_PROGRESS + AWAITING_PARTS |
| Ticket mới | Chỉ OPEN |
| Số việc cần xử lý | Số nhóm cảnh báo được đưa vào danh sách, không phải tổng số bản ghi cần xử lý |

**[CODE]** Tháng 1 đang lấy tháng so sánh là tháng 1 cùng năm qua `max(1, tháng − 1)`, không phải tháng 12 năm trước. Desktop nên quyết định lại phép so sánh này.

### 5.3. Luồng từ cảnh báo

| Điều kiện | Đích |
|---|---|
| Có hóa đơn quá hạn | `/admin/invoices?status=OVERDUE` |
| Có hóa đơn chờ/thu một phần | `/admin/invoices?status=PENDING` |
| Có ticket khẩn cấp | `/admin/tickets?priority=URGENT` |
| Không có khẩn cấp nhưng có ticket mới | `/admin/tickets?status=OPEN` |
| Còn ticket đang xử lý | `/admin/tickets?status=IN_PROGRESS` |
| Hợp đồng hết hạn/sắp hết hạn | `/admin/contracts` |
| Phòng bảo trì | `/admin/rooms?status=MAINTENANCE` |

Một số nhóm ưu tiên loại trừ nhau: cảnh báo ticket ưu tiên khẩn cấp trước, rồi ticket mới, rồi đang xử lý; hợp đồng hết hạn được ưu tiên trước sắp hết hạn. Đếm ticket khẩn cấp trong code không loại trừ ticket đã đóng, nên không suy diễn mọi cảnh báo khẩn cấp đều là công việc chưa hoàn thành.

Mở dashboard có gọi cập nhật tuổi nợ hóa đơn. Desktop nên tải dashboard từ dịch vụ tổng hợp, xác định rõ việc cập nhật nghiệp vụ chạy nền hay chỉ đọc, xem mục 19.

## 6. Cơ sở — danh sách, thêm, sửa

### 6.1. PROP-01 — Danh sách cơ sở

**Route:** `/admin/properties`. **Ảnh:** [02-properties](docs/admin-audit-20261015/02-properties.png).

**[UI]** Phần đầu có tên trang, mô tả và nút Thêm cơ sở. Bên dưới là ô tìm theo tên/địa chỉ và ba nút: Toàn bộ cơ sở, Có phòng trống, Đang hoạt động.

Mỗi card dạng hàng gồm:

- Icon tòa nhà; tên; địa chỉ; mô tả nếu có.
- Tổng số phòng, số phòng AVAILABLE và ngày phát hành hóa đơn mặc định.
- Các thao tác Chi tiết, Chỉnh sửa, Quản lý phòng, Xóa cơ sở.
- Khi bấm **Chi tiết**, mở rộng đơn giá ngay trong card: điện/kWh, nước/m³, dịch vụ, internet, rác, quản lý, phí thêm. Bấm “Ẩn chi tiết” để thu gọn, không đổi route.

| Thao tác | Kết quả |
|---|---|
| Gõ tìm kiếm | Lọc các card đang tải ở trang hiện tại; không phân biệt dấu kết hợp/chữ hoa thường theo hàm normalize |
| Có phòng trống | Chỉ card có số phòng AVAILABLE > 0 |
| Đang hoạt động | Hiện tại mọi card đều có `data-active=true`; nút này chưa phản ánh trạng thái hoạt động thật |
| Thêm cơ sở | Sang PROP-02 |
| Chỉnh sửa | Sang PROP-03 đúng ID cơ sở |
| Quản lý phòng | Sang ROOM-01 với `propertyId` đã chọn |
| Xóa | Hỏi xác nhận → POST xóa → quay về danh sách, hiện kết quả |

Danh sách mặc định mới tạo trước; có phân trang. Khi chưa có cơ sở, hiện empty state kèm nút tạo đầu tiên. Khi có dữ liệu nhưng lọc không trúng, hiện “Không tìm thấy cơ sở” và gợi ý đổi từ khóa/bộ lọc.

**[CODE]** Xóa cơ sở là xóa mềm. Service chặn nếu `totalRooms > 0`, yêu cầu xử lý/chuyển phòng trước. Nên kiểm tra số phòng thực tế thay vì chỉ tin bộ đếm tổng lưu trên cơ sở.

### 6.2. PROP-02 — Thêm cơ sở

**Route:** `/admin/properties/create`. **Ảnh:** [03-property-create](docs/admin-audit-20261015/03-property-create.png).

Form có ba khối đánh số; cuối trang có Hủy và Tạo cơ sở.

| Nhóm | Trường | Ràng buộc/hành vi |
|---|---|---|
| Thông tin | Tên cơ sở | Bắt buộc; tối đa 160 ký tự |
| Thông tin | Số nhà, tên đường | Bắt buộc; được kết hợp với phường để lưu địa chỉ |
| Thông tin | Tỉnh/Thành phố | Chọn từ danh sách; bắt buộc |
| Thông tin | Quận/Huyện | Nạp sau khi chọn tỉnh; bắt buộc |
| Thông tin | Phường/Xã | Nạp sau khi chọn quận; bắt buộc |
| Thông tin | Địa chỉ đầy đủ | Preview tự ghép; không phải ô nhập độc lập |
| Thông tin | Mô tả ngắn | Tùy chọn; tối đa 4000 ký tự ở DTO |
| Đơn giá | Giá điện | Số nguyên không âm, mặc định 4.000/kWh |
| Đơn giá | Giá nước | Số nguyên không âm, mặc định 25.000/m³ |
| Đơn giá | Phí dịch vụ/tháng | Số nguyên không âm, mặc định 0 |
| Đơn giá | Internet, rác, quản lý | Số nguyên không âm, mặc định 0 |
| Đơn giá | Ngày phát hành hằng tháng | Số nguyên 1–31, mặc định 1 |
| Chi phí khác | Tên, số tiền, chu kỳ | Thêm/bớt dòng; chu kỳ UI có Hằng tháng/Một lần |

Giá điện/nước ở DTO có tối đa 8 chữ số nguyên; các phí có tối đa 14 chữ số nguyên. Giá trị tiền không dùng số thực nhị phân để tính toán trong bản desktop.

Luồng địa chỉ **[UI/CODE]**:

1. Mở trang → tải danh sách tỉnh từ `https://provinces.open-api.vn/api/v1`.
2. Chọn tỉnh → xóa quận/phường đã chọn trước; tải quận.
3. Chọn quận → xóa phường đã chọn trước; tải phường.
4. Chọn phường hoặc sửa tên đường → cập nhật preview địa chỉ.
5. Khi lỗi mạng, vùng trạng thái báo không tải được dữ liệu; các select phụ chưa sẵn sàng.

Trong lượt test API trả 63 đơn vị cấp tỉnh theo bộ dữ liệu của API v1. Không xem bộ đơn vị hành chính này là dữ liệu hiện hành đã được chứng thực; desktop nên chọn nguồn địa chỉ và phiên bản dữ liệu phù hợp, có cache hoặc nhập tay khi mất mạng.

Luồng lưu:

1. Người dùng nhập dữ liệu; preview tiền theo định dạng Việt Nam.
2. Bấm Tạo cơ sở → JavaScript chuẩn hóa các ô tiền và kiểm tra bắt buộc.
3. Có lỗi → giữ form, hiện lỗi từng trường và focus trường đầu tiên; đã test bằng form trống.
4. Hợp lệ → POST `/admin/properties/create`.
5. Server kiểm tra Bean Validation, đủ mã/tên tỉnh–quận–phường, đơn giá/ngày.
6. Thành công → tạo bản ghi, ownerId là người đăng nhập, slug không trùng, tổng phòng ban đầu 0 → về danh sách, hiện flash.
7. Lỗi server → render lại trang thêm với lỗi và thông tin đã nhập.

**[LỖI đã test]** Chu kỳ “Một lần” không được giữ trong model phí lưu trữ. Tạo với `once`, mở sửa lại thành `monthly`; phí vẫn được tính trong kỳ thu tiền. Desktop cần lưu trường chu kỳ và trạng thái đã thu một lần, xem mục 19.

### 6.3. PROP-03 — Chỉnh sửa cơ sở

**Ảnh:** [04-property-edit](docs/admin-audit-20261015/04-property-edit.png).

- Tải form hiện tại; có Quay lại, Hủy và Lưu thay đổi.
- Khác form tạo: tỉnh/thành phố và quận/huyện hiện là ô text; không có chuỗi chọn tỉnh–quận–phường như form tạo.
- Đơn giá và phí động tương tự form tạo.
- POST `/admin/properties/{id}/update`; thành công trở về danh sách, lỗi render lại form sửa.
- Chủ trọ không sở hữu cơ sở không được sửa; GET ID không phù hợp chuyển về danh sách.

**[CODE]** Cập nhật cơ sở không tự cập nhật hàng loạt bản chụp giá của mọi hợp đồng. Phòng có cờ kế thừa, giá đã sao chép vào phòng và giá chụp trong hợp đồng là các lớp khác nhau. Desktop nên cho biết rõ “áp dụng cho phòng mới”, “áp dụng cho kỳ mới” hay “cập nhật phòng hiện có”.

## 7. Phòng — danh sách, thêm, sửa, chi tiết

### 7.1. ROOM-01 — Danh sách phòng

**Route:** `/admin/rooms`. **Ảnh:** [05-rooms](docs/admin-audit-20261015/05-rooms.png).

Header có nút sang Cơ sở và Thêm phòng. Dải trạng thái: Tất cả, Còn trống, Đang ở, Bảo trì, kèm số lượng. Bộ lọc tiếp theo có tìm kiếm, cơ sở, loại phòng.

| Bộ lọc | Dữ liệu |
|---|---|
| Tìm kiếm `q` | Mã phòng, tiêu đề, địa chỉ; server so khớp chữ thường |
| Cơ sở `propertyId` | Một cơ sở hoặc tất cả |
| Loại `type` | BOARDING, STUDIO, SINGLE, DOUBLE, APARTMENT, PENTHOUSE, OTHER |
| Trạng thái `status` | AVAILABLE, OCCUPIED, MAINTENANCE; HIDDEN có trong model/form nhưng không có tab riêng |
| Trang/số dòng | `page`, `size`; mặc định 10, tối đa tùy chọn 100 |

Gõ tìm kiếm tự tải lại sau khoảng 450 ms; đổi cơ sở/loại tự submit. Bấm pill trạng thái giữ những bộ lọc được template truyền tiếp. Danh sách sắp xếp phòng mới tạo trước. Các số lượng trên pill được đếm cho toàn chủ trọ, có thể khác tổng của cơ sở đang lọc.

Mỗi card phòng gồm: ảnh/đại diện phòng tùy dữ liệu, mã, tên, trạng thái, cơ sở, địa chỉ, người thuê hiện tại (hoặc chưa có khách), diện tích, giá thuê, Chi tiết/Chỉnh sửa/Xóa. Có thể xuất hiện cảnh báo hóa đơn trễ hạn theo dữ liệu liên quan.

Luồng:

- Thêm phòng → ROOM-02; nếu đang chọn cơ sở thì truyền cơ sở sang form.
- Chi tiết → ROOM-03.
- Chỉnh sửa → ROOM-04.
- Xóa → xác nhận → service kiểm tra; phòng đang có khách bị chặn, cần gỡ khách trước.
- Chưa có phòng/kết quả lọc rỗng → empty state, không thay bằng dữ liệu mẫu.

### 7.2. ROOM-02 — Thêm phòng

**Ảnh:** [06-room-create](docs/admin-audit-20261015/06-room-create.png). Form chia 5 khối:

**Khối 1 — Cơ sở và địa chỉ**

- Chọn cơ sở bắt buộc.
- Địa chỉ tự lấy từ cơ sở, hiển thị preview. Địa chỉ không nhập riêng trong luồng đang dùng.
- Chọn cơ sở đồng thời cập nhật dữ liệu đơn giá kế thừa phía dưới.

**Khối 2 — Thông tin phòng**

| Trường | Hành vi |
|---|---|
| Mã phòng | Tùy chọn, tối đa 32; server trim và viết hoa; duy nhất trong cơ sở |
| Tên phòng | Tùy chọn, tối đa 200; bỏ trống thì “Phòng {mã}” |
| Loại phòng | Một trong 7 loại, mặc định Phòng trọ/BOARDING |
| Diện tích | Bắt buộc, > 0; chấp nhận số thập phân |
| Thêm thông tin | Tạo dòng text tối đa 100 ký tự; dấu + thêm tiếp, thùng rác bỏ dòng |

**[UI]** “Thêm thông tin” lưu `roomInfoTexts[]`, ví dụ “Tầng 2, tối đa 2 người”. Không phải các input `floor`, `bedrooms`, `bathrooms` tách riêng trong UI hiện tại, dù entity/DTO có các trường đó.

**Khối 3 — Giá và trạng thái**

| Trường | Hành vi |
|---|---|
| Giá thuê tháng | Số nguyên không âm; mặc định 0 |
| Tiền cọc | Số nguyên không âm; mặc định 0 |
| Trạng thái | Còn trống/Đang ở/Bảo trì/Tạm ẩn |
| Khách thuê hiện tại | Chỉ hiện khi OCCUPIED; bắt buộc trong trạng thái này |
| Đã thanh toán đến | Ngày theo dõi trên phòng khi có khách |
| Kế thừa giá từ cơ sở | Mặc định bật; khóa các ô giá kế thừa, hiện nguồn và các phí |
| Đơn giá riêng | Khi tắt kế thừa, nhập điện/nước/dịch vụ và phí riêng từng dòng |

Khi đang kế thừa, preview gồm điện, nước, dịch vụ, internet, rác, quản lý và các phí thêm của cơ sở. Khi nhập phí riêng, dòng có tên phải có số tiền hợp lệ; client yêu cầu số tiền phí riêng > 0.

**Khối 4 — Tiện nghi và nội thất**

- Checkbox theo nhóm Nội thất, Tiện ích, Quy định.
- Ví dụ: máy lạnh, giường, tủ, Wi-Fi, thang máy, ban công, bảo vệ, cho thú cưng, cho nấu ăn.
- Nút thêm tiện ích/nội thất tạo dòng tên và nhóm FURNITURE/UTILITY/RULE/OTHER; dấu + thêm tiếp, xóa để bỏ dòng.
- Các checkbox chuẩn lưu mã tiện nghi; các dòng tự thêm lưu thông tin riêng của phòng.

**Khối 5 — Ảnh phòng**

- Chọn nhiều ảnh từ máy, có preview và bỏ ảnh đã chọn trước khi lưu.
- JPG/JPEG/PNG/WEBP, tối đa 10 MB/ảnh; tổng request tối đa 30 MB theo cấu hình server.
- Với JPG/PNG, server kiểm tra đọc được ảnh và kích thước tối thiểu 240 × 140.
- Ảnh bìa được đồng bộ với ảnh đại diện của phòng; khi chưa chọn bìa, service chọn ảnh phù hợp/ảnh đầu.

**Luồng lưu [UI/CODE]**

1. Bấm Tạo phòng → kiểm tra cơ sở, địa chỉ, diện tích, tiền, khách nếu OCCUPIED.
2. Có lỗi → hiện lỗi cạnh trường, giữ form.
3. POST multipart `/admin/rooms/create`.
4. Server xác minh chủ trọ sở hữu cơ sở; sinh mã `R-...` nếu trống; kiểm tra trùng mã trong cơ sở.
5. Sao chép đơn giá từ cơ sở nếu kế thừa; lưu tiện nghi, thông tin tự do, ảnh.
6. Có khách thì trạng thái OCCUPIED; gỡ khách khỏi phòng khác của cùng chủ trọ nếu đang gán nơi khác.
7. Tăng bộ đếm phòng của cơ sở.
8. Thành công → `/admin/rooms?propertyId={id}`; lỗi → render lại form với lỗi.

### 7.3. ROOM-04 — Sửa phòng

**Ảnh:** [08-room-edit](docs/admin-audit-20261015/08-room-edit.png).

- Cùng form 5 phần, nạp giá trị có sẵn; cuối trang là Hủy/Lưu thay đổi.
- Ảnh cũ có radio chọn “Ảnh đại diện” và checkbox “Xóa ảnh”; vẫn cho chọn thêm ảnh mới.
- Hủy/Quay lại về chi tiết phòng; lưu thành công cũng về chi tiết phòng.
- Chuyển khỏi OCCUPIED làm xóa liên kết khách và ngày theo dõi trên phòng theo service.
- Gán khách mới có thể tự gỡ họ khỏi phòng khác của cùng chủ trọ; cần cập nhật cả hai màn hình trong desktop.

**[LỖI đã test]** UI cho đổi cơ sở, nhưng `RoomAdminService.update()` không cập nhật `propertyId`. Test chọn Riverside rồi lưu, phòng vẫn thuộc cơ sở cũ. Desktop phải chọn một trong hai thiết kế: khóa cơ sở khi sửa, hoặc cung cấp nghiệp vụ chuyển cơ sở thực sự với cập nhật phòng/địa chỉ/bộ đếm/đơn giá.

### 7.4. ROOM-03 — Chi tiết phòng

**Ảnh:** [07-room-detail](docs/admin-audit-20261015/07-room-detail.png).

Bố cục:

1. Quay lại; tên phòng, badge trạng thái, mã/cơ sở; Chỉnh sửa và Xóa phòng.
2. Khu ảnh/bộ xem ảnh và thông tin giá/khách thuê tùy dữ liệu.
3. Thông tin phòng: cơ sở, địa chỉ, loại, diện tích và các dữ liệu được template hỗ trợ.
4. Tài chính: giá thuê, cọc, dịch vụ, điện/nước, nguồn kế thừa, chi phí cố định.
5. Hợp đồng liên quan: hợp đồng ACTIVE của khách hiện tại, thời gian, Mở hợp đồng.
6. Hóa đơn gần nhất: mã, kỳ, tổng tiền, Mở hóa đơn.
7. Mô tả và tiện nghi tự thêm khi có.

| Thao tác | Đích/hành vi |
|---|---|
| Quay lại | Danh sách phòng |
| Chỉnh sửa | ROOM-04 cùng ID |
| Mở hợp đồng | CON-02 dùng tenantId của khách hiện tại |
| Mở hóa đơn | INV-02 dùng ID hóa đơn gần nhất |
| Xem ảnh | Bộ gallery/lightbox; đóng để trở lại trang |
| Không có khách/hợp đồng/hóa đơn | Hiện trạng thái trống phù hợp, không hiện link tới ID rỗng |

**[CODE]** Trang chi tiết có lấy dữ liệu roomImages và một số dữ liệu tài chính liên quan; không nên giả định mọi trường có trong DTO, như toàn bộ `roomInfo`, đều đã được trình bày đầy đủ trên trang chi tiết.

## 8. Tính tiền phòng — danh sách và chi tiết kỳ

Đây là luồng trung tâm để phát hành hóa đơn trong giao diện hiện tại, không phải chỉ là màn hình ghi số điện nước.

### 8.1. BILL-01 — Danh sách kỳ thu tiền

**Route:** `/admin/utilities`. **Ảnh:** [09-utilities](docs/admin-audit-20261015/09-utilities.png).

**[UI]** Header mô tả quản lý kỳ thu tiền theo phòng đang thuê. Bộ lọc có tháng, năm, cơ sở, tìm kiếm và nút Lọc. Kỳ mặc định là tháng/năm hiện tại.

Các khối KPI:

| KPI | Ý nghĩa |
|---|---|
| Tổng dự kiến thu | Tổng các dòng thuộc kết quả tính tiền; có thể bao gồm phòng chưa nhập chỉ số nên điện/nước chưa đầy đủ |
| Chưa nhập chỉ số | Phòng có khách nhưng chưa có bản ghi UtilityReading của kỳ |
| Chưa xuất hóa đơn | Phòng sẵn sàng xuất: có khách, có chỉ số hợp lệ, chưa có hóa đơn |
| Đã xuất hóa đơn | Dòng có hóa đơn của kỳ, không chỉ hóa đơn đang chờ |
| Đã thanh toán | Dòng có hóa đơn PAID |

Có các tab lọc: Tất cả, Chưa nhập chỉ số, Chưa xuất hóa đơn, Đã xuất hóa đơn, Đã thanh toán. Dưới là danh sách phòng, số phòng hiển thị và Xuất CSV.

Mỗi dòng có mã/tên phòng, cơ sở, khách/số điện thoại, trạng thái tính tiền, nhắc thiếu chỉ số hoặc tình trạng hóa đơn, nút Chi tiết.

**[CODE]** Service xây danh sách từ phòng đang có khách; không nên dùng màn hình này làm danh mục đầy đủ mọi phòng trống. `occupied` trong tính tiền được xác định từ khách resolve được, không chỉ badge trạng thái phòng.

| Thao tác | Hành vi |
|---|---|
| Chọn tháng/năm/cơ sở, bấm Lọc | Nạp kỳ và tập phòng tương ứng |
| Gõ tìm kiếm | Có lọc client trên các dòng đã tải; submit lọc dùng `q` phía server |
| Chọn tab | Giữ kỳ và thông tin lọc được truyền trong link |
| Chi tiết | BILL-02 với `roomId`, `year`, `month` |
| Xuất CSV | Tải toàn bộ kết quả theo bộ lọc, không chỉ các dòng của trang đang xem |
| Phân trang | Dòng mới tạo trước, tùy chọn 10/20/50/100 |

Tìm kiếm server gồm mã/tên phòng, cơ sở, tên/email/điện thoại khách theo dữ liệu service. Tổng dự kiến và các bộ đếm có phạm vi khác nhau trong model (`rows` so với `allRows`); desktop nên ghi rõ KPI theo bộ lọc nào.

### 8.2. BILL-02 — Chi tiết một phòng trong một kỳ

**Route:** `/admin/utilities/rooms/{roomId}?year=2026&month=10`.

**Ảnh:** [10-chưa có chỉ số](docs/admin-audit-20261015/10-utility-room-detail.png), [21-đã xuất hóa đơn](docs/admin-audit-20261015/21-billing-issued.png).

Header: Quay lại Tính tiền phòng; tên phòng; mã/cơ sở/kỳ; nút tháng trước, select tháng/năm, nút tháng sau.

Bên dưới là **3 panel ngang** ở màn hình rộng, phía dưới là lịch sử các tháng.

| Panel | Nội dung |
|---|---|
| Trái — Thông tin thuê | Trạng thái; phòng; khách; cơ sở; tiền phòng; phí dịch vụ; phí cố định và từng dòng phí |
| Giữa — Điện nước tháng này | Điện cũ/mới; nước cũ/mới; preview lượng tiêu thụ và tiền; ghi chú; Lưu/Cập nhật chỉ số |
| Phải — Tổng tiền kỳ này | Từng khoản; tổng chi phí nổi bật; mã, ngày phát hành, hạn, trạng thái hóa đơn; nút phát hành/cập nhật/xem/đổi thanh toán |

### 8.3. Quy tắc chỉ số và tính tiền

| Dữ liệu | Quy tắc hiện tại |
|---|---|
| Điện cũ/nước cũ | Có bản ghi kỳ thì dùng bản ghi; nếu chưa có thì lấy chỉ số mới của **tháng liền trước**; không có tháng liền trước thì 0 |
| Điện mới/nước mới ban đầu | Nếu chưa có bản ghi, UI điền bằng chỉ số cũ |
| Bắt buộc | Nhập đủ các ô hợp lệ trước khi xuất; server yêu cầu ít nhất chỉ số mới, có fallback chỉ số cũ |
| Số âm | Server từ chối; UI chỉ giữ ký tự số nguyên cho ô công tơ |
| Chỉ số mới < cũ | Hiện lỗi và chặn lưu ở client; server cũng chặn |
| Sửa chỉ số cũ | Cho phép để xử lý thay công tơ/điều chỉnh; hiện không có nghiệp vụ thay công tơ riêng |
| Kỳ hợp lệ | Tháng 1–12, năm 2020–2100 theo service |
| Lưu lần đầu | Tạo UtilityReading cho phòng/kỳ |
| Lưu lần sau | Cập nhật cùng bản ghi phòng/kỳ; không tạo lịch sử phiên bản riêng |

Công thức preview:

```text
Điện tiêu thụ = max(0, điện mới − điện cũ)
Nước tiêu thụ = max(0, nước mới − nước cũ)
Tiền điện = làm tròn(điện tiêu thụ × giá điện)
Tiền nước = làm tròn(nước tiêu thụ × giá nước)
Phí cố định = phí dịch vụ + internet/rác/quản lý/phí khác áp dụng
Tổng preview = max(0, tiền thuê + phí cố định + điện + nước + phí trễ − giảm giá)
```

Không cộng phí dịch vụ hai lần: “Phí cố định” ở panel thông tin đã bao gồm phí dịch vụ, còn panel hóa đơn trình bày riêng từng dòng.

**Nguồn giá [CODE]:**

1. Điện/nước: ưu tiên snapshot của hợp đồng ACTIVE nếu có giá dương; nếu không, dùng cơ sở khi phòng kế thừa, hoặc giá riêng trên phòng.
2. Tiền thuê và dịch vụ: ưu tiên hợp đồng ACTIVE; không có thì dùng phòng.
3. Phí ngoài dịch vụ: cơ sở nếu phòng kế thừa; nếu không thì danh sách phí riêng trên phòng.

**Ví dụ đã test:** tiền phòng 3.000.000; dịch vụ 100.000; internet 50.000; phí khác 30.000; điện 100 → 200, đơn giá 4.000; nước 10 → 13, đơn giá 25.000. Tổng = **3.655.000 đồng**. Trong ví dụ, phí 30.000 được chọn “Một lần” nhưng bị website tính như phí hằng tháng — đây là lỗi đã nêu, không phải quy tắc mong muốn.

### 8.4. Luồng lưu và xuất hóa đơn

```mermaid
flowchart TD
    A[Mở phòng và kỳ] --> B{Đã có chỉ số?}
    B -- Chưa --> C[Nhập điện cũ/mới, nước cũ/mới]
    C --> D{Hợp lệ?}
    D -- Không --> E[Giữ form và hiện lỗi]
    D -- Có --> F[Lưu chỉ số]
    B -- Có --> G[Xem hoặc sửa chỉ số]
    G --> F
    F --> H{Đã có hóa đơn?}
    H -- Chưa --> I[Hiện nút Tạo hóa đơn]
    I --> J[Phát hành hóa đơn cho khách]
    H -- Có --> K[Đồng bộ lại hóa đơn theo chỉ số]
    J --> L[Chờ thanh toán]
    L --> M[Đánh dấu đã thanh toán]
    M --> N[PAID và cập nhật hạn trên phòng]
```

Trạng thái UI cụ thể:

1. **Chưa lưu chỉ số:** có panel hướng dẫn “Vui lòng lưu chỉ số để có thể xuất hóa đơn”; chưa hiện nút phát hành.
2. **Đã lưu, chưa có hóa đơn:** nút ở giữa đổi thành Cập nhật chỉ số; panel phải hiện Tạo hóa đơn.
3. **Bấm Tạo hóa đơn:** POST `/rooms/{id}/issue`, gửi lại cả chỉ số và ghi chú. Service lưu chỉ số rồi tạo/đồng bộ hóa đơn.
4. **Có hóa đơn chưa PAID:** hiện Cập nhật hóa đơn, Xem hóa đơn, Đã thanh toán.
5. **Có hóa đơn PAID:** hiện tình trạng đã thu, Xem hóa đơn, nút chuyển về chờ theo template; form chỉ số hiện vẫn có thể sửa, đây là rủi ro.
6. **Không có hợp đồng ACTIVE:** service có thể tạo hợp đồng thu tiền `AUTO-{yyyymm}-{suffix}`, thời hạn mặc định 12 tháng từ ngày bắt đầu ở phòng hoặc đầu kỳ, sau đó phát hành hóa đơn.
7. **Đã có hóa đơn cùng phòng/kỳ:** tìm hóa đơn hiện có để cập nhật, thay vì tạo thêm trong luồng BILL-02.

Hóa đơn mới có ngày phát hành bằng **ngày thực hiện thao tác** và hạn thanh toán **+10 ngày**. Trường ngày phát hành mặc định trên cơ sở không trực tiếp điều khiển hai ngày này trong luồng tạo hiện tại.

### 8.5. Hóa đơn đã hủy và hóa đơn đã thu

**[UI đã test]** Với hóa đơn CANCELLED, phần lịch sử hiện “Đã hủy”, nhưng phần tóm tắt phía trên vẫn hiện “Chờ thanh toán” và vẫn cho nhập chỉ số/cập nhật hóa đơn. Bấm lưu thì server từ chối: “Hóa đơn kỳ này đã hủy. Không thể sửa chỉ số điện nước.”

**[UI đã test]** Với hóa đơn PAID, sửa điện mới 200 → 210 làm tổng tăng từ 3.655.000 → 3.695.000, vẫn PAID. Service còn điều chỉnh paidAmount theo tổng mới. Desktop nên khóa hóa đơn đã quyết toán hoặc tạo nghiệp vụ điều chỉnh có lý do và lịch sử, không ghi lại số tiền đã thu một cách im lặng.

### 8.6. Lịch sử và xuất tệp

- Bảng lịch sử theo kỳ gồm: tháng/năm, khách của hóa đơn, điện cũ → mới và tiền, nước cũ → mới và tiền, tổng, trạng thái, mã hóa đơn.
- Bấm mã → INV-02.
- Mỗi kỳ có hóa đơn riêng; đổi tháng trên header không ghi đè hóa đơn tháng trước.
- Xuất Excel tại chi tiết: `/admin/utilities/rooms/{id}/export.xlsx?year=...&month=...`.
- Xuất CSV ở danh sách: `/admin/utilities/export.csv` kèm bộ lọc.
- Đã bấm tải cả hai loại tệp. Việc xác minh tệp trong khảo sát dừng ở tải thành công và kiểm tra cấu trúc tệp cơ bản; chưa kiểm toán mọi ô Excel.

### 8.7. Chức năng có code nhưng không có nút chính trong UI hiện tại

**[CODE]** Có endpoint chốt kỳ `/period/lock`: từ chối nếu còn phòng đang thuê chưa có chỉ số, rồi đặt `locked=true` cho bản ghi. Tuy nhiên `saveReading()` lại đặt `locked=false` mà không kiểm tra khóa trước đó. Không xem chức năng chốt kỳ là cơ chế khóa sổ hoàn chỉnh.

Có tính ngưỡng tiêu thụ bất thường theo trung bình tối đa 3 kỳ trước và hệ số 1.5, với ngưỡng sàn điện 20/nước 5; nhưng nhánh dựng nhãn trạng thái hiện truyền `false` cho cờ anomaly. Desktop cần quyết định có dùng cảnh báo bất thường hay không và hiển thị nhất quán.

## 9. Hóa đơn — danh sách và chi tiết

### 9.1. INV-01 — Danh sách

**Route:** `/admin/invoices`. **Ảnh:** [11-invoices](docs/admin-audit-20261015/11-invoices.png).

Header có tên và mô tả. Năm card KPI: Tất cả, Đã thu, Chờ thanh toán, Quá hạn, Đã hủy. Card có số lượng hoặc tổng tiền và số hóa đơn; bấm card là lọc trạng thái.

**Bảng dữ liệu** có các cột:

| Cột | Nội dung |
|---|---|
| Hóa đơn | Mã có link và ngày phát hành |
| Khách thuê | Tên, điện thoại hoặc email |
| Phòng | Avatar/mã, tên, mã phụ |
| Cơ sở | Tên cơ sở |
| Kỳ | Tháng/năm |
| Tổng tiền | Tiền VND, căn phải |
| Trạng thái | Pill có menu xổ xuống |
| Hạn thanh toán | Ngày đến hạn |
| Ngày tạo | Ngày giờ bản ghi |
| Thao tác | Chi tiết và thao tác khác nếu template có |

Bấm dòng ngoài các control hoặc bấm mã/Chi tiết → INV-02. Bấm pill trạng thái chỉ mở menu, không mở chi tiết.

**Khác biệt UI và controller:** controller nhận `q`, `propertyId`, `roomId`, `month`, `fromDate`, `toDate`, `status`; nhưng template danh sách hiện tại không dựng một thanh form tìm kiếm/lọc nâng cao tương ứng. Chức năng người dùng thấy rõ là lọc qua KPI và phân trang. Không mô tả thanh lọc nâng cao như tính năng UI đã có.

Nếu sử dụng query trực tiếp **[CODE]**:

- Mã/tên/phòng/khách được service tìm theo query.
- Khoảng ngày fromDate/toDate được ưu tiên hơn tháng khi cùng nhập; có cảnh báo.
- Ngày từ lớn hơn ngày đến → kết quả rỗng, thông báo lỗi.
- Cơ sở/phòng được xác minh trong tập thuộc chủ trọ.
- Trạng thái không hợp lệ được bỏ lọc; `size` chuẩn hóa 10/20/50/100.

KPI là tổng của chủ trọ theo trạng thái, không tự giới hạn toàn bộ vào bộ lọc danh sách. PAID cộng tổng hóa đơn PAID, không phải tổng mọi payment hoặc số dư ngân hàng.

### 9.2. Đổi trạng thái ngay trong bảng

Menu có ba lựa chọn: **Chưa thanh toán**, **Đã thu**, **Đã hủy**.

| Chọn | Thay đổi dữ liệu [CODE/UI] |
|---|---|
| Đã thu | status=PAID, paidAmount=totalAmount, paidAt=hiện tại; cập nhật hạn trên phòng |
| Chưa thanh toán | status=PENDING, paidAmount=0, paidAt=null; tính lại hạn trên phòng trong những điều kiện nhất định |
| Đã hủy | Có hộp xác nhận; status=CANCELLED, paidAmount=0, paidAt=null; thử tính lại hạn trên phòng |

POST `/admin/invoices/{id}/status` → redirect về danh sách và hiện flash. Không có giao dịch chuyển khoản thực tế khi admin đánh dấu Đã thu; đó là thao tác ghi nhận trạng thái trong hệ thống.

**[LỖI đã test]** Đánh dấu PAID không idempotent: từ hạn 31/10/2026, lần đánh dấu được quan sát thành 30/11/2026; bấm Đã thu thêm lần nữa thành 30/12/2026. Hủy sau đó trong tình huống này vẫn để hạn 30/12/2026 vì điều kiện rollback không khớp. Cần thay bằng tính coverage từ các khoản thanh toán hợp lệ, không cộng thêm tháng theo số lần bấm.

### 9.3. Tuổi nợ và tự hủy hóa đơn

**[CODE và UI với fixture trong database test]**:

- PENDING có dueDate trước hôm nay, nhưng chưa quá ngưỡng 10 ngày → OVERDUE.
- Hóa đơn thuộc tập trạng thái nợ được service xử lý, dueDate ≤ hôm nay − 10 ngày → CANCELLED, reset paidAmount/paidAt.
- PAID/CANCELLED không bị đổi tiếp trong bước cập nhật tuổi nợ này.
- Hàm được gọi khi mở dashboard, danh sách phòng, chi tiết phòng, danh sách hóa đơn và bởi job hằng ngày.

Đã đặt dueDate của hóa đơn test là 14/10/2026 rồi mở danh sách ngày 15/10 → Quá hạn; đặt 05/10 rồi mở lại → Đã hủy. Đây là kiểm tra bằng dữ liệu fixture, không phải thay đổi đồng hồ hệ thống.

**[DESKTOP]** Đây là một quyết định nghiệp vụ cần duyệt lại: tự hủy khoản phải thu chỉ vì quá hạn có thể làm mất hiển thị công nợ. Nên tách “quá hạn” và “hủy do quyết định người dùng”, không tự sao chép quy tắc này.

### 9.4. INV-02 — Chi tiết hóa đơn

**Ảnh:** [12-invoice-detail](docs/admin-audit-20261015/12-invoice-detail.png).

Nội dung:

1. Quay về Hóa đơn và nút In.
2. Mã, kỳ, ngày phát hành, hạn; tổng hóa đơn lớn, badge trạng thái.
3. Bảng khoản thu: tiền thuê, dịch vụ, điện với chỉ số, nước với chỉ số, từng khoản phí thêm; giảm giá/phí trễ nếu có theo template.
4. Thông tin liên quan: khách thuê, phòng, cơ sở, hợp đồng.
5. Thông tin theo dõi: thời điểm tạo, hạn thanh toán, thời điểm thanh toán khi có.

Server kiểm tra hóa đơn thuộc người đăng nhập; không sở hữu thì trả forbidden. Khách thuê có liên kết sang TEN-02. Phòng/cơ sở/hợp đồng trong panel chủ yếu là thông tin đối chiếu; không giả định mọi nhãn là link có thể bấm.

Nút In gọi luồng in của trình duyệt **[CODE]**; chưa in giấy hoặc kiểm thử máy in vật lý. Desktop cần preview bản in/tệp PDF riêng, ẩn sidebar/topbar/AI và xác định khổ giấy.

### 9.5. Thao tác backend khác

**[CODE]** Có tạo hóa đơn đơn, tạo hàng loạt, mark-paid, remind, delete. Không phải tất cả đều có nút hiển thị trong template danh sách đang dùng.

- Batch tạo cho hợp đồng ACTIVE chưa có kỳ, ban đầu điện nước bằng 0.
- Nhắc thanh toán tạo notification trong ứng dụng và thử email theo cấu hình SMTP.
- Xóa hóa đơn PAID bị chặn: yêu cầu hủy thay vì xóa.
- Xóa hóa đơn khác là xóa mềm theo entity.
- Giá hóa đơn là dữ liệu chụp của kỳ; desktop không nên dựng lịch sử bằng giá phòng mới nhất.

## 10. Khách thuê — danh sách và chi tiết

### 10.1. TEN-01 — Danh sách

**Route:** `/admin/tenants`. **Ảnh:** [15-tenants](docs/admin-audit-20261015/15-tenants.png).

Header có Tạo khách. Bốn KPI: Tổng khách; Đang ở; Sắp hết hạn; Cần xử lý. KPI phụ phân biệt chưa có phòng, quá hạn và thiếu ngày thanh toán.

Các hàng gồm: avatar, tên/số điện thoại, phòng, cơ sở, địa chỉ, hết hạn, trạng thái và Chi tiết. Bấm cả hàng mở TEN-02.

| Dữ liệu hiển thị | Ý nghĩa |
|---|---|
| Đang ở | Khách đang có liên kết phòng thuộc chủ trọ |
| Sắp hết hạn | `currentTenantPaidUntil` từ hôm nay đến 7 ngày tới |
| Quá hạn N ngày | `currentTenantPaidUntil` trước hôm nay |
| Thiếu ngày | Có khách trong phòng nhưng chưa có paidUntil |
| Đã trả phòng | UI dùng cho khách không có phòng; cũng có thể là tài khoản chưa từng được gán phòng |

**Không phải ngày hết hạn hợp đồng.** Trong dữ liệu gốc, khách có paidUntil 31/05 nhưng hợp đồng đến năm 2027; UI vẫn báo quá hạn thanh toán, dù hợp đồng còn hiệu lực.

Bộ lọc client có từ khóa, cơ sở, tình trạng có phòng, trạng thái hạn. JavaScript tìm trên các hàng đã tải, thêm tùy chọn cơ sở từ chính những hàng đó. Controller còn hỗ trợ query `q` phía server và xếp kết quả theo điểm phù hợp rồi mới tới ngày tạo. Cần thống nhất hai lớp lọc trong desktop để không bỏ sót khách ở trang khác.

### 10.2. Popup Tạo khách

Nút Tạo khách mở modal, không chuyển route. Có nút đóng, Hủy và Tạo tài khoản.

| Trường | Client | Server hiện tại |
|---|---|---|
| Họ và tên | Bắt buộc | Trim, không trống |
| Email | Bắt buộc, kiểm tra định dạng | Chuẩn hóa chữ thường, không trống, kiểm tra trùng |
| Mật khẩu | 8–64 ký tự | Trim, 8–64, mã hóa BCrypt |
| Số điện thoại | Bắt buộc, ít nhất 8 chữ số sau khi bỏ ký tự khác | Không trống, kiểm tra trùng |

Luồng:

1. Nhập thông tin; bấm Tạo tài khoản.
2. Lỗi client → lỗi ngay tại trường, focus trường sai.
3. POST `/admin/tenants/create`.
4. Thành công → tạo User TENANT, ACTIVE, emailVerified=true, phoneVerified=false; thông báo nội bộ cho chủ trọ; quay về danh sách.
5. Lỗi trùng/dữ liệu → redirect về danh sách, modal tự mở lại; giữ tên/email/điện thoại, không giữ mật khẩu; báo trường lỗi.
6. Tài khoản vừa tạo có thể đăng nhập ngay; đã dùng tài khoản test đăng nhập và xác minh không được vào admin.

**[CODE]** Kiểm tra email/điện thoại phía server ở flow này không hoàn toàn giống client. Desktop vẫn cần server validation tương đương, không chỉ dựa vào ô nhập.

### 10.3. TEN-02 — Chi tiết khách thuê

**Ảnh:** [16-tenant-detail](docs/admin-audit-20261015/16-tenant-detail.png).

Màn hình dài, gồm những phần sau theo thứ tự:

1. Link Khách thuê; avatar lớn, tên, vai trò, trạng thái tài khoản, điện thoại/email/ngày tạo; Sửa thông tin.
2. Bốn ô tóm tắt: đang thuê; ngày bắt đầu; ngày hết hạn thanh toán; công nợ và số hóa đơn chưa thu.
3. Thông tin thuê, nút Đổi phòng.
4. Hồ sơ cá nhân, thông tin giấy tờ và ảnh giấy tờ; Lưu hồ sơ.
5. Hợp đồng đang áp dụng.
6. Tất cả hóa đơn của khách trong phạm vi chủ trọ.
7. Bảo mật tài khoản: đổi mật khẩu.

“Sửa thông tin” là liên kết cuộn tới form hồ sơ, không phải một màn hình chỉnh sửa mới. “Trạng thái” trong form hồ sơ là ô chỉ đọc; không có thao tác khóa/mở tài khoản tại đây.

### 10.4. Đổi/gán/gỡ phòng

1. Bấm Đổi phòng → mở rộng vùng chọn phòng ngay trong trang.
2. Có lựa chọn “Chưa gán phòng”, danh sách phòng có thể gán, nhóm phòng đã có khách.
3. Phòng đang có khách khác được trình bày không thể chọn trong UI; server cũng chặn xung đột.
4. Chọn phòng bằng radio; nhập Ngày bắt đầu và Đã thanh toán đến.
5. Bấm Lưu thay đổi → POST `/admin/tenants/{tenantId}/room`.
6. Service kiểm tra phòng thuộc chủ trọ, kiểm tra khách TENANT, gỡ khách khỏi phòng khác của cùng chủ trọ; đặt phòng đích OCCUPIED.
7. Chọn “Chưa gán phòng” → xóa liên kết khách và các ngày ở phòng cũ, phòng cũ có thể trở lại AVAILABLE.
8. Thành công → trở về trang chi tiết nếu `returnTo=detail`, hoặc danh sách với các query tìm/trang được truyền tiếp.

**[CODE]** Không thấy validation bắt buộc `paidUntil >= startedOn` trong luồng gán phòng hiện tại; cần thêm nếu app desktop muốn bảo đảm tính nhất quán thời gian.

Gán phòng **không tự tạo hợp đồng ký**. Hợp đồng trước đó cũng không tự biến thành hợp đồng mới của phòng đích; cần điều chỉnh ở màn hình hợp đồng hoặc đi theo luồng hồ sơ thu tiền tự tạo khi xuất hóa đơn.

### 10.5. Lưu thông tin liên hệ và giấy tờ

| Trường | Hành vi |
|---|---|
| Họ tên, email đăng nhập | Bắt buộc; email kiểm tra trùng với tài khoản khác |
| Điện thoại | Có thể để trống ở flow chỉnh sửa; có giá trị thì kiểm tra trùng |
| Loại giấy tờ | CCCD / CMND / PASSPORT / chưa chọn |
| Số giấy tờ | Ô text, không thực hiện OCR hay xác minh nhà nước |
| Ngày cấp, nơi cấp | Ngày/text |
| Địa chỉ thường trú | Text |
| Ảnh mặt trước/mặt sau | File ảnh, preview, lưu multipart |
| Đã xác minh hồ sơ | Checkbox admin xác nhận thủ công |

POST `/identity` lưu cả thông tin tài khoản và giấy tờ. Đổi email/điện thoại còn tác động tới cờ xác minh; thao tác xác minh lưu người xác minh và thời điểm. Có notification nội bộ cho khách.

Đã test lưu hồ sơ khách giả lập, upload ảnh mặt trước, bật xác minh và đọc lại trạng thái. Ảnh cũ trong dữ liệu gốc có một URL mặt sau trả **404**; không coi badge “Đã có” là bằng chứng file tải được. Desktop cần kiểm tra lỗi ảnh riêng.

Có endpoint xóa ảnh từng mặt `/identity/{front|back}/delete` **[CODE]**: xóa file, xóa URL, bỏ trạng thái verified, cập nhật thời điểm và notification. Không coi bỏ ảnh là chỉ thay đổi preview.

### 10.6. Hợp đồng và hóa đơn trong chi tiết khách

- Hợp đồng: mã, thời hạn tháng, ngày bắt đầu/kết thúc, trạng thái; là hợp đồng mới nhất của khách trong phạm vi chủ trọ.
- Hóa đơn: mã, kỳ, phát hành, hạn, tổng, trạng thái; có trạng thái rỗng khi chưa có.
- Công nợ ở controller hiện cộng **totalAmount** của PENDING/PARTIALLY_PAID/OVERDUE, không trừ paidAmount cho mọi dòng; vì vậy có thể lớn hơn số thực còn phải thu khi có thanh toán một phần.
- Desktop nên có số “Đã thu” và “Còn phải thu” riêng, được tính từ dữ liệu thanh toán chuẩn.

### 10.7. Đổi mật khẩu khách

1. Nhập mật khẩu mới và nhập lại.
2. Bấm Đổi mật khẩu → hộp xác nhận.
3. POST `/admin/tenants/{tenantId}/password`.
4. Server kiểm tra 8–64 ký tự, khớp xác nhận; mã hóa và lưu; tạo notification cho khách.
5. Redirect về `#security`, hiện thành công hoặc lỗi.

Đã test nhánh nhập lại không khớp và đổi thành công **chỉ trên tài khoản audit trong database sao chép**. Không có mật khẩu tài khoản thật trong tài liệu này. Chính sách thu hồi các phiên đăng nhập cũ sau khi đổi mật khẩu chưa được kiểm thử.

## 11. Hợp đồng — danh sách và chi tiết

### 11.1. CON-01 — Danh sách hợp đồng

**Route:** `/admin/contracts`. **Ảnh:** [13-contracts](docs/admin-audit-20261015/13-contracts.png).

Header mô tả “Theo dõi hợp đồng của các khách đang được gán phòng”. Có KPI Tổng hợp đồng/khách đã gán phòng, Đã có hợp đồng, Sắp hết hạn trong 30 ngày, Đã hết hạn. Có ô tìm kiếm và phân trang.

**Điểm cốt lõi:** mỗi hàng là **khách đang được gán phòng**, kèm hợp đồng mới nhất nếu có. Không phải bảng liệt kê độc lập toàn bộ lịch sử hợp đồng.

Hàng gồm avatar/tên/liên hệ khách, phòng/địa chỉ, trạng thái hợp đồng, số ngày còn lại hoặc hết hạn, ngày bắt đầu–kết thúc, Chi tiết.

| Trường hợp | Hiển thị/điều hướng |
|---|---|
| Khách có phòng và có hợp đồng | Hiện dữ liệu hợp đồng mới nhất |
| Khách có phòng nhưng chưa có hợp đồng | Vẫn có thể xuất hiện để vào tạo/lưu hợp đồng |
| Khách không còn phòng | Không xuất hiện như hàng đang quản lý trong cách dựng danh sách hiện tại |
| Tìm kiếm | Query `q`; đối chiếu thông tin trong row; tự submit |
| Chi tiết | `/admin/contracts/{tenantId}` |

Số KPI trong controller được tính từ tập hàng sau áp dụng tìm kiếm; khác các KPI tổng hệ thống của một số trang khác. Desktop nên thống nhất và ghi rõ phạm vi.

### 11.2. CON-02 — Chi tiết/lưu hợp đồng

**Ảnh:** [14-contract-detail](docs/admin-audit-20261015/14-contract-detail.png).

Header: Quay lại, Hợp đồng thuê phòng, khách/phòng, badge và Xóa hợp đồng nếu có. Các ô tổng quan: mã, phòng, thời hạn, giá thuê.

Nội dung chính:

- Phòng áp dụng: trình bày phòng đã resolve; trong UI hiện tại chủ yếu là thông tin/hidden roomId, không phải một trình tạo hợp đồng tự do cho mọi khách.
- Ngày bắt đầu, ngày kết thúc.
- Nút thời hạn nhanh **3 / 6 / 12 / 24 tháng**.
- Ảnh hợp đồng: chọn nhiều ảnh, preview, xem ảnh đã lưu; chọn bỏ ảnh cũ theo UI.
- Lịch sử hợp đồng đã tạo.
- Cột tóm tắt khách, phòng, tiền thuê, cọc, dịch vụ, điện/nước.
- Cuối trang: Hủy và Lưu hợp đồng.

### 11.3. Tính thời hạn và validation

| Quy tắc | Hành vi |
|---|---|
| Bấm thời hạn nhanh | Cập nhật durationMonths và tính `ngày kết thúc = ngày bắt đầu + số tháng − 1 ngày` |
| Đổi ngày bắt đầu | Tự tính lại kết thúc theo duration đang chọn |
| Chỉnh kết thúc thủ công | Cho phép; durationMonths vẫn là lựa chọn riêng, không tự suy lại chính xác theo số ngày |
| Ngày kết thúc | Phải sau ngày bắt đầu, không được bằng |
| Ngày bắt đầu quá xa | Không quá hiện tại +5 năm |
| Duration server | Chỉ chấp nhận 3, 6, 12, 24 |

Đã test ngày bắt đầu 01/10/2026 +3 tháng → **31/12/2026**, và ngày kết thúc trước bắt đầu bị chặn. **[CODE]** Client dùng `Date.setMonth`, backend dùng `LocalDate.plusMonths`; cần test riêng ngày 29/30/31 cuối tháng vì hai phép toán có thể xử lý tràn ngày khác nhau.

### 11.4. Lưu hợp đồng và tác động liên quan

1. Bấm Lưu hợp đồng; client chặn nếu ngày sai.
2. POST multipart `/admin/contracts/{tenantId}`.
3. Resolve khách, hợp đồng mới nhất, phòng thuộc chủ trọ; phòng không được có khách khác.
4. Chưa có hợp đồng → tạo mã `HD-{yyyymm}-{suffix}`; có rồi → cập nhật hợp đồng mới nhất, không tự tạo phiên bản gia hạn riêng mỗi lần bấm lưu.
5. Snapshot lại tiền thuê/cọc/dịch vụ/đơn giá điện/nước từ phòng.
6. Tính trạng thái theo ngày kết thúc: EXPIRED, EXPIRING_SOON trong 30 ngày, hoặc ACTIVE.
7. Lưu ảnh mới/xử lý ảnh bỏ chọn.
8. Gán phòng OCCUPIED, đặt currentTenantId, ngày bắt đầu; nếu hạn thanh toán chưa có hoặc trước bắt đầu thì điền kỳ đầu.
9. Redirect về đúng trang chi tiết khách/hợp đồng, hiện flash.

Nếu chuyển phòng qua request hợp đồng, code có nhánh làm trống phòng cũ khi đủ điều kiện; điều này không đồng nghĩa UI hiện tại cung cấp bộ chọn chuyển phòng hoàn chỉnh.

### 11.5. Xóa hợp đồng

**[CODE]** Xóa hợp đồng mới nhất của khách: xử lý file ảnh, xóa record theo repository, về danh sách. Luồng này **không tự gỡ khách khỏi phòng** trong controller. Desktop cần tách rõ:

- Xóa hồ sơ nhập sai.
- Chấm dứt hợp đồng.
- Trả phòng/gỡ khách.
- Gia hạn tạo kỳ hợp đồng mới.

Không dùng một nút Xóa để đại diện tất cả nghiệp vụ trên. Các trạng thái và lịch sử hợp đồng cũ vẫn cần lưu để đối chiếu hóa đơn.

## 12. Ticket — danh sách, hội thoại, tạo và xử lý

### 12.1. TKT-01 — Danh sách

**Routes:** `/admin/tickets`, alias `/admin/maintenance`. **Ảnh:** [17-tickets](docs/admin-audit-20261015/17-tickets.png).

Header có Tạo ticket. Ba card lọc: Đang mở, Đã trả lời, Đã đóng. Dưới là ô tìm kiếm và danh sách kiểu inbox.

Mỗi hàng: icon loại sự cố; mã; loại; số ảnh nếu có; tiêu đề; mô tả; phòng/cơ sở; người báo; người được phân công; trạng thái; ưu tiên; SLA; ngày báo; tình trạng theo dõi; nút Chi tiết.

| Nhóm UI | Trạng thái backend tương ứng |
|---|---|
| Đang mở | OPEN |
| Đã trả lời | ACKNOWLEDGED, IN_PROGRESS, AWAITING_PARTS |
| Đã đóng | RESOLVED, CLOSED, CANCELLED |

Card lọc dùng query `state=OPEN/REPLIED/CLOSED`. Controller còn nhận `status`, priority, category, propertyId, roomId, sort; không phải tất cả có control hiển thị trên toolbar rút gọn.

Tìm kiếm có lọc client trên hàng hiện tại và tự submit server. Server phân trang; mặc định newest. Badge sidebar chỉ số ticket OPEN nên có thể nhỏ hơn tổng nhóm đang xử lý.

### 12.2. Mở Chi tiết ngay trong hàng

**Ảnh:** [23-ticket-expanded](docs/admin-audit-20261015/23-ticket-expanded.png).

Bấm Chi tiết để mở rộng, không sang một trang `/tickets/{id}` độc lập. Vùng mở gồm:

1. **Hội thoại**: người gửi, vai trò, nội dung, thời gian, ảnh; đoạn phân loại/trạng thái hệ thống.
2. **Đính kèm** của ticket.
3. **Trả lời khách thuê**: textarea, nhiều ảnh, Gửi trả lời.
4. **Workflow**: chọn Đang mở/Đã trả lời/Đã đóng, ghi chú, Cập nhật trạng thái.
5. **Phân công**: chọn người OWNER/ADMIN/STAFF, nút Gán.
6. **Audit log**: các mốc hiển thị dựa vào dữ liệu ticket; không nên hiểu đó là lịch sử bất biến đầy đủ của mọi thao tác.
7. Xóa ticket, có xác nhận theo UI.

Phản hồi thành công redirect về `/admin/tickets#ticket-{id}`. Desktop nên giữ ticket đang mở, cuộn tới nội dung mới, không làm người dùng tìm lại hàng.

### 12.3. Popup tạo ticket

Trường người dùng thấy: Tiêu đề bắt buộc/tối đa 200; Cơ sở tùy chọn; Phòng tùy chọn; Mô tả; nhiều ảnh. Có đóng/Hủy/Tạo ticket. Không có bộ chọn loại và ưu tiên trong modal hiện tại.

Luồng:

1. Mở modal; nhập nội dung, chọn liên kết phòng/cơ sở nếu cần.
2. Thêm ảnh bằng chọn file hoặc kéo thả; có thumbnail, xóa khỏi danh sách chọn; client giới hạn 12 ảnh.
3. POST multipart `/admin/tickets`.
4. Server lưu ảnh rồi tạo ticket mã `MT-{yyyymm}-{4 số}`, OPEN, người báo là admin/chủ trọ đang đăng nhập.
5. Tự suy luận loại và mức ưu tiên theo từ khóa nếu chưa có loại/ưu tiên cụ thể.
6. Tạo tin nhắn đầu tiên từ mô tả hoặc tiêu đề; notification nội bộ.
7. Redirect danh sách, hiện mã ticket vừa tạo.

Đã test tiêu đề “AUDIT Desktop mat nuoc”: kết quả **Nước / ống**, **Khẩn cấp**, OPEN; kèm một ảnh upload.

### 12.4. Phản hồi và chuyển trạng thái

| Thao tác | Tác động |
|---|---|
| Gửi trả lời trống cả chữ và ảnh | Server từ chối |
| Chủ trọ trả lời ticket OPEN | Đổi thành ACKNOWLEDGED, thêm message |
| Chủ trọ trả lời ticket đã đóng/hoàn tất/hủy | Code đưa lại ACKNOWLEDGED, xóa resolvedAt |
| Khách trả lời ticket đã đóng/hoàn tất/hủy | Code mở lại OPEN, xóa resolvedAt |
| Gán người xử lý khi OPEN | Đổi sang ACKNOWLEDGED |
| Chọn Đã đóng | CLOSED; lưu resolvedAt, ghi chú giải quyết nếu nhập |
| Có note khi đổi trạng thái | Lưu thêm message của chủ trọ |
| Trạng thái thay đổi | Gửi notification trong hệ thống cho người báo khác chủ trọ |

Đã test tạo → phản hồi → trạng thái Đã trả lời → Đóng, và đọc lại nội dung hội thoại. Service hiện cho đổi enum trực tiếp, chưa thấy ma trận bắt buộc các bước chuyển tiếp; desktop nên quy định reopen/close rõ ràng.

### 12.5. SLA hiện tại

| Ưu tiên | Hạn xử lý từ reportedAt |
|---|---|
| URGENT | 4 giờ |
| HIGH | 12 giờ |
| NORMAL | 48 giờ |
| LOW | 96 giờ |

Ticket đã RESOLVED/CLOSED/CANCELLED hiện “Đã đóng”; ticket còn mở hiển thị còn bao lâu hoặc quá hạn. SLA này tính theo giờ thực liên tục, chưa có lịch ngày làm việc/ngày nghỉ. Việc tái mở cần xác định có dùng lại reportedAt cũ hay tạo SLA mới.

### 12.6. Trang Thông báo cũ

GET `/admin/notifications` **redirect sang Ticket**. POST route cũ báo “Trang gửi thông báo đã được thay bằng hệ thống ticket.” rồi redirect. File template `admin/notifications.html` còn trong repository không có nghĩa màn hình gửi thông báo cũ vẫn đang được dùng.

## 13. Cài đặt hệ thống

**Route:** `/admin/system-settings`, alias `/admin/automations`.

**Ảnh:** [18-SMTP](docs/admin-audit-20261015/18-system-settings.png), [24-hỗ trợ](docs/admin-audit-20261015/24-settings-support.png), [25-luồng email](docs/admin-audit-20261015/25-settings-email-flows.png).

### 13.1. Khung và điều hướng tab

Header có trạng thái SMTP sẵn sàng/chưa sẵn sàng và nút Lưu cài đặt. Ba tab:

1. Setup mail SMTP — hash `#smtp`.
2. Thông tin hỗ trợ — `#support`.
3. Setup luồng email — `#email-flows`.

Chuyển tab chỉ ẩn/hiện panel, không submit; giá trị trong form vẫn giữ. URL hash được cập nhật bằng history.replaceState. Nút Lưu chung submit **cả form của ba tab**; thành công redirect về route không hash, UI trở về tab mặc định SMTP.

### 13.2. Tab SMTP

| Trường/control | Ý nghĩa |
|---|---|
| Bật SMTP | Cho phép hệ thống dùng SMTP cấu hình cho chủ trọ |
| Preset | Gmail 587, Gmail SSL 465, Outlook, Zoho |
| SMTP host/port | Host text; port 1–65535; mặc định 587 |
| Bảo mật | STARTTLS 587, SSL/TLS 465, không mã hóa |
| SMTP Auth | Bật/tắt xác thực |
| Username | Bắt buộc nếu dùng auth và SMTP bật |
| Mật khẩu/App Password | Không trả lại giá trị thật vào input; để trống thì giữ mật khẩu đã lưu |
| Xóa mật khẩu đã lưu | Checkbox có ý nghĩa xóa riêng |
| Email người gửi | Bắt buộc và đúng định dạng nếu SMTP bật |
| Tên người gửi | Tên hiển thị |

Preset chỉ điền host/port/bảo mật/auth; không tự nhập username/mật khẩu và không tự gửi thử. Đã test Gmail SSL 465 điền `smtp.gmail.com`, port 465 và lựa chọn SSL.

**Validation [UI/CODE]:** SMTP bật nhưng không có host → báo lỗi; thiếu from email/địa chỉ sai → lỗi; auth bật mà thiếu username/password → lỗi. Port ngoài khoảng được clamp trong controller. Đã test không cho lưu SMTP bật với host trống; cấu hình cũ vẫn SMTP tắt.

### 13.3. Gửi email test

- Một form riêng ở dưới tab SMTP, có email người nhận và nút Gửi email test.
- POST `/admin/system-settings/test-email`.
- Dùng **cấu hình đã lưu**, không dùng các ô chưa lưu trên màn hình.
- Hiện hướng dẫn cần lưu SMTP trước.
- Chưa gửi email test tới nhà cung cấp thật trong đợt khảo sát. Trạng thái “mailReady” là điều kiện cấu hình khả dụng, không chứng minh SMTP đã kết nối thành công.

### 13.4. Tab Thông tin hỗ trợ

Hai ô: email hỗ trợ và số điện thoại/liên hệ Zalo (`contactZalo` trong code). Có preview thông tin đang lưu, được hiển thị cho khách thuê ở các vùng hỗ trợ liên quan.

Đã test sửa và lưu bằng địa chỉ giả lập `example.test`, reload đọc lại được. Trường số liên hệ không đồng nghĩa đã tích hợp API gửi Zalo/SMS.

### 13.5. Tab Setup luồng email

| Control | Hành vi |
|---|---|
| Gửi hóa đơn mới | Email khi phát hành hóa đơn |
| Nhắc thanh toán | Email trước/sau hạn |
| Nhắc hợp đồng | Email khi đến mốc cảnh báo hết hạn |
| Nhắc trước hạn | Chuỗi ngày phân cách dấu phẩy, ví dụ `7,3,1` |
| Nhắc sau hạn | Ví dụ `1,3,7,14` |
| Nhắc hợp đồng trước | Số ngày 1–180, mặc định 30 |

**[CODE]** Job email chạy **08:00 mỗi ngày, Asia/Ho_Chi_Minh**. Nhắc thanh toán đối chiếu dueDate tại đúng các mốc cấu hình, tránh gửi lặp cùng ngày bằng lastReminderAt. Token ngày không hợp lệ bị bỏ qua; chỉ nhận 0–365. Nhắc hợp đồng truy vấn hợp đồng ACTIVE có endDate đúng ngày hiện tại + số ngày nhắc.

Các trường cũ như invoiceAutoCreate, invoiceCreateDay, phí trễ tự động và quietHours vẫn được gửi bằng hidden input. UI hiện không có panel bật/tắt chúng, và scheduler email đã đọc không cho thấy mọi cờ đó đang được thực thi. Không hứa có tự tạo hóa đơn/tự phạt/SMS/Zalo chỉ vì entity còn trường.

**[DESKTOP]** SMTP và lịch gửi nên là tác vụ backend hoặc Windows service được thiết kế rõ; nếu chỉ chạy timer khi cửa sổ desktop mở thì đóng app sẽ ngừng nhắc. Nên có log lần gửi, lỗi, retry và chống gửi trùng.

## 14. Báo cáo và trợ lý AI

### 14.1. REP-01 — Báo cáo & phân tích

**Route:** `/admin/reports`, hiện không có mục riêng trên sidebar. **Ảnh:** [19-reports](docs/admin-audit-20261015/19-reports.png).

Nội dung thực tế:

1. Header Báo cáo & phân tích, Xuất CSV, liên kết Tính tiền phòng.
2. Bộ lọc từ tháng/năm, đến tháng/năm, cơ sở.
3. KPI: Đã thu trong kỳ, Tổng phòng, Khách đang ở, Phòng đang ở/tỷ lệ lấp đầy, Phòng còn trống/bảo trì.
4. Khối tiền đã thu theo từng tháng, thể hiện tổng hóa đơn/đã thu/chưa thu/số hóa đơn.
5. Khối hiện trạng phòng và khách tại thời điểm xem.
6. Bảng thu theo tháng/năm.
7. Gợi ý thông minh dựa trên số liệu được service tổng hợp.
8. Bảng thu theo cơ sở.
9. Bảng thu theo phòng.

Quy tắc dữ liệu **[CODE]**:

- Mặc định 6 tháng kết thúc ở tháng hiện tại; tối đa 24 tháng.
- Nếu khoảng từ > đến, service đổi chỗ hai đầu; kỳ sai dùng fallback hợp lệ.
- Hóa đơn CANCELLED bị loại khỏi doanh thu báo cáo.
- Nhóm doanh thu theo **kỳ hóa đơn**, không theo tháng của paidAt/giao dịch ngân hàng.
- PAID: số thu bằng totalAmount; chưa PAID: số thu lấy paidAmount giới hạn không vượt totalAmount.
- Còn phải thu = max(0, tổng − đã thu).
- Số phòng/khách/lấp đầy là hiện trạng, không phải ảnh chụp lịch sử từng tháng đã chọn.
- Insight được tạo bằng quy tắc từ số liệu, không cần gọi AI để tạo mọi dòng.
- CSV còn chứa các cột chi phí điện/nước/sửa chữa/lợi nhuận tạm tính; giao diện đang hiển thị tập trung thu tiền hơn. Không đồng nhất điện nước tính cho khách với giá vốn thực tế nếu chưa có dữ liệu chi phí đầu vào.

**[UI]** Đã mở, quan sát các phần, tải CSV. Chưa đối soát báo cáo với sổ kế toán độc lập hoặc kiểm toán dữ liệu nhiều năm.

### 14.2. AI-02 — Widget trợ lý nổi

**Ảnh:** [26-ai-widget](docs/admin-audit-20261015/26-ai-widget.png).

Có trên layout admin: nút mở panel, tiêu đề và trạng thái, cuộc trò chuyện mới, đóng panel, vùng tin nhắn, các câu hỏi gợi ý, textarea tối đa **1000 ký tự**, đếm ký tự và Gửi.

Luồng:

1. Bấm nút AI góc phải dưới → mở panel, focus ô nhập.
2. Gõ câu hỏi hoặc bấm gợi ý.
3. Enter để gửi, Shift+Enter xuống dòng.
4. Hiện câu hỏi ngay; vô hiệu hóa gửi trong khi chờ, hiển thị trạng thái kiểm tra dữ liệu.
5. POST `/api/ai/chat` với `{message, conversationId}`.
6. Thành công → thêm câu trả lời, nguồn dữ liệu/hướng dẫn, gợi ý tiếp theo; lưu conversationId.
7. Lỗi → thông báo không kết nối được/AI bận; cho gửi lại.
8. Reload/chuyển trang → widget có thể tải lại conversation từ localStorage và API.
9. Cuộc trò chuyện mới → xóa liên kết hội thoại đang dùng ở client và bắt đầu hội thoại mới; không đồng nghĩa xóa mọi lịch sử trên server.

Gợi ý admin gồm Tổng quan hôm nay, Doanh thu tháng này, Phòng trống, Hóa đơn chưa thanh toán, Ticket mới, Khách thuê cần xử lý.

**[UI]** Đã gửi câu hỏi hướng dẫn “Chatbot làm được gì?” và nhận câu trả lời. Không dùng kết quả này để chứng minh các tính năng dự báo, tự sửa dữ liệu hoặc gửi email đã được thực thi. Service có thể dùng công cụ dữ liệu nội bộ và Gemini; không giả định `app.ai.enabled=false` nghĩa tất cả đường chat đều là mock vì còn luồng Gemini riêng.

### 14.3. AI-01 — Trang AI riêng

**Route:** `/admin/ai`. **Ảnh:** [20-ai](docs/admin-audit-20261015/20-ai.png).

Trang có ô hỏi lớn, Gửi, các gợi ý doanh thu Q2/sửa chữa/trễ hạn/soạn email/dự báo, vùng hội thoại và cột “Lịch sử truy vấn”. Layout admin vẫn đồng thời có widget nổi.

Khác widget mới:

| Thành phần | Trang AI riêng | Widget nổi |
|---|---|---|
| Client | `aiAssistant()` trong `ai-assistant.js` | `ai-chatbot.js` |
| API gửi | `/api/v1/ai/chat` với `{prompt, context}` | `/api/ai/chat` với `{message, conversationId}` |
| Lịch sử UI | Đọc `AiQueryRepository`, tối đa 10 truy vấn | Conversation/message và localStorage |
| Theo dõi conversation khi gửi | Client cũ không truyền lại conversationId cho mỗi lần gửi | Có truyền và khôi phục conversationId |
| Nguồn trả lời | Chủ yếu text | Text kèm sourceSummary/dataFound/gợi ý |

**[UI/CODE]** Đã gửi và nhận câu trả lời ở trang riêng, nhưng phần lịch sử cũ vẫn báo chưa có truy vấn; code hiện dùng hai mô hình lịch sử khác nhau. Desktop nên hợp nhất thành một trợ lý và một kho hội thoại.

### 14.4. Những route cũ không nên dựng lại thành màn hình đang hoạt động

- `/admin/notifications`: chuyển sang Ticket.
- `/admin/maintenance`: alias cùng màn hình Ticket.
- `/admin/automations`: alias Cài đặt hệ thống.
- Các file/template hoặc script test còn nhắc booking-requests không chứng minh có màn hình admin tương ứng; không có mục duyệt booking trên menu admin đã khảo sát. Nếu desktop muốn thêm, phải định nghĩa thành phạm vi mới.

## 15. Mô hình dữ liệu và quy tắc liên màn hình

### 15.1. Các đối tượng tối thiểu

| Đối tượng | Trường phục vụ giao diện/luồng |
|---|---|
| User | id, tên, email, phone, roles, status, cờ xác minh; dữ liệu giấy tờ và ảnh; mật khẩu chỉ lưu hash ở backend |
| Property | id, ownerId, tên/slug, địa chỉ, mô tả, bộ đếm phòng, đơn giá mặc định, ngày lập hóa đơn, các phí |
| Room | id, ownerId, propertyId, code/title/type/area, giá/cọc/dịch vụ, inheritTariff, đơn giá, phí riêng, tiện nghi, roomInfo, ảnh, trạng thái, currentTenantId/startedOn/paidUntil |
| RoomImage | id, roomId, URL, thứ tự, cờ cover |
| Contract | id, code, ownerId, roomId, tenantUserId, start/end, duration, snapshot giá, billingDay, status, điều khoản, ảnh |
| ContractImage | id, contractId, URL, thứ tự |
| UtilityReading | owner/property/room, year/month, ngày ghi, chỉ số cũ/mới, đơn giá, lượng tiêu thụ, thành tiền, note, locked |
| Invoice | id/code, owner/room/tenant/contract, kỳ, ngày phát hành/hạn, từng khoản, các chỉ số, otherItems, giảm/phí trễ, total, paid, status, paidAt, lastReminderAt |
| Payment | khoản thanh toán, phương thức, mã chuyển khoản/giao dịch, trạng thái, paidAt, liên kết hóa đơn; quan trọng khi tích hợp thanh toán thật |
| MaintenanceTicket | id/code, owner/property/room, reporter/assignee, loại/ưu tiên/trạng thái, title/description, ảnh, estimated/actualCost, reported/resolvedAt, note |
| TicketMessage | ticketId, sender, vai trò, body, ảnh, createdAt |
| AutomationSetting | ownerId, SMTP, liên hệ, cờ email, mốc nhắc; một số cờ cũ đang ẩn khỏi UI |
| Notification | người nhận, loại, tiêu đề/nội dung, link, trạng thái đọc |
| AiConversation/AiMessage | user/role, title, nội dung, thời gian, liên kết hội thoại |

Không nên ghép tất cả thành một bảng “phòng”: hồ sơ người thuê, hợp đồng, kỳ công tơ và hóa đơn là các đối tượng độc lập với lịch sử khác nhau.

### 15.2. Trạng thái và nhãn

| Nhóm | Giá trị lưu | Nhãn/ý nghĩa |
|---|---|---|
| Phòng | AVAILABLE | Còn trống |
| Phòng | OCCUPIED | Đang ở |
| Phòng | MAINTENANCE | Bảo trì |
| Phòng | HIDDEN | Tạm ẩn |
| Hợp đồng | ACTIVE | Đang hiệu lực |
| Hợp đồng | EXPIRING_SOON | Sắp hết hạn |
| Hợp đồng | EXPIRED | Đã hết hạn |
| Hợp đồng | TERMINATED | Đã chấm dứt |
| Hóa đơn | PENDING | Chưa/Chờ thanh toán |
| Hóa đơn | PARTIALLY_PAID | Thanh toán một phần |
| Hóa đơn | PAID | Đã thu/Đã thanh toán |
| Hóa đơn | OVERDUE | Quá hạn |
| Hóa đơn | CANCELLED | Đã hủy |
| Ticket | 7 trạng thái | Ánh xạ sang 3 nhóm UI như mục 12 |
| User | ACTIVE và giá trị enum khác | Tình trạng tài khoản; không phải trạng thái ở phòng |

“Chưa nhập chỉ số”, “Sẵn sàng”, “Chờ thanh toán” ở tính tiền là trạng thái **tổng hợp** từ phòng, khách, công tơ và hóa đơn; không phải một enum dùng thay cho InvoiceStatus.

### 15.3. Cập nhật liên màn hình

| Sự kiện | Những nơi cần tải/cập nhật lại trên desktop |
|---|---|
| Tạo/sửa cơ sở | Danh sách cơ sở, lựa chọn cơ sở trên form phòng, preview phí kế thừa |
| Tạo/xóa phòng | Danh sách phòng, số phòng cơ sở, dashboard, bộ chọn phòng |
| Gán/đổi/gỡ khách | Phòng cũ và mới, khách, danh sách hợp đồng, tính tiền, dashboard/report hiện trạng |
| Lưu hợp đồng | Chi tiết/danh sách hợp đồng, phòng, tóm tắt khách, giá áp dụng khi lập kỳ mới |
| Lưu chỉ số | Chi tiết kỳ, danh sách kỳ, tổng tiền preview; hóa đơn hiện có có thể bị cập nhật |
| Phát hành hóa đơn | Hóa đơn admin/khách, lịch sử kỳ, công nợ, dashboard/report, notification |
| Ghi nhận/hủy thu | Số tiền và trạng thái hóa đơn, paidUntil phòng, khách, KPI và báo cáo |
| Trả lời/đóng/gán ticket | Hàng ticket, hội thoại, KPI, badge sidebar/chuông, thông báo người báo |
| Sửa hồ sơ | Tên/liên hệ ở phòng, hóa đơn, hợp đồng, ticket khi chúng đọc dữ liệu người dùng trực tiếp |
| Lưu liên hệ hỗ trợ | Các panel hỗ trợ dành cho khách |

### 15.4. Ràng buộc desktop nên bảo đảm

**[DESKTOP]** Các ràng buộc sau là mục tiêu của bản mới, có thể mạnh hơn website hiện tại:

1. Mỗi phòng thuộc đúng một cơ sở; mã phòng không trùng trong cơ sở.
2. Không gán hai khách chính cùng lúc vào một phòng.
3. Không chuyển khách sang phòng MAINTENANCE/HIDDEN nếu chưa có quyết định nghiệp vụ cho phép.
4. Giữ lịch sử gán phòng thay vì chỉ ghi đè currentTenantId.
5. Một kỳ hóa đơn cần có khóa chống trùng theo mô hình phòng–khách–kỳ đã thống nhất; xử lý chuyển khách giữa kỳ riêng.
6. Thanh toán là sự kiện độc lập, có số tiền/phương thức/thời điểm/người ghi nhận; InvoiceStatus được suy ra từ số còn nợ.
7. PAID gọi lặp không làm tăng paidUntil hoặc tạo payment trùng.
8. CANCELLED không còn xuất hiện là Chờ thanh toán; không sửa tiền/ghi nhận thu lại bằng nút sai ngữ cảnh.
9. Hóa đơn đã quyết toán không tự đổi số tiền vì giá phòng/cơ sở thay đổi.
10. Thời hạn hợp đồng, paidUntil, dueDate, kỳ tháng, ngày tạo và paidAt không dùng chung trường.
11. Dữ liệu mọi service được giới hạn bằng workspace/owner scope, không chỉ ẩn nút trên giao diện.
12. Thao tác nhiều đối tượng phải transaction; lỗi upload hoặc lưu phải có chiến lược rollback/dọn file mồ côi.

## 16. Các quy trình vận hành đầu cuối

### 16.1. Thiết lập cơ sở mới và phòng

1. Đăng nhập admin.
2. Cơ sở → Thêm cơ sở.
3. Nhập tên, địa chỉ, giá điện/nước, các phí và ngày lập hóa đơn → lưu.
4. Tại card cơ sở chọn Quản lý phòng.
5. Thêm phòng; cơ sở được chọn sẵn.
6. Nhập mã/tên/loại/diện tích/giá/cọc; chọn kế thừa hoặc đơn giá riêng.
7. Tick tiện nghi, thêm thông tin, chọn ảnh → Tạo phòng.
8. Xem chi tiết phòng để kiểm tra dữ liệu; trạng thái mặc định Còn trống.

**Kết quả:** cơ sở và phòng tồn tại; chưa có khách, hợp đồng hoặc hóa đơn chỉ vì đã tạo phòng.

### 16.2. Tiếp nhận khách và ký/lưu hợp đồng

1. Khách thuê → Tạo khách; tạo tài khoản.
2. Vào chi tiết khách → Đổi phòng.
3. Chọn phòng còn khả dụng, ngày bắt đầu, paidUntil → lưu.
4. Nhập/cập nhật hồ sơ và ảnh giấy tờ → xác minh thủ công nếu đủ điều kiện.
5. Hợp đồng → tìm khách vừa gán phòng → Chi tiết.
6. Chọn thời hạn, kiểm tra ngày, upload ảnh hợp đồng → Lưu hợp đồng.
7. Đối chiếu lại phòng/khách/hợp đồng; không coi tiền cọc đã “thu thật” chỉ vì có giá trị depositAmount.

**Kết quả:** tài khoản có phòng, hồ sơ và hợp đồng. Công nợ phát sinh khi tạo hóa đơn, không chỉ vì lưu hợp đồng.

### 16.3. Chốt chỉ số và phát hành hóa đơn tháng

1. Tính tiền phòng → chọn tháng/năm/cơ sở.
2. Lọc Chưa nhập chỉ số.
3. Mở từng phòng; kiểm tra chỉ số cũ được chuyển từ tháng liền trước.
4. Nhập chỉ số mới, ghi chú thay đổi nếu có; đối chiếu preview lượng tiêu thụ và tiền.
5. Lưu chỉ số.
6. Khi nút Tạo hóa đơn xuất hiện, kiểm tra các khoản và bấm phát hành.
7. Xem hóa đơn; kiểm tra khách/phòng/kỳ/ngày/hạn/tổng.
8. Quay về danh sách kỳ để kiểm tra số phòng chưa có hóa đơn; xuất CSV nếu cần.

**Nhánh thay thế có code:** phòng có khách nhưng chưa có hợp đồng ACTIVE → service tạo hồ sơ thu tiền AUTO trước khi lập hóa đơn. Desktop nên hỏi/hiển thị rõ thay vì âm thầm tạo hồ sơ như một hợp đồng đã ký.

### 16.4. Ghi nhận thanh toán và kiểm tra số liệu

1. Hóa đơn → chọn card Chờ thanh toán hoặc mở từ chi tiết kỳ.
2. Đối chiếu chứng từ/giao dịch bên ngoài trước khi đánh dấu đã thu.
3. Đổi trạng thái Đã thu.
4. Hệ thống cập nhật PAID/paidAt/paidAmount và hạn phòng.
5. Kiểm tra chi tiết khách, dashboard và báo cáo theo kỳ.
6. Nếu ghi nhận sai, chuyển về Chưa thanh toán theo quy trình điều chỉnh được phê duyệt; lưu lý do ở desktop.

**Cần sửa khi port:** lệnh Đã thu phải an toàn khi gửi lại; không tăng hạn thêm chỉ vì bấm lặp. Thao tác đánh dấu thủ công không thay thế việc kết nối ngân hàng thật.

### 16.5. Xử lý hỗ trợ

1. Ticket → lọc Đang mở/Khẩn cấp hoặc vào từ cảnh báo dashboard.
2. Mở Chi tiết, đọc hội thoại và ảnh.
3. Gán người xử lý; hoặc trả lời tiếp nhận.
4. Thêm phản hồi/ảnh/ghi chú khi cần.
5. Chuyển Đã đóng sau khi hoàn thành.
6. Khách phản hồi thêm có thể mở lại ticket; kiểm tra badge/SLA.

### 16.6. Chuyển phòng, kết thúc ở và gia hạn

Website hiện phân tán các thao tác này. **[DESKTOP]** Nên định nghĩa thành các quy trình riêng:

| Quy trình | Bước cần có |
|---|---|
| Chuyển phòng | Phòng cũ/đích, ngày chuyển, chỉ số bàn giao, xử lý công nợ và cọc, cập nhật hợp đồng, lịch sử |
| Trả phòng | Chốt kỳ cuối, thanh toán/cọc, chấm dứt hợp đồng, gỡ khách, đặt trạng thái phòng mới |
| Gia hạn | Ngày bắt đầu/kết thúc mới, giá áp dụng, ảnh phụ lục, tạo version/hợp đồng kế tiếp |
| Thay công tơ | Ghi chỉ số cuối công tơ cũ, chỉ số đầu mới, lý do, giữ lịch sử |

Không khẳng định website đã có wizard đầy đủ cho bốn quy trình trên. Hiện có gán/gỡ phòng, sửa thời hạn hợp đồng và sửa chỉ số, nhưng chưa bao phủ hết tính toán bàn giao.

## 17. Danh mục thao tác và endpoint hiện có

Các route dưới đây là hợp đồng giao tiếp hiện tại để tra cứu/migrate. Phần lớn POST HTML trả redirect, **không phải REST JSON sẵn dùng cho desktop**. `{id}` trong một nhóm là ID đối tượng của nhóm, ngoại trừ hợp đồng dùng `{tenantId}`.

### 17.1. Cơ sở và phòng

| Method | Endpoint | Công dụng/ghi chú |
|---|---|---|
| GET | `/admin/properties` | Danh sách `page,size` |
| GET/POST | `/admin/properties/create` | Form và lưu từ trang tạo |
| POST | `/admin/properties` | Flow tạo cũ; validation/redirect khác flow mới |
| GET | `/admin/properties/{id}/edit` | Form sửa |
| POST | `/admin/properties/{id}/update` | Lưu sửa |
| POST | `/admin/properties/{id}/delete` | Xóa, chặn còn phòng |
| GET | `/admin/rooms` | `propertyId,status,type,q,page,size` |
| GET/POST | `/admin/rooms/create` | Form và lưu multipart |
| POST | `/admin/rooms` | Flow tạo cũ |
| GET | `/admin/rooms/{id}` | Chi tiết |
| GET/POST | `/admin/rooms/{id}/edit` | Form/lưu sửa toàn trang, multipart |
| POST | `/admin/rooms/{id}/update` | Flow cập nhật cũ |
| POST | `/admin/rooms/{id}/status` | Đổi trạng thái, có thể gỡ khách khi khỏi OCCUPIED |
| POST | `/admin/rooms/{id}/delete` | Xóa, chặn phòng có khách |
| POST | `/admin/rooms/bulk` | Có code tạo hàng loạt, tối đa 100, bỏ mã trùng; không có nút chính ở UI khảo sát |

### 17.2. Tính tiền và hóa đơn

| Method | Endpoint | Công dụng |
|---|---|---|
| GET | `/admin/utilities` | `year,month,propertyId,q,status,page,size` |
| GET | `/admin/utilities/rooms/{roomId}` | Chi tiết kỳ `year,month` |
| POST | `/admin/utilities/readings` | Lưu chỉ số, quay về danh sách |
| POST | `/admin/utilities/rooms/{roomId}/readings` | Lưu chỉ số, về chi tiết |
| POST | `/admin/utilities/rooms/{roomId}/issue` | Lưu chỉ số và tạo/cập nhật hóa đơn |
| POST | `/admin/utilities/invoices` | Tạo hóa đơn từ chỉ số đã lưu |
| POST | `/admin/utilities/invoices/{invoiceId}/status` | PAID/PENDING từ trang kỳ, có roomId/year/month để quay lại |
| POST | `/admin/utilities/period/lock` | Chốt kỳ; cơ chế khóa chưa hoàn chỉnh |
| GET | `/admin/utilities/export.csv` | Xuất danh sách kỳ theo lọc |
| GET | `/admin/utilities/rooms/{roomId}/export.xlsx` | Xuất Excel chi tiết |
| GET | `/admin/invoices` | Danh sách và query nâng cao controller hỗ trợ |
| GET | `/admin/invoices/{id}` | Chi tiết |
| POST | `/admin/invoices` | Tạo đơn theo contractId và kỳ |
| POST | `/admin/invoices/batch` | Tạo hàng loạt theo hợp đồng ACTIVE |
| POST | `/admin/invoices/{id}/status` | PAID/PENDING/CANCELLED |
| POST | `/admin/invoices/{id}/mark-paid` | Đánh dấu thu |
| POST | `/admin/invoices/{id}/remind` | Nhắc trong hệ thống và thử email |
| POST | `/admin/invoices/{id}/delete` | Xóa; chặn PAID |

Các action hóa đơn nhận `returnTo=detail` có thể trở về chi tiết; mặc định về danh sách. Các form kỳ dùng chỉ số `electricPrev/electricCurr/waterPrev/waterCurr`, `year/month`, ghi chú và readingDate khi có.

### 17.3. Khách thuê, hợp đồng, ticket

| Method | Endpoint | Công dụng |
|---|---|---|
| GET | `/admin/tenants` | `q,page,size`; bộ lọc khác phần lớn client |
| POST | `/admin/tenants/create` | Tạo tài khoản TENANT |
| GET | `/admin/tenants/{tenantId}` | Hồ sơ/thuê/hóa đơn/bảo mật |
| POST | `/admin/tenants/{tenantId}/room` | Gán/gỡ phòng, startedOn, paidUntil |
| POST | `/admin/tenants/{tenantId}/identity` | Hồ sơ + giấy tờ + ảnh, multipart |
| POST | `/admin/tenants/{tenantId}/identity/{side}/delete` | Xóa ảnh front/back |
| POST | `/admin/tenants/{tenantId}/password` | Đổi mật khẩu |
| GET | `/admin/contracts` | Danh sách theo khách đang gán phòng; `q,page,size` |
| GET/POST | `/admin/contracts/{tenantId}` | Chi tiết/lưu hợp đồng mới nhất, multipart |
| POST | `/admin/contracts/{tenantId}/delete` | Xóa hợp đồng mới nhất |
| GET/POST | `/admin/tickets` | Danh sách/tạo ticket |
| POST | `/admin/tickets/{id}/messages` | Trả lời, ảnh |
| POST | `/admin/tickets/{id}/status` | Đổi trạng thái và note |
| POST | `/admin/tickets/{id}/assign` | Gán assigneeId |
| POST | `/admin/tickets/{id}/delete` | Xóa ticket |
| POST | `/admin/tickets/bulk-status` | Đổi trạng thái nhiều ticket; code có, không là thao tác chính trên UI rút gọn |

Nhóm `/admin/maintenance` là alias của controller ticket. Không có endpoint xóa tài khoản khách thuê được dựng trong các action admin đã khảo sát.

### 17.4. Cài đặt, báo cáo, AI, phiên

| Method | Endpoint | Công dụng |
|---|---|---|
| GET/POST | `/admin/system-settings` | Đọc/lưu cài đặt theo chủ trọ |
| POST | `/admin/system-settings/test-email` | Gửi thử bằng cấu hình đã lưu |
| GET/POST | `/admin/automations` | Alias cài đặt |
| GET | `/admin/reports` | fromMonth/fromYear/toMonth/toYear/propertyId |
| GET | `/admin/reports/export.csv` | Xuất báo cáo cùng bộ lọc |
| GET | `/admin/ai` | Trang AI riêng |
| POST | `/api/ai/chat` | JSON message/conversationId |
| GET | `/api/ai/conversations` | Danh sách hội thoại theo người dùng/vai trò |
| GET/DELETE | `/api/ai/conversations/{conversationId}` | Đọc/xóa hội thoại thuộc người dùng |
| POST | `/api/v1/ai/chat` | Adapter cũ prompt/context |
| GET | `/admin/notifications` | Redirect Ticket |
| POST | `/admin/notifications` | Thông báo flow cũ đã thay bằng ticket |
| GET/POST | `/login` | Form/xác thực session |
| GET | `/post-login` | Chọn vùng admin/khách theo role |
| POST | `/logout` | Đăng xuất, xóa cookie liên quan |

**[DESKTOP]** Nếu giữ backend, cần bổ sung lớp API có response dữ liệu/lỗi rõ ràng cho các thao tác MVC, thay vì parse HTML/flash/redirect trong ứng dụng desktop.

## 18. Kết quả kiểm thử và giới hạn xác minh

### 18.1. Các màn hình đã mở

20 biến thể trang admin trong bộ ảnh 01–20 trả HTTP 200: dashboard, cơ sở danh sách/thêm/sửa, phòng danh sách/thêm/chi tiết/sửa, tính tiền danh sách/chi tiết, hóa đơn danh sách/chi tiết, hợp đồng danh sách/chi tiết, khách danh sách/chi tiết, ticket, cài đặt, báo cáo, AI. Đăng nhập được kiểm tra riêng. Các tab hỗ trợ/email, ticket mở rộng, hóa đơn đã phát hành, tình trạng sai lệch khi hủy, widget AI có ảnh bổ sung.

### 18.2. Kiểm thử chức năng trên bản sao local

“Đạt” dưới đây là hành vi của trường hợp test cụ thể; “Tái hiện lỗi” không được tính là chức năng đúng chỉ vì test quan sát được nó.

| ID/nhóm | Tình huống thực hiện | Kết quả |
|---|---|---|
| AUTH | Chưa login mở admin; TENANT mở admin; OWNER đăng nhập | Redirect login / 403 / vào admin đúng |
| PROP-SEARCH | Gõ Lotus; lọc Có phòng trống khi chưa có phòng trống | Đúng card và empty state |
| PROP-DETAIL | Mở/thu gọn đơn giá trong card | Đạt, không đổi URL |
| PROP-REQUIRED | Submit form tạo trống | Đạt, lỗi ngay các trường cần thiết |
| PROP-ADDRESS | Tải tỉnh, chọn tỉnh/quận/phường | Đạt với API địa chỉ đang truy cập được |
| PROP-CREATE | Tạo cơ sở audit và đọc lại trang sửa | Đạt |
| PROP-FEE-ONCE | Chọn phí một lần, lưu và mở sửa | **Tái hiện lỗi: thành monthly** |
| PROP-DELETE-GUARD | Xác nhận xóa cơ sở test có 1 phòng | Đạt, server từ chối xóa |
| ROOM-CREATE | Tạo phòng 25.5 m², 3.000.000/tháng, kế thừa giá | Đạt |
| ROOM-EXTRA | Thêm dòng thông tin bổ sung | Đạt, thực chất là text roomInfoTexts |
| ROOM-IMAGE | Upload ảnh khi sửa, xem lại ảnh phòng | Đạt, ảnh tải được |
| ROOM-MOVE | Đổi cơ sở trong form sửa rồi lưu | **Tái hiện lỗi: propertyId không đổi** |
| ROOM-DELETE-GUARD | Xác nhận xóa phòng audit đang có khách | Đạt, server chặn |
| TEN-CREATE | Tạo tài khoản khách test, đọc lại | Đạt |
| TEN-DUPLICATE | Tạo tiếp với cùng email | Đạt, modal mở lại và báo email đã sử dụng |
| TEN-ASSIGN | Gán phòng, ngày bắt đầu và paidUntil | Đạt |
| TEN-IDENTITY | Nhập giấy tờ giả lập, upload ảnh, xác minh | Đạt, tải lại ảnh và cờ verified |
| TEN-PASSWORD-INVALID | Mật khẩu xác nhận khác | Đạt, từ chối |
| TEN-PASSWORD-SAVE | Đổi mật khẩu tài khoản audit | Đạt, thông báo thành công |
| CON-DURATION | 01/10/2026 + 3 tháng | Đạt, kết thúc 31/12/2026 |
| CON-DATE-INVALID | Kết thúc trước bắt đầu | Đạt, nút lưu bị chặn |
| CON-SAVE | Tạo/lưu hợp đồng cho khách audit | Đạt |
| CON-IMAGE | Upload ảnh hợp đồng và lưu lại | Đạt, có ảnh trong trang |
| BILL-INVALID | Điện mới 99 < điện cũ 100 | Đạt, chặn lưu và báo lỗi |
| BILL-CALC | Dữ liệu ví dụ tổng 3.655.000 | Đạt, preview đúng phép tính |
| BILL-SAVE | Lưu chỉ số kỳ 10/2026 | Đạt, xuất hiện nút Tạo hóa đơn |
| BILL-ISSUE | Tạo hóa đơn và xem lịch sử kỳ | Đạt, hóa đơn PT-HD-11 trong bản test |
| BILL-CARRY | Sang kỳ 11 sau khi kỳ 10 điện mới 200/nước 13 | Đạt, chỉ số cũ chuyển sang 200/13 |
| INV-PAID | Chọn Đã thu từ dropdown danh sách | Đạt việc đổi trạng thái; phát hiện vấn đề paidUntil riêng |
| INV-UNPAY | Chuyển PAID về PENDING | Đạt việc đổi trạng thái và reset paidAmount |
| INV-REPEAT | Chọn PAID nhiều lần cùng hóa đơn | **Tái hiện lỗi: tăng thêm tháng vào paidUntil** |
| INV-PAID-EDIT | Hóa đơn đã thu, sửa điện mới 200→210 | **Tái hiện rủi ro: tổng/paidAmount thay đổi nhưng vẫn PAID** |
| INV-CANCEL | Hủy qua menu và xác nhận | Đạt trạng thái CANCELLED trong DB/danh sách |
| BILL-CANCELLED | Mở lại kỳ đã hủy | **Tái hiện lỗi: phần tóm tắt vẫn Chờ thanh toán** |
| BILL-CANCELLED-SAVE | Bấm cập nhật chỉ số kỳ đã hủy | Server chặn đúng, dù UI vẫn cho nhập |
| AGING-OVERDUE | Fixture dueDate 14/10, mở ngày 15/10 | Tự đổi OVERDUE |
| AGING-CANCEL | Fixture dueDate 05/10, mở ngày 15/10 | Tự đổi CANCELLED theo code hiện tại |
| EXPORT-XLSX | Bấm Xuất Excel tại chi tiết kỳ | Tải tệp `.xlsx` thành công |
| EXPORT-CSV | Bấm CSV kỳ và CSV báo cáo | Tải hai tệp thành công |
| TKT-DETAIL | Mở Chi tiết trong hàng | Đạt, có hội thoại/workflow/phân công |
| TKT-CREATE | Tạo ticket “mat nuoc”, chọn phòng/cơ sở, 1 ảnh | Đạt; PLUMBING, URGENT |
| TKT-REPLY | Gửi phản hồi và đọc lại hội thoại | Đạt, ACKNOWLEDGED trước khi đóng |
| TKT-CLOSE | Chọn CLOSED và ghi chú | Đạt, đã đóng |
| SET-PRESET | Gmail SSL 465 | Đạt host/port/SSL |
| SET-SUPPORT | Lưu email/số liên hệ test rồi reload | Đạt |
| SET-TABS | Chuyển SMTP/Hỗ trợ/Luồng email | Đạt, URL hash thay đổi |
| SET-INVALID | Bật SMTP nhưng bỏ host | Đạt, từ chối lưu |
| AI-WIDGET | Gửi câu hỏi hướng dẫn chung | Có câu trả lời |
| AI-PAGE | Gửi cùng loại câu hỏi ở trang AI riêng | Có câu trả lời; lịch sử cũ vẫn trống |
| IMAGE-OLD | Mở hồ sơ seed có ảnh mặt sau cũ | Phát hiện URL file 404 trong website gốc |

Một số lần thăm dò tự động ban đầu dùng giả định selector không đúng (ví dụ tưởng “Thêm thông tin” là ô floor, hoặc tưởng PAID giữ nguyên ngày cuối kỳ). Các giả định đã được đối chiếu lại với UI/mã nguồn; kết luận cuối cùng là bảng trên, không phải mọi cờ `pass` của các lần thăm dò thô.

### 18.3. Bộ kiểm thử sẵn có

Đã chạy `./mvnw.cmd test` ngày khảo sát:

```text
Tests run: 91
Failures: 1
Errors: 0
Skipped: 0
=> 90 test đạt, 1 test thất bại.
```

Test thất bại: `AiToolServiceSecurityTest.adminContextUsesOwnerScopedSummary`, tại assertion kỳ `06/2026`. Fixture repository và assertion viết cứng tháng 6, nhưng câu hỏi là “tháng này” và thời gian thực tế đã là tháng 10/2026, nên context trả `period: 10/2026`. Đây là bằng chứng test phụ thuộc ngày hiện tại, **không đủ để kết luận có lỗi lộ dữ liệu owner**. Không sửa test hay logic ứng dụng trong phạm vi tài liệu này.

Chi tiết nằm trong `target/surefire-reports`. Các test còn lại bao gồm template/CSS, room service, auth, ticket, AI, payment mock và các luồng liên quan; kết quả mock không thay thế thử nghiệm thanh toán ngân hàng thật.

### 18.4. Những phần chưa test thực thi đầy đủ

- SMTP thật, email gửi thành công/thất bại/retry, job 08:00 chạy đúng lịch thực tế.
- Đối soát ngân hàng thật, xác nhận tự động, hoàn tiền, thanh toán một phần từ nhiều nguồn.
- Tất cả trang bằng vai trò ADMIN và STAFF; tenant/anonymous chỉ test truy cập vùng admin.
- Tất cả nhánh xóa thành công, khôi phục dữ liệu, xóa tài khoản, lỗi giữa transaction và upload.
- Chốt kỳ qua endpoint ẩn, batch tạo phòng/hóa đơn, bulk ticket và mọi query lọc nâng cao không có control UI.
- Ranh giới ngày cuối tháng/năm nhuận, đổi múi giờ, người dùng đồng thời, double-click song song, optimistic locking.
- Máy in vật lý, bố cục bản in trên mọi khổ giấy.
- Mọi kích thước cửa sổ, khả năng dùng offline hoàn toàn, khả năng truy cập bằng screen reader.
- Độ chính xác của tính năng dự báo/soạn email AI và mọi ý định nghiệp vụ AI.

## 19. Lỗi và điểm cần quyết định trước khi làm desktop

### 19.1. Các vấn đề đã tái hiện hoặc có bằng chứng trực tiếp

| Mức ưu tiên | Vấn đề | Cách tái hiện/bằng chứng | Hành vi desktop đề xuất |
|---|---|---|---|
| P0 — tài chính | PAID lặp tăng paidUntil | Cùng hóa đơn, chọn Đã thu nhiều lần: 30/11 rồi 30/12 | Lệnh idempotent; tính coverage từ kỳ/payment, không cộng theo lần gọi |
| P0 — tài chính | Sửa hóa đơn đã thu đổi cả tiền đã thu | Lưu chỉ số mới sau PAID: 3.655.000→3.695.000, vẫn PAID | Khóa quyết toán hoặc phiếu điều chỉnh, lưu người/lý do/chênh lệch |
| P0 — công nợ | Tự hủy sau 10 ngày quá hạn | Test fixture ngày 05/10, mở ngày 15/10 → CANCELLED | Giữ công nợ quá hạn, chỉ hủy theo nghiệp vụ rõ ràng |
| P1 | Phí “Một lần” thành phí tháng | Tạo phí once, mở sửa lại monthly, vào kỳ vẫn cộng | Lưu cycle + kỳ áp dụng + dấu đã thu |
| P1 | Đổi cơ sở phòng không được lưu | Chọn cơ sở khác trong form sửa, lưu, vẫn cơ sở cũ | Khóa ô hoặc làm nghiệp vụ chuyển cơ sở thật |
| P1 | Hóa đơn hủy hiển thị Chờ thanh toán ở tính tiền | Lịch sử CANCELLED nhưng panel tổng hợp “Chờ thanh toán” | Dùng một ánh xạ trạng thái, ẩn nút sai ngữ cảnh |
| P1 | Hủy sau PAID lặp không thu hồi hạn đã cộng | DB CANCELLED nhưng paidUntil vẫn 30/12 trong tình huống test | Tính lại hạn từ toàn bộ chứng từ hợp lệ |
| P2 | Lịch sử AI riêng không khớp chat mới | Trang AI trả lời nhưng AiQuery history vẫn trống | Hợp nhất conversation/message |
| P2 | Ảnh giấy tờ cũ bị thiếu | URL mặt sau seed 404 trên cổng 8080 | Thông báo file thiếu, tải lại/khôi phục, đừng chỉ tin URL |
| P2 | Bộ lọc “Đang hoạt động” cơ sở không có nghĩa thực | Template đặt `data-active=true` cho mọi card | Thêm status thật hoặc bỏ bộ lọc |
| P2 | Lọc client chỉ xét trang đã tải | Mã JS cơ sở/khách lấy các card/row hiện có | Lọc toàn tập server, KPI/pager nhất quán |
| P2 | Lời hướng dẫn thông tin phòng khác control thực | “Thêm thông tin” tạo dòng text roomInfoTexts | Giữ ghi chú tự do hoặc tách trường số rõ ràng |
| P2 | Test “tháng này” viết cứng 06/2026 | 1/91 test thất bại tại ngày khảo sát | Inject Clock/fixture ngày để test ổn định |

P0 ở bảng này là mức ưu tiên khi thiết kế lại nghiệp vụ, không phải tuyên bố hệ thống đã gây mất tiền thực tế trong khảo sát.

### 19.2. Các rủi ro đọc từ mã, cần kiểm thử bổ sung

| Vấn đề [CODE] | Vì sao ảnh hưởng việc port |
|---|---|
| Truy cập admin và phạm vi owner chưa tách rõ | ADMIN/STAFF có role nhưng nhiều query dùng ID của chính họ làm ownerId; một số danh mục TENANT toàn hệ thống |
| Query phòng theo propertyId ở list không cùng cách kiểm tra owner như các chi tiết | Cần kiểm tra quyền tại repository/service cho mọi đường dữ liệu, không dựa vào select |
| Công nợ khách cộng total thay vì remaining | Thanh toán một phần có thể báo nợ lớn hơn thực tế |
| Giá cơ sở/phòng/hợp đồng có nhiều lớp snapshot | Đổi đơn giá chưa xác định rõ áp dụng hồi tố hay kỳ mới |
| Khóa kỳ bị mở lại khi lưu chỉ số | Cờ locked chưa bảo vệ sổ đã chốt |
| Ngày lập hóa đơn trên cơ sở không điều khiển ngày phát hành luồng hiện tại | Người dùng thấy cài đặt nhưng hóa đơn thực tế dùng today và today+10 |
| Gia hạn sửa hợp đồng mới nhất | Có thể mất hình ảnh lịch sử điều khoản trước nếu không tạo version |
| Xóa hợp đồng không gỡ khách | Không dùng xóa như quy trình trả phòng |
| Client Date.setMonth so với server plusMonths | Có thể khác ngày cuối tháng |
| Số liệu một số danh sách bị giới hạn 200/1000/5000 khi tải để xử lý trong bộ nhớ | Cần pagination/query thực, không mặc định không bao giờ vượt ngưỡng |
| Một số job/cờ automation cũ chưa hiện UI/không có consumer tương ứng | Không đưa vào scope desktop như tính năng đã hoàn chỉnh |
| Timestamps có hiển thị không cùng cách định dạng ở các panel | Nên thống nhất UTC lưu trữ và Asia/Ho_Chi_Minh hiển thị, test chênh giờ |

### 19.3. Phần nên giữ và phần nên sửa

**Nên giữ:** shell sidebar, nhóm menu, card trạng thái, bố cục danh sách–chi tiết, form chia khối, preview tiền, kế thừa giá có nguồn rõ ràng, tính tiền theo phòng/kỳ, lịch sử hóa đơn, ticket mở rộng, cài đặt ba tab.

**Nên sửa trước khi dùng dữ liệu thật:** thao tác thu tiền/hủy/điều chỉnh, hạn thanh toán, quyền theo owner, kỳ phí một lần, tính bất biến hóa đơn, lịch sử hợp đồng/gán phòng, thiếu nhất quán trạng thái và lọc/phân trang.

## 20. Đặc tả chuyển đổi sang desktop và tiêu chí nghiệm thu

Toàn bộ mục 20 là **[DESKTOP]**, không phải báo cáo website đã có các tính năng này.

### 20.1. Tổ chức ứng dụng

Giữ một MainWindow với Sidebar, Topbar, ContentHost, ToastHost, ModalHost và AI panel. Mỗi screen trong bảng 2.2 tương ứng một view/view-model hoặc page component; tách trạng thái của form khỏi dữ liệu đã lưu.

| Thành phần dùng chung | Trách nhiệm |
|---|---|
| NavigationService | Menu, breadcrumb, quay lại, giữ filter/page/scroll |
| Session/Workspace | Người dùng, vai trò, chủ trọ/cơ sở được phép, hết phiên |
| DataGrid/List | Sort, filter, pagination, empty/loading/error |
| MoneyInput/MoneyDisplay | Nhập số nguyên VND, preview và định dạng nhất quán |
| AddressSelector | Tỉnh/quận/phường theo nguồn dữ liệu, cache và lỗi mạng |
| ImagePicker/Gallery | Preview, giới hạn, tải/hiển thị lỗi, chọn cover, xem lớn |
| ConfirmDialog | Xác nhận có tên đối tượng và tác động cụ thể |
| FormState | Dirty, validation, lưu, hủy, lỗi và retry |
| BillingCalculator | Công thức duy nhất, shared với backend hoặc được backend xác nhận |
| StatusMapper | Nhãn/màu/hành động hợp lệ cho phòng/hợp đồng/hóa đơn/ticket |
| Export/Print | Chọn thư mục, ghi tệp, mở tệp, preview bản in |
| AuditTrail | Ai làm gì, lúc nào, trước/sau, lý do thay đổi |

### 20.2. Hai hướng lưu trữ/kết nối cần phân biệt

| Phương án | Khi phù hợp | Điều cần xây |
|---|---|---|
| Desktop kết nối backend hiện có | Nhiều máy, khách vẫn dùng web, cần dữ liệu đồng bộ | API JSON đầy đủ, auth/owner scope, phiên bản API, xử lý mạng |
| Desktop dùng dữ liệu local | Một máy hoặc cần offline rõ ràng | Database local, service nghiệp vụ, backup/restore, migration; nếu có đồng bộ thì cần giải quyết xung đột |

Không chọn framework hay thay backend chỉ từ ảnh UI. Các luồng trong tài liệu dùng được cho cả hai hướng. Nếu muốn khách thuê vẫn nhận hóa đơn/ticket trên website, desktop phải ghi vào cùng nguồn dữ liệu nghiệp vụ hoặc có cơ chế đồng bộ xác định.

### 20.3. Trạng thái chuẩn cho mọi view/form

```text
Danh sách: Loading → Loaded có dữ liệu / Empty / FilterNoResult / Error
Form: Clean → Dirty → Validating → Saving → Saved / ValidationError / NetworkError
Upload: Chưa chọn → Preview → Uploading → Uploaded / Rejected / Failed
Lệnh tài chính: Ready → Confirming → Submitting → Succeeded / Failed
```

Khi đang Saving/Submitting, khóa nút tương ứng và chống gửi lặp ở cả client lẫn server. Khi mạng lỗi, không tự coi đã thành công; cho reload trạng thái để xác minh trước khi retry lệnh có tác động tài chính.

### 20.4. Giữ trải nghiệm tương đương và cải thiện cho desktop

1. Menu ở vị trí cố định, active rõ; tab/điều hướng không mở nhiều cửa sổ rời ngoài ý muốn.
2. Cửa sổ nhỏ vẫn xem đủ nội dung; có scroll bảng, không ẩn nút lưu/đóng.
3. Phím Tab đi theo thứ tự hợp lý; Enter chỉ gửi đúng form; Escape đóng popup, không hủy dữ liệu âm thầm.
4. Quay lại danh sách giữ từ khóa, cơ sở, trạng thái, trang và vị trí cuộn.
5. Chuỗi ngày nhập bằng DatePicker, hiển thị dd/MM/yyyy; kỳ tháng là một kiểu dữ liệu YearMonth riêng.
6. Tất cả số tiền có cùng chuẩn; tính bằng decimal/integer VND, không floating-point tùy tiện.
7. Mỗi lỗi server ánh xạ về trường hoặc khu form; không chỉ popup “Có lỗi”.
8. Khi không có kết quả, phân biệt chưa có dữ liệu với lọc không trúng.
9. File picker nhớ thư mục hợp lý; export hỏi vị trí lưu và báo đường dẫn sau hoàn tất.
10. Trước khi đóng app/chuyển view có dữ liệu chưa lưu, cho Lưu/Bỏ thay đổi/Ở lại.
11. Token/mật khẩu lưu bằng cơ chế bảo vệ phù hợp của hệ điều hành hoặc backend; UI chỉ nhận dữ liệu cần thiết.
12. Các tác vụ nền/email/đối soát phải có trạng thái chạy độc lập với việc cửa sổ đang mở.

### 20.5. Tiêu chí nghiệm thu chức năng

| Nhóm | Điều kiện đạt |
|---|---|
| Đăng nhập | Sai thông tin báo đúng; TENANT không vào admin; hết phiên có luồng trở lại |
| Cơ sở | Tạo/sửa đủ địa chỉ và phí; phí một lần được giữ; không xóa cơ sở còn phòng |
| Phòng | Tạo mã duy nhất trong cơ sở; diện tích hợp lệ; trạng thái/người thuê nhất quán |
| Giá kế thừa | Hiển thị nguồn giá; thay cơ sở/đơn giá có quy tắc hiệu lực rõ |
| Upload | Ảnh đúng định dạng/kích thước; file hỏng/quá lớn báo rõ; ảnh tải lại được |
| Khách | Tạo không trùng; hồ sơ giữ dữ liệu; gán/gỡ/đổi phòng không xung đột |
| Hợp đồng | Thời hạn tính đúng cuối tháng/năm nhuận; lịch sử không mất khi gia hạn |
| Chỉ số | Sang kỳ chuyển đúng; mới < cũ bị chặn; thay công tơ có nghiệp vụ riêng |
| Hóa đơn | Một kỳ không tạo trùng; tổng đúng; giá lịch sử không đổi do cấu hình mới |
| Thanh toán | PAID lặp không thay đổi kết quả; thu một phần đúng; hủy/điều chỉnh có lý do và audit |
| Trạng thái | List, detail, billing, tenant, dashboard/report cùng một trạng thái và số tiền |
| Ticket | Tạo/ảnh/trả lời/gán/đóng/mở lại đúng nhóm trạng thái và badge |
| SMTP | Lưu/test dùng cấu hình đúng; lỗi gửi được ghi nhận; không gửi trùng theo lịch |
| Báo cáo | Phân biệt theo kỳ và theo ngày thu; canceled/partial nhất quán với định nghĩa |
| Export/Print | Đúng bộ lọc và kỳ, định dạng Việt Nam, mở được tệp, không in thành phần điều hướng |
| Phân quyền | Kiểm tra đối tượng/owner ở backend, không chỉ dựa vào menu/ID client gửi |
| Offline/mạng | Không mất dữ liệu đang nhập; retry không nhân đôi bản ghi/thanh toán |
| Nhiều người dùng | Xung đột có thông báo, không ghi đè ngầm giao dịch đã thay đổi |

### 20.6. Thứ tự triển khai gợi ý theo phụ thuộc

1. Shell, phiên, workspace/quyền, UI components và validation.
2. Cơ sở và đơn giá → Phòng/ảnh/tiện nghi.
3. Khách/hồ sơ → gán phòng và lịch sử gán.
4. Hợp đồng và phiên bản điều khoản.
5. Kỳ điện nước → hóa đơn → payment/điều chỉnh.
6. Dashboard/báo cáo dựa trên định nghĩa tài chính đã chốt.
7. Ticket và notification.
8. SMTP/jobs, export/print, AI và tích hợp bổ sung.

Thứ tự trên không bỏ trang nào; mục đích là hoàn thành dữ liệu nền trước các màn hình tổng hợp.

## 21. Ảnh tham chiếu và vị trí mã nguồn

### 21.1. Bộ ảnh trong dự án

Tất cả ảnh nằm trong [docs/admin-audit-20261015](docs/admin-audit-20261015/). Các ảnh có thông tin dữ liệu local nên chỉ dùng trong phạm vi dự án của bạn khi chưa ẩn dữ liệu cá nhân.

| Tệp | Nội dung |
|---|---|
| [01-dashboard.png](docs/admin-audit-20261015/01-dashboard.png) | Dashboard |
| [02-properties.png](docs/admin-audit-20261015/02-properties.png) | Danh sách cơ sở |
| [03-property-create.png](docs/admin-audit-20261015/03-property-create.png) | Thêm cơ sở |
| [04-property-edit.png](docs/admin-audit-20261015/04-property-edit.png) | Sửa cơ sở |
| [05-rooms.png](docs/admin-audit-20261015/05-rooms.png) | Danh sách phòng |
| [06-room-create.png](docs/admin-audit-20261015/06-room-create.png) | Thêm phòng |
| [07-room-detail.png](docs/admin-audit-20261015/07-room-detail.png) | Chi tiết phòng |
| [08-room-edit.png](docs/admin-audit-20261015/08-room-edit.png) | Sửa phòng |
| [09-utilities.png](docs/admin-audit-20261015/09-utilities.png) | Danh sách kỳ tính tiền |
| [10-utility-room-detail.png](docs/admin-audit-20261015/10-utility-room-detail.png) | Chi tiết kỳ chưa có chỉ số |
| [11-invoices.png](docs/admin-audit-20261015/11-invoices.png) | Danh sách hóa đơn |
| [12-invoice-detail.png](docs/admin-audit-20261015/12-invoice-detail.png) | Chi tiết hóa đơn |
| [13-contracts.png](docs/admin-audit-20261015/13-contracts.png) | Danh sách hợp đồng |
| [14-contract-detail.png](docs/admin-audit-20261015/14-contract-detail.png) | Chi tiết hợp đồng |
| [15-tenants.png](docs/admin-audit-20261015/15-tenants.png) | Danh sách khách |
| [16-tenant-detail.png](docs/admin-audit-20261015/16-tenant-detail.png) | Chi tiết khách |
| [17-tickets.png](docs/admin-audit-20261015/17-tickets.png) | Inbox ticket |
| [18-system-settings.png](docs/admin-audit-20261015/18-system-settings.png) | Tab SMTP |
| [19-reports.png](docs/admin-audit-20261015/19-reports.png) | Báo cáo |
| [20-ai.png](docs/admin-audit-20261015/20-ai.png) | Trang AI riêng |
| [21-billing-issued.png](docs/admin-audit-20261015/21-billing-issued.png) | Kỳ đã xuất hóa đơn test |
| [22-cancelled-billing-mismatch.png](docs/admin-audit-20261015/22-cancelled-billing-mismatch.png) | Sai lệch nhãn hóa đơn hủy và thông báo server |
| [23-ticket-expanded.png](docs/admin-audit-20261015/23-ticket-expanded.png) | Chi tiết ticket mở rộng |
| [24-settings-support.png](docs/admin-audit-20261015/24-settings-support.png) | Tab thông tin hỗ trợ |
| [25-settings-email-flows.png](docs/admin-audit-20261015/25-settings-email-flows.png) | Tab luồng email |
| [26-ai-widget.png](docs/admin-audit-20261015/26-ai-widget.png) | Widget AI có hội thoại thử |

Tệp tải thử: `test-room-billing.xlsx`, `test-billing.csv`, `test-reports.csv` trong cùng thư mục. Đã kiểm tra tệp XLSX có cấu trúc ZIP/OpenXML với workbook và sheet, và CSV có header/dòng dữ liệu UTF-8. Nhật ký thăm dò trình duyệt: [browser-evidence.json](docs/admin-audit-20261015/browser-evidence.json), gồm 20 trang và 55 quan sát/thao tác có gắn các lần thăm dò được hiệu chỉnh. Bản sao database và log server ở `target` dùng cho khảo sát, không phải cấu hình triển khai production.

### 21.2. Nguồn để lập trình viên đối chiếu

| Phạm vi | Vị trí |
|---|---|
| Shell/sidebar/topbar | `src/main/resources/templates/layouts/admin-layout.html` |
| CSS/tokens | `src/main/resources/static/css/input.css`, `app.css`, `tailwind.config.js` |
| Form và bố cục từng trang | `src/main/resources/templates/admin/*.html` |
| Controller trang/action | `src/main/java/vn/glassliving/admin/page/` |
| Cơ sở | `property/dto/PropertyForm.java`, `property/service/PropertyService.java` |
| Phòng/gán khách/ảnh | `room/dto/RoomForm.java`, `room/service/RoomAdminService.java` |
| Tính kỳ và nguồn giá | `utility/service/RoomBillingService.java` |
| Excel | `utility/service/RoomBillingExcelExporter.java` |
| Hóa đơn/tuổi nợ/paidUntil | `invoice/service/InvoiceService.java` |
| Ticket/hội thoại | `maintenance/service/MaintenanceService.java` |
| Báo cáo | `report/service/AdminReportService.java` |
| Email và job | `automation/service/AutomationEmailService.java`, `AutomationScheduler.java` |
| Đối soát nền | `payment/service/PaymentAutoApprovalScheduler.java`, `PaymentService.java` |
| Auth và role | `config/SecurityConfig.java`, `auth/controller/AuthWebController.java` |
| Upload và tài nguyên | `common/storage/LocalUploadService.java`, `config/WebMvcConfig.java` |
| UI theo trang | `static/js/admin-properties.js`, `admin-room-create.js`, `admin-tenants.js`, `admin-contracts.js`, `admin-utilities.js`, `admin-tickets.js` |
| UI chung | `static/js/ui/search.js`, `select.js`, `modal.js`, `toast.js`, các module UI khác |
| AI mới | `static/js/modules/ai-chatbot.js`, `ai/controller/AiChatController.java`, `ai/service/AiChatService.java` |
| AI cũ/adapter | `static/js/modules/ai-assistant.js`, `ai/controller/AiApiController.java`, `admin/page/ai/AiPageController.java` |
| Định nghĩa trường/trạng thái | Các entity/repository và migration trong `src/main/resources/db/migration` |
| Kết quả Maven | `target/surefire-reports` |

Khi lập kế hoạch desktop, nên dùng **luồng đã xác minh + sửa các vấn đề ở mục 19** làm yêu cầu nghiệp vụ; dùng ảnh và CSS làm chuẩn tham chiếu giao diện. Các đề xuất ở mục 20 cần được chuyển thành backlog và quyết định sản phẩm, không được gán ngược thành chức năng website hiện có.
