# SmartRent Desktop — Kịch bản demo

Mỗi kịch bản ghi rõ trạng thái hiện tại. Toàn bộ 12 luồng bắt buộc đã chạy được trên dữ liệu demo (Phase 1–6).

## Đang chạy được (Phase 1)

### S1 — Đăng nhập theo vai trò
1. Mở ứng dụng → màn đăng nhập (dữ liệu demo được chuẩn bị nền).
2. Bấm thẻ **Trần Minh Khang · Chủ sở hữu** → email/mật khẩu tự điền → **Đăng nhập**.
3. Thử sai mật khẩu → thông báo “Email hoặc mật khẩu không đúng.”
4. Đăng xuất (thẻ người dùng cuối sidebar) → đăng nhập **manager@smartrent.test** → Dashboard chỉ còn 2 cơ sở (Lotus, Riverside), 21 phòng; menu ẩn các mục không có quyền (Thu chi, Cài đặt…).
5. Đăng nhập **staff@smartrent.test** → menu tối giản (phòng, khách, điện nước, ticket, tài sản, thông báo).

### S2 — Đọc Dashboard
1. Dashboard kỳ tháng hiện tại: 4 KPI chính, 6 KPI phụ (rê chuột vào biểu tượng ⓘ để xem định nghĩa).
2. Đổi **Năm** / **Khoảng ngày** / cơ sở → số liệu và biểu đồ cập nhật.
3. Bấm các mục “Việc cần làm”, hóa đơn quá hạn, hợp đồng, ticket → mở đúng chi tiết/danh sách đã lọc.

### S3 — Giao diện
1. Ctrl+B thu gọn sidebar; thu nhỏ cửa sổ < 1180 px → sidebar tự thu gọn.
2. Ctrl+Shift+L hoặc nút mặt trăng → Dark Mode (lưu lựa chọn cho lần mở sau).
3. Ctrl+K → tìm “L101”, “Ngọc”, “INV-” → Enter mở kết quả.

## Phase 4–6 (tài chính, vận hành, AI)

### S4 — Điện nước → tính tiền → phát hành (FLOW 03)
1. **Điện nước** › kỳ tháng hiện tại › chip **Chưa nhập** → nhập chỉ số mới vào ô (Enter/Tab sang ô kế; ô đổi tô vàng; chỉ số nhỏ hơn chỉ số cũ viền đỏ).
2. Thanh dưới cùng → **Lưu chỉ số**; **Xác nhận chỉ số nháp** để khóa sửa (sửa sau phải ghi lý do).
3. **Tính tiền kỳ này** → chip **Sẵn sàng** → **Xem trước**: từng khoản kèm nguồn đơn giá, chỉ số dùng tính, số ngày tính; thêm phụ thu/giảm trừ.
4. **Phát hành hóa đơn** → mở chi tiết hóa đơn. Bấm lại không tạo hóa đơn thứ hai.

### S5 — Thu tiền một phần → đủ (FLOW 04/05)
1. **Hóa đơn & Công nợ** › chip **Quá hạn** → mở hóa đơn → **Ghi nhận thu tiền**.
2. Nhập số nhỏ hơn công nợ → **Ghi nhận** → trạng thái “Thanh toán một phần”, KPI “Còn nợ” giảm đúng số tiền.
3. Ghi nhận phần còn lại (chuyển khoản cần mã tham chiếu) → “Đã thanh toán”. Ghi lại cùng số tiền/tham chiếu trong 24 giờ → hộp thoại cảnh báo nghi trùng.
4. **Giao dịch & Tiền cọc › Giao dịch thu** → mở giao dịch → **Hủy giao dịch** (có lý do) → hóa đơn trở lại còn nợ.

### S6 — Thu chi & báo cáo (FLOW 12)
1. **Thu chi** › **Ghi khoản chi** (danh mục, số tiền, cơ sở/phòng) → KPI “Chi phí”, biểu đồ chi theo danh mục cập nhật.
2. **Báo cáo** › 6 tháng gần nhất → doanh thu/đã thu/chi phí, lấp đầy, đúng hạn; tab theo cơ sở/phòng; **Xuất CSV** (UTF-8, mở được bằng Excel).

### S7 — Ticket (FLOW 08)
1. **Ticket & Bảo trì** › **Tạo ticket** “Mất nước phòng L203” → tự gợi ý Nước/ống · Khẩn cấp (SLA 4 giờ).
2. Chi tiết → chọn **Người xử lý** (tự chuyển “Đã tiếp nhận”) → **Bắt đầu xử lý** → gửi phản hồi khách (mô phỏng) / ghi chú nội bộ.
3. **Hoàn tất** (ghi kết quả) → **Ghi chi phí** → khoản chi “Sửa chữa” xuất hiện ở Thu chi, đúng một khoản/ticket → **Đóng ticket**; **Mở lại** cần lý do.

