using System.Windows;
using System.Windows.Threading;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SmartRent.Desktop.Behaviors;
using SmartRent.Desktop.Components.Charts;
using SmartRent.Desktop.Hosting;
using SmartRent.Desktop.Services;

namespace SmartRent.Desktop;

public partial class App : Application
{
    private IHost? _host;
    private ILogger<App>? _logger;

    public static IServiceProvider Services => ((App)Current)._host?.Services
        ?? throw new InvalidOperationException("Ứng dụng chưa khởi tạo xong.");

    protected override async void OnStartup(StartupEventArgs e)
    {
        // Định dạng số/ngày trong binding (StringFormat) theo tiếng Việt: 2.575 thay vì 2,575.
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement),
            new FrameworkPropertyMetadata(System.Windows.Markup.XmlLanguage.GetLanguage("vi-VN")));
        // Run/Span (TextElement) không kế thừa giá trị mặc định ở trên khi nằm trong DataTemplate → đặt riêng.
        FrameworkContentElement.LanguageProperty.OverrideMetadata(typeof(System.Windows.Documents.TextElement),
            new FrameworkPropertyMetadata(System.Windows.Markup.XmlLanguage.GetLanguage("vi-VN")));
        base.OnStartup(e);
        _host = AppHost.Build(e.Args);
        _logger = _host.Services.GetRequiredService<ILogger<App>>();
        RegisterGlobalExceptionHandlers();
        await _host.StartAsync();

        Themes.StyleOverrides.Apply(this);
        Behaviors.NestedScrollFix.Register();
        ChartStyles.ConfigureGlobal();
        var preferences = _host.Services.GetRequiredService<UiPreferences>();
        var options = _host.Services.GetRequiredService<StartupOptions>();
        TransitionContentControl.ReduceMotion = preferences.ReduceMotion || options.IsCaptureMode;

        var theme = _host.Services.GetRequiredService<IThemeService>();
        var useDark = options.IsCaptureMode ? options.CaptureDark : preferences.Theme == nameof(AppTheme.Dark);
        theme.Apply(useDark ? AppTheme.Dark : AppTheme.Light);

        _host.Services.GetRequiredService<DataChangedBridge>();
        var window = _host.Services.GetRequiredService<MainWindow>();
        MainWindow = window;
        window.Show();
        _logger.LogInformation("SmartRent Desktop khởi động (Demo Mode)");
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        try
        {
            if (_host is not null)
            {
                await _host.StopAsync(TimeSpan.FromSeconds(2));
                _host.Dispose();
            }
        }
        finally
        {
            base.OnExit(e);
        }
    }

    private void RegisterGlobalExceptionHandlers()
    {
        DispatcherUnhandledException += OnDispatcherUnhandledException;
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            _logger?.LogError(args.Exception, "Lỗi tác vụ nền không được xử lý");
            args.SetObserved();
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            _logger?.LogCritical(args.ExceptionObject as Exception, "Lỗi nghiêm trọng (terminating={Terminating})", args.IsTerminating);
    }

    private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        _logger?.LogError(e.Exception, "Lỗi giao diện không được xử lý");
        try
        {
            Services.GetRequiredService<IToastService>().Error("Đã xảy ra lỗi", $"{e.Exception.Message} (chi tiết trong file log)");
            e.Handled = true;
        }
        catch
        {
            // Nếu không hiển thị được toast thì để WPF xử lý mặc định.
        }
    }
}
