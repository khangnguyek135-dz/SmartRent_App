using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SmartRent.Core.MockData;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Features.Authentication;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Hosting;

/// <summary>
/// Chế độ kiểm tra giao diện tự động (<c>--capture &lt;thư mục&gt;</c>): đăng nhập demo, mở lần lượt các màn hình
/// ở 1366×768 và 1920×1080, lưu ảnh PNG để rà soát bố cục. Chỉ dùng cho phát triển/kiểm thử.
/// </summary>
public sealed partial class CaptureRunner(Window window, MainWindowViewModel viewModel, StartupOptions options, ILogger logger)
{
    private static readonly (int Width, int Height)[] Sizes = [(1366, 768), (1920, 1080)];
    private int _index;

    public async Task RunAsync()
    {
        var folder = Path.GetFullPath(options.CaptureDirectory!);
        Directory.CreateDirectory(folder);
        window.WindowState = WindowState.Normal;
        window.Left = 0;
        window.Top = 0;

        var services = App.Services;
        LogStyleDiagnostics();
        var login = services.GetRequiredService<LoginViewModel>();
        await WaitUntil(() => !login.IsPreparing, 20000);

        foreach (var size in Sizes) await Shot(folder, "login", size);

        login.Email = "owner@smartrent.test";
        login.Password = DemoSeeder.DemoPassword;
        await login.LoginCommand.ExecuteAsync(null);
        await WaitUntil(() => viewModel.Shell?.Navigation.Current is { State: not ViewState.Loading }, 20000);
        var navigation = viewModel.Shell!.Navigation;

        foreach (var step in Steps.Where(s => options.CaptureOnly.Count == 0 || options.CaptureOnly.Any(o => s.Name.StartsWith(o, StringComparison.OrdinalIgnoreCase))))
        {
            var parameter = step.Parameter is null ? null : await step.Parameter(services);
            await navigation.NavigateAsync(step.Key, parameter, root: true);
            await WaitUntil(() => navigation.Current is { State: not ViewState.Loading, IsRefreshing: false }, 20000);
            if (step.Tab is { } tab) navigation.Current?.GetType().GetProperty("SelectedTab")?.SetValue(navigation.Current, tab);
            if (step.Step is { } wizardStep && navigation.Current is WizardPageViewModel wizard)
            {
                await WaitUntil(() => wizard.State != ViewState.Loading, 10000);
                wizard.CurrentStep = wizardStep;
            }
            foreach (var size in Sizes) await Shot(folder, step.Name, size);
            // Trang dài: chụp thêm phần giữa và cuối trang
            if (step.Scroll && ScrollPage(0.5))
            {
                await Shot(folder, step.Name + "-mid", Sizes[1]);
                ScrollPage(1);
                await Shot(folder, step.Name + "-bottom", Sizes[1]);
                ScrollPage(0);
            }
            if (step.Extra is not null)
            {
                await step.Extra(services);
                await Shot(folder, step.ExtraName ?? step.Name + "-extra", Sizes[0]);
                services.GetRequiredService<IDialogService>().CloseAll();
                viewModel.Shell!.Drawer.Close();
            }
        }
        if (options.CaptureOnly.Count > 0)
        {
            logger.LogInformation("Đã lưu {Count} ảnh chụp vào {Folder}", _index, folder);
            return;
        }

        // Sidebar thu gọn
        await navigation.NavigateAsync(PageKey.Dashboard, root: true);
        await WaitUntil(() => navigation.Current is { State: not ViewState.Loading, IsRefreshing: false }, 20000);
        viewModel.Shell.ToggleSidebarCommand.Execute(null);
        await Shot(folder, "dashboard-sidebar-collapsed", Sizes[0]);
        viewModel.Shell.ToggleSidebarCommand.Execute(null);

        // Hộp thoại xác nhận
        var dialogs = services.GetRequiredService<IDialogService>();
        _ = dialogs.ConfirmWithReasonAsync("Hủy hóa đơn INV-202610-0001", "Hóa đơn sẽ chuyển sang trạng thái Đã hủy và không còn tính vào công nợ.", "Hủy hóa đơn",
            detail: "Thao tác được ghi vào nhật ký kèm lý do. Hóa đơn đã có thanh toán phải hủy giao dịch trước.");
        await Shot(folder, "dialog-confirm-reason", Sizes[0]);
        dialogs.CloseAll();

        // Dark mode
        var theme = services.GetRequiredService<IThemeService>();
        var original = theme.Current;
        theme.Apply(AppTheme.Dark);
        await Task.Delay(400);
        await navigation.NavigateAsync(PageKey.Dashboard, root: true);
        await WaitUntil(() => navigation.Current is { State: not ViewState.Loading, IsRefreshing: false }, 20000);
        foreach (var size in Sizes) await Shot(folder, "dashboard-dark", size);
        theme.Apply(original);

        // Cửa sổ thu nhỏ (kích thước tối thiểu)
        await Shot(folder, "dashboard-min", (1024, 640));
        logger.LogInformation("Đã lưu {Count} ảnh chụp vào {Folder}", _index, folder);
    }

