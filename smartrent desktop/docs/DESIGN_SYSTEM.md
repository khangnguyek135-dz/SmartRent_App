# SmartRent Desktop — Design System

Phong cách: **Premium Enterprise SaaS + Windows 11 Fluent**. Nền tảng: WPF + WPF UI 4.3 (lepoco). Mọi màu phụ thuộc theme dùng `DynamicResource` để đổi Light/Dark lúc chạy.

## 1. Token màu (`Themes/Colors.Light.xaml`, `Themes/Colors.Dark.xaml`)

| Token | Light | Dark | Dùng cho |
|---|---|---|---|
| `Brush.Primary` | #2563EB | #3B82F6 | Nút chính, mục menu đang chọn, liên kết |
| `Brush.PrimaryHover` | #1D4ED8 | #60A5FA | Hover nút chính |
| `Brush.Secondary` | #7C3AED | #8B5CF6 | Điểm nhấn tím, đường chênh lệch |
| `Brush.Accent` | #06B6D4 | #22D3EE | Đường “đã thu”, AI |
| `Brush.Background` | #F8FAFC | #0B1120 | Nền cửa sổ |
| `Brush.BackgroundSecondary` | #EFF6FF | #0F172A | Nền phụ |
| `Brush.Surface` | #FFFFFF | #121B2D | Card, hộp thoại |
| `Brush.TextPrimary` | #0F172A | #E8EDF5 | Chữ chính |
| `Brush.TextSecondary` | #64748B | #9AA8BD | Chữ phụ |
| `Brush.Border` | #E2E8F0 | #223049 | Viền |
| `Brush.Success` | #16A34A | #22C55E | Thành công |
| `Brush.Warning` | #F59E0B | #F59E0B | Cảnh báo |
| `Brush.Danger` | #DC2626 | #EF4444 | Lỗi/nguy hiểm |

**Tone** (badge, icon tile, toast): `Brush.Tone.{Neutral|Primary|Success|Warning|Danger|Info|Purple}.{Text|Soft|Solid}` — ánh xạ từ `StatusTone` (Core) qua `StatusMapper` duy nhất.

**Gradient** (dùng tiết chế): `Brush.Brand` (xanh→tím: logo, nút AI, avatar mặc định), `Brush.Ai` (tím→xanh→cyan), `Brush.PageBackground` (nền trang rất nhạt), `Brush.BrandSoft`.

**Bóng đổ**: `Shadow.Sm` (card), `Shadow.Md` (hover/toast), `Shadow.Lg` (hộp thoại). Danh sách dài dùng `Card.Flat` (không bóng) để nhẹ GPU.

## 2. Typography (`Themes/Typography.xaml`)

Font: **Segoe UI Variable Text / Display** (có sẵn trên Windows 11, hỗ trợ tiếng Việt đầy đủ), fallback Segoe UI. Inter/Be Vietnam Pro (OFL) có thể nhúng sau vào `Assets/Fonts` và thay `Font.Body`/`Font.Display`.

| Style | Cỡ | Độ đậm | Dùng cho |
|---|---|---|---|
| `Text.PageTitle` | 26 | SemiBold (Display) | Tiêu đề trang |
| `Text.Kpi` | 28 | SemiBold, số tabular | Giá trị KPI |
| `Text.SectionTitle` | 18 | SemiBold | Tiêu đề khu vực, hộp thoại |
| `Text.CardTitle` | 15 | SemiBold | Tiêu đề card |
| `Text.Body` / `Text.BodyStrong` | 14 | Regular / SemiBold | Nội dung |
| `Text.Secondary` | 13 | Regular | Mô tả |
| `Text.Caption` / `Text.Muted` | 12 | Regular | Chú thích |
| `Text.Overline` | 11 | SemiBold | Nhãn nhóm |
| `Text.Money` / `Text.MoneyStrong` | 14 | số tabular, căn phải | Tiền |

## 3. Khoảng cách & bo góc (`Themes/Spacing.xaml`)

Lưới 4 px. `Page.Padding` 28/22/28/28 · `Card.Padding` 20 · `Field.Margin` 0/0/0/18 (chừa chỗ thông điệp lỗi) · Bo góc: card 14, nút 10, input 6, pill 999 · Sidebar 264 px (thu gọn 76 px) · Topbar 64 px · Control 38 px (nhỏ 32 px).

## 4. Thành phần (đường dẫn trong `src/SmartRent.Desktop`)

