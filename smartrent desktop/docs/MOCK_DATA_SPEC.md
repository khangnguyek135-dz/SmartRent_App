# SmartRent Desktop — Đặc tả dữ liệu demo

Toàn bộ dữ liệu nằm trong **một** `DemoDataStore` (singleton, `src/SmartRent.Core/MockData`). Mọi màn hình đọc/ghi qua service → số liệu không lệch giữa các trang. Seed **một lần mỗi lần chạy ứng dụng** (`DemoSeeder.Seed()`, chạy nền khi mở màn đăng nhập); đóng ứng dụng thì dữ liệu reset. Giao diện luôn hiển thị nhãn **DEMO MODE**.

Dữ liệu sinh **tương đối theo “hôm nay”** của `IClock` (không có ngày cố định lỗi thời) với `Random` hạt giống cố định → cùng một ngày cho ra cùng bộ dữ liệu. Tên, email `@*.test`, số điện thoại `0900 000 xxx`, số giấy tờ (tiền tố `099`) đều giả.

## 1. Khối lượng

Số liệu đo tại ngày tham chiếu 15/10/2026 10:30 (test `SeedStatisticsTests`); số hóa đơn/giao dịch thay đổi nhẹ theo ngày chạy vì dữ liệu sinh tương đối.

| Đối tượng | Số lượng | Ghi chú |
|---|---|---|
| Người dùng | 6 | OWNER, ADMIN, MANAGER (Lotus+Riverside), ACCOUNTANT, 2 STAFF (giới hạn cơ sở) |
| Cơ sở | 4 | Lotus (TP.HCM, 4 tầng), Riverside (TP.HCM, 3 tầng), Garden (Hà Nội, 2 tầng), Sunrise (Đà Nẵng, 2 tầng, mới khai trương) |
| Bảng giá cơ sở | 6 | Lotus đổi giá cách đây 5 tháng (điện 3.800→4.000); Riverside có bảng giá **đã lên lịch** cho tháng sau |
| Phòng | 32 | 20 đang thuê · 9 còn trống · 2 bảo trì · 1 tạm ẩn; 2 phòng dùng giá riêng (G202, S202) |
| Giữ chỗ | 2 | L402, S103 — lớp thông tin riêng, không đổi trạng thái phòng |
| Khách thuê | 24 | 20 đang ở, 2 đã trả phòng, 2 chưa nhận phòng (1 có hợp đồng nháp) |
| Đợt lưu trú | 23 | 1 khách chuyển phòng (R203 → R201) |
| Hợp đồng | 23 | Đang hiệu lực, 3 sắp hết hạn, 1 đã hết hạn nhưng khách còn ở, 3 đã thanh lý, 1 nháp; có phiên bản gia hạn/điều chỉnh giá; 1 hợp đồng cố định đơn giá điện nước |
| Công tơ | 65 | 2/phòng + 1 công tơ điện đã thay (L101) |
| Chỉ số | 406 | Liên tục theo công tơ; Garden kỳ hiện tại có 2 phòng **bản nháp**; Sunrise kỳ hiện tại chưa nhập; R102 kỳ trước tiêu thụ điện **bất thường** |
| Kỳ tính tiền | 85 | Các kỳ cũ đã chốt |
| Hóa đơn | 220 | Đã thu, chờ, một phần, quá hạn, 1 hóa đơn **đã hủy có lý do** (lập lại), 1 hóa đơn có **phiếu điều chỉnh** |
| Giao dịch | 216 | Tiền mặt, chuyển khoản, **cấn trừ cọc**; thanh toán một phần |
| Giao dịch cọc | 28 | Nhận cọc, chuyển cọc khi chuyển phòng, khấu trừ, hoàn cọc; 1 đợt thuê mới nộp 50% cọc |
| Thu chi | 237 | 12 tháng: điện/nước chung, internet, vệ sinh, bảo vệ, lương, mua thiết bị, sửa chữa (liên kết ticket), thu khác |
| Danh mục thu chi | 12 | 3 danh mục hệ thống (Sửa chữa — dùng cho chi phí ticket/bảo trì, Chi phí khác, Thu khác) không sửa/lưu trữ được; còn lại tùy chỉnh |
| Ticket | 14 | Đủ 7 trạng thái, có SLA quá hạn, 1 ticket từng mở lại, chi phí sửa chữa liên kết Thu chi |
| Tài sản | 171 | Theo phòng và khu vực chung, lịch bảo trì, lịch sử bàn giao |
| Thông báo | 20 (sinh tự động) | Quá hạn, khách nợ nhiều kỳ, hợp đồng sắp/đã hết hạn, ticket mới/khẩn, công tơ chưa nhập, bảo trì, thanh toán mới |
| Nhật ký | 43 | Thao tác 3 tuần gần nhất |
| Hội thoại AI | 1 | Hội thoại hướng dẫn “SmartRent AI làm được gì?” của Chủ sở hữu (không chứa số liệu để không lệch với dữ liệu trong phiên); câu trả lời mới luôn tính từ dữ liệu hiện tại |

