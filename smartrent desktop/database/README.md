# SmartRent trên SQL Server Express

Ứng dụng chính là SmartRent.WinForms. Dịch vụ SQL Server Express trên máy chạy với tên `.\SQLEXPRESS`. Dữ liệu mẫu không chứa tài khoản thật. Đây là môi trường học tập cục bộ, dùng tài khoản demo và phân quyền trong ứng dụng.

## Xem bảng trong Visual Studio

1. Mở `SmartRent.sln` và chọn **View → SQL Server Object Explorer**.
2. Chọn **Add SQL Server**, nhập `.\SQLEXPRESS` và chọn **Windows Authentication**. Nếu chứng chỉ tự ký của SQL Express gây lỗi, chỉ chọn **Trust Server Certificate** cho máy cục bộ này.
3. Mở **Databases → SmartRent → Tables → dbo.rooms → View Data**. Hoặc dùng SSMS với cùng máy chủ và tài khoản Windows.
4. Chạy WinForms, chọn **Phòng cho thuê**, nhấp đúp một dòng, sửa tên phòng rồi **Lưu**. Trong cửa sổ SQL, chạy lại [Observe.sql](Observe.sql) hoặc làm mới View Data. So sánh `created_at` với `updated_at`. Nếu đổi giá, nhập lý do để thấy giá cũ và mới trong `dbo.audit_entries`.
5. Sau khi xóa, tra nhật ký theo mã đối tượng. Sau khi thu tiền, xem `dbo.payments` và `dbo.v_invoice_balances`. Hóa đơn đã phát hành giữ các dòng ban đầu, số còn nợ được tính từ phiếu thu.

## Xem lệnh INSERT trong Visual Studio

Trong Solution Explorer, mở **database → InsertData.sql**. Đây là bộ dữ liệu mẫu độc lập được tạo ngày 16/12/2026. Database SmartRent hiện có đã được WinForms nạp qua EF Core. Dùng **Observe.sql** để xem dữ liệu đang lưu.

Nếu muốn tự nạp mẫu, tạo một database mới, chọn đúng database đó và chạy **Schema.sql** rồi **InsertData.sql** trước khi mở ứng dụng. Script kiểm tra cả 23 bảng và từ chối nạp chồng nếu đã có dữ liệu. Khi dùng tên khác, đặt biến môi trường SMARTRENT_SQLSERVER trỏ đến database tương ứng. Các view và trigger đã nằm trong Schema.sql.

## Khởi tạo trên máy khác

Cài .NET 10, SQL Server Express và chạy lệnh từ thư mục chứa solution. Lệnh đầu tạo database nếu thiếu, tạo bảng trên database trống và sinh dữ liệu khi chưa có workspace. Không chạy script tạo bảng trên database đã có dữ liệu.

```powershell
dotnet run --project src/SmartRent.WinForms -- --init-db
dotnet run --project src/SmartRent.WinForms
```

Có thể bỏ qua lệnh đầu vì ứng dụng tự khởi tạo. Chỉ cần quyền tạo database khi database chưa tồn tại. Để dùng instance khác, đặt biến môi trường `SMARTRENT_SQLSERVER` cho tiến trình WinForms với chuỗi kết nối đến database riêng của SmartRent. Tài khoản Windows cần quyền đọc, ghi và tạo schema lúc khởi tạo. [Schema.sql](Schema.sql) là bản DDL tham khảo do EF Core tạo, không bao gồm dữ liệu. [Views.sql](Views.sql) định nghĩa các view được cài khi khởi tạo.

## Cách lưu và kiểm thử

- `SqlStore` tải dữ liệu từ SQL vào bộ nhớ lúc khởi động. Các service dùng `IDataContext.Write` để lưu thay đổi, số thứ tự và nhật ký trong một giao dịch EF Core. Khi thêm tính năng, không sửa danh sách bên ngoài `Write`. Khi có xung đột phiên, thao tác bị từ chối và dữ liệu được tải lại.
- Dùng một phiên WinForms để nhập liệu. F5 trong app đọc lại bộ nhớ phiên. Nếu sửa trực tiếp bằng SQL, mở lại ứng dụng để nạp thay đổi. Không thêm ID thủ công vì app quản lý bộ đếm. Chỉ các thao tác đã có xử lý lưu mới ghi dữ liệu.
- Các bảng dùng giờ cục bộ, kiểu `datetime2`. Thời gian tạo dữ liệu mẫu có thể được đặt theo ngày nghiệp vụ lịch sử. Trigger duy trì `updated_at` khi sửa trực tiếp bằng SQL. Thao tác xem, lọc, chọn dòng không cập nhật bản ghi. Đăng nhập có ghi thời gian và nhật ký.
- Thực thể chính có bảng riêng. Danh sách lồng như dòng hóa đơn, phân bổ phiếu thu, phiên bản hợp đồng lưu JSON. Truy vấn trực tiếp qua `v_invoice_items`, `v_payment_allocations`, `v_contract_versions`. Xem thêm `v_room_list`, `v_invoice_balances`, `v_latest_changes`.
- `dotnet run --project src/SmartRent.WinForms -- --sql-smoke` tạo một database thử với tên ngẫu nhiên trên SQL Express cục bộ và xóa chính database đó khi kết thúc. Kết quả nằm ở `smoke/result.txt` bên cạnh file thực thi. `--smoke` tiếp tục dùng dữ liệu trong bộ nhớ.

