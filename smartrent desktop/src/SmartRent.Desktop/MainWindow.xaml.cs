using System.Windows;
using System.Windows.Input;
using Microsoft.Extensions.Logging;
using SmartRent.Desktop.Hosting;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop;

public partial class MainWindow
{
    private readonly MainWindowViewModel _viewModel;
    private readonly StartupOptions _options;
    private readonly ILogger<MainWindow> _logger;

    public MainWindow(MainWindowViewModel viewModel, StartupOptions options, ILogger<MainWindow> logger)
    {
        _viewModel = viewModel;
        _options = options;
        _logger = logger;
        DataContext = viewModel;
        InitializeComponent();
        Loaded += OnLoaded;
        PreviewKeyDown += OnPreviewKeyDown;
        Closing += OnClosing;
    }

    private bool _closeConfirmed;

    /// <summary>Đóng cửa sổ khi form còn thay đổi chưa lưu: hỏi Lưu / Bỏ thay đổi / Ở lại như khi rời trang.</summary>
    private async void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_closeConfirmed || _options.IsCaptureMode || _viewModel.Shell?.Navigation.Current is not { } page) return;
        e.Cancel = true;
        try
        {
            if (!await page.CanNavigateAwayAsync()) return;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lỗi khi kiểm tra thay đổi chưa lưu trước khi đóng");
        }
        _closeConfirmed = true;
        Close();
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoaded;
        await _viewModel.InitializeAsync();
        if (_options.IsCaptureMode)
        {
            try
            {
                await new CaptureRunner(this, _viewModel, _options, _logger).RunAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Chế độ chụp màn hình thất bại");
            }
            finally
            {
                Close();
            }
        }
    }

    /// <summary>Esc đóng hộp thoại trên cùng — xử lý ở cửa sổ vì hộp thoại là overlay.</summary>
    private void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && _viewModel.Dialogs.HasOpenDialog)
        {
            _viewModel.Dialogs.CancelTop();
            e.Handled = true;
        }
    }
}