    private async Task Shot(string folder, string name, (int Width, int Height) size)
    {
        window.Width = size.Width;
        window.Height = size.Height;
        await Task.Delay(1600);
        await window.Dispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
        var content = (FrameworkElement)window.Content;
        content.UpdateLayout();
        var dpi = VisualTreeHelper.GetDpi(content);
        var bitmap = new RenderTargetBitmap(
            (int)Math.Ceiling(content.ActualWidth * dpi.DpiScaleX), (int)Math.Ceiling(content.ActualHeight * dpi.DpiScaleY),
            dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        var background = new DrawingVisual();
        using (var dc = background.RenderOpen())
            dc.DrawRectangle(window.Background ?? Brushes.White, null, new Rect(0, 0, content.ActualWidth, content.ActualHeight));
        bitmap.Render(background);
        // Render trực tiếp (VisualBrush bị co giãn theo bounds của nội dung bị cắt).
        bitmap.Render(content);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        var file = Path.Combine(folder, $"{++_index:00}-{name}-{size.Width}x{size.Height}.png");
        await using var stream = File.Create(file);
        encoder.Save(stream);
        logger.LogInformation("Chụp {File}", file);
    }

    /// <summary>Cuộn ScrollViewer có nội dung dài nhất (vùng trang) tới tỉ lệ cho trước.</summary>
    private bool ScrollPage(double fraction)
    {
        var viewers = new List<System.Windows.Controls.ScrollViewer>();
        void Walk(DependencyObject node)
        {
            for (var i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
            {
                var child = VisualTreeHelper.GetChild(node, i);
                if (child is System.Windows.Controls.ScrollViewer sv) viewers.Add(sv);
                Walk(child);
            }
        }
        Walk(window);
        var target = viewers.OrderByDescending(v => v.ScrollableHeight).FirstOrDefault();
        if (target is null || target.ScrollableHeight < 100) return false;
        target.ScrollToVerticalOffset(target.ScrollableHeight * fraction);
        return true;
    }

    /// <summary>Ghi log chuỗi style của các control nhập liệu để phát hiện style bị mất.</summary>
    private void LogStyleDiagnostics()
    {
        foreach (var type in new[] { typeof(System.Windows.Controls.TextBox), typeof(Wpf.Ui.Controls.TextBox), typeof(System.Windows.Controls.ComboBox), typeof(System.Windows.Controls.CheckBox) })
        {
            var style = Application.Current.TryFindResource(type) as Style;
            var chain = new List<string>();
            var hasTemplate = false;
            for (var s = style; s is not null; s = s.BasedOn)
            {
                var templateSetter = s.Setters.OfType<Setter>().Any(x => x.Property == System.Windows.Controls.Control.TemplateProperty);
                hasTemplate |= templateSetter;
                chain.Add($"{s.TargetType.Name}[{s.Setters.Count} setters{(templateSetter ? ", template" : "")}]");
            }
            logger.LogInformation("Style {Type}: {Chain} → template={HasTemplate}", type.Name, string.Join(" ← ", chain), hasTemplate);
        }
        foreach (var dictionary in Application.Current.Resources.MergedDictionaries)
            logger.LogInformation("Merged: {Source} ({Type}, {Count} keys)", dictionary.Source?.OriginalString ?? "(no source)", dictionary.GetType().Name, dictionary.Count);
    }

    private static async Task WaitUntil(Func<bool> condition, int timeoutMs)
    {
        var start = Environment.TickCount64;
        while (!condition() && Environment.TickCount64 - start < timeoutMs) await Task.Delay(100);
        await Task.Delay(200);
    }
}
