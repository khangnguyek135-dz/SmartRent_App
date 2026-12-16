using System.Collections.ObjectModel;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using Microsoft.Win32;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;
using SmartRent.Core.Services;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;
using Wpf.Ui.Controls;

namespace SmartRent.Desktop.Features.Settings;

public sealed record SectionItem(SettingsSection Section, string Label, SymbolRegular Icon, string Description);

/// <summary>Bọc mẫu email để xem trước trực tiếp khi gõ (ghi xuyên vào bản sao cài đặt).</summary>
public sealed partial class TemplateEditor(EmailTemplate template, Func<string, string> render) : ObservableObject
{
    public EmailTemplate Template { get; } = template;
    public string Name => Template.Name;

    public string Subject
    {
        get => Template.Subject;
        set { if (Template.Subject == value) return; Template.Subject = value; OnPropertyChanged(); OnPropertyChanged(nameof(PreviewSubject)); }
    }

    public string Body
    {
        get => Template.Body;
        set { if (Template.Body == value) return; Template.Body = value; OnPropertyChanged(); OnPropertyChanged(nameof(PreviewBody)); }
    }

    public string PreviewSubject => render(Subject);
    public string PreviewBody => render(Body);
}

/// <summary>
/// Cài đặt 12 nhóm: chỉnh trên bản sao, lưu từng nhóm (kiểm tra hợp lệ, ghi nhật ký), hủy thay đổi, cảnh báo khi rời trang chưa lưu.
/// SMTP không lưu mật khẩu; “gửi thử”, sao lưu và kết nối website là mô phỏng và được ghi rõ trên màn hình.
/// </summary>
public sealed partial class SettingsViewModel : PageViewModel, ITransientPage
{
    private static readonly JsonSerializerOptions Json = new();
    private readonly ISettingsService _settings;
    private readonly IUserContext _user;
    private readonly IThemeService _theme;
    private readonly UiPreferences _preferences;
    private readonly INavigationService _navigation;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;
    private readonly IFileSaveService _files;
    private Dictionary<SettingsSection, string> _snapshots = [];

    public SettingsViewModel(ISettingsService settings, IUserContext user, IThemeService theme, UiPreferences preferences, INavigationService navigation, IDialogService dialogs,
        IToastService toast, IFileSaveService files, ILogger<SettingsViewModel> logger)
    {
        _settings = settings;
        _user = user;
        _theme = theme;
        _preferences = preferences;
        _navigation = navigation;
        _dialogs = dialogs;
        _toast = toast;
        _files = files;
        Logger = logger;
        Title = "Cài đặt";
        Model = settings.GetCopy();
        SelectedSection = Sections[0];
    }

    public IReadOnlyList<SectionItem> Sections { get; } =
    [
        new(SettingsSection.General, "Chung", SymbolRegular.Settings24, "Tên workspace, múi giờ, tiền tệ, độ trễ mô phỏng"),
        new(SettingsSection.Organization, "Thông tin đơn vị", SymbolRegular.Building24, "Tên pháp lý, mã số thuế, tài khoản ngân hàng in trên hóa đơn"),
        new(SettingsSection.Billing, "Tính tiền & hóa đơn", SymbolRegular.Calculator24, "Ngày lập, hạn thanh toán, đơn giá mặc định, cảnh báo bất thường"),
        new(SettingsSection.Smtp, "Email (SMTP)", SymbolRegular.Mail24, "Máy chủ gửi email — bản demo không gửi email thật"),
        new(SettingsSection.EmailTemplates, "Mẫu email", SymbolRegular.MailTemplate24, "Nội dung email hóa đơn, nhắc nợ, hợp đồng, biên nhận"),
        new(SettingsSection.Reminders, "Nhắc nhở tự động", SymbolRegular.AlertOn24, "Lịch nhắc trước/sau hạn, nhắc hợp đồng"),
        new(SettingsSection.Support, "Hỗ trợ khách thuê", SymbolRegular.PersonSupport24, "Email, hotline, giờ làm việc hiển thị cho khách"),
        new(SettingsSection.Appearance, "Giao diện", SymbolRegular.PaintBrush24, "Chủ đề sáng/tối, thanh bên, hiệu ứng"),
        new(SettingsSection.Notifications, "Thông báo", SymbolRegular.Alert24, "Loại cảnh báo được tạo trong Trung tâm thông báo"),
        new(SettingsSection.Website, "Kết nối website", SymbolRegular.GlobeDesktop24, "Địa chỉ backend, cổng khách, webhook (mô phỏng)"),
        new(SettingsSection.Ai, "SmartRent AI", SymbolRegular.BotSparkle24, "Bật/tắt trợ lý demo, gợi ý, hành động đề xuất"),
        new(SettingsSection.Backup, "Sao lưu", SymbolRegular.CloudArrowUp24, "Lịch sao lưu (mô phỏng), xuất cấu hình")
    ];

    public IReadOnlyList<string> ThemeOptions { get; } = ["Light", "Dark", "System"];
    public IReadOnlyList<string> EncryptionOptions { get; } = ["STARTTLS", "SSL", "NONE"];
    public ObservableCollection<TemplateEditor> Templates { get; } = [];
    public IReadOnlyList<string> TemplateVariables => _settings.TemplateVariables.Select(v => $"{{{v}}}").ToList();

