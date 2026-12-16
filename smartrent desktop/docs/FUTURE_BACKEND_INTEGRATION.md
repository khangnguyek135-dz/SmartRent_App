# SmartRent Desktop — Tích hợp backend trong tương lai

> Giai đoạn hiện tại: **không có backend, không database, không REST API, không cổng thanh toán, không AI thật.** Tài liệu này chỉ mô tả điểm thay thế.

## 1. Kiến trúc thay thế

```
Desktop (WPF, ViewModel)
   │  chỉ phụ thuộc interface trong SmartRent.Core/Interfaces
   ▼
I*Service  ──(hiện tại)──► Demo*Service ──► IDataContext ──► InMemory*Repository ──► DemoDataStore
           ──(tương lai)──► Api*Service  ──► HttpClient (REST/JSON) ──► Backend
```

- **Điểm thay thế chính: các `I*Service`.** Khi có backend, quy tắc nghiệp vụ (tính tiền, thanh toán, phân quyền) phải chạy ở server; desktop chỉ gửi lệnh và hiển thị kết quả.
- `I*Repository` + `IDataContext` là lớp lưu trữ của bản demo; có thể dùng lại nếu chọn hướng **desktop + CSDL cục bộ** (đặc tả mục 20.2).
- Đăng ký DI tập trung ở `ServiceCollectionExtensions.AddSmartRentDemo()` — thay bằng `AddSmartRentApi(baseUrl)`.

## 2. Bảng interface ↔ API dự kiến

| Interface (Core) | Phương thức | API REST dự kiến | Ghi chú |
|---|---|---|---|
| `IAuthService` | `LoginAsync`, `LogoutAsync` | `POST /api/auth/login`, `POST /api/auth/logout`, `POST /api/auth/refresh` | JWT/refresh token lưu bằng DPAPI/Windows Credential Locker; không lưu mật khẩu |
| `IUserContext` | `Can`, `ScopedPropertyIds` | `GET /api/me` (roles, permissions, propertyScope) | Backend vẫn phải kiểm tra quyền & owner scope mọi request |
| `IDashboardService` | `GetAsync(filter)` | `GET /api/dashboard?propertyId&from&to&mode` | Dùng đúng định nghĩa trong `FinanceMetrics` |
| `ILookupService` | properties, staff, categories | `GET /api/lookups/...` | Có cache |
| `INotificationService` | list, mark read/handled, refresh | `GET /api/notifications`, `PATCH /api/notifications/{id}` | Sinh cảnh báo nên là job server |
| `IAuditService` | recent, by entity, query | `GET /api/audit?entityType&entityId&...` | Nhật ký bất biến ở server |
| `ISearchService` | `SearchAsync` | `GET /api/search?q=` | |
| `IBadgeService` | `GetBadges` | `GET /api/badges` | |
| `IPropertyService`, `IRoomService`, `ITenantService` | CRUD, bảng giá có hiệu lực, giữ chỗ, người ở cùng | `/api/properties`, `/api/properties/{id}/tariffs`, `/api/rooms`, `/api/rooms/{id}/reservations`, `/api/tenants` | Bảng giá: không cho lùi ngày; ảnh qua endpoint upload riêng |
| `IContractService`, `IOccupancyService` | Hợp đồng có phiên bản; nhận/trả/chuyển phòng | `/api/contracts`, `/api/contracts/{id}/versions`, `POST /api/occupancies/check-in|check-out|transfer` | Một transaction cho phòng + hợp đồng + cọc + công tơ + tài sản |
| `IUtilityService` | chỉ số theo kỳ, xác nhận, thay công tơ, chốt/mở kỳ | `/api/readings?period`, `POST /api/readings/batch`, `/api/meters/{id}/replace`, `/api/billing-periods/{propertyId}/{period}/lock` | Sửa chỉ số đã xác nhận cần lý do (revision) |
| `IBillingService` | xem trước, phát hành đơn lẻ/hàng loạt | `POST /api/billing/preview`, `POST /api/invoices` (khóa duy nhất occupancyId+period) | Server tính lại, không tin tổng tiền từ client |
| `IInvoiceService` | danh sách, số đếm, chi tiết, điều chỉnh, hủy, nhắc, công nợ | `/api/invoices`, `/api/invoices/{id}/adjustments`, `/api/invoices/{id}/cancel`, `/api/invoices/{id}/reminders`, `/api/receivables?groupBy` | Nhắc thanh toán: job server gửi email/Zalo thật |
| `IPaymentService` | ghi nhận (Idempotency-Key), phân bổ, hủy | `POST /api/payments`, `POST /api/payments/{id}/void` | Phát hiện nghi trùng ở server |
| `IDepositService` | số dư, sổ, nhận/hoàn/cấn trừ/hủy | `/api/deposits`, `/api/deposits/offset` | Cọc không tính doanh thu |
| `IFinanceService`, `IReportService` | thu chi, danh mục, báo cáo, CSV | `/api/cash-entries`, `/api/cash-categories`, `/api/reports?from&to`, `/api/reports/export?table` | Cùng định nghĩa KPI với dashboard |
| `ITicketService`, `IAssetService` | ticket (SLA, phân công, hội thoại, chi phí), tài sản (bảo trì, di chuyển, thanh lý) | `/api/tickets`, `/api/tickets/{id}/messages`, `/api/tickets/{id}/cost`, `/api/assets`, `/api/assets/{id}/maintenance` | Phản hồi khách gửi qua cổng/Zalo ở server |
| `IUserAdminService` | nhân viên, mời, khóa, ma trận quyền | `/api/users`, `/api/users/invitations`, `/api/roles/{role}/permissions` | Lời mời gửi email thật ở server; quyền kiểm tra ở mọi request |
| `ISettingsService` | lưu từng nhóm, kiểm tra SMTP | `/api/settings/{section}`, `POST /api/settings/smtp/test` | Mật khẩu SMTP chỉ lưu ở server (mã hóa), không trả về client |
| `IWebsiteIntegrationService` | trạng thái, kiểm tra kết nối | `GET /api/integration/status` | Thay bản mô phỏng khi có backend |
| `IAiAssistantService` | hỏi đáp, hội thoại, xác nhận đề xuất | `POST /api/ai/chat {message, conversationId}`, `/api/ai/conversations` | Khóa API mô hình chỉ ở server; công cụ dữ liệu dùng chung quyền người dùng; đề xuất hành động vẫn cần xác nhận |

