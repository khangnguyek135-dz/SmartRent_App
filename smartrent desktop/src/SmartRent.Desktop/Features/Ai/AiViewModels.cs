using System.Collections.ObjectModel;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.Logging;
using SmartRent.Core.Common;
using SmartRent.Core.Enums;
using SmartRent.Core.Interfaces;
using SmartRent.Core.Models;
using SmartRent.Desktop.Components.Common;
using SmartRent.Desktop.Services;
using SmartRent.Desktop.Services.Navigation;
using SmartRent.Desktop.ViewModels;

namespace SmartRent.Desktop.Features.Ai;

public sealed partial class AiMessageViewModel(AiMessage message) : ObservableObject
{
    public AiMessage Message { get; } = message;
    public bool IsUser => Message.Role == AiRole.User;
    public bool IsAssistant => !IsUser;
    public bool IsThinking { get; init; }
    public string Text => Message.Text;
    public DateTime At => Message.At;
    public IReadOnlyList<AiResultCard> Cards => Message.Cards;
    public IReadOnlyList<string> FollowUps => Message.FollowUps;
    public string? Source => Message.SourceSummary;
    public bool IsUnsupported => Message.IsUnsupported;
    public AiProposedAction? Action => Message.ProposedAction;
    public bool HasAction => Action is not null;
    public bool ActionPending => Action is { IsConfirmed: false, IsDismissed: false };
    public string? ActionResult => Action switch
    {
        { IsConfirmed: true } a => a.ResultMessage ?? "Đã xác nhận.",
        { IsDismissed: true } => "Đã bỏ qua đề xuất.",
        _ => null
    };

    public void Refresh()
    {
        OnPropertyChanged(nameof(ActionPending));
        OnPropertyChanged(nameof(ActionResult));
    }
}

/// <summary>
/// Phiên trò chuyện SmartRent AI dùng chung cho panel bên phải và trang AI: gửi (Enter), xuống dòng (Shift+Enter), tối đa 1000 ký tự,
/// trạng thái “đang kiểm tra dữ liệu”, gợi ý, card mở đối tượng, hành động đề xuất cần xác nhận, cuộc trò chuyện mới.
/// </summary>
public sealed partial class AiChatViewModel : ViewModelBase
{
    private readonly IAiAssistantService _ai;
    private readonly INavigationService _navigation;
    private readonly IToastService _toast;
    private readonly IUserContext _user;
    private readonly ILogger<AiChatViewModel> _logger;

    public AiChatViewModel(IAiAssistantService ai, INavigationService navigation, IToastService toast, IUserContext user, ILogger<AiChatViewModel> logger)
    {
        _ai = ai;
        _navigation = navigation;
        _toast = toast;
        _user = user;
        _logger = logger;
        foreach (var s in ai.GetSuggestions()) Suggestions.Add(s);
    }

    public ObservableCollection<AiMessageViewModel> Messages { get; } = [];
    public ObservableCollection<string> Suggestions { get; } = [];
    public int MaxLength => IAiAssistantService.MaxMessageLength;
    public bool IsEmpty => Messages.Count == 0;
    public bool IsEnabled => _ai.IsEnabled;
    public string CounterText => $"{Input.Length}/{MaxLength}";

    [ObservableProperty] public partial int? ConversationId { get; set; }
    [ObservableProperty] public partial string Input { get; set; } = string.Empty;
    [ObservableProperty] public partial bool IsThinking { get; set; }
    [ObservableProperty] public partial string? LastError { get; set; }

    /// <summary>Hội thoại thay đổi (tin mới, đổi/xóa hội thoại) — trang AI cập nhật lịch sử.</summary>
    public event EventHandler? ConversationChanged;

    partial void OnInputChanged(string value) => OnPropertyChanged(nameof(CounterText));

    private void RaiseEmpty() => OnPropertyChanged(nameof(IsEmpty));

    [RelayCommand]
    private async Task SendAsync()
    {
        var text = Input.Trim();
        if (text.Length == 0 || IsThinking) return;
        await AskAsync(text);
    }

    [RelayCommand]
    private Task AskSuggestionAsync(string? suggestion) => string.IsNullOrWhiteSpace(suggestion) || IsThinking ? Task.CompletedTask : AskAsync(suggestion);

    private async Task AskAsync(string text)
    {
        if (!_ai.IsEnabled)
        {
            LastError = _user.Can(Permission.UseAiAssistant) ? "SmartRent AI đang tắt trong Cài đặt." : "Vai trò hiện tại không được dùng SmartRent AI.";
            return;
        }
        LastError = null;
        var pending = new AiMessageViewModel(new AiMessage { Role = AiRole.User, Text = text, At = DateTime.Now });
        var thinking = new AiMessageViewModel(new AiMessage { Role = AiRole.Assistant, Text = "Đang kiểm tra dữ liệu…", At = DateTime.Now }) { IsThinking = true };
        Messages.Add(pending);
        Messages.Add(thinking);
        RaiseEmpty();
        Input = string.Empty;
        IsThinking = true;
        try
        {
            var result = await _ai.AskAsync(ConversationId, text);
            Messages.Remove(thinking);
            if (!result.Success)
            {
                Messages.Remove(pending);
                Input = text;
                LastError = result.Message ?? result.ErrorSummary;
                RaiseEmpty();
                return;
            }
            ConversationId = result.Value!.ConversationId;
            Messages[Messages.IndexOf(pending)] = new AiMessageViewModel(result.Value.Question);
            Messages.Add(new AiMessageViewModel(result.Value.Answer));
            ConversationChanged?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Trợ lý AI lỗi");
            Messages.Remove(thinking);
            LastError = "Trợ lý bận hoặc gặp lỗi — thử gửi lại.";
            Input = text;
        }
        finally
        {
            IsThinking = false;
        }
    }

