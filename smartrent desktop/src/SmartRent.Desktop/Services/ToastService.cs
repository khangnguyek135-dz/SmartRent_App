using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using SmartRent.Core.Enums;
using Wpf.Ui.Controls;

namespace SmartRent.Desktop.Services;

public enum ToastKind { Success, Info, Warning, Error }

public sealed partial class ToastItem : ObservableObject
{
    public required ToastKind Kind { get; init; }
    public required string Title { get; init; }
    public string? Message { get; init; }
    public DateTime CreatedAt { get; } = DateTime.Now;
    public string? ActionText { get; init; }
    public Action? Action { get; init; }

    public StatusTone Tone => Kind switch
    {
        ToastKind.Success => StatusTone.Success,
        ToastKind.Warning => StatusTone.Warning,
        ToastKind.Error => StatusTone.Danger,
        _ => StatusTone.Primary
    };

    public SymbolRegular Icon => Kind switch
    {
        ToastKind.Success => SymbolRegular.CheckmarkCircle24,
        ToastKind.Warning => SymbolRegular.Warning24,
        ToastKind.Error => SymbolRegular.ErrorCircle24,
        _ => SymbolRegular.Info24
    };

    internal DispatcherTimer? Timer { get; set; }
    internal ToastService? Owner { get; set; }

    [RelayCommand]
    private void Close() => Owner?.Dismiss(this);

    [RelayCommand]
    private void RunAction()
    {
        Action?.Invoke();
        Owner?.Dismiss(this);
    }
}

public interface IToastService
{
    ObservableCollection<ToastItem> Toasts { get; }
    void Show(ToastKind kind, string title, string? message = null, string? actionText = null, Action? action = null);
    void Success(string title, string? message = null);
    void Info(string title, string? message = null);
    void Warning(string title, string? message = null);
    void Error(string title, string? message = null);
}

/// <summary>Thông báo kết quả thao tác (góc phải dưới), tự ẩn; lỗi hiển thị lâu hơn.</summary>
public sealed class ToastService : IToastService
{
    private const int MaxVisible = 4;

    public ObservableCollection<ToastItem> Toasts { get; } = [];

    public void Show(ToastKind kind, string title, string? message = null, string? actionText = null, Action? action = null)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;
        if (!dispatcher.CheckAccess())
        {
            dispatcher.BeginInvoke(() => Show(kind, title, message, actionText, action));
            return;
        }

        var item = new ToastItem { Kind = kind, Title = title, Message = message, ActionText = actionText, Action = action, Owner = this };
        Toasts.Add(item);
        while (Toasts.Count > MaxVisible) Dismiss(Toasts[0]);

        var duration = kind == ToastKind.Error ? TimeSpan.FromSeconds(7) : TimeSpan.FromSeconds(actionText is null ? 4.5 : 7);
        item.Timer = new DispatcherTimer { Interval = duration };
        item.Timer.Tick += (_, _) => Dismiss(item);
        item.Timer.Start();
    }

    public void Success(string title, string? message = null) => Show(ToastKind.Success, title, message);
    public void Info(string title, string? message = null) => Show(ToastKind.Info, title, message);
    public void Warning(string title, string? message = null) => Show(ToastKind.Warning, title, message);
    public void Error(string title, string? message = null) => Show(ToastKind.Error, title, message);

    internal void Dismiss(ToastItem item)
    {
        item.Timer?.Stop();
        item.Timer = null;
        Toasts.Remove(item);
    }
}
