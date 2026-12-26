# SmartRent Desktop

Ứng dụng quản lý cho thuê phòng bằng C# / .NET 10, WinForms và AntdUI 2.4.24. Mở `SmartRent.sln` trong Visual Studio và chọn **SmartRent.WinForms** làm Startup Project.

## Chạy trên Windows

```powershell
dotnet build SmartRent.sln
dotnet run --project src/SmartRent.WinForms
dotnet test tests/SmartRent.Core.Tests
dotnet run --project src/SmartRent.WinForms -- --sql-smoke
```

Chọn tài khoản mẫu trên form đăng nhập. WinForms dùng **SQL Server Express** tại `.\SQLEXPRESS`, database `SmartRent`, với xác thực Windows. Ứng dụng chỉ sinh dữ liệu mẫu khi tạo bảng trong database trống. Mỗi lần mở màn hình hoặc nhấn F5, service truy vấn SQL Server. Xem [hướng dẫn kết nối](database/README.md) và [truy vấn theo dõi](database/Observe.sql). Cổng thanh toán và AI vẫn mô phỏng.

## Tài khoản

Form đăng nhập có nút **Đăng ký** và **Quên mật khẩu**. Tài khoản tự đăng ký luôn ở trạng thái chờ duyệt. Chủ sở hữu hoặc Quản trị viên mở **Nhân viên**, chọn tài khoản, gán cơ sở rồi nhấn **Duyệt tài khoản**. Chỉ Chủ sở hữu duyệt được Quản trị viên. Quản lý và Nhân viên phải có ít nhất một cơ sở, vì danh sách cơ sở trống nghĩa là xem được mọi cơ sở. Nhập sai mật khẩu 5 lần sẽ bị khóa 15 phút.

Người đang đăng nhập tự đổi mật khẩu ở **Cài đặt → Đổi mật khẩu**. Tài khoản đã đổi thì form đăng nhập không điền sẵn mật khẩu mẫu nữa. Khi nhân viên quên mật khẩu, mở **Nhân viên**, chọn tài khoản rồi nhấn **Đặt lại mật khẩu**. Chỉ Chủ sở hữu đặt lại được cho Quản trị viên.