### S8 — Hệ thống
1. **Nhân viên & Phân quyền** › **Mời nhân viên** (Nhân viên kỹ thuật, gán cơ sở) → trạng thái “Đã mời” → **Kích hoạt**.
2. Tab **Phân quyền** → bật “Ghi thu chi” cho Nhân viên → đăng nhập staff để thấy menu Thu chi; **Khôi phục mặc định**.
3. Tab **Nhật ký** → lọc theo đối tượng/ngày, mở đối tượng.
4. **Cài đặt** › Tính tiền & hóa đơn → đổi ngày lập hóa đơn = 31 → báo lỗi; đổi = 3 → Lưu. Thử rời trang khi chưa lưu → hộp thoại Lưu/Bỏ/Ở lại.
5. **Thông báo** → mở cảnh báo hóa đơn quá hạn (tự đánh dấu đã đọc), **Đánh dấu đã xử lý**.

### S9 — SmartRent AI (FLOW 11)
1. Bấm **SmartRent AI** trên topbar → panel phải → gợi ý **Hóa đơn chưa thanh toán**.
2. Câu trả lời có số liệu khớp màn hình Hóa đơn, card từng hóa đơn quá hạn (bấm → mở chi tiết) và đề xuất **Ghi nhận nhắc** (chỉ ghi nhật ký, không gửi tin).
3. Hỏi “Soạn email nhắc nợ” → bản nháp theo mẫu email trong Cài đặt, ghi rõ không gửi; “Xóa hết hóa đơn quá hạn” → từ chối.
4. Nút ↗ mở trang AI: cùng hội thoại + lịch sử bên phải.

## Kịch bản bắt buộc của đặc tả (trạng thái)

| Flow | Nội dung | Trạng thái |
|---|---|---|
| FLOW 01 | Tạo cơ sở → tầng → phòng → giá → tiện nghi → thấy ở danh sách & dashboard | **Chạy được** — Cơ sở › Thêm cơ sở (tầng & bảng giá), Phòng › Thêm phòng; test EndToEndFlowTests |
| FLOW 02 | Tạo khách → chọn phòng trống → hợp đồng → cọc → bàn giao → phòng Đang thuê | **Chạy được** — Khách thuê › Thêm khách, Nhận / Trả phòng › wizard 8 bước (dữ liệu: khách Đỗ Khánh Linh có hợp đồng nháp phòng S102) |
| FLOW 03 | Chọn tháng → nhập chỉ số → tính phí → xem trước → phát hành | **Chạy được** — Điện nước (nhập, Enter sang ô kế) › Tính tiền phòng › Xem trước › Phát hành (dữ liệu: Garden có chỉ số nháp, Sunrise chưa nhập) |
| FLOW 04 | Mở hóa đơn → ghi nhận thu → công nợ & dashboard cập nhật | **Chạy được** — Hóa đơn › Chi tiết › Ghi nhận thu tiền |
| FLOW 05 | Thu một phần → thu phần còn lại → Đã thanh toán | **Chạy được** (dữ liệu: L401, R202 đang thanh toán dở) |
| FLOW 06 | Gia hạn hợp đồng → phiên bản mới → lịch sử | **Chạy được** — Hợp đồng › Gia hạn (dữ liệu: L101, R101, G101 đã có phiên bản) |
| FLOW 07 | Trả phòng → chốt công tơ → công nợ → quyết toán cọc | **Chạy được** — wizard Trả phòng 9 bước |
| FLOW 08 | Ticket: tạo → phân công → phản hồi → hoàn thành | **Chạy được** — Ticket & Bảo trì › Tạo ticket › Chi tiết (phân công, phản hồi mô phỏng, Hoàn tất, Ghi chi phí) |
| FLOW 09 | Đổi đơn giá cơ sở có ngày hiệu lực, giữ hóa đơn lịch sử | **Chạy được** — Cơ sở › Bảng giá (dữ liệu: Lotus đổi giá điện 5 tháng trước; Riverside có bảng giá lên lịch) |
| FLOW 10 | Đổi vai trò demo → menu/dữ liệu thay đổi | **Chạy được** (S1) — ma trận quyền chỉnh tại Nhân viên & Phân quyền |
| FLOW 11 | AI: hỏi công nợ → kết quả từ mock → mở danh sách | **Chạy được** — nút SmartRent AI › “Hóa đơn chưa thanh toán” › bấm card |
| FLOW 12 | Tạo thu/chi → dashboard & báo cáo cập nhật | **Chạy được** — Thu chi › Ghi khoản chi |
