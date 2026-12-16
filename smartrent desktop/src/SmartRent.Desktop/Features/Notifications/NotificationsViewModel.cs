using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CommunityToolkit.Mvvm.Messaging;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Domain;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Notifications;

public sealed record TypeOption(NotificationType? Value, string Label);

public sealed record NotificationGroup(string Header, IReadOnlyList<NotificationItem> Items);

/// <summary>
/// Trung tâm thông báo — độc lập với Ticket: đọc/chưa đọc, đã xử lý, lọc theo loại, mở đối tượng liên quan, quét lại cảnh báo từ dữ liệu.
/// Cảnh báo tự giải quyết khi sự việc không còn (ví dụ hóa đơn đã thu đủ).
/// </summary>
public sealed partial class NotificationsViewModel : PageViewModel, IRecipient<DataChangedMessage>
{
    private readonly INotificationService _notifications;
    private readonly INavigationService _navigation;
    private readonly IToastService _toast;
    private readonly IClock _clock;
    private readonly Debouncer _debouncer = new(TimeSpan.FromMilliseconds(300));
    private bool _active;

    public NotificationsViewModel(INotificationService notifications, INavigationService navigation, IToastService toast, IClock clock, ILogger<NotificationsViewModel> logger)
    {
        _notifications = notifications;
        _navigation = navigation;
        _toast = toast;
        _clock = clock;
        Logger = logger;
        Title = "Thông báo";
        SelectedType = Types[0];
        WeakReferenceMessenger.Default.Register(this);
    }

    public IReadOnlyList<TypeOption> Types { get; } = [new(null, "Mọi loại"), .. Enum.GetValues<NotificationType>().Select(t => new TypeOption(t, Labels.Of(t)))];
    public ObservableCollection<NotificationGroup> Groups { get; } = [];

    [ObservableProperty] public partial TypeOption SelectedType { get; set; }
    /// <summary>unread · open (chưa xử lý) · handled · all</summary>
    [ObservableProperty] public partial string Filter { get; set; } = "open";
    [ObservableProperty] public partial int UnreadCount { get; set; }
    [ObservableProperty] public partial int OpenCount { get; set; }
    [ObservableProperty] public partial int CriticalCount { get; set; }
    [ObservableProperty] public partial int HandledCount { get; set; }

    partial void OnSelectedTypeChanged(TypeOption value) { if (HasLoadedOnce) _ = ReloadAsync(); }
    partial void OnFilterChanged(string value) { if (HasLoadedOnce) _ = ReloadAsync(); }

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack)
    {
        _active = true;
        if (!isBack && parameter is string filter) Filter = filter;
        return ReloadAsync();
    }

    public override void OnNavigatedFrom()
    {
        _active = false;
        base.OnNavigatedFrom();
    }

    protected override async Task LoadAsync(CancellationToken ct)
    {
        var all = await _notifications.GetAsync(new NotificationQuery(SelectedType.Value), ct);
        ct.ThrowIfCancellationRequested();
        UnreadCount = all.Count(n => !n.IsRead && !n.IsHandled);
        OpenCount = all.Count(n => !n.IsHandled);
        CriticalCount = all.Count(n => !n.IsHandled && n.Severity == NotificationSeverity.Critical);
        HandledCount = all.Count(n => n.IsHandled);
        var items = all.Where(n => Filter switch
        {
            "unread" => !n.IsRead && !n.IsHandled,
            "open" => !n.IsHandled,
            "handled" => n.IsHandled,
            _ => true
        }).ToList();
        var today = _clock.Today;
        string Bucket(DateTime at) => DateOnly.FromDateTime(at) == today ? "Hôm nay"
            : DateOnly.FromDateTime(at) == today.AddDays(-1) ? "Hôm qua"
            : DateOnly.FromDateTime(at) > today.AddDays(-7) ? "7 ngày qua" : "Trước đó";
        Groups.Clear();
        foreach (var g in items.GroupBy(n => Bucket(n.CreatedAt))) Groups.Add(new NotificationGroup(g.Key, g.ToList()));
        Subtitle = $"{UnreadCount} chưa đọc · {OpenCount} cần xử lý";
        State = all.Count == 0 ? ViewState.Empty : items.Count == 0 ? ViewState.NoResults : ViewState.Loaded;
    }

    public void Receive(DataChangedMessage message)
    {
        if (_active && HasLoadedOnce && message.Affects(EntityKind.Notification)) _ = _debouncer.RunAsync(_ => ReloadAsync());
    }

    [RelayCommand] private void SetFilter(string? filter) => Filter = filter ?? "open";
    [RelayCommand] private void ClearFilters() { SelectedType = Types[0]; Filter = "all"; }

    [RelayCommand]
    private async Task OpenAsync(NotificationItem? item)
    {
        if (item is null) return;
        if (!item.IsRead) await _notifications.MarkReadAsync(item.Id);
        if (item.Target is { } target) await _navigation.NavigateAsync(target);
        else await ReloadAsync();
    }

    [RelayCommand]
    private async Task ToggleReadAsync(NotificationItem? item)
    {
        if (item is null) return;
        await _notifications.MarkReadAsync(item.Id, !item.IsRead);
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task HandleAsync(NotificationItem? item)
    {
        if (item is null || item.IsHandled) return;
        await _notifications.MarkHandledAsync(item.Id);
        _toast.Success("Đã đánh dấu đã xử lý");
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task MarkAllReadAsync()
    {
        await _notifications.MarkAllReadAsync();
        await ReloadAsync();
    }

    [RelayCommand]
    private async Task ScanAsync()
    {
        var created = await _notifications.RefreshAsync();
        if (created > 0) _toast.Info("Đã quét lại dữ liệu", $"{created} cảnh báo mới.");
        else _toast.Info("Đã quét lại dữ liệu", "Không có cảnh báo mới.");
        await ReloadAsync();
    }

    [RelayCommand] private Task OpenSettingsAsync() => _navigation.NavigateAsync(PageKey.Settings, "Notifications");

    public override void Dispose()
    {
        WeakReferenceMessenger.Default.UnregisterAll(this);
        _debouncer.Dispose();
        base.Dispose();
    }
}