    [RelayCommand]
    private void NewConversation()
    {
        ConversationId = null;
        Messages.Clear();
        LastError = null;
        RaiseEmpty();
        ConversationChanged?.Invoke(this, EventArgs.Empty);
    }

    public async Task LoadConversationAsync(int id)
    {
        var conversation = await _ai.GetConversationAsync(id);
        if (conversation is null) return;
        ConversationId = conversation.Id;
        Messages.Clear();
        foreach (var m in conversation.Messages) Messages.Add(new AiMessageViewModel(m));
        LastError = null;
        RaiseEmpty();
    }

    [RelayCommand]
    private Task OpenCardAsync(AiResultCard? card)
    {
        if (card?.TargetKind is not { } kind) return Task.CompletedTask;
        return _navigation.NavigateAsync(new NavigationTarget(kind, card.TargetId, card.NavigationKey));
    }

    [RelayCommand]
    private async Task ConfirmActionAsync(AiMessageViewModel? message)
    {
        if (message is null || ConversationId is not { } cid) return;
        var result = await _ai.ConfirmActionAsync(cid, message.Message.Id);
        if (result.Success) _toast.Info("Đã thực hiện đề xuất (mô phỏng)", result.Message);
        else _toast.Warning("Không thực hiện được", result.Message);
        message.Refresh();
    }

    [RelayCommand]
    private async Task DismissActionAsync(AiMessageViewModel? message)
    {
        if (message is null || ConversationId is not { } cid) return;
        await _ai.DismissActionAsync(cid, message.Message.Id);
        message.Refresh();
    }

    [RelayCommand]
    private void Copy(AiMessageViewModel? message)
    {
        if (message is null) return;
        try
        {
            Clipboard.SetText(message.Action?.Draft ?? message.Text);
            _toast.Success("Đã sao chép");
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Không sao chép được");
        }
    }
}

/// <summary>Trang SmartRent AI: khung trò chuyện lớn + lịch sử hội thoại (cùng kho với panel).</summary>
public sealed partial class AiPageViewModel : PageViewModel, ITransientPage
{
    private readonly IAiAssistantService _ai;
    private readonly IDialogService _dialogs;
    private readonly IToastService _toast;

    public AiPageViewModel(AiChatViewModel chat, IAiAssistantService ai, IDialogService dialogs, IToastService toast, ILogger<AiPageViewModel> logger)
    {
        Chat = chat;
        _ai = ai;
        _dialogs = dialogs;
        _toast = toast;
        Logger = logger;
        Title = "SmartRent AI";
        Subtitle = "AI Demo — trả lời từ dữ liệu mẫu, chưa kết nối mô hình thật";
        Chat.ConversationChanged += OnConversationChanged;
    }

    public AiChatViewModel Chat { get; }
    public ObservableCollection<AiConversationSummary> History { get; } = [];
    [ObservableProperty] public partial AiConversationSummary? SelectedHistory { get; set; }

    partial void OnSelectedHistoryChanged(AiConversationSummary? value)
    {
        if (value is not null && value.Id != Chat.ConversationId) _ = Chat.LoadConversationAsync(value.Id);
    }

    protected override Task OnNavigatedToAsync(object? parameter, bool isBack) => ReloadAsync();

    protected override async Task LoadAsync(CancellationToken ct)
    {
        await LoadHistoryAsync();
        State = ViewState.Loaded;
    }

    private async Task LoadHistoryAsync()
    {
        var items = await _ai.GetConversationsAsync();
        History.Clear();
        foreach (var h in items) History.Add(h);
        SelectedHistory = History.FirstOrDefault(h => h.Id == Chat.ConversationId);
    }

    private void OnConversationChanged(object? sender, EventArgs e) => _ = LoadHistoryAsync();

    [RelayCommand]
    private async Task DeleteAsync(AiConversationSummary? item)
    {
        if (item is null) return;
        if (!await _dialogs.ConfirmAsync("Xóa hội thoại", $"Xóa “{item.Title}” khỏi lịch sử demo?", "Xóa", DialogTone.Danger)) return;
        var result = await _ai.DeleteConversationAsync(item.Id);
        if (!result.Success) { _toast.Error("Không xóa được", result.Message); return; }
        if (Chat.ConversationId == item.Id) Chat.NewConversationCommand.Execute(null);
        await LoadHistoryAsync();
    }

    public override void Dispose()
    {
        Chat.ConversationChanged -= OnConversationChanged;
        base.Dispose();
    }
}
