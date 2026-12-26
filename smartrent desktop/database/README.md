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

Nếu muốn tự nạp mẫu, tạo một database mới, chọn đúng database đó và chạy **Schema.sql** rồi **InsertData.sql** trước khi mở ứng dụng. Script kiểm tra 23 bảng dữ liệu mẫu (bảng ảnh `room_photos` để trống) và từ chối nạp chồng nếu đã có dữ liệu. Khi dùng tên khác, đặt biến môi trường SMARTRENT_SQLSERVER trỏ đến database tương ứng. Các view và trigger đã nằm trong Schema.sql.

## Khởi tạo trên máy khác

Cài .NET 10, SQL Server Express và chạy lệnh từ thư mục chứa solution. Lệnh đầu tạo database nếu thiếu, tạo bảng và sinh dữ liệu khi database chưa có bảng. Không chạy script tạo bảng trên database đã có dữ liệu.

```powershell
dotnet run --project src/SmartRent.WinForms -- --init-db
dotnet run --project src/SmartRent.WinForms
```

Có thể bỏ qua lệnh đầu vì ứng dụng tự khởi tạo. Chỉ cần quyền tạo database khi database chưa tồn tại. Để dùng instance khác, đặt biến môi trường `SMARTRENT_SQLSERVER` cho tiến trình WinForms với chuỗi kết nối đến database riêng của SmartRent. Tài khoản Windows cần quyền đọc, ghi và tạo schema lúc khởi tạo. [Schema.sql](Schema.sql) là bản DDL tham khảo do EF Core tạo, không bao gồm dữ liệu. [Views.sql](Views.sql) định nghĩa các view được cài khi khởi tạo.

## Dữ liệu phòng cho website

Website chỉ cần đọc hai view. Cả hai đều bỏ phòng **Tạm ẩn** và cơ sở ngừng hoạt động, không chứa thông tin khách thuê.

| View | Nội dung |
| --- | --- |
| `v_website_rooms` | Mã, tên, cơ sở, địa chỉ, tầng, loại, diện tích, sức chứa, giá, cọc, mô tả, tiện nghi (JSON), `is_available`, `cover_photo_id`, `photo_count` |
| `v_website_room_photos` | `thumbnail` (ảnh nhỏ cho danh sách), `content` (ảnh đầy đủ), `content_type`, `is_cover`, `sort_order` |

```sql
-- Danh sách phòng còn trống
SELECT * FROM dbo.v_website_rooms WHERE is_available = 1 ORDER BY monthly_rent;
-- Các ảnh của một phòng, chưa lấy dữ liệu ảnh
SELECT photo_id, is_cover, width, height FROM dbo.v_website_room_photos
WHERE room_id = @id ORDER BY is_cover DESC, sort_order;
-- Dữ liệu của một ảnh
SELECT content_type, content FROM dbo.v_website_room_photos WHERE photo_id = @photoId;
```

Backend của website nên có một địa chỉ trả ảnh, ví dụ `/api/photos/{id}`, gửi `content` với kiểu `content_type`. Trang web dùng địa chỉ đó trong thẻ `<img>`. Không đưa chuỗi kết nối SQL Server vào mã chạy trên trình duyệt. Tài khoản SQL của website chỉ cần quyền SELECT trên hai view này.

## Sao lưu và khôi phục

**Cài đặt → Sao lưu dữ liệu** chạy `BACKUP DATABASE` với `COPY_ONLY, CHECKSUM`. Tệp nằm trên máy cài SQL Server. Để trống thư mục thì dùng thư mục Backup mặc định của SQL Server. Nếu chọn thư mục riêng, dịch vụ SQL Server phải có quyền ghi vào đó.

Để khôi phục, đóng SmartRent, mở SSMS, nhấp phải **Databases → Restore Database**, chọn **Device** và trỏ tới tệp `.bak`. Khôi phục đè lên database đang dùng sẽ mất các thay đổi sau lúc sao lưu.

Nếu Chủ sở hữu quên mật khẩu mà email không gửi được, chạy lệnh dưới đây trong SSMS để đưa tài khoản về mật khẩu mẫu `demo123`, rồi đăng nhập và đổi ngay:

```sql
UPDATE dbo.users SET password_hash = N'', failed_login_attempts = 0, locked_until = NULL
WHERE email = N'owner@smartrent.test';
```

## Cách lưu và kiểm thử

- WinForms đăng ký `AddSmartRentSql`. `SqlStore.Initialize` kiểm tra phiên bản workspace và chỉ tạo schema, view, trigger, dữ liệu mẫu khi database trống. Nếu database có bảng nhưng thiếu workspace, hãy kiểm tra kết nối và dữ liệu trước khi mở lại.
- Mỗi lần gọi service tạo một phạm vi EF Core riêng. Khi nhấn **F5**, giao diện đọc lại dữ liệu từ SQL Server. Khi lưu, EF Core kiểm tra phiên bản và ghi các thay đổi, bộ đếm cùng nhật ký trong một giao dịch. Nếu có xung đột, tải lại và kiểm tra trước khi sửa tiếp. Xem [kiến trúc SQL](../docs/WinForms/SQL.md).
- Các bảng dùng giờ cục bộ, kiểu `datetime2`. Thời gian tạo dữ liệu mẫu có thể được đặt theo ngày nghiệp vụ lịch sử. Trigger duy trì `updated_at` khi sửa trực tiếp bằng SQL. Thao tác xem, lọc, chọn dòng không cập nhật bản ghi. Đăng nhập có ghi thời gian và nhật ký.
- Thực thể chính có bảng riêng. Danh sách lồng như dòng hóa đơn, phân bổ phiếu thu, phiên bản hợp đồng lưu JSON. Truy vấn trực tiếp qua `v_invoice_items`, `v_payment_allocations`, `v_contract_versions`. Xem thêm `v_room_list`, `v_invoice_balances`, `v_latest_changes`.
- `dotnet run --project src/SmartRent.WinForms -- --sql-smoke` tạo một database thử với tên ngẫu nhiên trên SQL Express cục bộ và xóa chính database đó khi kết thúc. Kết quả nằm ở `smoke/result.txt` bên cạnh file thực thi. `--smoke` tiếp tục dùng dữ liệu trong bộ nhớ.

