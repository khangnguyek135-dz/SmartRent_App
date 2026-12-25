# Backend SmartRent cho KAN-12, KAN-18, KAN-19 và KAN-25

Mã chạy trên nhánh HuyKhang nằm trong [các service C#](../../src/SmartRent.Core/Services), [thao tác tài chính](../../src/SmartRent.WinForms/FrmChinh.Finance.cs) và [cài đặt WinForms](../../src/SmartRent.WinForms/FrmChinh.Settings.cs). Xem [hướng dẫn chạy và kiểm thử](../../README.md). Các file TXT và HTML là bản lưu tham khảo, không tự cập nhật khi mã nguồn thay đổi.

Các bản trích dưới đây lấy từ commit `4c7e3ac`. Các liên kết C# mở đúng phiên bản gốc vì nhánh HuyKhang dùng cấu trúc thư mục khác. Ứng dụng không biên dịch các file trong thư mục này.

| Task | Bản trích | Mã nguồn trong dự án |
| --- | --- | --- |
| KAN-12 · Hóa đơn và thanh toán | [KAN-12.txt](KAN-12.txt) | [Lập hóa đơn](https://github.com/khangnguyek135-dz/SmartRent_App/blob/4c7e3acb24803774d057d76627a29c8275d605f3/smartrent%20desktop/src/SmartRent.Core/Billing/BillingService.cs), [hóa đơn và công nợ](https://github.com/khangnguyek135-dz/SmartRent_App/blob/4c7e3acb24803774d057d76627a29c8275d605f3/smartrent%20desktop/src/SmartRent.Core/Invoice/InvoiceService.cs), [thanh toán](https://github.com/khangnguyek135-dz/SmartRent_App/blob/4c7e3acb24803774d057d76627a29c8275d605f3/smartrent%20desktop/src/SmartRent.Core/Payment/PaymentService.cs) |
| KAN-18 · Đăng xuất và giao diện | [KAN-18.txt](KAN-18.txt) | [Đăng xuất](https://github.com/khangnguyek135-dz/SmartRent_App/blob/4c7e3acb24803774d057d76627a29c8275d605f3/smartrent%20desktop/src/SmartRent.Core/Auth/AuthService.cs), [lưu cấu hình giao diện](https://github.com/khangnguyek135-dz/SmartRent_App/blob/4c7e3acb24803774d057d76627a29c8275d605f3/smartrent%20desktop/src/SmartRent.Core/Settings/SettingsService.cs) |
| KAN-19 · Điện nước, tiền cọc và thanh toán | [KAN-19.txt](KAN-19.txt) | [Điện nước](https://github.com/khangnguyek135-dz/SmartRent_App/blob/4c7e3acb24803774d057d76627a29c8275d605f3/smartrent%20desktop/src/SmartRent.Core/Utility/UtilityService.cs), [tiền cọc](https://github.com/khangnguyek135-dz/SmartRent_App/blob/4c7e3acb24803774d057d76627a29c8275d605f3/smartrent%20desktop/src/SmartRent.Core/Deposit/DepositService.cs), [thanh toán](https://github.com/khangnguyek135-dz/SmartRent_App/blob/4c7e3acb24803774d057d76627a29c8275d605f3/smartrent%20desktop/src/SmartRent.Core/Payment/PaymentService.cs) |
| KAN-25 · Cài đặt | [KAN-25.txt](KAN-25.txt) | [Cài đặt](https://github.com/khangnguyek135-dz/SmartRent_App/blob/4c7e3acb24803774d057d76627a29c8275d605f3/smartrent%20desktop/src/SmartRent.Core/Settings/SettingsService.cs), [cấu trúc dữ liệu](https://github.com/khangnguyek135-dz/SmartRent_App/blob/4c7e3acb24803774d057d76627a29c8275d605f3/smartrent%20desktop/src/SmartRent.Core/Settings/SettingsModels.cs) |

## Sao chép code

Mở [Copy-Backend.html](Copy-Backend.html) từ bản clone trên máy trong trình duyệt. Chọn task, file và hàm, rồi bấm **Copy hàm** hoặc **Copy cả file .cs**. Giữ bốn file TXT cạnh file HTML để mở được các bản trích từ trang này.

KAN-12 và KAN-19 dùng chung `PaymentService`. KAN-18 và KAN-25 dùng chung `SettingsService`. Mỗi lớp chỉ cần một bản trong project.
