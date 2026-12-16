using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.MockData;
using SmartRent.Core.Models;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace SmartRent.Desktop.Services;

public static class AppPaths
{
    public static string DataFolder { get; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SmartRent");
    public static string LogFolder { get; } = Path.Combine(DataFolder, "logs");
    public static string PreferencesFile { get; } = Path.Combine(DataFolder, "preferences.json");
}

/// <summary>Tùy chọn giao diện lưu cục bộ (KHÔNG lưu mật khẩu, KHÔNG lưu dữ liệu nghiệp vụ).</summary>
public sealed class UiPreferences
{
    public string Theme { get; set; } = "Light";
    public bool SidebarCollapsed { get; set; }
    public bool RememberEmail { get; set; }
    public string? LastEmail { get; set; }
    public bool ReduceMotion { get; set; }

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static UiPreferences Load()
    {
        try
        {
            return File.Exists(AppPaths.PreferencesFile)
                ? JsonSerializer.Deserialize<UiPreferences>(File.ReadAllText(AppPaths.PreferencesFile)) ?? new UiPreferences()
                : new UiPreferences();
        }
        catch (Exception)
        {
            return new UiPreferences();
        }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(AppPaths.DataFolder);
            File.WriteAllText(AppPaths.PreferencesFile, JsonSerializer.Serialize(this, Json));
        }
        catch (Exception)
        {
            // Không chặn ứng dụng nếu không ghi được tùy chọn.
        }
    }
}

public enum AppTheme { Light, Dark }

public interface IThemeService
{
    AppTheme Current { get; }
    bool IsDark { get; }
    void Apply(AppTheme theme);
    void Toggle();
    event EventHandler? ThemeChanged;
}

/// <summary>Đổi bộ token màu (Colors.Light/Dark.xaml) và theme WPF UI lúc chạy.</summary>
public sealed class ThemeService(UiPreferences preferences, ILogger<ThemeService> logger) : IThemeService
{
    public AppTheme Current { get; private set; } = AppTheme.Light;
    public bool IsDark => Current == AppTheme.Dark;
    public event EventHandler? ThemeChanged;

    public void Apply(AppTheme theme)
    {
        var app = Application.Current;
        if (app is null) return;
        try
        {
            var dictionaries = app.Resources.MergedDictionaries;
            var source = new Uri($"pack://application:,,,/SmartRent;component/Themes/Colors.{theme}.xaml", UriKind.Absolute);
            var replacement = new ResourceDictionary { Source = source };
            var existing = dictionaries.FirstOrDefault(d => d.Source?.OriginalString.Contains("/Colors.", StringComparison.OrdinalIgnoreCase) == true
                                                           || d.Source?.OriginalString.StartsWith("Themes/Colors.", StringComparison.OrdinalIgnoreCase) == true);
            if (existing is not null) dictionaries[dictionaries.IndexOf(existing)] = replacement;
            else dictionaries.Insert(0, replacement);

            var wpfTheme = theme == AppTheme.Dark ? ApplicationTheme.Dark : ApplicationTheme.Light;
            ApplicationThemeManager.Apply(wpfTheme, WindowBackdropType.None, false);
            if (replacement["Color.Primary"] is Color accent)
                ApplicationAccentColorManager.Apply(accent, wpfTheme, false, false);

            Current = theme;
            preferences.Theme = theme.ToString();
            preferences.Save();
            ThemeChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Không áp dụng được theme {Theme}", theme);
        }
    }

    public void Toggle() => Apply(IsDark ? AppTheme.Light : AppTheme.Dark);
}

/// <summary>Tin nhắn: dữ liệu demo đã thay đổi (luôn phát trên UI thread).</summary>
public sealed record DataChangedMessage(IReadOnlySet<EntityKind> Kinds)
{
    public bool Affects(params EntityKind[] kinds) => kinds.Any(Kinds.Contains);
}

/// <summary>Chuyển sự kiện thay đổi của Mock Data Store sang Messenger trên UI thread (tránh truy cập UI từ luồng nền).</summary>
public sealed class DataChangedBridge : IDisposable
{
    private readonly IDataContext _data;

    public DataChangedBridge(IDataContext data)
    {
        _data = data;
        _data.Changed += OnChanged;
    }

    private void OnChanged(object? sender, DataChangedEventArgs e)
    {
        var message = new DataChangedMessage(e.Kinds);
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;
        if (dispatcher.CheckAccess()) WeakReferenceMessenger.Default.Send(message);
        else dispatcher.BeginInvoke(() => WeakReferenceMessenger.Default.Send(message));
    }

    public void Dispose() => _data.Changed -= OnChanged;
}

/// <summary>
/// Phiên làm việc demo: đăng nhập tạo một DI scope mới (trang danh sách, điều hướng, shell);
/// đăng xuất hủy scope để không rò rỉ trạng thái giữa các phiên/vai trò.
/// </summary>
public sealed class SessionService(IServiceProvider root, IAuthService auth, IUserContext user, ILogger<SessionService> logger)
{
    public IServiceScope? Scope { get; private set; }
    public AppUser? CurrentUser => user.CurrentUser;
    public bool IsAuthenticated => user.IsAuthenticated;

    public event EventHandler? LoggedIn;
    public event EventHandler? LoggedOut;

    public async Task<OperationResult<AppUser>> LoginAsync(string email, string password, CancellationToken ct = default)
    {
        var result = await auth.LoginAsync(email, password, ct);
        if (!result.Success) return result;
        Scope?.Dispose();
        Scope = root.CreateScope();
        logger.LogInformation("Đăng nhập demo: {Email} ({Role})", result.Value!.Email, result.Value.Role);
        LoggedIn?.Invoke(this, EventArgs.Empty);
        return result;
    }

    public async Task LogoutAsync()
    {
        var email = user.CurrentUser?.Email;
        await auth.LogoutAsync();
        LoggedOut?.Invoke(this, EventArgs.Empty);
        Scope?.Dispose();
        Scope = null;
        logger.LogInformation("Đăng xuất: {Email}", email);
    }
}

/// <summary>Chạy tác vụ sau khoảng trễ, hủy lần gọi trước (debounce tìm kiếm/bộ lọc).</summary>
public sealed class Debouncer(TimeSpan delay) : IDisposable
{
    private CancellationTokenSource? _cts;

    public async Task RunAsync(Func<CancellationToken, Task> action)
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        try
        {
            await Task.Delay(delay, token);
            await action(token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
    }

    public void Cancel() => _cts?.Cancel();

    public void Dispose()
    {
        _cts?.Cancel();
        _cts?.Dispose();
    }
}