    [ObservableProperty] public partial AppSettings Model { get; set; }
    [ObservableProperty] public partial SectionItem SelectedSection { get; set; }
    [ObservableProperty] public partial TemplateEditor? SelectedTemplate { get; set; }
    [ObservableProperty] public partial bool IsSaving { get; set; }
    [ObservableProperty] public partial string? SaveErrors { get; set; }
    [ObservableProperty] public partial string TestRecipient { get; set; } = "nhan-thu@example.test";
    [ObservableProperty] public partial bool PasswordTyped { get; set; }
    [ObservableProperty] public partial bool IsTesting { get; set; }

    public bool CanEdit => SelectedSection.Section switch
    {
        SettingsSection.Appearance => true,
        SettingsSection.Website => _user.Can(Core.Enums.Permission.ManageWebsiteIntegration),
        _ => _user.Can(Core.Enums.Permission.ManageSettings)
    };

    partial void OnSelectedSectionChanged(SectionItem value)
    {
        SaveErrors = null;
        OnPropertyChanged(nameof(CanEdit));
    }

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        if (!isBack && parameter is string key && Enum.TryParse<SettingsSection>(key, true, out var section))
            SelectedSection = Sections.First(s => s.Section == section);
        return ReloadAsync();
    }

    protected override Task LoadAsync(CancellationToken ct)
    {
        Model = _settings.GetCopy();
        // Giao diện phản ánh trạng thái thực của máy này (theme đang dùng, tùy chọn đã lưu).
        if (Model.Appearance.Theme != "System") Model.Appearance.Theme = _theme.IsDark ? "Dark" : "Light";
        Model.Appearance.SidebarCollapsed = _preferences.SidebarCollapsed;
        Model.Appearance.ReduceMotion = _preferences.ReduceMotion;
        _snapshots = Enum.GetValues<SettingsSection>().ToDictionary(s => s, s => Snapshot(Model, s));
        BuildTemplates();
        PasswordTyped = Model.Smtp.HasPasswordPlaceholder;
        Subtitle = "Lưu riêng từng nhóm · mọi thay đổi được ghi nhật ký";
        State = ViewState.Loaded;
        return Task.CompletedTask;
    }

    private void BuildTemplates()
    {
        var key = SelectedTemplate?.Template.Key;
        Templates.Clear();
        foreach (var t in Model.EmailTemplates) Templates.Add(new TemplateEditor(t, _settings.RenderTemplatePreview));
        SelectedTemplate = Templates.FirstOrDefault(t => t.Template.Key == key) ?? Templates.FirstOrDefault();
    }

    private static string Snapshot(AppSettings s, SettingsSection section) => section switch
    {
        SettingsSection.General => JsonSerializer.Serialize(s.General, Json),
        SettingsSection.Organization => JsonSerializer.Serialize(s.Organization, Json),
        SettingsSection.Billing => JsonSerializer.Serialize(s.Billing, Json),
        SettingsSection.Smtp => JsonSerializer.Serialize(SmtpShape(s.Smtp), Json),
        SettingsSection.EmailTemplates => JsonSerializer.Serialize(s.EmailTemplates, Json),
        SettingsSection.Reminders => JsonSerializer.Serialize(s.Reminders, Json),
        SettingsSection.Support => JsonSerializer.Serialize(s.Support, Json),
        SettingsSection.Appearance => JsonSerializer.Serialize(s.Appearance, Json),
        SettingsSection.Notifications => JsonSerializer.Serialize(s.Notifications, Json),
        SettingsSection.Website => JsonSerializer.Serialize(s.Website, Json),
        SettingsSection.Ai => JsonSerializer.Serialize(s.Ai, Json),
        SettingsSection.Backup => JsonSerializer.Serialize(new { s.Backup.AutoBackup, s.Backup.Schedule, s.Backup.Location }, Json),
        _ => string.Empty
    };

    private static object SmtpShape(SmtpSettings m) => new { m.Enabled, m.Host, m.Port, m.Encryption, m.UseAuthentication, m.Username, m.HasPasswordPlaceholder, m.FromEmail, m.FromName };

    private bool IsDirty(SettingsSection section) => _snapshots.TryGetValue(section, out var saved) && saved != Snapshot(Model, section);

    private IReadOnlyList<SectionItem> DirtySections() => Sections.Where(s => IsDirty(s.Section)).ToList();

    public override async Task<bool> CanNavigateAwayAsync()
    {
        var dirty = DirtySections();
        if (dirty.Count == 0) return true;
        var choice = await _dialogs.AskUnsavedChangesAsync();
        return choice switch
        {
            UnsavedChoice.Save => await SaveAllAsync(dirty),
            UnsavedChoice.Discard => true,
            _ => false
        };
    }

    private async Task<bool> SaveAllAsync(IReadOnlyList<SectionItem> sections)
    {
        foreach (var s in sections)
            if (!await SaveSectionAsync(s.Section)) { SelectedSection = s; return false; }
        return true;
    }

    private async Task<bool> SaveSectionAsync(SettingsSection section)
    {
        SaveErrors = null;
        IsSaving = true;
        try
        {
            if (section == SettingsSection.Smtp) Model.Smtp.HasPasswordPlaceholder = PasswordTyped;
            var result = await _settings.SaveSectionAsync(section, Model);
            if (!result.Success)
            {
                SaveErrors = result.Errors.Count > 0 ? string.Join("\n", result.Errors.Select(e => $"• {e.Message}")) : result.Message;
                return false;
            }
            _snapshots[section] = Snapshot(Model, section);
            if (section == SettingsSection.Appearance) ApplyAppearance();
            _toast.Success(result.Message ?? "Đã lưu");
            return true;
        }
        finally
        {
            IsSaving = false;
        }
    }

    private void ApplyAppearance()
    {
        var a = Model.Appearance;
        var theme = a.Theme switch
        {
            "Dark" => AppTheme.Dark,
            "System" => SystemPrefersDark() ? AppTheme.Dark : AppTheme.Light,
            _ => AppTheme.Light
        };
        if (theme != _theme.Current) _theme.Apply(theme);
        _preferences.ReduceMotion = a.ReduceMotion;
        Behaviors.TransitionContentControl.ReduceMotion = a.ReduceMotion;
        _preferences.SidebarCollapsed = a.SidebarCollapsed;
        _preferences.Save();
    }

    private static bool SystemPrefersDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int light && light == 0;
        }
        catch
        {
            return false;
        }
    }

    [RelayCommand] private Task SaveAsync() => SaveSectionAsync(SelectedSection.Section);

    [RelayCommand]
    private void Discard()
    {
        var fresh = _settings.GetCopy();
        var m = Model;
        switch (SelectedSection.Section)
        {
            case SettingsSection.General: m.General = fresh.General; break;
            case SettingsSection.Organization: m.Organization = fresh.Organization; break;
            case SettingsSection.Billing: m.Billing = fresh.Billing; break;
            case SettingsSection.Smtp: m.Smtp = fresh.Smtp; PasswordTyped = fresh.Smtp.HasPasswordPlaceholder; break;
            case SettingsSection.EmailTemplates: m.EmailTemplates = fresh.EmailTemplates; BuildTemplates(); break;
            case SettingsSection.Reminders: m.Reminders = fresh.Reminders; break;
            case SettingsSection.Support: m.Support = fresh.Support; break;
            case SettingsSection.Appearance: m.Appearance = fresh.Appearance; break;
            case SettingsSection.Notifications: m.Notifications = fresh.Notifications; break;
            case SettingsSection.Website: m.Website = fresh.Website; break;
            case SettingsSection.Ai: m.Ai = fresh.Ai; break;
            case SettingsSection.Backup: m.Backup = fresh.Backup; break;
        }
        SaveErrors = null;
        // Gán lại để binding đọc giá trị mới (đối tượng cài đặt là POCO không phát thông báo).
        Model = null!;
        Model = m;
        _toast.Info("Đã hủy thay đổi", SelectedSection.Label);
    }

    [RelayCommand]
    private async Task TestSmtpAsync()
    {
        IsTesting = true;
        try
        {
            var result = await _settings.TestSmtpAsync(Model.Smtp, TestRecipient);
            if (result.Success) _toast.Info("Kiểm tra cấu hình (mô phỏng)", result.Message);
            else _toast.Warning("Cấu hình chưa hợp lệ", result.Errors.Count > 0 ? string.Join(" ", result.Errors.Select(e => e.Message)) : result.Message);
            var fresh = _settings.GetCopy().Smtp;
            Model.Smtp.LastTestAt = fresh.LastTestAt;
            Model.Smtp.LastTestResult = fresh.LastTestResult;
            OnPropertyChanged(nameof(Model));
        }
        finally
        {
            IsTesting = false;
        }
    }

    [RelayCommand]
    private void InsertVariable(string? variable)
    {
        if (SelectedTemplate is null || string.IsNullOrEmpty(variable)) return;
        SelectedTemplate.Body = $"{SelectedTemplate.Body}{variable}";
    }

    [RelayCommand]
    private async Task ExportConfigAsync()
    {
        var copy = _settings.GetCopy();
        copy.Smtp.HasPasswordPlaceholder = false;
        var json = JsonSerializer.Serialize(copy, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
        try
        {
            var path = await _files.SaveTextAsync($"smartrent-settings-{DateTime.Now:yyyyMMdd}.json", "Tệp JSON", ".json", json);
            if (path is not null) _toast.Success("Đã xuất cấu hình", path);
        }
        catch (Exception ex)
        {
            Logger?.LogError(ex, "Xuất cấu hình thất bại");
            _toast.Error("Không ghi được tệp", ex.Message);
        }
    }

    [RelayCommand] private Task OpenWebsiteAsync() => _navigation.NavigateAsync(PageKey.Website);
    [RelayCommand] private Task OpenNotificationsAsync() => _navigation.NavigateAsync(PageKey.Notifications);

    public string SectionLabel(SettingsSection s) => DemoSettingsService.LabelOf(s);
}