## 3. Yêu cầu backend phải thực thi lại (không tin client)

1. Phân quyền theo vai trò **và** phạm vi cơ sở/owner cho mọi đối tượng (đặc tả 4.2, 19.2).
2. Thanh toán **idempotent**: header `Idempotency-Key` (model `Payment` đã có `IdempotencyKey`; lệnh ghi nhận thu ở Phase 4 sinh khóa cho mỗi lần mở hộp thoại thu tiền); không cộng `paidUntil` theo số lần gọi.
3. Trạng thái hóa đơn suy ra từ thanh toán hợp lệ; hóa đơn đã phát hành bất biến, điều chỉnh có lý do + audit.
4. Không tự hủy hóa đơn quá hạn.
5. Khóa chống trùng hóa đơn theo đợt thuê–kỳ; khóa kỳ đã chốt thật sự chặn sửa chỉ số.
6. Phí một lần lưu chu kỳ + dấu đã thu.
7. Giá có ngày hiệu lực; hóa đơn chụp giá.
8. Giao dịch nhiều bảng (nhận/trả/chuyển phòng) trong một transaction; optimistic concurrency (ETag/rowversion).
9. Job nhắc thanh toán/email chạy ở server (không phụ thuộc cửa sổ desktop đang mở), có log và chống gửi trùng.
10. Ảnh/tệp: lưu trữ server, kiểm tra định dạng/kích thước, dọn tệp mồ côi.

## 4. Xử lý mạng ở desktop (khi có API)

- Giữ trạng thái `Loading/Error` đã có; thêm retry có kiểm soát cho lệnh đọc.
- Lệnh tài chính: khi lỗi mạng **không coi là thành công**; tải lại trạng thái trước khi cho thử lại (cùng idempotency key).
- Ánh xạ lỗi server `{ field, message }` vào `OperationResult.Errors` → form hiện lỗi tại trường.
- Hết phiên → quay về đăng nhập, giữ dữ liệu form chưa lưu nếu có thể.

## 5. AI thật

`IAiAssistantService` (Phase 6) sẽ có `MockAiAssistantService`; khi tích hợp mô hình thật, gọi qua backend (không đặt API key trong desktop), giới hạn công cụ dữ liệu theo owner scope, và mọi hành động đề xuất vẫn cần người dùng xác nhận.
