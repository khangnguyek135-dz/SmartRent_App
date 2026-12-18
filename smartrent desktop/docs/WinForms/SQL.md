# WinForms và SQL Server

## Từ giao diện tới dữ liệu

1. [Program.cs](../../src/SmartRent.WinForms/Program.cs) đọc biến môi trường SMARTRENT_SQLSERVER hoặc dùng xác thực Windows trên `.\SQLEXPRESS`. Mặc định chọn database SmartRent. Nếu kết nối lỗi, ứng dụng báo lỗi và dừng.
2. [SqlStore](../../src/SmartRent.SqlServer/Persistence/SqlStore.cs) kiểm tra phiên bản workspace. Chỉ khi tạo bảng lần đầu mới dùng DemoSeeder để sinh dữ liệu. WPF và cờ --smoke dùng AddSmartRentDemo riêng.
3. [SqlRegistration](../../src/SmartRent.SqlServer/SqlRegistration.cs) tạo phạm vi DI cho mỗi lần gọi service, kể cả khi form giữ service nhiều giờ. Phạm vi được giải phóng sau khi tác vụ hoàn tất hoặc gặp lỗi.
4. [SqlUnit](../../src/SmartRent.SqlServer/Persistence/SqlUnit.cs) quản lý context và các repository. Read gọi truy vấn trong phạm vi hiện hành. Write mở giao dịch cho phần thay đổi. EF theo dõi thực thể được truy vấn, cấp số, kiểm tra updated_at và workspace.revision rồi lưu bản ghi, nhật ký và bộ đếm cùng nhau. Khi có lỗi, giao dịch chưa commit được hoàn tác và context bị bỏ. Lần đọc sau sử dụng context mới.
5. [SqlRepository](../../src/SmartRent.SqlServer/Persistence/SqlRepository.cs) dùng biểu thức EF cho tra cứu, kiểm tra tồn tại và đếm. [KeyQueries](../../src/SmartRent.SqlServer/Persistence/KeyQueries.cs) nhận tiêu chí theo nghiệp vụ, tham số hóa giá trị và chỉ cho sắp xếp theo cột được định nghĩa sẵn. SQL đếm và lấy khóa theo trang trước khi service ánh xạ DTO. Tài sản dùng trực tiếp LINQ với CountAsync, Skip và Take.
6. [FrmChinh.Paging](../../src/SmartRent.WinForms/Shell/FrmChinh.Paging.cs) điều khiển phân trang ở Phòng, Khách thuê, Hợp đồng, Lưu trú, Hóa đơn, Thanh toán, Sổ thu chi, Bảo trì, Tài sản và Nhật ký. Những màn hình dạng danh sách không phân trang như Điện nước và Tính tiền lọc theo kỳ và từ khóa. Bảng tổng hợp theo tháng lọc văn bản bên trong kết quả báo cáo đã tính.

## Vị trí file

| Thư mục | Chức năng |
|---|---|
| Auth, UserAdmin, Settings | Đăng nhập, phiên người dùng, nhân viên, cài đặt |
| Property, Room, Amenity | Cơ sở và bảng giá, phòng, danh mục tiện nghi |
| Tenant, Contract, Occupancy | Khách, hợp đồng, nhận phòng, chuyển phòng và trả phòng |
| Utility, Billing, Invoice, Payment | Chỉ số, tính tiền, hóa đơn và thanh toán |
| Cash, Deposit, Report, Dashboard | Sổ thu chi, tiền cọc, báo cáo, tổng quan |
| Asset, Ticket, Notification, Audit | Tài sản, bảo trì, thông báo, nhật ký |
| Shell, Shared, Persistence | Form chính, ánh xạ DTO, hạ tầng lưu trữ |

Mỗi form có file Designer cùng thư mục. Các nghiệp vụ dùng chung một form giữ chung trình chỉnh sửa. Hợp đồng và nhận phòng cùng dùng FrmNhanPhong. Tiện nghi là danh mục và thuộc tính của phòng, được lưu trong các trường JSON hiện có của rooms.

## Phạm vi và giới hạn

- Schema v1 được giữ nguyên. Báo cáo đọc các view v_invoice_items, v_invoice_balances, v_payment_allocations và v_contract_versions có trong Schema.sql. Không chạy lại InsertData.sql trên database đang sử dụng.
- Truy vấn tài chính tổng hợp theo kỳ và phòng ở SQL. Các quy tắc như ngày lưu trú, công thức tính tiền, trạng thái và định dạng DTO chạy bằng C# trên kết quả liên quan. Một số thao tác tra cứu liên kết còn thực hiện nhiều truy vấn theo từng đối tượng.
- Kiểm tra xung đột áp dụng từ lúc service đọc dữ liệu trong lần gọi hiện tại. Form giữ lâu không có khóa độc quyền. Nên tải lại trước khi chỉnh sửa dữ liệu đã thay đổi ở một cửa sổ khác.
- Ứng dụng giữ cơ chế đăng nhập demo dùng mật khẩu chung. Thay đổi lưu trữ không bổ sung xác thực thực tế, gửi email hoặc kết nối AI thật.

## Kiểm thử từ thư mục solution

~~~powershell
dotnet build SmartRent.sln
dotnet test SmartRent.sln --no-build
dotnet run --project src/SmartRent.WinForms --no-build -- --sql-smoke
dotnet run --project src/SmartRent.WinForms --no-build -- --smoke
~~~

Chạy lần lượt hai lệnh smoke vì chúng dùng chung file kết quả trong cùng cấu hình build. Bài SQL tạo database SmartRent_Test_ kèm GUID trên SQL Express cục bộ, tự xóa đúng database thử khi kết thúc. Cần quyền tạo và xóa database thử. Bài kiểm tra bộ nhớ chỉ dùng dữ liệu mẫu. Xem smoke/result.txt bên cạnh file thực thi.