## 2. Định nghĩa số liệu (dùng chung Dashboard / Báo cáo / Hóa đơn / AI — `Domain/FinanceMetrics.cs`)

| Số liệu | Định nghĩa |
|---|---|
| Phải thu theo kỳ (doanh thu theo kỳ) | Σ tổng hóa đơn **đã phát hành** có kỳ trong khoảng; không gồm nháp/đã hủy; không gồm tiền cọc |
| Đã thu của kỳ | Σ phần đã thanh toán (≤ tổng) của các hóa đơn thuộc kỳ |
| Thực thu | Σ giao dịch hợp lệ theo **ngày giao dịch**; không gồm “cấn trừ cọc” |
| Công nợ | Σ (tổng hóa đơn hợp lệ − thanh toán hợp lệ đã phân bổ), mọi kỳ, tại thời điểm xem |
| Quá hạn | Hóa đơn còn nợ và `hôm nay > hạn thanh toán` — **không bao giờ tự hủy** |
| Tiền cọc đang giữ | Σ (nhận + chuyển đến − khấu trừ − hoàn − chuyển đi) |
| Chi phí vận hành | Σ khoản chi theo ngày chi |
| Dòng tiền thuần | Thực thu + thu khác − chi phí |
| Kết quả vận hành tạm tính | Phải thu theo kỳ − chi phí (không phải lợi nhuận kế toán) |
| Tỷ lệ lấp đầy | Phòng đang thuê / (tổng phòng − phòng tạm ẩn) |
| Đã thanh toán đến | Ngày cuối của chuỗi kỳ liên tiếp đã tất toán — **tính từ chứng từ**, không cộng dồn theo số lần bấm |
| So sánh kỳ trước | Kỳ liền trước (tháng 1 so với tháng 12 năm trước) |

## 3. Quy tắc lưu trữ quan trọng

- Trạng thái thanh toán của hóa đơn **suy ra** từ các `Payment` hợp lệ; không có cờ PAID gán tay.
- Hóa đơn đã phát hành: các khoản bất biến; thay đổi qua `InvoiceAdjustment` có lý do.
- Phí “một lần” (`FeeCycle.OneTime`) chỉ thu nếu đợt thuê chưa có hóa đơn hợp lệ chứa phí đó.
- Phòng “Đang thuê” ⇔ có đúng một `Occupancy` đang hiệu lực (kiểm tra bằng unit test).
- Giá cơ sở có ngày hiệu lực; hóa đơn chụp giá tại thời điểm lập → đổi giá không sửa lịch sử.
- Hợp đồng: điều khoản nằm trong `ContractVersion`; gia hạn/điều chỉnh tạo phiên bản mới.

## 4. Bất biến được kiểm thử (`tests/SmartRent.Core.Tests/DemoDataConsistencyTests.cs`)

Chạy với 4 “ngày hôm nay” khác nhau (15/10/2026, 03/01/2027, 31/03/2026, 29/02/2028): khối lượng dữ liệu; trạng thái phòng khớp đợt lưu trú; một khách không ở hai phòng; hóa đơn duy nhất theo đợt thuê–kỳ; không thu vượt; hóa đơn hủy không có thanh toán; không có giao dịch tương lai; số dư cọc không âm và đợt thuê đã kết thúc được quyết toán về 0; chỉ số công tơ liên tục; KPI dashboard khớp định nghĩa sổ cái; phạm vi theo vai trò (Manager chỉ thấy 2 cơ sở/21 phòng); thông báo không trùng.

## 5. Tài khoản demo

| Vai trò | Email | Phạm vi |
|---|---|---|
| OWNER | owner@smartrent.test | Toàn bộ |
| ADMIN | admin@smartrent.test | Toàn bộ |
| MANAGER | manager@smartrent.test | Lotus, Riverside |
| ACCOUNTANT | accountant@smartrent.test | Toàn bộ |
| STAFF | staff@smartrent.test | Lotus, Garden |

Mật khẩu demo cho mọi tài khoản: `demo123`. Đây là xác thực **mô phỏng**, không phải cơ chế bảo mật.