| Thành phần | Vị trí | Ghi chú |
|---|---|---|
| AppShell / AppSidebar / AppTopbar / Breadcrumb / NavigationMenuItem | `Features/Shell/ShellView.xaml` | Sidebar nhóm, thu gọn (Ctrl+B), tự thu gọn < 1180 px; badge; breadcrumb bấm được |
| PageHeader, SectionHeader, ChartCard, StatCard, InfoRow (DetailPanel), Avatar, FormField | `Components/Common/DisplayComponents.cs` + `Themes/Components.xaml` | Lookless control, template trong theme |
| StatusBadge | `Components/Common/StatusBadge.cs` | Gán `Status` bằng bất kỳ enum trạng thái → nhãn/màu từ `StatusMapper` |
| StateView, EmptyState, Loading skeleton, ErrorState | `Components/Common/StateView.cs`, `EmptyState.cs`, `Themes/Controls.xaml` | Loading/Loaded/Empty/NoResults/Error; skeleton Table/Cards/Dashboard/Detail |
| ResponsiveGrid | `Components/Common/ResponsiveGrid.cs` | Tự chia cột theo bề rộng; `Span`; `BalanceColumns` tránh thẻ lẻ |
| PrimaryButton/Secondary/Ghost/Soft/Danger/DangerGhost/Gradient/Icon/Link | `Themes/Buttons.xaml` | `c:Ux.Icon` để gắn icon; biến thể `.Small` |
| Segmented control, Chip lọc | `Themes/Buttons.xaml` (`Segment.*`, `Chip`) | |
| SearchBox | `Themes/StyleOverrides.cs` (khóa `SearchBox`) | Debounce trong ViewModel |
| MonthYearPicker, DateRangePicker | `Components/Forms/*.xaml` | Kỳ là kiểu `BillingMonth` riêng |
| CurrencyInput, PercentageInput | `Components/Forms/NumericInputs.cs` | decimal, phân cách nghìn khi gõ, giữ con trỏ |
| DataTable (style DataGrid) | `Themes/Tables.xaml` | Ảo hóa hàng, header sắp xếp, `.Compact`, `.Editable` |
| Pagination | `Components/Tables/Pagination.xaml` + `ViewModels/PagingState.cs` | 10/20/50/100, trang hiển thị từ 1 |
| ConfirmDialog (có/không lý do), AlertDialog, UnsavedChangesDialog | `Services/DialogService.cs` + `Features/Common/DialogViews.xaml` | Overlay trong cửa sổ, Esc đóng, không đóng khi đang xử lý |
| ToastNotification | `Services/ToastService.cs` + `MainWindow.xaml` | Góc phải dưới, tự ẩn, lỗi giữ lâu hơn |
| ActivityTimeline / TimelineItem / AuditTimeline | `Themes/Components.xaml` (`Template.TimelineItem`) | Dữ liệu `ActivityItem` |
| Tabs gạch chân | `Themes/Controls.xaml` (`Tabs.Underline`) | Trang chi tiết |
| SideDrawer, ImageUploader, ImageGallery | `Services/DrawerService.cs`, `Components/Media/*` | Drawer xem nhanh phòng; tải ảnh/xem ảnh lớn |
| Bảng nhập liệu kiểu bảng tính | `Behaviors/UiBehaviors.cs` (`EnterMovesFocus`, `SelectAllOnFocusBehavior`) | Enter/Shift+Enter chuyển ô; ô đổi tô vàng, ô sai viền đỏ, ô khóa hiển thị chỉ đọc |
| Thanh lưu dính đáy (`Form.Footer`) | `Themes/Cards.xaml` | Hiện khi có thay đổi chưa lưu / có lựa chọn hàng loạt |
| PrintPreview | `Components/PrintHelper.cs` + mẫu `InvoicePrintDialogViewModel` | Nền giấy trắng cả ở Dark Mode; in qua hộp thoại in Windows |
| Lưu tệp | `Services/FileSaveService.cs` | CSV UTF-8 có BOM (Excel đọc đúng tiếng Việt), JSON cấu hình |
| AIChatPanel / trang AI | `Features/Ai/AiChatView.xaml` | Dùng chung cho panel phải và trang AI; card kết quả, đề xuất cần xác nhận, gợi ý tiếp theo |
| Danh sách nhóm cài đặt | `Features/Settings/SettingsView.xaml` | Cột trái 12 nhóm, nội dung phải, lưu theo nhóm |

## 5. Quy tắc

1. Không viết style riêng cho Button/TextBox/Border/DataGrid trong từng màn hình — dùng style dùng chung.
2. Trạng thái luôn hiển thị qua `StatusBadge`/`StatusMapper` — không tự đặt nhãn.
3. Nút chỉ có icon phải có `ToolTip`. Mọi thao tác nguy hiểm dùng `ConfirmDialog` (tone Danger), thao tác tài chính/hủy yêu cầu lý do.
4. Tiền hiển thị bằng converter `Money` (định dạng vi-VN, ký hiệu ₫), căn phải trong bảng. Số trong binding (`StringFormat`) dùng ngôn ngữ vi-VN đặt toàn cục khi khởi động (2.575, không phải 2,575).
5. Icon WPF UI: **chỉ dùng mã ≤ 0xFFFF** (SymbolIcon không vẽ được ký tự ngoài BMP, ví dụ `Door24`). Dùng `DoorTag24` cho phòng.
6. Converter khai báo trong `Themes/Converters.xaml`; style kế thừa WPF UI tạo bằng code trong `Themes/StyleOverrides.cs`.
7. Kiểm tra mỗi màn hình ở 1366×768, 1920×1080, 1024×640 và Dark Mode bằng `SmartRent.exe --capture <thư mục> [--dark]`.
8. Run có `StringFormat` với giá trị có thể null phải đặt `TargetNullValue=''` để không hiện dấu phân cách thừa.
9. Nút trong bảng/thẻ có nội dung nhiều dòng phải đặt `Height="Auto"` (style nút có chiều cao cố định).
