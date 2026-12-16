# SmartRent Desktop — Bản đồ màn hình

Trạng thái: ✅ đã làm & xác minh · 🟡 đã làm, chưa xác minh đủ · — chưa có. Trang “Đang phát triển” không còn được dùng — mọi mục menu đã có màn hình thật.
`TODO(ref-image)`: cần đối chiếu ảnh website gốc (bộ ảnh `docs/admin-audit-20261015` không có trong dự án).

| ID | Màn hình | PageKey | Phase | Trạng thái | Tham chiếu đặc tả |
|---|---|---|---|---|---|
| AUTH-01 | Đăng nhập demo (5 vai trò, ghi nhớ email, quên mật khẩu demo, Light/Dark) | — | 1 | ✅ | §4.1 · TODO(ref-image) |
| SHELL | Shell: sidebar thu gọn, topbar, breadcrumb, tìm kiếm toàn cục, theme, thông báo, trợ giúp, panel AI | — | 1 | ✅ (tìm kiếm 🟡) | §3 |
| ADM-01 | Bảng điều khiển | `Dashboard` | 1 | ✅ | §5 · TODO(ref-image 01) |
| PROP-01..03 | Danh sách / thêm / sửa cơ sở | `Properties`, `PropertyEditor` | 2 | ✅ | §6 |
| PROP-04 | Chi tiết cơ sở (6 tab), tầng, bảng giá hiệu lực | `PropertyDetail` | 2 | ✅ (hộp thoại tầng 🟡) | mới |
| ROOM-01 | Danh sách phòng (bảng) + drawer xem nhanh | `Rooms` | 2 | ✅ | §7.1 |
| ROOM-05 | Sơ đồ phòng theo tầng | `RoomMap` | 2 | ✅ | mới |
| ROOM-02..04 | Thêm / sửa / chi tiết phòng (8 tab), lịch sử giá, giữ chỗ | `RoomEditor`, `RoomDetail` | 2 | ✅ | §7.2–7.4 |
| TEN-01..02 | Danh sách / chi tiết khách, hồ sơ, người ở cùng | `Tenants`, `TenantDetail`, `TenantEditor` | 2 | ✅ | §10 (form tạo khách là trang riêng thay cho popup) |
| CON-01..02 | Hợp đồng, phiên bản, gia hạn, phụ lục, điều chỉnh giá, thanh lý | `Contracts`, `ContractDetail`, `ContractEditor` | 3 | ✅ | §11 |
| OCC-01..03 | Trung tâm lưu trú + wizard nhận (8 bước) / trả (9 bước) / chuyển phòng (7 bước) | `Occupancy`, `CheckIn`, `CheckOut`, `Transfer` | 3 | ✅ | §16.6 |
| UTL-01 | Điện nước: công tơ, chỉ số kỳ, nhập hàng loạt, thay công tơ, chốt kỳ | `Utilities` | 4 | ✅ (chốt kỳ, thay công tơ 🟡) | §8.3, §8.7 |
| BILL-01..02 | Tính tiền theo kỳ / chi tiết phòng / xem trước / phát hành | `Billing`, `BillingRoom` | 4 | ✅ | §8 |
| INV-01..02 | Hóa đơn & công nợ, chi tiết, điều chỉnh, hủy có lý do, bản in | `Invoices`, `InvoiceDetail` | 4 | ✅ (in thật 🟡) | §9 |
| PAY-01..03 | Giao dịch, ghi nhận thu, sổ cọc, hoàn cọc | `Payments`, `PaymentDetail`, `Deposits` | 4 | ✅ | mới |
| FIN-01 | Thu chi & danh mục | `Finance` | 4 | ✅ | mới |
| REP-01 | Báo cáo & xuất CSV | `Reports` | 4 | ✅ (lưu CSV 🟡) | §14.1 |
| TKT-01..02 | Ticket & bảo trì, hội thoại, phân công, chi phí | `Tickets`, `TicketDetail` | 5 | ✅ | §12 |
| AST-01..02 | Tài sản, lịch bảo trì | `Assets`, `AssetDetail` | 5 | ✅ | mới |
| NOT-01 | Trung tâm thông báo | `Notifications` | 5 | ✅ | mới |
| USR-01 | Nhân viên & phân quyền, nhật ký | `Users` | 5 | ✅ (3 tab: nhân viên, ma trận quyền, nhật ký) | §4.2 |
| SET-01 | Cài đặt 12 tab | `Settings` | 5 | ✅ (xuất JSON 🟡) | §13 |
| WEB-01 | Kết nối website (mô phỏng) | `Website` | 5 | ✅ (mô phỏng) | mới |
| AI-01..02 | Trang AI + panel AI | `Ai` | 6 | ✅ (panel + trang, mô phỏng) | §14.2–14.3 |

Hộp thoại dùng chung (Phase 1 ✅): xác nhận, xác nhận kèm lý do, thông báo, thay đổi chưa lưu. Toast ✅.
Hộp thoại Phase 2: bảng giá ✅, giữ chỗ ✅, người ở cùng ✅, đổi trạng thái phòng 🟡, tầng 🟡, xác minh hồ sơ 🟡, trình xem ảnh 🟡.
Hộp thoại Phase 3: kích hoạt, gia hạn ✅, phụ lục, điều chỉnh giá, thanh lý 🟡.
Hộp thoại Phase 4: ghi nhận thu tiền ✅, bản in hóa đơn ✅, khoản thu chi ✅, điều chỉnh hóa đơn 🟡, thay công tơ 🟡, nhận/hoàn/cấn trừ cọc 🟡, danh mục thu chi 🟡.
Hộp thoại Phase 5: tạo/sửa ticket ✅, ghi bảo trì ✅, chi phí sửa chữa 🟡, thêm/sửa tài sản 🟡, đổi tình trạng 🟡, di chuyển tài sản 🟡, mời/sửa nhân viên 🟡.