Nút **Quên mật khẩu** gửi mã xác nhận qua email nếu đã bật [gửi email](#gửi-email-smtp). Khi chưa bật, mã hiện ngay trên màn hình, nên bất kỳ ai biết email đều đặt lại được mật khẩu. Hãy bật gửi email trước khi dùng với dữ liệu thật.

Khi mở database cũ, ứng dụng tự thêm các cột tài khoản còn thiếu vào bảng `users`.

Trang **Nhân viên** có nút **Tạo tài khoản** để tạo tài khoản đăng nhập được ngay, gán luôn chức vụ và cơ sở. Với tài khoản đã có, nhấn **Gán chức vụ** trên dòng hoặc mũi tên ở ô chức vụ.

## Địa chỉ hành chính

Mọi ô địa chỉ đều chọn theo **Tỉnh/Thành phố → Phường/Xã → Số nhà, đường**, theo đơn vị hành chính hai cấp áp dụng từ 01/07/2025. Gõ vài chữ, có dấu hoặc không dấu, để tìm. Ứng dụng lấy danh mục từ [AddressKit](https://production.cas.so/address-kit/latest/provinces), dự phòng [Provinces Open API](https://provinces.open-api.vn/), mỗi tuần một lần rồi lưu trên máy. Mất mạng thì dùng bản đã lưu hoặc bản đi kèm. Có thể tải lại ngay ở **Cài đặt**. Địa chỉ cũ chưa khớp danh mục được giữ nguyên ở ô số nhà cho đến khi chọn lại.

Mã nằm ở [AddressDirectory](src/SmartRent.Core/Address/AddressDirectory.cs) và [AddressPicker](src/SmartRent.WinForms/Controls/AddressPicker.cs).

## Ảnh phòng

Ở trang **Phòng cho thuê**, chọn phòng rồi nhấn **Ảnh phòng**, hoặc mở **Sửa** và nhấn **Ảnh phòng** trong form. Chọn được nhiều tệp JPG, PNG hoặc BMP cùng lúc, tối đa 12 ảnh mỗi phòng. Ảnh đầu tiên là ảnh bìa, có thể đổi bằng **Đặt làm ảnh bìa**. Mỗi thao tác được lưu ngay. Phòng mới cần lưu trước rồi mới thêm ảnh.

Ứng dụng xoay ảnh đúng chiều, thu nhỏ còn tối đa 1600 px, tạo thêm ảnh nhỏ 480 px rồi lưu vào bảng `room_photos`. Website đọc qua hai view, xem [cách lấy phòng và ảnh cho website](database/README.md#dữ-liệu-phòng-cho-website).

## Hóa đơn, điện nước và cài đặt

Mở **Cài đặt**, chọn một dòng và nhấn **Sửa** hoặc F2. **Giao diện cá nhân** lưu chế độ sáng, tối hoặc theo hệ thống và ngôn ngữ Việt/Anh theo tài khoản. Các tài khoản có quyền quản lý cài đặt có thể sửa thông tin đơn vị, thời hạn trả tiền, giá điện nước mặc định cho cơ sở mới, thông báo và lịch nhắc. Lịch nhắc chỉ lưu cấu hình. Một số thông báo nghiệp vụ và màn hình khác vẫn dùng tiếng Việt kể cả khi chọn English.

Mỗi dòng có một nút cho việc nên làm tiếp theo, mũi tên bên cạnh mở mọi thao tác khác. Nhấp chuột phải vào dòng cũng mở danh sách đó. Cửa sổ hẹp thì các cột phụ tự ẩn. Mũi tên ở ô trạng thái đổi trạng thái ngay trên dòng. Các lệnh hiển thị tùy theo quyền của tài khoản và trạng thái dữ liệu. Ở **Điện nước** và **Tính tiền phòng**, đánh dấu ô đầu dòng để làm nhiều phòng một lượt.

| Màn hình | Cách dùng |
| --- | --- |
| Phòng cho thuê | Xem khách đang ở ngay trên bảng. Đổi giữa **Còn trống**, **Đang thuê**, **Đã đặt cọc**, **Bảo trì**, **Tạm ẩn**. **Làm trống** mở form trả phòng để quyết toán. |
| Khách thuê | **Chi tiết** gồm thông tin khách, phòng đang ở, hợp đồng, hóa đơn và phiếu thu. |
| Tính tiền phòng | **Xem và lập** hiện tiền nhà, số điện nước cũ, mới, đã dùng và các phí. Thêm khoản phát sinh nếu cần rồi mới nhấn xác nhận tạo hóa đơn. |
| Hóa đơn | Ba trạng thái **Chưa thanh toán**, **Đã thanh toán**, **Đã hủy**. Chuyển sang đã thanh toán sẽ mở form thu tiền. Chuyển ngược lại sẽ hủy phiếu thu kèm lý do. Điều chỉnh tăng hoặc giảm cũng cần lý do. |
| Lịch sử thu tiền | Hủy phiếu thu kèm lý do. Khi thu tiền, hãy kiểm tra lại trước khi xác nhận giao dịch có dấu hiệu trùng. |
| Tiền cọc | Xem lịch sử của đợt lưu trú và chọn giao dịch cần hủy. Không hủy riêng khoản chuyển cọc giữa các phòng. |
| Điện nước | Lọc phòng thiếu chỉ số, ghi nhiều phòng trong một bảng, xác nhận rồi lập hóa đơn. Chỉ số là số nguyên. Chốt hoặc mở lại kỳ áp dụng cho **toàn bộ cơ sở**. |

Kiểm tra riêng bố cục của mọi form và trang (chữ bị cắt, ô đè nhau, ô nằm ngoài khung) bằng `--smoke-forms`, thêm `--english` để kiểm tra nền tối và tiếng Anh. Ảnh chụp nằm trong thư mục `smoke` cạnh tệp chạy.

Kiểm tra giao diện bằng `dotnet run --project src/SmartRent.WinForms -- --smoke`. Tùy chọn `--sql-smoke` kiểm tra thêm việc lưu dữ liệu trên database tạm riêng trong SQL Express và cần quyền tạo database. Thêm `--pages` để chỉ chạy phần thao tác trên các trang, hoặc `--skip-pages` để bỏ phần đó.

## Gửi email (SMTP)

Mở **Cài đặt → Email (SMTP)**. Với Gmail:

1. Bật xác minh 2 bước trong tài khoản Google, rồi tạo một **mật khẩu ứng dụng**.
2. Giữ máy chủ `smtp.gmail.com`, STARTTLS, cổng 587. Nhập địa chỉ Gmail vào **Tên đăng nhập** và dán mật khẩu ứng dụng vào **Mật khẩu**.
3. Nhấn **Gửi thử**. Nhận được thư thì chọn **Bật gửi email** và nhấn **Lưu**.

Cấu hình lưu trong database, riêng mật khẩu được Windows mã hóa và lưu trên từng máy ở `%LOCALAPPDATA%\SmartRent`. Máy khác dùng chung database phải nhập mật khẩu một lần. Hiện email chỉ dùng cho thư gửi thử và mã quên mật khẩu, lịch nhắc nợ chưa tự gửi thư.

Mã nằm ở [MailService](src/SmartRent.Core/Mail/MailService.cs) và [MailSecrets](src/SmartRent.WinForms/Settings/MailSecrets.cs).

## Sao lưu dữ liệu

**Cài đặt → Sao lưu dữ liệu** tạo tệp `.bak` chứa toàn bộ database. Xem [cách khôi phục](database/README.md#sao-lưu-và-khôi-phục).

## Tổng quan và dữ liệu mẫu

Màn hình Tổng quan có 8 chỉ số so với kỳ trước, biểu đồ doanh thu và số đã thu theo 12 kỳ hóa đơn, dòng tiền thu và chi trong 6 tháng và tình trạng phòng hiện tại. Chọn cơ sở hoặc đổi tháng để xem số liệu khác, rê chuột lên biểu đồ để đọc giá trị. Cuộn xuống để xem hiệu quả từng cơ sở, việc cần xử lý và hóa đơn quá hạn. Nhấp đúp vào một việc để mở màn hình tương ứng. Dữ liệu giới hạn theo cơ sở của tài khoản đăng nhập.

Màn hình Hợp đồng lọc theo trạng thái, kèm số lượng từng nhóm. Nhấp đúp để xem điều khoản, các phiên bản, hóa đơn, lịch sử và tệp đính kèm. Bản nháp có thể sửa, ký hoặc hủy. Hợp đồng đã ký thay đổi bằng gia hạn, phụ lục, đổi giá hoặc **Kết thúc hợp đồng**, mỗi lần tạo một phiên bản mới. Ký nhầm hoặc kết thúc nhầm thì chọn **Đưa về bản nháp** hoặc **Mở lại hợp đồng** kèm lý do. Kết thúc hợp đồng không phải trả phòng. Khách đang ở mà chưa có hợp đồng nằm trong bộ lọc riêng, nhấp đúp để lập hợp đồng. Tệp đính kèm chỉ lưu đường dẫn trên máy đã thêm.

**Xem PDF** mở bản hợp đồng thuê đầy đủ, có chỗ ký cho hai bên. Thanh phía trên báo thông tin còn thiếu, kèm nút để điền ngay. Mục chưa điền được chừa dòng chấm trên bản in. Nhấn **Tải file PDF** để lưu và in. Mẫu soạn theo Luật Nhà ở 2023 và Bộ luật Dân sự 2015. Hãy nhờ người có chuyên môn đọc lại trước khi dùng thật. Nội dung nằm ở [ContractDocument](src/SmartRent.Core/Contract/ContractDocument.cs) và [ContractPdf](src/SmartRent.WinForms/Contract/ContractPdf.cs). PDF dùng thư viện QuestPDF với giấy phép Community.

Màn hình Thông báo tự tạo nhắc việc từ dữ liệu: hóa đơn quá hạn, hợp đồng sắp hết hạn, ticket mới, sự cố khẩn, công tơ chưa nhập, tài sản đến lịch bảo trì và thanh toán mới. Ứng dụng quét khi đăng nhập, khi mở trang, sau khi lưu và mỗi 5 phút. Nhắc việc đã giải quyết tự chuyển sang đã xử lý. Nút chuông hiện số chưa đọc; nhấp đúp một thông báo để mở đúng hồ sơ.

Mở **database** trong Solution Explorer để xem [các lệnh INSERT](database/InsertData.sql). Chỉ chạy file này khi tự nạp mẫu vào database trống đã tạo bảng.

## Bảng giá, sổ thu chi và báo cáo

- **Cơ sở → Chi tiết** mở [bảng giá](docs/WinForms/FrmBangGia.png). Chọn phiên bản để xem, nhập giá và ngày hiệu lực rồi nhấn **Thêm bảng giá mới**. Hóa đơn đã lập được giữ nguyên.
- **Phòng cho thuê → Sửa → Giá theo cơ sở** mở [đơn giá phòng](docs/WinForms/GiaPhong.png). Bỏ chọn tự động để nhập giá riêng, nhấn **Áp dụng cho phòng** rồi **Lưu** ở form phòng. Để trở về giá cơ sở, mở **Giá riêng** và bật lại tùy chọn tự động.
- [Sổ thu chi](docs/WinForms/dgvThuChi1366.png) lọc theo cơ sở, loại và danh mục. Dùng nút **Sửa** trên dòng hoặc F2 để [sửa phiếu](docs/WinForms/SuaPhieu.png). Phiếu hủy chỉ được xem.
- [Báo cáo](docs/WinForms/dgvBaoCao1366.png) dùng kỳ đầu, kỳ cuối và cơ sở cho cả hai biểu đồ và bảng. Các nút 3, 6, 12 tháng tính đến tháng hiện tại. **Năm nay** lấy tháng 1 đến tháng 12. Rê chuột lên từng tháng để xem số liệu. Ô tìm kiếm chỉ lọc dòng trong bảng và CSV.
- Trong Designer, xem **FrmBangGia** và hai tab **Sổ thu chi**, **Báo cáo** của **FrmChinh**. Logic bộ lọc nằm trong `FrmChinh.Filters.cs`. Biểu đồ dùng control `ReportChart`.

## Tìm mã nguồn theo nghiệp vụ

Xem [luồng truy vấn, giao dịch và kiểm thử](docs/WinForms/SQL.md). Thư mục trong ba project dùng chung tên nghiệp vụ. Ví dụ, để sửa phòng, mở [form](src/SmartRent.WinForms/Room/FrmPhong.cs), [service](src/SmartRent.Core/Room/RoomService.cs) và [truy vấn](src/SmartRent.SqlServer/Room/RoomQueries.cs).

Các bảng có phân trang hiển thị tối đa 50 dòng mỗi lần. Gõ từ khóa, chọn bộ lọc hoặc bấm tiêu đề cột để truy vấn lại. Nút **CSV** xuất toàn bộ kết quả phù hợp theo từng trang.

## Sửa giao diện và nối dịch vụ

- Mở `src/SmartRent.WinForms/Room/FrmPhong.cs` bằng View Designer để chỉnh form phòng. Control nằm trong `FrmPhong.Designer.cs`. Mã đọc `txtMaPhong.Text`, `numGiaThue.Value` và gọi `IRoomService` nằm ở `btnLuu_Click` trong `FrmPhong.cs`.
- `FrmChinh.Designer.cs` khai báo các bảng WinForms riêng như `dgvPhong`, `dgvKhachThue`, `dgvHoaDon` và thanh lệnh dùng chung. `FrmChinh.cs` quản lý menu, quyền và phím tắt. `FrmChinh.Data.cs` tải dữ liệu, `FrmChinh.Grid.cs` hiển thị, lọc và xuất CSV. `FrmChinh.Actions.cs` mở form và gọi dịch vụ theo dòng đã chọn. Mỗi dòng giữ DTO gốc trong `DataGridViewRow.Tag`.
- Dùng Ctrl+F để tìm, F5 để tải lại, Insert để thêm và F2 để mở thao tác trên dòng. Nhấp đúp vào hóa đơn quá hạn ở trang tổng quan để xem hóa đơn đó nếu có quyền.
- Ô nhập dùng chung nằm trong `src/SmartRent.WinForms/Controls`: `DateBox` chọn ngày hoặc tháng (`MonthOnly = true`), `SelectBox` danh sách chọn, `NumberBox` ô số, `MemoBox` ô nhiều dòng. Kéo thả được từ Toolbox sau khi build. Dùng các ô này thay cho DateTimePicker, ComboBox và NumericUpDown để giao diện đồng nhất.
- Các form gọi service trong SmartRent.Core. SmartRent.SqlServer lưu thay đổi qua EF Core. Chế độ kiểm thử --smoke dùng bộ nhớ và --sql-smoke dùng database thử riêng.
- Bản WinForms có 20 mục quản lý. Các luồng nâng cao của WPF như sơ đồ phòng, ảnh, phụ lục hợp đồng, in và giao diện tối chưa được chuyển đầy đủ. Các tài liệu WPF cũ được giữ để tham khảo. Tài liệu bản đang chạy nằm trong `docs/WinForms`.

## Bản WPF tham chiếu

Thư mục `src/SmartRent.Desktop` được giữ riêng ngoài solution chính. Để chạy WPF, dùng `dotnet run --project src/SmartRent.Desktop`. Phần dưới đây là hướng dẫn của phiên bản đó.

Ứng dụng Windows quản lý phòng trọ, căn hộ dịch vụ và tài chính cho thuê — **frontend desktop (Demo Mode)**.

> Backend: **chưa triển khai** · Database: **chưa kết nối** · Payment gateway: **chưa tích hợp** · AI model: **chưa tích hợp**.
> Mọi dữ liệu là dữ liệu giả lập trong bộ nhớ, reset khi đóng ứng dụng.

## Yêu cầu

- Windows 10 2004+ / Windows 11
- .NET SDK 10.0 (đã kiểm tra với 10.0.401)

## Chạy

```powershell
dotnet build src/SmartRent.Desktop
dotnet run --project src/SmartRent.Desktop
```

Tài khoản demo (mật khẩu `demo123`): `owner@smartrent.test`, `admin@smartrent.test`, `manager@smartrent.test`, `accountant@smartrent.test`, `staff@smartrent.test` — hoặc bấm thẻ tài khoản trên màn đăng nhập.

## Kiểm thử

```powershell
dotnet test tests/SmartRent.Core.Tests
```

Kiểm tra giao diện tự động (đăng nhập, mở các màn hình, lưu ảnh ở 1366×768, 1920×1080, 1024×640, Light/Dark):

```powershell
src\SmartRent.Desktop\bin\Debug\net10.0-windows10.0.19041.0\SmartRent.exe --capture .\captures
```

Log: `%LOCALAPPDATA%\SmartRent\logs`. Tùy chọn giao diện (theme, sidebar, email ghi nhớ — không lưu mật khẩu): `%LOCALAPPDATA%\SmartRent\preferences.json`.

## Cấu trúc

```
src/SmartRent.Core       Models, Enums, Interfaces, Domain rules, MockData (DemoDataStore, DemoSeeder), Demo services
src/SmartRent.Desktop    WPF: Themes (design system), Components, Features/*, Services (navigation, dialog, toast, theme, session)
tests/SmartRent.Core.Tests  Unit test quy tắc nghiệp vụ & tính nhất quán dữ liệu demo
docs/                    Roadmap, design system, screen map, navigation, mock data, checklist, demo, backend integration
```

Tài liệu nghiệp vụ gốc: `DAC_TA_LUONG_ADMIN_CHO_APP_DESKTOP.md`. Trạng thái chức năng: `docs/FEATURE_CHECKLIST.md`.

